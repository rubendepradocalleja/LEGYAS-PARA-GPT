using LEGYAS.Data;
using System;

namespace LEGYAS.Facturacion
{
    public static class FiscalFacturaStatusService
    {
        public static void UpdateTbaiResult(AccessDb db, long facturaId, string estado, DateTime fechaEnvio, string tbaiId, string huella, string qr, string resp)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));

            db.ExecuteNonQuery(
                "UPDATE FAC_Facturas SET TBAI_ESTADO=?, TBAI_FECHA_ENVIO=?, TBAI_ID=?, TBAI_HUELLA=?, TBAI_QR=?, TBAI_RESP=? WHERE Id=?",
                AccessDb.P("@p1", estado ?? ""),
                AccessDb.P("@p2", fechaEnvio),
                AccessDb.P("@p3", tbaiId ?? ""),
                AccessDb.P("@p4", huella ?? ""),
                AccessDb.P("@p5", qr ?? ""),
                AccessDb.P("@p6", resp ?? ""),
                AccessDb.P("@p7", facturaId)
            );
        }

        /// <summary>
        /// Para anulación: NO tocamos TBAI_ID / TBAI_HUELLA / TBAI_QR (puede no venir nada en respuesta).
        /// </summary>
        public static void UpdateTbaiAnulacionResult(AccessDb db, long facturaId, string estado, DateTime fechaEnvio, string resp)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));

            db.ExecuteNonQuery(
                "UPDATE FAC_Facturas SET TBAI_ESTADO=?, TBAI_FECHA_ENVIO=?, TBAI_RESP=? WHERE Id=?",
                AccessDb.P("@p1", estado ?? ""),
                AccessDb.P("@p2", fechaEnvio),
                AccessDb.P("@p3", resp ?? ""),
                AccessDb.P("@p4", facturaId)
            );
        }

        public static void UpdateSiiResult(AccessDb db, long facturaId, string estado, DateTime fechaEnvio, string csv, string resp)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));

            db.ExecuteNonQuery(
                "UPDATE FAC_Facturas SET SII_ESTADO=?, SII_FECHA_ENVIO=?, SII_CSV=?, SII_RESP=? WHERE Id=?",
                AccessDb.P("@p1", estado ?? ""),
                AccessDb.P("@p2", fechaEnvio),
                AccessDb.P("@p3", csv ?? ""),
                AccessDb.P("@p4", resp ?? ""),
                AccessDb.P("@p5", facturaId)
            );
        }
    }
}
