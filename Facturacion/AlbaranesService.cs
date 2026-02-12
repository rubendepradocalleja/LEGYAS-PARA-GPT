using LEGYAS.Config;
using LEGYAS.Data;
using LEGYAS.Recambios;
using System;
using System.Data;
using System.Linq;

namespace LEGYAS.Facturacion
{
    public sealed class AlbaranesService
    {

        // Overload "comodín" para compatibilidad con llamadas antiguas (8 args)
        public long CreateBorrador(object a1, object a2, object a3, object a4, object a5, object a6, object a7, object a8)
        {
            // Intentamos mapear lo esencial sin romper:
            int empresaId = 0;
            DateTime fecha = DateTime.Today;
            string serie = "A";
            string cliente = "";
            string obs = "";

            try { empresaId = Convert.ToInt32(a1); } catch { }
            try { fecha = Convert.ToDateTime(a2); } catch { }
            try { serie = Convert.ToString(a3) ?? "A"; } catch { }
            try { cliente = Convert.ToString(a4) ?? ""; } catch { }

            // Obs: priorizamos último parámetro
            try { obs = Convert.ToString(a8) ?? ""; } catch { }

            // fallback: concatenamos extras si obs viene vacío.
            if (string.IsNullOrWhiteSpace(obs))
            {
                var extra = string.Join(" | ", new object[] { a5, a6, a7 }
                    .Select(x => Convert.ToString(x))
                    .Where(x => !string.IsNullOrWhiteSpace(x)));
                obs = extra;
            }

            return CreateBorrador(empresaId, fecha, serie, cliente, obs);
        }

        private readonly AccessDb _db;

        public AlbaranesService(AccessDb db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            EnsureTables();
        }

        public void EnsureTables()
        {
            _db.TryCreateTable(
                "CREATE TABLE ALB_Albaranes (" +
                "Id AUTOINCREMENT PRIMARY KEY," +
                "EmpresaId LONG," +
                "Fecha DATETIME," +
                "Serie TEXT(10)," +
                "Numero LONG," +
                "ClienteNombre TEXT(120)," +
                "Observaciones MEMO," +
                "Base CURRENCY," +
                "Iva CURRENCY," +
                "Total CURRENCY," +
                "Estado TEXT(20)" +
                ")");
            // --- EXT: columnas para circuito ALBARAN -> FACTURA ---
            try { _db.ExecuteNonQuery("ALTER TABLE ALB_Albaranes ADD COLUMN FacturaId LONG"); } catch { }
            try { _db.ExecuteNonQuery("ALTER TABLE ALB_Albaranes ADD COLUMN Facturada YESNO"); } catch { }
            try { _db.ExecuteNonQuery("ALTER TABLE ALB_Albaranes ADD COLUMN FechaFacturacion DATETIME"); } catch { }

            try { _db.ExecuteNonQuery("CREATE INDEX IX_ALB_Albaranes_Facturada ON ALB_Albaranes (EmpresaId, Facturada)"); } catch { }

            _db.TryCreateTable(
                "CREATE TABLE ALB_AlbaranLineas (" +
                "Id AUTOINCREMENT PRIMARY KEY," +
                "AlbaranId LONG," +
                "Orden LONG," +
                "ArticuloId LONG," +
                "Concepto TEXT(255)," +
                "Cantidad DOUBLE," +
                "Precio CURRENCY," +
                "DtoPct DOUBLE," +
                "IvaPct DOUBLE," +
                "Base CURRENCY," +
                "Iva CURRENCY," +
                "Total CURRENCY" +
                ")");
        }

        public long CreateBorrador(int empresaId, DateTime fecha, string serie, string clienteNombre, string obs)
        {
            if (string.IsNullOrWhiteSpace(serie)) serie = "A";

            _db.ExecuteNonQuery(
                "INSERT INTO ALB_Albaranes (EmpresaId, Fecha, Serie, Numero, ClienteNombre, Observaciones, Base, Iva, Total, Estado) VALUES (?,?,?,?,?,?,?,?,?,?)",
                AccessDb.P("@p1", empresaId),
                AccessDb.P("@p2", fecha.Date),
                AccessDb.P("@p3", serie.Trim()),
                AccessDb.P("@p4", 0L),
                AccessDb.P("@p5", (clienteNombre ?? "").Trim()),
                AccessDb.P("@p6", (obs ?? "").Trim()),
                AccessDb.P("@p7", 0m),
                AccessDb.P("@p8", 0m),
                AccessDb.P("@p9", 0m),
                AccessDb.P("@p10", "BORRADOR"));

            return Convert.ToInt64(_db.ExecuteScalar("SELECT @@IDENTITY"));
        }

        public DataTable LoadCabecera(long id) => _db.Query("SELECT * FROM ALB_Albaranes WHERE Id=?", AccessDb.P("@p1", id));
        public DataTable LoadLineas(long albaranId) => _db.Query("SELECT * FROM ALB_AlbaranLineas WHERE AlbaranId=? ORDER BY Orden, Id", AccessDb.P("@p1", albaranId));

