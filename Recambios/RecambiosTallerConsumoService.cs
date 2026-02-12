using System;
using System.Data;
using LEGYAS.Config;
using LEGYAS.Data;

namespace LEGYAS.Recambios
{
    public sealed class RecambiosTallerConsumoService
    {
        private readonly AccessDb _db;

        public RecambiosTallerConsumoService(AccessDb db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            RecambiosBootstrap.Ensure(_db);
        }

        public void EnsureConsumosFromOrden(int empresaId, long ordenId)
        {
            var ps = new ParametrosService(_db);
            ps.Ensure();
            var permitirNegativo = ps.GetBool(empresaId, "STOCK_PERMITIR_NEGATIVO", false);

            var repo = new RecambiosRepository(_db);

            var piezas = _db.Query(
                "SELECT Id, OrdenId, PiezaId, Descripcion, Cantidad, Precio FROM T_OrdenPiezas WHERE OrdenId=? ORDER BY Id",
                AccessDb.P("@p1", ordenId));

            foreach (DataRow r in piezas.Rows)
            {
                var ordenPiezaId = ToLong(r["Id"]);
                var piezaId = ToLong(r["PiezaId"]);
                var cant = ToDouble(r["Cantidad"]);
                var precio = ToDecimal(r["Precio"]);

                if (ordenPiezaId <= 0 || piezaId <= 0) continue;
                if (Math.Abs(cant) < 0.0000001) continue;

                var exists = _db.ExecuteScalar("SELECT COUNT(*) FROM R_ConsumosTaller WHERE OrdenPiezaId=?", AccessDb.P("@p1", ordenPiezaId));
                long n; long.TryParse(Convert.ToString(exists), out n);
                if (n > 0) continue;

                var cur = repo.GetStock(piezaId);
                var next = cur - Math.Abs(cant);

                if (!permitirNegativo && next < -0.0000001)
                    throw new InvalidOperationException("Stock negativo no permitido. ArtículoId=" + piezaId + " Stock=" + cur + " Cant=" + cant);

                repo.AddStock(piezaId, -Math.Abs(cant), "CONSUMO_TALLER", "TALLER", ordenId, precio, "OR " + ordenId + " (pieza " + ordenPiezaId + ")");

                var movIdObj = _db.ExecuteScalar("SELECT @@IDENTITY");
                var movId = 0L; long.TryParse(Convert.ToString(movIdObj), out movId);

                _db.ExecuteNonQuery(
                    "INSERT INTO R_ConsumosTaller (OrdenPiezaId, OrdenId, MovimientoId, Fecha) VALUES (?,?,?,?)",
                    AccessDb.P("@p1", ordenPiezaId),
                    AccessDb.P("@p2", ordenId),
                    AccessDb.P("@p3", movId),
                    AccessDb.P("@p4", DateTime.Now));
            }
        }

        private static long ToLong(object o)
        {
            if (o == null || o == DBNull.Value) return 0;
            long n; long.TryParse(Convert.ToString(o), out n);
            return n;
        }

        private static double ToDouble(object o)
        {
            if (o == null || o == DBNull.Value) return 0;
            double n; double.TryParse(Convert.ToString(o), out n);
            return n;
        }

        private static decimal ToDecimal(object o)
        {
            if (o == null || o == DBNull.Value) return 0m;
            decimal n; decimal.TryParse(Convert.ToString(o), out n);
            return n;
        }
    }
}
