// Archivo: Taller/TallerFacturaBridge.cs
using System;
using System.Data;
using LEGYAS.Config;
using LEGYAS.Data;
using LEGYAS.Facturacion;

namespace LEGYAS.Taller
{
    /// <summary>
    /// Puente OT (TL_Ordenes) -> Factura (FC_FACTURAS/LINEAS).
    /// Crea líneas desde TL_OrdenTrabajos (MO) y TL_OrdenPiezas (material).
    /// </summary>
    public static class TallerFacturaBridge
    {
        public static Factura BuildFacturaBorradorFromOrden(AccessDb db, int empresaId, long ordenId)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            if (empresaId <= 0) throw new InvalidOperationException("EmpresaId inválida.");

            var cab = db.Query("SELECT * FROM TL_Ordenes WHERE Id=?", AccessDb.P("@p1", ordenId));
            if (cab.Rows.Count == 0) throw new InvalidOperationException("OT no encontrada.");

            var r = cab.Rows[0];

            var serieFactura = GetSerieFacturaDefecto(db, empresaId);
            var serieOt = ToStr(r, "Serie");
            var numOt = ToLong(r, "Numero");
            var mat = ToStr(r, "VehiculoMatricula");
            var cli = ToStr(r, "ClienteNombre");

            var f = new Factura
            {
                EmpresaId = empresaId,
                Serie = string.IsNullOrWhiteSpace(serieFactura) ? "A" : serieFactura.Trim(),
                Fecha = ToDate(r, "FechaApertura", DateTime.Today),

                // Señal circuito: esta factura viene de Taller
                OrdenTallerId = ordenId,

                // Tipificación VBSIR (SEGURO / GARANTIA / EXPRESS / TALLER)
                Tipo = InferTipoDesdeOrden(r),

                // Cliente
                ClienteNombre = cli,
                ClienteNif = ToStr(r, "ClienteNif"),
                ClienteDireccion = ToStr(r, "ClienteDireccion"),
                ClienteCP = ToStr(r, "ClienteCP"),
                ClientePoblacion = ToStr(r, "ClientePoblacion"),
                ClienteProvincia = ToStr(r, "ClienteProvincia"),
                ClientePais = string.IsNullOrWhiteSpace(ToStr(r, "ClientePais")) ? "ES" : ToStr(r, "ClientePais"),
                ClienteEmail = ToStr(r, "ClienteEmail"),
                ClienteTelefono = ToStr(r, "ClienteTelefono"),

                Observaciones = BuildObs(ToStr(r, "Obs"), $"{serieOt}-{numOt}", mat)
            };

            int orden = 1;

            // Mano de obra
            var trabajos = db.Query("SELECT * FROM TL_OrdenTrabajos WHERE OrdenId=? ORDER BY Id", AccessDb.P("@p1", ordenId));
            foreach (DataRow tr in trabajos.Rows)
            {
                var desc = SafeToString(tr, "Operacion");
                if (string.IsNullOrWhiteSpace(desc)) desc = SafeToString(tr, "Descripcion");
                if (string.IsNullOrWhiteSpace(desc)) desc = "Mano de obra";

                // ✅ FIX: esquema real TL_* usa Minutos/Unidades, no Horas/Cantidad
                var horas = ReadHorasFromTrabajoRow(tr);
                var precioHora = SafeToDecimal(tr, "PrecioHora", SafeToDecimal(tr, "Precio", 0m));
                var dto = SafeToDecimal(tr, "DtoPct", 0m);
                var iva = SafeToDecimal(tr, "IvaPct", 21m);

                if (horas == 0m) continue;

                f.Lineas.Add(new FacturaLinea
                {
                    Orden = orden++,
                    Concepto = $"MO - {desc}",
                    Cantidad = horas,
                    PrecioUnitario = precioHora,
                    DtoPct = dto,
                    IvaPct = iva
                });
            }