        public void SaveLineas(long albaranId, DataTable dtLineas)
        {
            _db.ExecuteNonQuery("DELETE FROM ALB_AlbaranLineas WHERE AlbaranId=?", AccessDb.P("@p1", albaranId));

            int orden = 1;
            decimal baseTotal = 0m, ivaTotal = 0m, total = 0m;

            foreach (DataRow r in dtLineas.Rows)
            {
                if (r.RowState == DataRowState.Deleted) continue;

                var articuloId = ToLong(r["ArticuloId"]);
                var concepto = Convert.ToString(r["Concepto"]) ?? "";
                var cant = ToDouble(r["Cantidad"]);
                var precio = ToDecimal(r["Precio"]);
                var dtoPct = ToDouble(r["DtoPct"]);
                var ivaPct = ToDouble(r["IvaPct"]);

                if (Math.Abs(cant) < 0.0000001) continue;
                if (string.IsNullOrWhiteSpace(concepto) && articuloId <= 0) continue;

                var bruto = (decimal)cant * precio;
                var dto = bruto * (decimal)(dtoPct / 100.0);
                var b = bruto - dto;
                var i = b * (decimal)(ivaPct / 100.0);
                var t = b + i;

                baseTotal += b;
                ivaTotal += i;
                total += t;

                _db.ExecuteNonQuery(
                    "INSERT INTO ALB_AlbaranLineas (AlbaranId, Orden, ArticuloId, Concepto, Cantidad, Precio, DtoPct, IvaPct, Base, Iva, Total) VALUES (?,?,?,?,?,?,?,?,?,?,?)",
                    AccessDb.P("@p1", albaranId),
                    AccessDb.P("@p2", orden++),
                    AccessDb.P("@p3", articuloId <= 0 ? (object)DBNull.Value : articuloId),
                    AccessDb.P("@p4", concepto),
                    AccessDb.P("@p5", cant),
                    AccessDb.P("@p6", precio),
                    AccessDb.P("@p7", dtoPct),
                    AccessDb.P("@p8", ivaPct),
                    AccessDb.P("@p9", b),
                    AccessDb.P("@p10", i),
                    AccessDb.P("@p11", t));
            }

            _db.ExecuteNonQuery(
                "UPDATE ALB_Albaranes SET Base=?, Iva=?, Total=? WHERE Id=?",
                AccessDb.P("@p1", baseTotal),
                AccessDb.P("@p2", ivaTotal),
                AccessDb.P("@p3", total),
                AccessDb.P("@p4", albaranId));
        }

        public void Emitir(long albaranId)
        {
            var cab = LoadCabecera(albaranId);
            if (cab.Rows.Count == 0) throw new InvalidOperationException("Albarán no existe.");

            var r0 = cab.Rows[0];
            var estado = Convert.ToString(r0["Estado"]) ?? "";
            if (string.Equals(estado, "EMITIDA", StringComparison.OrdinalIgnoreCase))
                return;

            var empresaId = ToInt(r0["EmpresaId"]);
            var serie = Convert.ToString(r0["Serie"]) ?? "A";
            var numero = ToLong(r0["Numero"]);

            if (numero <= 0)
            {
                numero = LEGYAS.DbHelper.GetNextNumeroSerie(empresaId, "ALB", serie);
                _db.ExecuteNonQuery("UPDATE ALB_Albaranes SET Numero=? WHERE Id=?", AccessDb.P("@p1", numero), AccessDb.P("@p2", albaranId));
            }

            // Opcional: si las líneas llevan ArticuloId, descontamos stock al emitir
            try
            {
                RecambiosBootstrap.Ensure(_db);
                var repo = new RecambiosRepository(_db);
                var ps = new ParametrosService(_db);
                ps.Ensure();
                var permitirNegativo = ps.GetBool(empresaId, "STOCK_PERMITIR_NEGATIVO", false);

                var lin = LoadLineas(albaranId);
                foreach (DataRow lr in lin.Rows)
                {
                    var artId = ToLong(lr["ArticuloId"]);
                    if (artId <= 0) continue;

                    var cant = Math.Abs(ToDouble(lr["Cantidad"]));
                    var precio = ToDecimal(lr["Precio"]);

                    var cur = repo.GetStock(artId);
                    var next = cur - cant;
                    if (!permitirNegativo && next < -0.0000001)
                        throw new InvalidOperationException("Stock negativo no permitido. ArtículoId=" + artId);

                    repo.AddStock(artId, -cant, "SALIDA", "ALBARAN", albaranId, precio, "Albarán " + serie + "-" + numero);
                }
            }
            catch
            {
                // Si no hay stock/recambios, el albarán sigue emitiéndose.
            }

            _db.ExecuteNonQuery("UPDATE ALB_Albaranes SET Estado='EMITIDA' WHERE Id=?", AccessDb.P("@p1", albaranId));
        }

        private static long ToLong(object o)
        {
            if (o == null || o == DBNull.Value) return 0;
            long n; long.TryParse(Convert.ToString(o), out n);
            return n;
        }

        private static int ToInt(object o)
        {
            if (o == null || o == DBNull.Value) return 0;
            int n; int.TryParse(Convert.ToString(o), out n);
            return n;
        }

        private static double ToDouble(object o)
        {
            if (o == null || o == DBNull.Value) return 0.0;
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
