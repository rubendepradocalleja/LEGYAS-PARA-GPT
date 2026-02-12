using System;
using LEGYAS.Data;

namespace LEGYAS.Core.Audit
{
    public static class AuditService
    {
        public static void Log(string modulo, string accion, string tabla, long? refId, string detalle)
        {
            try
            {
                string path = AppDb.ResolveMainDbPath();
                if (string.IsNullOrWhiteSpace(path)) return;

                using (var db = new AccessDb(path))
                {
                    Data.AccessSchema.TryEnsureAuditTable(db);

                    int empresaId = EmpresaScope.EmpresaIdSafe;
                    string user = SafeUser();
                    string machine = SafeMachine();

                    db.ExecuteNonQuery(
                        "INSERT INTO SYS_AUDIT_LOG (EmpresaId, Fecha, Usuario, Maquina, Modulo, Accion, Tabla, RefId, Detalle) VALUES (?,?,?,?,?,?,?,?,?)",
                        AccessDb.P("@p1", empresaId),
                        AccessDb.P("@p2", DateTime.Now),
                        AccessDb.P("@p3", user),
                        AccessDb.P("@p4", machine),
                        AccessDb.P("@p5", modulo ?? ""),
                        AccessDb.P("@p6", accion ?? ""),
                        AccessDb.P("@p7", tabla ?? ""),
                        AccessDb.P("@p8", refId.HasValue ? (object)refId.Value : DBNull.Value),
                        AccessDb.P("@p9", detalle ?? "")
                    );
                }
            }
            catch
            {
                // auditoría nunca debe romper flujo
            }
        }

        private static string SafeUser()
        {
            try { return Environment.UserName ?? ""; } catch { return ""; }
        }

        private static string SafeMachine()
        {
            try { return Environment.MachineName ?? ""; } catch { return ""; }
        }
    }
}
