// Recambios/RecambiosSalidaFacturacionBridge.cs
using System;
using System.Data;
using LEGYAS.Config;
using LEGYAS.Data;
using LEGYAS.Facturacion;

namespace LEGYAS.Recambios
{
    public static class RecambiosSalidaFacturacionBridge
    {
        // Compatibilidad: algunos forms llaman a este nombre
        public static long CrearAlbaranDesdeSalida(int empresaId, long salidaId)
        {
            return CrearAlbaranBorradorDesdeSalida(empresaId, salidaId, emitir: false);
        }

        // Variante por si en algún sitio lo llaman con emitir
        public static long CrearAlbaranDesdeSalida(int empresaId, long salidaId, bool emitir)
        {
            return CrearAlbaranBorradorDesdeSalida(empresaId, salidaId, emitir);
        }

        // Variante por si en algún sitio lo llaman con serie
        public static long CrearAlbaranDesdeSalida(int empresaId, long salidaId, string serie)
        {
            // La serie realmente la decide el propio documento, pero mantenemos firma para compilar
            return CrearAlbaranBorradorDesdeSalida(empresaId, salidaId, emitir: false);
        }
        public static long CrearAlbaranBorradorDesdeSalida(int empresaId, long salidaId, bool emitir = false)
        {
            if (salidaId <= 0) throw new ArgumentException("salidaId inválido");

            if (!DbSession.IsReady)
                throw new InvalidOperationException("BD no seleccionada (DbSession).");

            using (var db = DbSession.OpenDb())
            {
                RecambiosBootstrap.Ensure(db);

                var rec = new RecambiosDocumentosService(db);
                var cab = rec.LoadSalida(salidaId);
                if (cab.Rows.Count == 0) throw new InvalidOperationException("La salida no existe.");

                var r0 = cab.Rows[0];

                // Si ya está enlazada a un albarán, reutilizamos
                long albaranExistente = 0;
                if (cab.Columns.Contains("AlbaranId"))
                    albaranExistente = ToLong(r0["AlbaranId"]);
                if (albaranExistente > 0) return albaranExistente;

                var fecha = ToDate(r0, "Fecha");
                var serie = ToStr(r0, "Serie", "A");
                var cliente = ToStr(r0, "Cliente", "");
                var motivo = cab.Columns.Contains("Motivo") ? Convert.ToString(r0["Motivo"]) ?? "" : "";

                var albSvc = new AlbaranesService(db);

                // Crea albarán
                var obs = $"Generado desde Salida #{salidaId}. {motivo}".Trim();
                long albaranId = albSvc.CreateBorrador(empresaId, fecha, serie, cliente, obs);

                // IVA por defecto
                var ps = new ParametrosService(db);
                ps.Ensure();
                var ivaDef = ps.GetInt(empresaId, "IVA_DEFECTO", 21);

                // Construimos dt compatible con SaveLineas()
                var dt = new DataTable();
                dt.Columns.Add("ArticuloId", typeof(long));
                dt.Columns.Add("Concepto", typeof(string));
                dt.Columns.Add("Cantidad", typeof(double));
                dt.Columns.Add("Precio", typeof(decimal));
                dt.Columns.Add("DtoPct", typeof(double));
                dt.Columns.Add("IvaPct", typeof(double));

                var lin = rec.LoadSalidaLineas(salidaId);
                foreach (DataRow lr in lin.Rows)
                {
                    long artId = lin.Columns.Contains("ArticuloId") ? ToLong(lr["ArticuloId"]) : 0;
                    string desc = lin.Columns.Contains("Descripcion") ? (Convert.ToString(lr["Descripcion"]) ?? "") : "";
                    double cant = lin.Columns.Contains("Cantidad") ? ToDouble(lr["Cantidad"]) : 0.0;

                    // Precio del albarán: usamos PrecioUnit si existe
                    decimal precio = 0m;
                    if (lin.Columns.Contains("PrecioUnit")) precio = ToDecimal(lr["PrecioUnit"]);

                    if (Math.Abs(cant) < 0.0000001) continue;

                    dt.Rows.Add(artId, desc, cant, precio, 0.0, (double)ivaDef);
                }

                albSvc.SaveLineas(albaranId, dt);

                if (emitir)
                    albSvc.Emitir(albaranId);

                // Persistimos enlace en la salida si la columna existe (migración ya la mete bootstrap)
                try
                {
                    db.ExecuteNonQuery(
                        "UPDATE R_Salidas SET AlbaranId=? WHERE Id=?",
                        AccessDb.P("@p1", albaranId),
                        AccessDb.P("@p2", salidaId));
                }
                catch { }

                // Estado (opcional)
                try
                {
                    db.ExecuteNonQuery(
                        "UPDATE R_Salidas SET Estado=? WHERE Id=?",
                        AccessDb.P("@p1", emitir ? "FACTURADA" : "BORRADOR"),
                        AccessDb.P("@p2", salidaId));
                }
                catch { }

                return albaranId;
            }
        }

        private static string ToStr(DataRow r, string col, string def)
        {
            try
            {
                if (r.Table.Columns.Contains(col) && r[col] != DBNull.Value)
                {
                    var s = Convert.ToString(r[col]) ?? "";
                    return string.IsNullOrWhiteSpace(s) ? def : s;
                }
            }
            catch { }
            return def;
        }

        private static DateTime ToDate(DataRow r, string col)
        {
            try
            {
                if (r.Table.Columns.Contains(col) && r[col] != DBNull.Value)
                {
                    if (DateTime.TryParse(Convert.ToString(r[col]), out var d)) return d;
                }
            }
            catch { }
            return DateTime.Today;
        }

        private static long ToLong(object o)
        {
            if (o == null || o == DBNull.Value) return 0;
            long.TryParse(Convert.ToString(o), out var v);
            return v;
        }

        private static double ToDouble(object o)
        {
            if (o == null || o == DBNull.Value) return 0.0;
            double.TryParse(Convert.ToString(o), out var v);
            return v;
        }

        private static decimal ToDecimal(object o)
        {
            if (o == null || o == DBNull.Value) return 0m;
            decimal.TryParse(Convert.ToString(o), out var v);
            return v;
        }
    }
}
