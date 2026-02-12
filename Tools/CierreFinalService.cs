// Tools/CierreFinalService.cs
using System;
using System.Data.OleDb;
using LEGYAS.Facturacion;

namespace LEGYAS.Tools
{
    internal static class CierreFinalService
    {
        public static void RunAll(Action<string> log)
        {
            log = log ?? (_ => { });

            log("== CIERRE 100% ==");
            log("Empresa actual: " + FiscalRuntime.GetEmpresaActualSafe());

            // 1) Asegurar schema fiscal (si existe servicio)
            EnsureFiscalSchemas(log);

            // 2) Checklist Remesas / Recibos (solo sanity: tablas existen)
            CheckRemesasTables(log);

            // 3) Índices suaves (best-effort)
            EnsureSoftIndexes(log);

            // 4) Auditor multiempresa (si existe)
            RunMultiEmpresaAudit(log);

            log("CIERRE 100%: fin.");
            log("Atajos: Ctrl+Shift+F11 (Fiscal Worker), Ctrl+Shift+F12 (Cierre 100%).");
        }

        private static void EnsureFiscalSchemas(Action<string> log)
        {
            try
            {
                var t = FiscalRuntime.FindType("LEGYAS.Facturacion.FiscalSchemaService") ?? FiscalRuntime.FindType("FiscalSchemaService");
                if (t == null) { log("FiscalSchemaService: NO encontrado."); return; }

                // buscamos método EnsureFiscalSchemas()
                var mi = t.GetMethod("EnsureFiscalSchemas", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                if (mi == null) { log("FiscalSchemaService.EnsureFiscalSchemas: NO encontrado."); return; }

                mi.Invoke(null, null);
                log("FiscalSchemaService: OK (EnsureFiscalSchemas).");
            }
            catch (Exception ex)
            {
                log("FiscalSchemaService ERROR: " + ex.Message);
            }
        }

        private static void CheckRemesasTables(Action<string> log)
        {
            // Solo sanity check: intentamos consultar recuento para confirmar existencia
            var db = FiscalRuntime.TryGetAccessDb();
            var cn = FiscalRuntime.TryOpenOleDbFromAccessDb(db);
            if (cn == null)
            {
                log("Remesas check: no se pudo abrir OleDbConnection (DbSession/AccessDb no accesible).");
                return;
            }

            try
            {
                CountTable(cn, "REC_Remesas", log);
                CountTable(cn, "REC_RemesaLineas", log);
                CountTable(cn, "REC_Recibos", log);
            }
            catch (Exception ex)
            {
                log("Remesas check ERROR: " + ex.Message);
            }
            finally
            {
                try { cn.Close(); cn.Dispose(); } catch { }
            }
        }

        private static void EnsureSoftIndexes(Action<string> log)
        {
            var db = FiscalRuntime.TryGetAccessDb();
            var cn = FiscalRuntime.TryOpenOleDbFromAccessDb(db);
            if (cn == null)
            {
                log("Índices: no se pudo abrir OleDbConnection.");
                return;
            }

            try
            {
                // Access: CREATE INDEX idx ON Tabla(Col)
                TryExec(cn, "CREATE INDEX IX_REC_Recibos_Empresa ON REC_Recibos(EmpresaId)", log);
                TryExec(cn, "CREATE INDEX IX_REC_Recibos_Remesa ON REC_Recibos(RemesaId)", log);
                TryExec(cn, "CREATE INDEX IX_REC_Remesas_Empresa ON REC_Remesas(EmpresaId)", log);

                // Fiscal colas
                TryExec(cn, "CREATE INDEX IX_FC_SII_Empresa_Estado ON FC_SII_ENVIO(EMPRESA_ID, ESTADO)", log);
                TryExec(cn, "CREATE INDEX IX_FC_TBAI_Empresa_Estado ON FC_TBAI_ENVIO(EMPRESA_ID, ESTADO)", log);
                TryExec(cn, "CREATE INDEX IX_FC_LROE_Empresa ON FC_LROE_EXPORT(EMPRESA_ID)", log);

                log("Índices suaves: OK (best-effort).");
            }
            catch (Exception ex)
            {
                log("Índices ERROR: " + ex.Message);
            }
            finally
            {
                try { cn.Close(); cn.Dispose(); } catch { }
            }
        }

        private static void RunMultiEmpresaAudit(Action<string> log)
        {
            try
            {
                var t = FiscalRuntime.FindType("LEGYAS.Tools.MultiEmpresaAuditService") ?? FiscalRuntime.FindType("MultiEmpresaAuditService");
                if (t == null)
                {
                    log("MultiEmpresaAuditService: NO encontrado (si lo tienes, perfecto; si no, no bloquea).");
                    return;
                }

                // Intentamos método Scan() o Escanear()
                object svc = Activator.CreateInstance(t);
                var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;

                var mi = t.GetMethod("Scan", flags) ?? t.GetMethod("Escanear", flags) ?? t.GetMethod("RunScan", flags);
                if (mi == null)
                {
                    log("MultiEmpresaAuditService: encontrado, pero sin método Scan/Escanear.");
                    return;
                }

                var res = mi.Invoke(svc, null);
                log("MultiEmpresaAuditService: scan ejecutado (resultado=" + (res != null ? res.ToString() : "null") + ").");
            }
            catch (Exception ex)
            {
                log("MultiEmpresaAudit ERROR: " + ex.Message);
            }
        }

        private static void CountTable(OleDbConnection cn, string table, Action<string> log)
        {
            using (var cmd = new OleDbCommand("SELECT COUNT(*) FROM " + table, cn))
            {
                var n = Convert.ToInt32(cmd.ExecuteScalar());
                log("OK tabla " + table + " (rows=" + n + ")");
            }
        }

        private static void TryExec(OleDbConnection cn, string sql, Action<string> log)
        {
            try
            {
                using (var cmd = new OleDbCommand(sql, cn))
                {
                    cmd.ExecuteNonQuery();
                }
                log("INDEX OK: " + sql);
            }
            catch
            {
                // índice puede existir o no ser soportado en esa BD: no bloquea
            }
        }
    }
}
