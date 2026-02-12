using System;
using System.Data.OleDb;
using LEGYAS.Data;

namespace LEGYAS.Facturacion
{
    /// <summary>
    /// Auto-enqueue fiscal al emitir factura:
    /// - Respeta flags por empresa (SII/TBAI) en FC_EMPRESA_CONFIG
    /// - No duplica: si ya existe un envío para (empresa,factura,tipo) no vuelve a encolar
    /// - Deja trazas en FC_ENVIO_LOG
    /// </summary>
    public static class FiscalAutoEnqueueService
    {
        private const string MDB = "SAMOA.MDB";

        public static void TryEnqueueOnFacturaEmitida(AccessDb db, int empresaId, long facturaId)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            if (empresaId <= 0 || facturaId <= 0) return;

            try { FiscalSchemaService.EnsureFiscalSchemas(); } catch { }

            var cfgSvc = new FiscalConfigService();
            var cfg = cfgSvc.GetOrCreate(empresaId);
            var log = new FiscalLogService();

            // cargar factura DTO (para payload)
            Factura f = null;
            try { f = Factura.LoadFromDb(db, facturaId); }
            catch (Exception ex)
            {
                try { log.Add(empresaId, "FISCAL", "AUTO_ENQUEUE", facturaId, "ERROR", "No se pudo cargar factura: " + ex.Message, null, null); } catch { }
                return;
            }

            if (cfg.SiiActivo)
            {
                try
                {
                    if (!ExisteEnvio("FC_SII_ENVIO", empresaId, facturaId, "EMITIDA"))
                    {
                        var sii = new SiiService(empresaId);
                        var payload = sii.BuildPayloadEmitida(f, new FiscalContext(cfg));
                        sii.EncolarEmitida(facturaId, payload);
                        try { log.Add(empresaId, "SII", "ENCOLAR_EMITIDA", facturaId, "INFO", "Encolado automático al emitir factura.", payload, null); } catch { }
                    }
                }
                catch (Exception ex)
                {
                    try { log.Add(empresaId, "SII", "ENCOLAR_EMITIDA", facturaId, "ERROR", ex.Message, null, null); } catch { }
                }
            }

            if (cfg.TbaiActivo)
            {
                try
                {
                    if (!ExisteEnvio("FC_TBAI_ENVIO", empresaId, facturaId, "EMITIDA"))
                    {
                        
                        var payload = TicketBaiService.BuildPayload(db, empresaId, facturaId, DateTime.Now);
                        TicketBaiService.Encolar(empresaId, facturaId, payload, "EMITIDA");
                        try { log.Add(empresaId, "TBAI", "ENCOLAR_EMITIDA", facturaId, "INFO", "Encolado automático al emitir factura.", payload, null); } catch { }
                    }
                }
                catch (Exception ex)
                {
                    try { log.Add(empresaId, "TBAI", "ENCOLAR_EMITIDA", facturaId, "ERROR", ex.Message, null, null); } catch { }
                }
            }
        }

        private static bool ExisteEnvio(string table, int empresaId, long facturaId, string tipo)
        {
            try
            {
                using (var cn = DbHelper.OpenConnection(MDB))
                {
                    using (var cmd = cn.CreateCommand())
                    {
                        // tipo puede no estar informado en BDs viejas -> lo tratamos como opcional
                        cmd.CommandText =
                            "SELECT COUNT(*) FROM " + table + " WHERE EMPRESA_ID=? AND FACTURA_ID=? AND (TIPO IS NULL OR TIPO='' OR TIPO=?)";
                        cmd.Parameters.Add(AccessDb.P("@p1", empresaId));
                        cmd.Parameters.Add(AccessDb.P("@p2", facturaId));
                        cmd.Parameters.Add(AccessDb.P("@p3", tipo ?? ""));
                        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
                    }
                }
            }
            catch
            {
                // fallback sin TIPO
                try
                {
                    using (var cn = DbHelper.OpenConnection(MDB))
                    {
                        using (var cmd = cn.CreateCommand())
                        {
                            cmd.CommandText = "SELECT COUNT(*) FROM " + table + " WHERE EMPRESA_ID=? AND FACTURA_ID=?";
                            cmd.Parameters.Add(AccessDb.P("@p1", empresaId));
                            cmd.Parameters.Add(AccessDb.P("@p2", facturaId));
                            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
                        }
                    }
                }
                catch { return false; }
            }
        }
    }
}
