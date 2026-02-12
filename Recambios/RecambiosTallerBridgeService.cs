using System;
using System.Data;
using LEGYAS.Data;
using LEGYAS.Recambios;
using LEGYAS.Taller;

namespace LEGYAS.Services
{
    public static class RecambiosTallerBridgeService
    {
        public sealed class ConsumoResult
        {
            public int Lineas { get; set; }
            public int Consumidas { get; set; }
            public int OmitidasYaConsumidas { get; set; }
            public int OmitidasSinArticulo { get; set; }
        }

        public static ConsumoResult ConsumirPiezasDeOrden(AccessDb db, int empresaId, long ordenId, string usuario)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            if (ordenId <= 0) throw new ArgumentException("ordenId inválido.");

            TallerBootstrap.Ensure(db);
            RecambiosBootstrap.Ensure(db);

            var res = new ConsumoResult();

            // TL_OrdenPiezas: Id, OrdenId, Referencia, Descripcion, Cantidad, Precio, Importe
            var dt = db.Query(
                "SELECT * FROM TL_OrdenPiezas WHERE OrdenId=? ORDER BY Id",
                AccessDb.P("@p1", ordenId));

            var repo = new RecambiosRepository(db);

            foreach (DataRow r in dt.Rows)
            {
                res.Lineas++;

                long ordenPiezaId = ToLong(r["Id"]);
                string referencia = (Convert.ToString(r["Referencia"]) ?? "").Trim();
                string desc = (Convert.ToString(r["Descripcion"]) ?? "").Trim();
                double cant = ReadCantidadFromRow(r);
                decimal precio = ToDec(r["Precio"]);

                if (ordenPiezaId <= 0 || cant <= 0.0000001) continue;

                // Idempotencia
                var chk = db.Query("SELECT OrdenPiezaId FROM R_ConsumosTaller WHERE OrdenPiezaId=?", AccessDb.P("@p1", ordenPiezaId));
                if (chk.Rows.Count > 0)
                {
                    res.OmitidasYaConsumidas++;
                    continue;
                }

                // Map: TL_OrdenPiezas.Referencia -> R_Articulos.Codigo
                if (string.IsNullOrWhiteSpace(referencia))
                {
                    res.OmitidasSinArticulo++;
                    continue;
                }

                long articuloId = GetOrCreateArticuloByCodigo(db, referencia, desc);

                if (articuloId <= 0)
                {
                    res.OmitidasSinArticulo++;
                    continue;
                }

                // Consume (stock negativo según política)
                repo.AddStockWithPolicy(empresaId, articuloId, -Math.Abs(cant), "CONSUMO_TALLER", "TALLER_OT", ordenId, precio, (usuario ?? "").Trim());

                // Marcamos consumido (MovimientoId opcional)
                db.ExecuteNonQuery(
                    "INSERT INTO R_ConsumosTaller (OrdenPiezaId, OrdenId, MovimientoId, Fecha, Usuario) VALUES (?,?,?,?,?)",
                    AccessDb.P("@p1", ordenPiezaId),
                    AccessDb.P("@p2", ordenId),
                    AccessDb.P("@p3", DBNull.Value),
                    AccessDb.P("@p4", DateTime.Now),
                    AccessDb.P("@p5", (usuario ?? "").Trim()));

                res.Consumidas++;
            }

            return res;
        }

        

private static double ReadCantidadFromRow(DataRow r)
{
    if (r == null) return 0d;
    try
    {
        if (r.Table.Columns.Contains("Cantidad")) return ToDouble(r["Cantidad"]);
        if (r.Table.Columns.Contains("Unidades")) return ToDouble(r["Unidades"]);
        if (r.Table.Columns.Contains("Unid")) return ToDouble(r["Unid"]);
    }
    catch { }
    return 0d;
}

private static long GetOrCreateArticuloByCodigo(AccessDb db, string codigo, string desc)
        {
            codigo = (codigo ?? "").Trim();
            if (codigo.Length == 0) return 0;

            var dt = db.Query("SELECT Id FROM R_Articulos WHERE Codigo=?", AccessDb.P("@p1", codigo));
            if (dt.Rows.Count > 0)
                return ToLong(dt.Rows[0]["Id"]);

            // Crea artículo mínimo
            if (string.IsNullOrWhiteSpace(desc)) desc = codigo;

            db.ExecuteNonQuery(
                "INSERT INTO R_Articulos (Codigo, Descripcion, Marca, Familia, Unidad, IvaId, PrecioCoste, PrecioVenta, Activo, UltAct) " +
                "VALUES (?,?,?,?,?,?,?,?,?,?)",
                AccessDb.P("@p1", codigo),
                AccessDb.P("@p2", desc),
                AccessDb.P("@p3", ""),
                AccessDb.P("@p4", ""),
                AccessDb.P("@p5", "U"),
                AccessDb.P("@p6", DBNull.Value),
                AccessDb.P("@p7", 0m),
                AccessDb.P("@p8", 0m),
                AccessDb.P("@p9", true),
                AccessDb.P("@p10", DateTime.Now));

            var id = db.ExecuteScalar("SELECT @@IDENTITY");
            try { return Convert.ToInt64(id); } catch { return 0; }
        }

        private static long ToLong(object o)
        {
            try { return Convert.ToInt64(o); } catch { return 0; }
        }

        private static double ToDouble(object o)
        {
            try { return Convert.ToDouble(o); } catch { return 0; }
        }

        private static decimal ToDec(object o)
        {
            try { return Convert.ToDecimal(o); } catch { return 0m; }
        }
    }
}
