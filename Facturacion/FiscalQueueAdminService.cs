using System;
using System.Data;
using System.Data.OleDb;

namespace LEGYAS.Facturacion
{
    public static class FiscalQueueAdminService
    {
        private const string MDB = "SAMOA.MDB";

        public static void MarcarPendiente(string tabla, long id, bool forzarAhora = true)
        {
            // Intento completo (con NEXT_AT/LOCKED_AT). Si la tabla es vieja, fallback.
            var sql1 = $"UPDATE {tabla} SET ESTADO=?, ERROR=NULL, " +
                       (forzarAhora ? "NEXT_AT=NULL, " : "") +
                       "LOCKED_AT=NULL WHERE ID=?";

            if (!TryExec(sql1, "PENDIENTE", id))
            {
                var sql2 = $"UPDATE {tabla} SET ESTADO=?, ERROR=NULL WHERE ID=?";
                Exec(sql2, "PENDIENTE", id);
            }
        }

        public static void MarcarEnviado(string tabla, long id)
        {
            var sql = $"UPDATE {tabla} SET ESTADO=?, ERROR=NULL WHERE ID=?";
            Exec(sql, "ENVIADO", id);
        }

        public static void LiberarLock(string tabla, long id)
        {
            var sql = $"UPDATE {tabla} SET LOCKED_AT=NULL WHERE ID=?";
            if (!TryExec(sql, id))
            {
                // tablas antiguas sin LOCKED_AT => no pasa nada
            }
        }

        public static void GuardarRespuesta(string tabla, long id, string respuesta)
        {
            var sql = $"UPDATE {tabla} SET RESPUESTA=? WHERE ID=?";
            if (!TryExec(sql, respuesta ?? "", id))
            {
                // si no hay RESPUESTA, ignorar
            }
        }

        public static void GuardarPayload(string tabla, long id, string payload)
        {
            var sql = $"UPDATE {tabla} SET PAYLOAD=? WHERE ID=?";
            if (!TryExec(sql, payload ?? "", id))
            {
                // si no hay PAYLOAD, ignorar
            }
        }

        public static (string payload, string error, string respuesta) GetDetalle(string tabla, long id, string payloadField)
        {
            payloadField = string.IsNullOrWhiteSpace(payloadField) ? "PAYLOAD" : payloadField;

            // Intento con RESPUESTA
            try
            {
                var dt = DbHelper.ExecuteQuery(MDB, $"SELECT {payloadField}, ERROR, RESPUESTA FROM {tabla} WHERE ID=?",
                    new OleDbParameter("@p1", id));
                if (dt.Rows.Count == 0) return ("", "", "");

                string p = dt.Rows[0][0] == DBNull.Value ? "" : Convert.ToString(dt.Rows[0][0]);
                string e = dt.Rows[0]["ERROR"] == DBNull.Value ? "" : Convert.ToString(dt.Rows[0]["ERROR"]);
                string r = dt.Rows[0]["RESPUESTA"] == DBNull.Value ? "" : Convert.ToString(dt.Rows[0]["RESPUESTA"]);
                return (p ?? "", e ?? "", r ?? "");
            }
            catch
            {
                // Fallback sin RESPUESTA
                var dt = DbHelper.ExecuteQuery(MDB, $"SELECT {payloadField}, ERROR FROM {tabla} WHERE ID=?",
                    new OleDbParameter("@p1", id));
                if (dt.Rows.Count == 0) return ("", "", "");

                string p = dt.Rows[0][0] == DBNull.Value ? "" : Convert.ToString(dt.Rows[0][0]);
                string e = dt.Rows[0]["ERROR"] == DBNull.Value ? "" : Convert.ToString(dt.Rows[0]["ERROR"]);
                return (p ?? "", e ?? "", "");
            }
        }

        private static void Exec(string sql, params object[] args)
        {
            var ps = new OleDbParameter[args.Length];
            for (int i = 0; i < args.Length; i++)
                ps[i] = new OleDbParameter("@p" + (i + 1), args[i] ?? DBNull.Value);

            DbHelper.ExecuteNonQuery(MDB, sql, ps);
        }

        private static bool TryExec(string sql, params object[] args)
        {
            try
            {
                Exec(sql, args);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
