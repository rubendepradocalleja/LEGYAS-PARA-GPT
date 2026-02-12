using System;
using System.Data;
using LEGYAS.Data;

namespace LEGYAS.Taller
{
    public sealed class TallerMovimientoRepository
    {
        private readonly AccessDb _db;

        public TallerMovimientoRepository(AccessDb db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
        }

        public bool ExistsMovimientoFacturada(long ordenId)
        {
            var o = _db.ExecuteScalar(
                "SELECT Count(*) FROM T_MovimientosTaller WHERE OrdenId=? AND Tipo='FACTURADA'",
                AccessDb.P("@p1", ordenId));
            try { return Convert.ToInt32(o) > 0; } catch { return false; }
        }

        public long InsertMovimientoFacturada(long ordenId, long ordenNumero, DateTime fecha, long? clienteId, long? vehiculoId,
            decimal mo, decimal piezas, decimal total, string obs)
        {
            _db.ExecuteNonQuery(
                "INSERT INTO T_MovimientosTaller (OrdenId, OrdenNumero, Fecha, Tipo, ClienteId, VehiculoId, ImporteMO, ImportePiezas, ImporteTotal, Contabilizado, PreAsientoId, Observaciones) " +
                "VALUES (?,?,?,?,?,?,?,?,?,0,Null,?)",
                AccessDb.P("@p1", ordenId),
                AccessDb.P("@p2", ordenNumero),
                AccessDb.P("@p3", fecha),
                AccessDb.P("@p4", "FACTURADA"),
                AccessDb.P("@p5", (object)clienteId ?? DBNull.Value),
                AccessDb.P("@p6", (object)vehiculoId ?? DBNull.Value),
                AccessDb.P("@p7", mo),
                AccessDb.P("@p8", piezas),
                AccessDb.P("@p9", total),
                AccessDb.P("@p10", obs));

            var id = _db.ExecuteScalar("SELECT @@IDENTITY");
            return Convert.ToInt64(id);
        }

        public void SetPreAsiento(long movId, long preAsientoId)
        {
            _db.ExecuteNonQuery(
                "UPDATE T_MovimientosTaller SET PreAsientoId=? WHERE Id=?",
                AccessDb.P("@p1", preAsientoId),
                AccessDb.P("@p2", movId));
        }

        public void MarkContabilizado(long movId)
        {
            _db.ExecuteNonQuery(
                "UPDATE T_MovimientosTaller SET Contabilizado=1 WHERE Id=?",
                AccessDb.P("@p1", movId));
        }
    }
}
