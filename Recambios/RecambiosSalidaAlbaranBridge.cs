using System;
using System.Data;
using LEGYAS.Config;
using LEGYAS.Data;
using LEGYAS.Facturacion;

namespace LEGYAS.Recambios
{
    /// <summary>
    /// Circuito: Recambios (Salida) -> Facturación (Albarán)
    /// - Crea borrador de ALB_Albaranes
    /// - Copia líneas de R_SalidaLineas a ALB_AlbaranLineas
    /// - Guarda enlace en R_Salidas.AlbaranId (si existe)
    /// </summary>
    public sealed class RecambiosSalidaAlbaranBridge
    {
        private readonly AccessDb _db;

        public RecambiosSalidaAlbaranBridge(AccessDb db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            RecambiosBootstrap.Ensure(_db);
        }

        public long CreateAlbaranFromSalida(int empresaId, long salidaId, bool emitirAlbaran = false)
        {
            if (salidaId <= 0) throw new ArgumentException("salidaId inválido");

            var recSvc = new RecambiosDocumentosService(_db);
            var cab = recSvc.LoadSalida(salidaId);
            if (cab.Rows.Count == 0) throw new InvalidOperationException("La salida no existe.");

            var r0 = cab.Rows[0];

            // Si ya existe enlace, reutilizamos
            long albaranIdExistente = 0;
            if (cab.Columns.Contains("AlbaranId"))
                albaranIdExistente = ToLong(r0["AlbaranId"]);

            if (albaranIdExistente > 0)
                return albaranIdExistente;

            var fecha = Convert.ToDateTime(r0["Fecha"]);
            var serie = Convert.ToString(r0["Serie"]) ?? "A";
            var cliente = Convert.ToString(r0["Cliente"]) ?? "";
            var obs = $"Generado desde Salida #{salidaId}. Motivo={Convert.ToString(r0["Motivo"]) ?? ""}";

            var albSvc = new AlbaranesService(_db);

            // Creamos borrador
            var albaranId = albSvc.CreateBorrador(empresaId, fecha, serie, cliente, obs);

            // IVA por defecto
            var ps = new ParametrosService(_db);
            ps.Ensure();
            var ivaDef = ps.GetInt(empresaId, "IVA_DEFECTO", 21);

            // Montamos DataTable compatible con SaveLineas(albaranId, dt)
            var dt = new DataTable();
            dt.Columns.Add("ArticuloId", typeof(long));
            dt.Columns.Add("Concepto", typeof(string));
            dt.Columns.Add("Cantidad", typeof(double));
            dt.Columns.Add("Precio", typeof(decimal));
            dt.Columns.Add("DtoPct", typeof(double));
            dt.Columns.Add("IvaPct", typeof(double));

            var lin = recSvc.LoadSalidaLineas(salidaId);
            foreach (DataRow lr in lin.Rows)
            {
                var artId = ToLong(lr["ArticuloId"]);
                var concepto = Convert.ToString(lr["Descripcion"]) ?? "";
                var cant = ToDouble(lr["Cantidad"]);

                // Precio del albarán: usamos PrecioUnit de la salida (si viene vacío, 0)
                var precio = ToDecimal(lr.Table.Columns.Contains("PrecioUnit") ? lr["PrecioUnit"] : 0m);

                if (Math.Abs(cant) < 0.0000001) continue;
                if (artId <= 0 && string.IsNullOrWhiteSpace(concepto)) continue;

                dt.Rows.Add(artId, concepto, cant, precio, 0.0, (double)ivaDef);
            }

            albSvc.SaveLineas(albaranId, dt);

            // Guardamos enlace en salida (si la columna existe)
            try
            {
                _db.ExecuteNonQuery(
                    "UPDATE R_Salidas SET AlbaranId=? WHERE Id=?",
                    AccessDb.P("@p1", albaranId),
                    AccessDb.P("@p2", salidaId));
            }
            catch
            {
                // Si en alguna BD vieja no existe columna, no reventamos.
            }

            if (emitirAlbaran)
                albSvc.Emitir(albaranId);

            return albaranId;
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