            // Material (piezas)
            var piezas = db.Query("SELECT * FROM TL_OrdenPiezas WHERE OrdenId=? ORDER BY Id", AccessDb.P("@p1", ordenId));
            foreach (DataRow pr in piezas.Rows)
            {
                var referencia = SafeToString(pr, "Referencia");
                var descripcion = SafeToString(pr, "Descripcion");
                var concepto = $"PIEZA - {referencia} {descripcion}".Trim();

                // ✅ FIX: esquema real TL_* usa Unidades, no Cantidad
                var cant = ReadCantidadFromPiezaRow(pr);
                var precio = SafeToDecimal(pr, "Precio", 0m);

                var dto = SafeToDecimal(pr, "DtoPct", 0m);
                var iva = SafeToDecimal(pr, "IvaPct", 21m);

                if (cant == 0m) continue;

                f.Lineas.Add(new FacturaLinea
                {
                    Orden = orden++,
                    Concepto = string.IsNullOrWhiteSpace(concepto) ? "PIEZA" : concepto,
                    Cantidad = cant,
                    PrecioUnitario = precio,
                    DtoPct = dto,
                    IvaPct = iva
                });
            }

            return f;
        }

        public static void MarkOrdenFacturada(AccessDb db, long ordenId, long facturaId)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            EnsureLinkSchema(db);

            db.ExecuteNonQuery(
                "UPDATE TL_Ordenes SET Estado='FACTURADA', FacturaId=?, FechaFactura=? WHERE Id=?",
                AccessDb.P("@p1", facturaId),
                AccessDb.P("@p2", DateTime.Now),
                AccessDb.P("@p3", ordenId));
        }

        private static void EnsureLinkSchema(AccessDb db)
        {
            TryAddColumn(db, "TL_Ordenes", "FacturaId", "LONG");
            TryAddColumn(db, "TL_Ordenes", "FechaFactura", "DATETIME");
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

        private static string BuildObs(string obs, string ot, string mat)
        {
            obs = (obs ?? "").Trim();
            var head = $"De OT {ot}" + (string.IsNullOrWhiteSpace(mat) ? "" : $" ({mat})");
            if (string.IsNullOrWhiteSpace(obs)) return head;
            return head + Environment.NewLine + obs;
        }
        private static string InferTipoDesdeOrden(DataRow r)
        {
            try
            {
                var raw = ToStr(r, "TipoOrden");
                if (string.IsNullOrWhiteSpace(raw))
                    raw = ToStr(r, "Tipo");

                var t = (raw ?? "").Trim().ToUpperInvariant();
                t = t.Replace("Í", "I").Replace("Á", "A").Replace("É", "E").Replace("Ó", "O").Replace("Ú", "U");
                if (t.Contains("SEG")) return "SEGURO";
                if (t.Contains("GAR")) return "GARANTIA";
                if (t.Contains("EXP")) return "EXPRESS";
                return "TALLER";
            }
            catch { return "TALLER"; }
        }

        private static decimal ReadHorasFromTrabajoRow(DataRow r)
        {
            if (r == null) return 0m;

            // TL_* nuevo: Minutos
            if (r.Table.Columns.Contains("Minutos") && r["Minutos"] != DBNull.Value)
            {
                try
                {
                    var minutos = Convert.ToDecimal(r["Minutos"]);
                    return Math.Round(minutos / 60m, 2);
                }
                catch { }
            }

            // Compat BD antigua: Horas
            if (r.Table.Columns.Contains("Horas") && r["Horas"] != DBNull.Value)
            {
                try { return Convert.ToDecimal(r["Horas"]); } catch { }
            }

            // Ultimo fallback: Cantidad (legacy)
            if (r.Table.Columns.Contains("Cantidad") && r["Cantidad"] != DBNull.Value)
            {
                try { return Convert.ToDecimal(r["Cantidad"]); } catch { }
            }

            return 0m;
        }

        private static decimal ReadCantidadFromPiezaRow(DataRow r)
        {
            if (r == null) return 0m;

            // TL_* nuevo: Unidades
            if (r.Table.Columns.Contains("Unidades") && r["Unidades"] != DBNull.Value)
            {
                try { return Convert.ToDecimal(r["Unidades"]); } catch { }
            }

            // Compat BD antigua: Cantidad
            if (r.Table.Columns.Contains("Cantidad") && r["Cantidad"] != DBNull.Value)
            {
                try { return Convert.ToDecimal(r["Cantidad"]); } catch { }
            }

            return 0m;
        }

        private static string ToStr(DataRow r, string col)
            => r.Table.Columns.Contains(col) ? Convert.ToString(r[col]) ?? "" : "";

        private static long ToLong(DataRow r, string col)
        {
            if (!r.Table.Columns.Contains(col)) return 0;
            long n; long.TryParse(Convert.ToString(r[col]), out n);
            return n;
        }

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
        private static string IroeTipoDesdeOrden(DataRow r)
        {
            return InferTipoDesdeOrden(r);
        }
    }
}
