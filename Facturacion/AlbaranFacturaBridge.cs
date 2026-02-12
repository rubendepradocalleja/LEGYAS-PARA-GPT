// Archivo: Facturacion/AlbaranFacturaBridge.cs
using System;
using System.Data;
using LEGYAS.Config;
using LEGYAS.Data;

namespace LEGYAS.Facturacion
{
    /// <summary>
    /// Puente ALBARAN -> FACTURA (circuito clásico VBSIR).
    /// - Construye un borrador de factura desde ALB_Albaranes/ALB_AlbaranLineas
    /// - Marca el albarán como FACTURADO y guarda FacturaId/FechaFactura.
    /// </summary>
    public static class AlbaranFacturaBridge
    {
        public static Factura BuildFacturaBorradorFromAlbaran(AccessDb db, int empresaId, long albaranId)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            if (empresaId <= 0) throw new InvalidOperationException("EmpresaId inválida.");

            var cab = db.Query("SELECT * FROM ALB_Albaranes WHERE Id=?", AccessDb.P("@p1", albaranId));
            if (cab.Rows.Count == 0) throw new InvalidOperationException("Albarán no encontrado.");

            var r = cab.Rows[0];

            // Serie factura por parámetro (si existe), fallback "A"
            var serieFactura = GetSerieFacturaDefecto(db, empresaId);

            var serieAlb = ToStr(r, "Serie");
            var numAlb = ToLong(r, "Numero");
            var txtAlb = $"{(string.IsNullOrWhiteSpace(serieAlb) ? "A" : serieAlb)}-{numAlb}";

            var f = new Factura
            {
                EmpresaId = empresaId,
                Serie = string.IsNullOrWhiteSpace(serieFactura) ? "A" : serieFactura.Trim(),
                Fecha = ToDate(r, "Fecha", DateTime.Today),
                ClienteNombre = ToStr(r, "ClienteNombre"),
                Observaciones = BuildObs(ToStr(r, "Observaciones"), txtAlb)
            };

            // Lineas
            var lin = db.Query("SELECT * FROM ALB_AlbaranLineas WHERE AlbaranId=? ORDER BY Orden, Id", AccessDb.P("@p1", albaranId));

            int orden = 1;
            foreach (DataRow lr in lin.Rows)
            {
                var concepto = SafeToString(lr, "Concepto");
                var cant = SafeToDecimal(lr, "Cantidad", 0m);
                var precio = SafeToDecimal(lr, "Precio", 0m);
                var dto = SafeToDecimal(lr, "DtoPct", 0m);
                var iva = SafeToDecimal(lr, "IvaPct", 21m);

                if (cant == 0m) continue;
                if (string.IsNullOrWhiteSpace(concepto))
                {
                    var artId = SafeToLong(lr, "ArticuloId", 0);
                    concepto = artId > 0 ? $"Artículo #{artId}" : "Línea sin concepto";
                }

                f.Lineas.Add(new FacturaLinea
                {
                    Orden = orden++,
                    Concepto = concepto,
                    Cantidad = cant,
                    PrecioUnitario = precio,
                    DtoPct = dto,
                    IvaPct = iva
                });
            }

            return f;
        }

        public static void MarkAlbaranFacturado(AccessDb db, long albaranId, long facturaId)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));

            EnsureLinkSchema(db);

            db.ExecuteNonQuery(
                "UPDATE ALB_Albaranes SET Estado='FACTURADO', Facturado=TRUE, FacturaId=?, FechaFactura=? WHERE Id=?",
                AccessDb.P("@p1", facturaId),
                AccessDb.P("@p2", DateTime.Now),
                AccessDb.P("@p3", albaranId));
        }

        private static void EnsureLinkSchema(AccessDb db)
        {
            TryAddColumn(db, "ALB_Albaranes", "FacturaId", "LONG");
            TryAddColumn(db, "ALB_Albaranes", "FechaFactura", "DATETIME");
            TryAddColumn(db, "ALB_Albaranes", "Facturado", "YESNO");
        }

        private static void TryAddColumn(AccessDb db, string table, string col, string type)
        {
            try { db.ExecuteNonQuery($"ALTER TABLE {table} ADD COLUMN {col} {type}"); } catch { }
        }

        private static string GetSerieFacturaDefecto(AccessDb db, int empresaId)
        {
            try
            {
                var ps = new ParametrosService(db);
                ps.Ensure();
                return ps.GetString(empresaId, "SERIE_FACTURA_DEFECTO", "A");
            }
            catch { return "A"; }
        }

        private static string BuildObs(string obs, string txtAlb)
        {
            obs = (obs ?? "").Trim();
            var head = $"De albarán {txtAlb}";
            if (string.IsNullOrWhiteSpace(obs)) return head;
            return head + Environment.NewLine + obs;
        }

        private static string ToStr(DataRow r, string col)
            => r.Table.Columns.Contains(col) ? Convert.ToString(r[col]) ?? "" : "";

        private static DateTime ToDate(DataRow r, string col, DateTime def)
        {
            if (!r.Table.Columns.Contains(col)) return def;
            try
            {
                var o = r[col];
                if (o == null || o == DBNull.Value) return def;
                return Convert.ToDateTime(o);
            }
            catch { return def; }
        }

        private static long ToLong(DataRow r, string col)
        {
            if (!r.Table.Columns.Contains(col)) return 0;
            long n; long.TryParse(Convert.ToString(r[col]), out n);
            return n;
        }

        private static string SafeToString(DataRow r, string col)
        {
            if (!r.Table.Columns.Contains(col)) return "";
            return Convert.ToString(r[col]) ?? "";
        }

        private static decimal SafeToDecimal(DataRow r, string col, decimal def)
        {
            if (!r.Table.Columns.Contains(col)) return def;
            try
            {
                var o = r[col];
                if (o == null || o == DBNull.Value) return def;
                decimal n;
                if (decimal.TryParse(Convert.ToString(o), out n)) return n;
                return def;
            }
            catch { return def; }
        }

        private static long SafeToLong(DataRow r, string col, long def)
        {
            if (!r.Table.Columns.Contains(col)) return def;
            try
            {
                var o = r[col];
                if (o == null || o == DBNull.Value) return def;
                long n;
                if (long.TryParse(Convert.ToString(o), out n)) return n;
                return def;
            }
            catch { return def; }
        }
    }
}
