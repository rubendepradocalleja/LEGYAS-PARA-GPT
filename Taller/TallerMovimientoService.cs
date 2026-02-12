using LEGYAS.Contabilidad;
using LEGYAS.Core;
using LEGYAS.Data;
using LEGYAS.Recambios;
using System;
using System.Data;

namespace LEGYAS.Taller
{
    public sealed class TallerMovimientoService
    {
        private readonly AccessDb _db;

        public TallerMovimientoService(AccessDb db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
        }

        public void EnsureMovimientoFacturadaFromOrden(long ordenId)
        {
            TallerBootstrap.Ensure(_db);
            ContabilidadBootstrap.Ensure(_db);

            var repo = new OrdenRepository(_db);
            var movRepo = new TallerMovimientoRepository(_db);

            if (movRepo.ExistsMovimientoFacturada(ordenId))
                return;

            var orden = repo.LoadOrden(ordenId);
            if (orden == null) return;

            var numero = ToLong(orden["Numero"]);

            // ✅ FIX: tolerar FechaSalida/FechaCierre/FechaFactura (según BD/patch)
            var fecha = ReadDateAny(orden, "FechaSalida", "FechaCierre", "FechaFactura", "FechaEntrada", "FechaApertura") ?? DateTime.Today;
            fecha = fecha.Date;

            var clienteId = ToLongNullable(orden["ClienteId"]);
            var vehiculoId = ToLongNullable(orden["VehiculoId"]);

            var dtMO = repo.LoadTrabajos(ordenId);
            var dtPz = repo.LoadPiezas(ordenId);

            var mo = Sum(dtMO, "Importe");
            var pz = Sum(dtPz, "Importe");
            var total = mo + pz;

            var movId = movRepo.InsertMovimientoFacturada(
                ordenId, numero, fecha, clienteId, vehiculoId, mo, pz, total,
                "Generado al marcar FACTURADA (Taller)."
            );

            var preId = CreatePreAsientoTaller(movId, numero, fecha, mo, pz, total);
            movRepo.SetPreAsiento(movId, preId);

            // Consumo de recambios desde piezas de la orden (idempotente por línea)
            try
            {
                var consumo = new RecambiosTallerConsumoService(_db);
                consumo.EnsureConsumosFromOrden(0, ordenId);
            }
            catch
            {
                // No bloqueamos por consumo. Se revisa desde Recambios/Movimientos.
            }
        }

        private long CreatePreAsientoTaller(long movId, long ordenNumero, DateTime fecha, decimal mo, decimal pz, decimal total)
        {
            // ✅ FIX: empresaId estable (multiempresa)
            var empresaId = EmpresaScope.EmpresaIdSafe;
            if (empresaId <= 0 && AppState.EmpresaId > 0) empresaId = AppState.EmpresaId;

            var desc = $"Taller OR {ordenNumero} (mov {movId})";

            // idempotencia
            try
            {
                var o = _db.ExecuteScalar(
                    "SELECT TOP 1 Id FROM C_PreAsientos WHERE EmpresaId=? AND Origen='TALLER' AND OrigenId=?",
                    AccessDb.P("@p1", empresaId),
                    AccessDb.P("@p2", movId));

                var existing = ToLong(o);
                if (existing > 0) return existing;
            }
            catch { }

            var ps = new LEGYAS.Config.ParametrosService(_db);
            ps.Ensure();

            var ctaClientes = ps.GetString(empresaId, "CTA_CLIENTES_430", "430000");
            var ctaMo = ps.GetString(empresaId, "CTA_VENTAS_MO_705", "705000");
            var ctaPz = ps.GetString(empresaId, "CTA_VENTAS_PIEZAS_700", "700000");

            _db.ExecuteNonQuery(
                "INSERT INTO C_PreAsientos (EmpresaId, Fecha, Origen, OrigenId, Descripcion, ImporteTotal, Estado) VALUES (?,?,?,?,?,?,'PENDIENTE')",
                AccessDb.P("@p1", empresaId),
                AccessDb.P("@p2", fecha),
                AccessDb.P("@p3", "TALLER"),
                AccessDb.P("@p4", movId),
                AccessDb.P("@p5", desc),
                AccessDb.P("@p6", total));

            var preId = Convert.ToInt64(_db.ExecuteScalar("SELECT @@IDENTITY"));

            _db.ExecuteNonQuery(
                "INSERT INTO C_PreAsientoLineas (PreAsientoId, Cuenta, Concepto, Debe, Haber) VALUES (?,?,?,?,?)",
                AccessDb.P("@p1", preId),
                AccessDb.P("@p2", ctaClientes),
                AccessDb.P("@p3", "Cliente"),
                AccessDb.P("@p4", total),
                AccessDb.P("@p5", 0m));

            if (mo != 0m)
            {
                _db.ExecuteNonQuery(
                    "INSERT INTO C_PreAsientoLineas (PreAsientoId, Cuenta, Concepto, Debe, Haber) VALUES (?,?,?,?,?)",
                    AccessDb.P("@p1", preId),
                    AccessDb.P("@p2", ctaMo),
                    AccessDb.P("@p3", "Ventas MO"),
                    AccessDb.P("@p4", 0m),
                    AccessDb.P("@p5", mo));
            }

            if (pz != 0m)
            {
                _db.ExecuteNonQuery(
                    "INSERT INTO C_PreAsientoLineas (PreAsientoId, Cuenta, Concepto, Debe, Haber) VALUES (?,?,?,?,?)",
                    AccessDb.P("@p1", preId),
                    AccessDb.P("@p2", ctaPz),
                    AccessDb.P("@p3", "Ventas piezas"),
                    AccessDb.P("@p4", 0m),
                    AccessDb.P("@p5", pz));
            }

            return preId;
        }

        private static DateTime? ReadDateAny(DataRow r, params string[] cols)
        {
            if (r == null || r.Table == null || cols == null) return null;

            foreach (var c in cols)
            {
                try
                {
                    if (!r.Table.Columns.Contains(c)) continue;
                    var o = r[c];
                    if (o == null || o == DBNull.Value) continue;
                    return Convert.ToDateTime(o);
                }
                catch { }
            }

            return null;
        }

        private static decimal Sum(DataTable dt, string col)
        {
            decimal s = 0m;
            if (dt == null || !dt.Columns.Contains(col)) return 0m;

            foreach (DataRow r in dt.Rows)
            {
                if (r.RowState == DataRowState.Deleted) continue;
                try { s += Convert.ToDecimal(r[col]); } catch { }
            }
            return s;
        }

        private static long ToLong(object o)
        {
            long n;
            long.TryParse(Convert.ToString(o), out n);
            return n;
        }

        private static long? ToLongNullable(object o)
        {
            if (o == null || o == DBNull.Value) return null;
            long n;
            if (long.TryParse(Convert.ToString(o), out n)) return n;
            return null;
        }
    }
}
