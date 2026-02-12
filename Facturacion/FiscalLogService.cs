using System;
using LEGYAS.Data;

namespace LEGYAS.Facturacion
{
    /// <summary>
    /// Registro de trazas de envíos fiscales (SII / TicketBAI / LROE).
    /// Se usa para auditar encolado, procesado, errores y respuestas.
    /// </summary>
    public sealed class FiscalLogService
    {
        private const string MDB = "SAMOA.MDB";

        public void Add(long empresaId, string modulo, string operacion, long? refId,
                        string estado, string mensaje, string payload, string respuesta)
        {
            using (var cn = DbHelper.OpenConnection(MDB))
            using (var cmd = cn.CreateCommand())
            {
                cmd.CommandText =
                    "INSERT INTO FC_ENVIO_LOG (EMPRESA_ID, MODULO, OPERACION, REF_ID, ESTADO, MENSAJE, PAYLOAD, RESPUESTA, CREATED_AT) " +
                    "VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?)";

                // Access LONG = Int32 => AccessDb.P evita Int64/overflow
                cmd.Parameters.Add(AccessDb.P("@p1", empresaId));
                cmd.Parameters.Add(AccessDb.P("@p2", modulo));
                cmd.Parameters.Add(AccessDb.P("@p3", operacion));
                cmd.Parameters.Add(AccessDb.P("@p4", refId.HasValue ? (object)refId.Value : null));
                cmd.Parameters.Add(AccessDb.P("@p5", estado));
                cmd.Parameters.Add(AccessDb.P("@p6", mensaje));
                cmd.Parameters.Add(AccessDb.P("@p7", payload));
                cmd.Parameters.Add(AccessDb.P("@p8", respuesta));
                cmd.Parameters.Add(AccessDb.P("@p9", DateTime.Now));

                cmd.ExecuteNonQuery();
            }
        }

        public void AddInfo(long empresaId, string modulo, string operacion, long? refId, string mensaje)
            => Add(empresaId, modulo, operacion, refId, "INFO", mensaje, null, null);

        public void AddError(long empresaId, string modulo, string operacion, long? refId, string mensaje,
                             string payload = null, string respuesta = null)
            => Add(empresaId, modulo, operacion, refId, "ERROR", mensaje, payload, respuesta);

        /// <summary>
        /// Compat: llamadas antiguas en worker/cola.
        /// Firma: Write(empresaId, modulo, estado, refId, mensaje)
        /// </summary>
        public static void Write(long empresaId, string modulo, string estado, long? refId, string mensaje)
        {
            try
            {
                new FiscalLogService().Add(
                    empresaId,
                    modulo,
                    "PROCESADOR",
                    refId,
                    estado ?? "INFO",
                    mensaje ?? "",
                    null,
                    null
                );
            }
            catch
            {
                // nunca romper circuito por logging
            }
        }
    }
}
