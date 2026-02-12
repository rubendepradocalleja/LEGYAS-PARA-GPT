using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Linq;
using LEGYAS.Data;

namespace LEGYAS.Facturacion
{
    /// <summary>
    /// Circuito: ALB_Albaranes (emitidos) -> Factura (borrador/emitida) -> marcar albaranes facturados.
    /// </summary>
    public sealed class AlbaranesFacturacionService
    {
        private readonly AccessDb _db;
        private readonly int _empresaId;

        public AlbaranesFacturacionService(AccessDb db, int empresaId)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            _empresaId = empresaId;

            EnsureLinkColumns();
        }

        private void EnsureLinkColumns()
        {
            try { _db.ExecuteNonQuery("ALTER TABLE ALB_Albaranes ADD COLUMN FacturaId LONG"); } catch { }
            try { _db.ExecuteNonQuery("ALTER TABLE ALB_Albaranes ADD COLUMN Facturada YESNO"); } catch { }
            try { _db.ExecuteNonQuery("ALTER TABLE ALB_Albaranes ADD COLUMN FechaFacturacion DATETIME"); } catch { }
        }

        public long CrearFacturaDesdeAlbaranes(IReadOnlyList<long> albaranIds, string serieFactura, bool emitirFactura)
        {
            if (albaranIds == null || albaranIds.Count == 0)
                throw new InvalidOperationException("Selecciona al menos un albarán.");

            serieFactura = string.IsNullOrWhiteSpace(serieFactura) ? "A" : serieFactura.Trim();

            // 1) Cargar cabeceras
            var headers = LoadAlbaranes(albaranIds);

            // 2) Validaciones
            string clienteNombre = null;

            foreach (DataRow r in headers.Rows)
            {
                var estado = ToStr(r, "Estado").Trim().ToUpperInvariant();

                // Permitimos EMITIDA (y si alguien usa FACTURADA ya lo bloqueamos)
                if (estado != "EMITIDA" && estado != "FACTURADA")
                    throw new InvalidOperationException("Solo se pueden facturar albaranes emitidos.");

                var yaFact = ToBool(r, "Facturada") || ToLong(r, "FacturaId") > 0 || estado == "FACTURADA";
                if (yaFact)
                    throw new InvalidOperationException("Hay albaranes ya facturados dentro de la selección.");

                var cn = ToStr(r, "ClienteNombre").Trim();
                if (string.IsNullOrWhiteSpace(cn))
                    throw new InvalidOperationException("Hay albaranes sin cliente.");

                if (clienteNombre == null) clienteNombre = cn;
                else if (!clienteNombre.Equals(cn, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("No mezcles clientes. Selecciona albaranes del mismo cliente.");
            }

            // 3) Cargar líneas
            var lineas = LoadLineas(albaranIds);
            if (lineas.Rows.Count == 0)
                throw new InvalidOperationException("Los albaranes seleccionados no tienen líneas.");

            // 4) Construir Factura (ojo: Factura y FacturaLinea NO están dentro de FacturacionService)
            var factura = new Factura
            {
                EmpresaId = _empresaId,
                Serie = serieFactura,
                Fecha = GetMaxFecha(headers) ?? DateTime.Today,
                ClienteNombre = clienteNombre,
                Observaciones = "Facturación de albaranes: " + string.Join(", ",
                    headers.Rows.Cast<DataRow>().Select(r => $"{ToStr(r, "Serie")}-{ToLong(r, "Numero")}"))
            };

            foreach (DataRow lr in lineas.Rows)
            {
                var albSerie = ToStr(lr, "Serie");
                var albNumero = ToLong(lr, "Numero");

                factura.Lineas.Add(new FacturaLinea
                {
                    Concepto = $"{ToStr(lr, "Concepto")} (ALB {albSerie}-{albNumero})",
                    Cantidad = ToDec(lr, "Cantidad"),
                    PrecioUnitario = ToDec(lr, "PrecioUnitario"),
                    DtoPct = ToDec(lr, "DtoPct"),
                    IvaPct = ToDec(lr, "IvaPct")
                });
            }

            // 5) Guardar + emitir
            var fsvc = new FacturacionService(_empresaId);
            var facturaId = fsvc.SaveBorrador(factura);

            if (emitirFactura)
                fsvc.Emitir(facturaId);

            // 6) Marcar albaranes como facturados
            var now = DateTime.Now;
            foreach (var id in albaranIds.Distinct())
            {
                _db.ExecuteNonQuery(
                    "UPDATE ALB_Albaranes SET FacturaId=?, Facturada=TRUE, FechaFacturacion=?, Estado='FACTURADA' WHERE Id=?",
                    AccessDb.P("@p1", facturaId),
                    AccessDb.P("@p2", now),
                    AccessDb.P("@p3", id)
                );
            }

            return facturaId;
        }

        private DataTable LoadAlbaranes(IReadOnlyList<long> ids)
        {
            var inSql = string.Join(",", ids.Select(_ => "?"));
            var ps = new List<OleDbParameter>();

            ps.Add(AccessDb.P("@e", _empresaId));
            foreach (var id in ids) ps.Add(AccessDb.P("@id", id));

            return _db.Query(
                $"SELECT Id, EmpresaId, Serie, Numero, Fecha, ClienteNombre, Estado, Facturada, FacturaId " +
                $"FROM ALB_Albaranes WHERE EmpresaId=? AND Id IN ({inSql})",
                ps.ToArray()
            );
        }

        private DataTable LoadLineas(IReadOnlyList<long> ids)
        {
            var inSql = string.Join(",", ids.Select(_ => "?"));
            var ps = new List<OleDbParameter>();

            ps.Add(AccessDb.P("@e", _empresaId));
            foreach (var id in ids) ps.Add(AccessDb.P("@id", id));

            return _db.Query(
                $"SELECT a.Serie, a.Numero, l.Concepto, l.Cantidad, l.PrecioUnitario, l.DtoPct, l.IvaPct " +
                $"FROM ALB_Albaranes a INNER JOIN ALB_AlbaranLineas l ON a.Id=l.AlbaranId " +
                $"WHERE a.EmpresaId=? AND a.Id IN ({inSql}) " +
                $"ORDER BY a.Fecha, a.Serie, a.Numero, l.Id",
                ps.ToArray()
            );
        }

        private static DateTime? GetMaxFecha(DataTable headers)
        {
            DateTime? max = null;
            foreach (DataRow r in headers.Rows)
            {
                if (r["Fecha"] == DBNull.Value) continue;
                var d = Convert.ToDateTime(r["Fecha"]);
                if (max == null || d > max.Value) max = d;
            }
            return max;
        }

        private static string ToStr(DataRow r, string col)
            => r.Table.Columns.Contains(col) && r[col] != DBNull.Value ? Convert.ToString(r[col]) ?? "" : "";

        private static long ToLong(DataRow r, string col)
        {
            if (!r.Table.Columns.Contains(col) || r[col] == DBNull.Value) return 0;
            long n; long.TryParse(Convert.ToString(r[col]), out n);
            return n;
        }

        private static decimal ToDec(DataRow r, string col)
        {
            if (!r.Table.Columns.Contains(col) || r[col] == DBNull.Value) return 0m;
            decimal n; decimal.TryParse(Convert.ToString(r[col]), out n);
            return n;
        }

        private static bool ToBool(DataRow r, string col)
        {
            if (!r.Table.Columns.Contains(col) || r[col] == DBNull.Value) return false;
            try { return Convert.ToBoolean(r[col]); } catch { return false; }
        }
    }
}
