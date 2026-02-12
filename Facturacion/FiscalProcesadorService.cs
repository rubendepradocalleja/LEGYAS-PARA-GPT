// REEMPLAZAR ENTERO: Facturacion/FiscalProcesadorService.cs
using LEGYAS.Data;
using System;
using System.IO;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Globalization;
using System.Text;

namespace LEGYAS.Facturacion
{
    public sealed class FiscalProcesadorResultado
    {
        public int EnviadosOk;
        public int Errores;
        public int Reintentables;
    }

    public static class FiscalProcesadorService
    {
        private const string MDB = "SAMOA.MDB";


        /// <summary>
        /// Resuelve la ruta a la BD principal de la empresa:
        /// - Si EMPRESAS.RUTA_DATOS existe y apunta a un fichero existente => se usa.
        /// - Si no, fallback a la BD principal actual (DbSession/AppDb) y se persiste en SAMOA (best-effort).
        /// </summary>
        private static string ResolveEmpresaDbPath(int empresaId, DataRow empresaRow)
        {
            string ruta = "";
            try { ruta = Convert.ToString(empresaRow["RUTA_DATOS"] ?? ""); } catch { }

            // 1) Si ya está configurada y existe -> OK
            if (!string.IsNullOrWhiteSpace(ruta) && File.Exists(ruta))
                return ruta;

            // 2) Fallback: BD principal actual (DbSession -> AppDb)
            var fb = AppDb.ResolveMainDbPath();
            if (!string.IsNullOrWhiteSpace(fb) && File.Exists(fb))
            {
                // Best-effort: persistir en SAMOA para que quede estable
                try
                {
                    var nombre = Convert.ToString(empresaRow["NOMBRE"] ?? "");
                    var cif = Convert.ToString(empresaRow["CIF"] ?? "");
                    var activa = true;
                    try { activa = Convert.ToBoolean(empresaRow["ACTIVA"]); } catch { }

                    DbHelper.UpdateEmpresa(empresaId, nombre, cif, fb, activa);
                }
                catch { }

                return fb;
            }

            throw new InvalidOperationException("Empresa sin RUTA_DATOS y no se pudo resolver la BD principal (DbSession/AppDb).");
        }

        // =========================================================
        // API pública (UI/Operaciones/QA)
        // =========================================================
        public static string ProcesarPendientesSii(int maxPorTipo)
        {
            int ok = 0, err = 0;
            ProcesarPendientesSiiConProgreso(maxPorTipo, null, _ => { }, () => false, ref ok, ref err);
            return $"SII: OK={ok}, ERROR={err}";
        }

        public static string ProcesarPendientesTbai(int maxPorTipo)
        {
            int ok = 0, err = 0;
            ProcesarPendientesTbaiConProgreso(maxPorTipo, null, _ => { }, () => false, ref ok, ref err);
            return $"TicketBAI: OK={ok}, ERROR={err}";
        }

        public static void ProcesarPendientesSiiConProgreso(
            int max,
            int? empresaFiltro,
            Action<string> reportStep,
            Func<bool> cancelRequested,
            ref int ok,
            ref int err)
        {
            if (reportStep == null) reportStep = _ => { };
            if (cancelRequested == null) cancelRequested = () => false;

            FiscalSchemaService.EnsureFiscalSchemas();

            using (var cn = DbHelper.OpenConnection(MDB))
            {
                foreach (int empId in EnumerarEmpresas(empresaFiltro))
                {
                    if (cancelRequested()) return;

                    var res = ProcesarPendientesSiiEmpresa(cn, empId, max);
                    ok += res.EnviadosOk;
                    err += res.Errores;

                    reportStep($"empresa {empId}: OK {res.EnviadosOk}, ERROR {res.Errores}, RETRY {res.Reintentables}");
                }
            }
        }

        public static void ProcesarPendientesTbaiConProgreso(
            int max,
            int? empresaFiltro,
            Action<string> reportStep,
            Func<bool> cancelRequested,
            ref int ok,
            ref int err)
        {
            if (reportStep == null) reportStep = _ => { };
            if (cancelRequested == null) cancelRequested = () => false;

            FiscalSchemaService.EnsureFiscalSchemas();

            using (var cn = DbHelper.OpenConnection(MDB))
            {
                foreach (int empId in EnumerarEmpresas(empresaFiltro))
                {
                    if (cancelRequested()) return;

                    var res = ProcesarPendientesTbaiEmpresa(cn, empId, max);
                    ok += res.EnviadosOk;
                    err += res.Errores;

                    reportStep($"empresa {empId}: OK {res.EnviadosOk}, ERROR {res.Errores}, RETRY {res.Reintentables}");
                }
            }
        }

        public static FiscalProcesadorResultado ProcesarPendientes(int empresaId, int maxPorTipo = 20)
        {
            FiscalSchemaService.EnsureFiscalSchemas();

            var res = new FiscalProcesadorResultado();

            using (var cn = DbHelper.OpenConnection(MDB))
            {
                var r1 = ProcesarPendientesSiiEmpresa(cn, empresaId, maxPorTipo);
                var r2 = ProcesarPendientesTbaiEmpresa(cn, empresaId, maxPorTipo);

                res.EnviadosOk = r1.EnviadosOk + r2.EnviadosOk;
                res.Errores = r1.Errores + r2.Errores;
                res.Reintentables = r1.Reintentables + r2.Reintentables;
            }

            return res;
        }

        // =========================================================
        // Interno: por módulo
        // =========================================================
        private static FiscalProcesadorResultado ProcesarPendientesSiiEmpresa(OleDbConnection cn, int empresaId, int maxPorTipo)
        {
            var res = new FiscalProcesadorResultado();

            foreach (DataRow r in FetchPendientes(cn, "FC_SII_ENVIO", empresaId, maxPorTipo).Rows)
            {
                long envioId = ToLong(r["ID"]);
                if (!TryLock(cn, "FC_SII_ENVIO", envioId)) continue;

                long facturaId = ToLong(r["FACTURA_ID"]);
                int intentos = ToInt(r["INTENTOS"]);

                try
                {
                    ProcesarSii(cn, empresaId, envioId, facturaId);
                    MarkEnviado(cn, "FC_SII_ENVIO", envioId, "");
                    res.EnviadosOk++;
                }
                catch (Exception ex)
                {
                    HandleErrorWithRetry(
                        cn,
                        tabla: "FC_SII_ENVIO",
                        empresaId: empresaId,
                        envioId: envioId,
                        facturaId: facturaId,
                        intentos: intentos,
                        modulo: "SII",
                        ex: ex,
                        res: res
                    );
                }
            }

            return res;
        }

        private static FiscalProcesadorResultado ProcesarPendientesTbaiEmpresa(OleDbConnection cn, int empresaId, int maxPorTipo)
        {
            var res = new FiscalProcesadorResultado();

            foreach (DataRow r in FetchPendientes(cn, "FC_TBAI_ENVIO", empresaId, maxPorTipo).Rows)
            {
                long envioId = ToLong(r["ID"]);
                if (!TryLock(cn, "FC_TBAI_ENVIO", envioId)) continue;

                long facturaId = ToLong(r["FACTURA_ID"]);
                int intentos = ToInt(r["INTENTOS"]);

                // ✅ tipo (ALTA / ANULACION / ...)
                string tipo = "ALTA";
                try
                {
                    if (r.Table.Columns.Contains("TIPO"))
                        tipo = Convert.ToString(r["TIPO"] ?? "ALTA");
                }
                catch { /* ignore */ }

                if (string.IsNullOrWhiteSpace(tipo)) tipo = "ALTA";

                try
                {
                    ProcesarTbai(cn, empresaId, envioId, facturaId, tipo);
                    MarkEnviado(cn, "FC_TBAI_ENVIO", envioId, "");
                    res.EnviadosOk++;
                }
                catch (Exception ex)
                {
                    HandleErrorWithRetry(
                        cn,
                        tabla: "FC_TBAI_ENVIO",
                        empresaId: empresaId,
                        envioId: envioId,
                        facturaId: facturaId,
                        intentos: intentos,
                        modulo: "TBAI",
                        ex: ex,
                        res: res
                    );
                }
            }

            return res;
        }


        // =========================================================
        // SII REAL (si hay cert) + fallback simulado (si NO hay cert)
        // =========================================================
        private static void ProcesarSii(OleDbConnection cnSamoa, int empresaId, long envioId, long facturaId)
        {
            var ctx = FiscalContextLoader.Load(empresaId);
            if (ctx == null) throw new InvalidOperationException("FiscalContext no disponible.");

            var empresaRow = DbHelper.GetEmpresaById(empresaId);
            if (empresaRow == null) throw new InvalidOperationException("Empresa no existe en SAMOA.MDB.");

            var rutaDatos = ResolveEmpresaDbPath(empresaId, empresaRow);

            using (var dbEmpresa = new AccessDb(rutaDatos))
            {
                FacturacionBootstrap.Ensure(dbEmpresa);

                var factura = Factura.LoadFromDb(dbEmpresa, facturaId);
                FiscalFacturaValidationService.ValidateForSii(empresaRow, factura);

                // payload desde cola si existe; si no, generar
                var payload = GetPayloadFromQueue(cnSamoa, "FC_SII_ENVIO", envioId);
                if (string.IsNullOrWhiteSpace(payload))
                {
                    payload = SiiService.BuildPayloadEmitida(dbEmpresa, empresaId, facturaId, DateTime.Now);
                    SetPayload(cnSamoa, "FC_SII_ENVIO", envioId, payload);
                }

                // REAL si hay cert
                if (!string.IsNullOrWhiteSpace(ctx.SiiCertRuta))
                {
                    var send = SiiAeatClient.SendEmitida(ctx, payload);

                    // Guardar estado en factura
                    FiscalFacturaStatusService.UpdateSiiResult(dbEmpresa, facturaId,
                        estado: send.Ok ? "ENVIADO" : "ERROR",
                        fechaEnvio: DateTime.Now,
                        csv: send.Csv ?? "",
                        resp: Trunc(send.RespuestaRaw ?? "", 2000));

                    if (!send.Ok)
                        throw new InvalidOperationException("SII: respuesta no OK.");

                    FiscalLogService.Write(empresaId, "SII", "ENVIADO", facturaId, "SII enviado OK.");
                    SetRespuesta(cnSamoa, "FC_SII_ENVIO", envioId, Trunc(send.RespuestaRaw ?? "", 4000));
                    return;
                }

                // SIMULADO si NO hay cert
                var fakeResp = "SIMULADO SII (sin certificado configurado)";
                var fakeCsv = "SIM-" + envioId + "-" + DateTime.Now.ToString("yyyyMMddHHmmss");

                FiscalFacturaStatusService.UpdateSiiResult(dbEmpresa, facturaId,
                    estado: "ENVIADO",
                    fechaEnvio: DateTime.Now,
                    csv: fakeCsv,
                    resp: Trunc(fakeResp, 2000));

                FiscalLogService.Write(empresaId, "SII", "ENVIADO", facturaId, "SII simulado (sin cert).");
                SetRespuesta(cnSamoa, "FC_SII_ENVIO", envioId, Trunc(fakeResp, 4000));
            }
        }

        // =========================================================
        // TBAI REAL (si hay cert) + fallback simulado (si NO hay cert)
        // =========================================================
        private static void ProcesarTbai(OleDbConnection cnSamoa, int empresaId, long envioId, long facturaId, string tipo)
        {
            var ctx = FiscalContextLoader.Load(empresaId);
            if (ctx == null) throw new InvalidOperationException("FiscalContext no disponible.");

            var empresaRow = DbHelper.GetEmpresaById(empresaId);
            if (empresaRow == null) throw new InvalidOperationException("Empresa no existe en SAMOA.MDB.");

            var rutaDatos = ResolveEmpresaDbPath(empresaId, empresaRow);

            tipo = (tipo ?? "ALTA").Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(tipo)) tipo = "ALTA";

            using (var dbEmpresa = new LEGYAS.Data.AccessDb(rutaDatos))
            {
                FacturacionBootstrap.Ensure(dbEmpresa);

                // payload desde cola si existe; si no, generar según TIPO
                var unsignedXml = GetPayloadFromQueue(cnSamoa, "FC_TBAI_ENVIO", envioId);
                if (string.IsNullOrWhiteSpace(unsignedXml))
                {
                    if (tipo == "ANULACION" || tipo == "ANULACIÓN" || tipo == "BAJA")
                        unsignedXml = TicketBaiService.BuildPayloadAnulacion(dbEmpresa, empresaId, facturaId);
                    else
                        unsignedXml = TicketBaiService.BuildPayload(dbEmpresa, empresaId, facturaId, DateTime.Now);

                    SetPayload(cnSamoa, "FC_TBAI_ENVIO", envioId, unsignedXml);
                }

                // REAL si hay cert
                if (!string.IsNullOrWhiteSpace(ctx.TbaiCertRuta))
                {
                    if (tipo == "ANULACION" || tipo == "ANULACIÓN" || tipo == "BAJA")
                    {
                        // Validación específica (requiere TBAI_HUELLA/TBAI_ID si real)
                        var dtFac = dbEmpresa.Query("SELECT TOP 1 Serie, Numero, Fecha, TBAI_ID, TBAI_HUELLA FROM FAC_Facturas WHERE Id=?",
                            LEGYAS.Data.AccessDb.P("@p1", facturaId));
                        if (dtFac.Rows.Count == 0) throw new InvalidOperationException("Factura no encontrada (anulación).");

                        FiscalFacturaValidationService.ValidateForTbaiAnulacion(ctx, empresaRow, dtFac.Rows[0]);

                        var send = TicketBaiClient.SendAnulacion(ctx, unsignedXml);

                        FiscalFacturaStatusService.UpdateTbaiAnulacionResult(dbEmpresa, facturaId,
                            estado: send.Ok ? "ANULADO" : "ERROR",
                            fechaEnvio: DateTime.Now,
                            resp: Trunc(send.Raw, 2000));

                        if (!send.Ok)
                            throw new InvalidOperationException("TicketBAI (anulación): respuesta no OK.");

                        FiscalLogService.Write(empresaId, "TBAI", "ANULADO", facturaId, "TicketBAI anulación OK.");
                        SetRespuesta(cnSamoa, "FC_TBAI_ENVIO", envioId, Trunc(send.Raw, 4000));
                        return;
                    }
                    else
                    {
                        var factura = Factura.LoadFromDb(dbEmpresa, facturaId);
                        FiscalFacturaValidationService.ValidateForTbai(ctx, empresaRow, factura);

                        var send = TicketBaiClient.SendAlta(ctx, unsignedXml);

                        FiscalFacturaStatusService.UpdateTbaiResult(dbEmpresa, facturaId,
                            estado: send.Ok ? "ENVIADO" : "ERROR",
                            fechaEnvio: DateTime.Now,
                            tbaiId: send.TbaiId ?? "",
                            huella: send.Huella ?? "",
                            qr: send.Qr ?? "",
                            resp: Trunc(send.Raw, 2000));

                        if (!send.Ok)
                            throw new InvalidOperationException("TicketBAI: respuesta no OK.");

                        FiscalLogService.Write(empresaId, "TBAI", "ENVIADO", facturaId, "TicketBAI enviado OK.");
                        SetRespuesta(cnSamoa, "FC_TBAI_ENVIO", envioId, Trunc(send.Raw, 4000));
                        return;
                    }
                }

                // SIMULADO si NO hay cert
                if (tipo == "ANULACION" || tipo == "ANULACIÓN" || tipo == "BAJA")
                {
                    var fakeResp = "SIMULADO TBAI ANULACION (sin certificado configurado)";
                    FiscalFacturaStatusService.UpdateTbaiAnulacionResult(dbEmpresa, facturaId,
                        estado: "ANULADO",
                        fechaEnvio: DateTime.Now,
                        resp: Trunc(fakeResp, 2000));

                    FiscalLogService.Write(empresaId, "TBAI", "ANULADO", facturaId, "TicketBAI anulación simulada (sin cert).");
                    SetRespuesta(cnSamoa, "FC_TBAI_ENVIO", envioId, Trunc(fakeResp, 4000));
                }
                else
                {
                    var fakeResp = "SIMULADO TBAI (sin certificado configurado)";
                    var fakeTbaiId = "SIM-" + envioId + "-" + DateTime.Now.ToString("yyyyMMddHHmmss");
                    var fakeHuella = Convert.ToBase64String(Encoding.UTF8.GetBytes(fakeTbaiId));
                    var fakeQr = (TicketBaiEndpointResolver.ResolveQrBase(ctx) ?? "").TrimEnd('/') + "/?id=" + Uri.EscapeDataString(fakeTbaiId);

                    FiscalFacturaStatusService.UpdateTbaiResult(dbEmpresa, facturaId,
                        estado: "ENVIADO",
                        fechaEnvio: DateTime.Now,
                        tbaiId: fakeTbaiId,
                        huella: fakeHuella,
                        qr: fakeQr,
                        resp: Trunc(fakeResp, 2000));

                    FiscalLogService.Write(empresaId, "TBAI", "ENVIADO", facturaId, "TicketBAI simulado (sin cert).");
                    SetRespuesta(cnSamoa, "FC_TBAI_ENVIO", envioId, Trunc(fakeResp, 4000));
                }
            }
        }


        // =========================================================
        // Retry único (NO duplicar)
        // =========================================================
        private static void HandleErrorWithRetry(
            OleDbConnection cn,
            string tabla,
            int empresaId,
            long envioId,
            long facturaId,
            int intentos,
            string modulo,
            Exception ex,
            FiscalProcesadorResultado res)
        {
            int httpCode;
            bool retryable = FiscalRetryPolicy.IsRetryable(ex, out httpCode);

            int maxIntentos = FiscalRetryPolicy.DefaultMaxIntentos;
            int nextIntentos = intentos + 1;

            string raw = Trunc(ex.ToString(), 4000);
            string msg = Trunc(ex.Message, 1000);

            if (retryable && nextIntentos < maxIntentos)
            {
                DateTime nextAt = FiscalRetryPolicy.ComputeNextAt(nextIntentos);

                MarkRetry(cn, tabla, envioId, msg, raw, nextAt);
                FiscalLogService.Write(empresaId, modulo, "RETRY", facturaId,
                    $"Reintento programado (HTTP {httpCode}) nextAt={nextAt:yyyy-MM-dd HH:mm:ss}. {msg}");

                res.Reintentables++;
                return;
            }

            MarkError(cn, tabla, envioId, msg, raw);
            FiscalLogService.Write(empresaId, modulo, "ERROR", facturaId, msg);
            res.Errores++;
        }

        // =========================================================
        // Enumerar empresas (único)
        // =========================================================
        private static IEnumerable<int> EnumerarEmpresas(int? empresaFiltro)
        {
            var list = new List<int>();

            if (empresaFiltro.HasValue && empresaFiltro.Value > 0)
            {
                list.Add(empresaFiltro.Value);
                return list;
            }

            try
            {
                var dt = DbHelper.GetEmpresas();
                foreach (DataRow r in dt.Rows)
                {
                    int id = 0;
                    try { id = Convert.ToInt32(r["ID"]); } catch { id = 0; }
                    if (id > 0) list.Add(id);
                }
            }
            catch { }

            if (list.Count == 0) list.Add(1);
            return list;
        }

        // =========================================================
        // Cola helpers
        // =========================================================
        private static DataTable FetchPendientes(OleDbConnection cn, string tabla, int empresaId, int max)
        {
            var dt = new DataTable();

            // Solo pendientes y que NEXT_AT esté vencido o nulo, y por debajo de max intentos.
            // TOP no admite parámetro en Access, por eso lo incrustamos.
            int top = Math.Max(1, max);
            int maxIntentos = FiscalRetryPolicy.DefaultMaxIntentos;

            string sql =
                "SELECT TOP " + top.ToString(CultureInfo.InvariantCulture) +
                " * FROM " + tabla +
                " WHERE ESTADO='PENDIENTE' " +
                " AND (NEXT_AT IS NULL OR NEXT_AT<=?) " +
                " AND INTENTOS < ?";

            if (empresaId > 0)
                sql += " AND EMPRESA_ID=?";

            sql += " ORDER BY ID ASC";

            using (var cmd = new OleDbCommand(sql, cn))
            {
                cmd.Parameters.Add(AccessDb.P("@p1", DateTime.Now));
                cmd.Parameters.Add(AccessDb.P("@p2", maxIntentos));
                if (empresaId > 0)
                    cmd.Parameters.Add(AccessDb.P("@p3", empresaId));

                using (var da = new OleDbDataAdapter(cmd))
                    da.Fill(dt);
            }

            return dt;
        }

        private static bool TryLock(OleDbConnection cn, string tabla, long id)
        {
            // best-effort: si no existe LOCKED_AT -> true
            try
            {
                using (var cmd = cn.CreateCommand())
                {
                    cmd.CommandText = "UPDATE " + tabla + " SET LOCKED_AT=? WHERE ID=? AND (LOCKED_AT IS NULL)";
                    cmd.Parameters.Add(AccessDb.P("@p1", DateTime.Now));
                    cmd.Parameters.Add(AccessDb.P("@p2", id));
                    return cmd.ExecuteNonQuery() > 0;
                }
            }
            catch
            {
                return true;
            }
        }

        private static string GetPayloadFromQueue(OleDbConnection cn, string tabla, long id)
        {
            try
            {
                using (var cmd = cn.CreateCommand())
                {
                    cmd.CommandText = "SELECT PAYLOAD FROM " + tabla + " WHERE ID=?";
                    cmd.Parameters.Add(AccessDb.P("@p1", id));
                    var o = cmd.ExecuteScalar();
                    return o == null || o == DBNull.Value ? "" : Convert.ToString(o);
                }
            }
            catch
            {
                return "";
            }
        }

        private static void SetPayload(OleDbConnection cn, string tabla, long id, string payload)
        {
            TryUpdate(cn, "UPDATE " + tabla + " SET PAYLOAD=? WHERE ID=?", payload ?? "", id);
        }

        private static void SetRespuesta(OleDbConnection cn, string tabla, long id, string respuesta)
        {
            TryUpdate(cn, "UPDATE " + tabla + " SET RESPUESTA=? WHERE ID=?", respuesta ?? "", id);
        }

        private static void MarkEnviado(OleDbConnection cn, string tabla, long id, string respuesta)
        {
            // Pasa a ENVIADO, limpia NEXT_AT, guarda respuesta y fecha
            if (TryUpdate(cn,
                "UPDATE " + tabla + " SET ESTADO='ENVIADO', FECHA_ENVIO=?, NEXT_AT=NULL, ERROR=NULL, RESPUESTA=?, INTENTOS=INTENTOS+1, LOCKED_AT=NULL WHERE ID=?",
                DateTime.Now, respuesta ?? "", id))
                return;

            TryUpdate(cn,
                "UPDATE " + tabla + " SET ESTADO='ENVIADO', FECHA_ENVIO=?, RESPUESTA=?, INTENTOS=INTENTOS+1 WHERE ID=?",
                DateTime.Now, respuesta ?? "", id);
        }

        private static void MarkError(OleDbConnection cn, string tabla, long id, string msg, string raw)
        {
            if (TryUpdate(cn,
                "UPDATE " + tabla + " SET ESTADO='ERROR', ERROR=?, RESPUESTA=?, INTENTOS=INTENTOS+1, LOCKED_AT=NULL WHERE ID=?",
                Trunc(msg, 1000), Trunc(raw, 4000), id))
                return;

            TryUpdate(cn,
                "UPDATE " + tabla + " SET ESTADO='ERROR', RESPUESTA=?, INTENTOS=INTENTOS+1 WHERE ID=?",
                Trunc(raw ?? msg, 4000), id);
        }

        private static void MarkRetry(OleDbConnection cn, string tabla, long id, string msg, string raw, DateTime nextAt)
        {
            if (TryUpdate(cn,
                "UPDATE " + tabla + " SET ESTADO='PENDIENTE', NEXT_AT=?, ERROR=?, RESPUESTA=?, INTENTOS=INTENTOS+1, LOCKED_AT=NULL WHERE ID=?",
                nextAt, Trunc(msg, 1000), Trunc(raw, 4000), id))
                return;

            TryUpdate(cn,
                "UPDATE " + tabla + " SET ESTADO='PENDIENTE', RESPUESTA=?, INTENTOS=INTENTOS+1 WHERE ID=?",
                Trunc(raw ?? msg, 4000), id);
        }

        private static bool TryUpdate(OleDbConnection cn, string sql, params object[] args)
        {
            try
            {
                using (var cmd = cn.CreateCommand())
                {
                    cmd.CommandText = sql;
                    if (args != null)
                    {
                        for (int i = 0; i < args.Length; i++)
                            cmd.Parameters.Add(AccessDb.P("@p" + (i + 1).ToString(CultureInfo.InvariantCulture), args[i] ?? DBNull.Value));
                    }
                    cmd.ExecuteNonQuery();
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        // =========================================================
        // Utils
        // =========================================================
        private static long ToLong(object v)
        {
            if (v == null || v == DBNull.Value) return 0;
            try { return Convert.ToInt64(v, CultureInfo.InvariantCulture); } catch { return 0; }
        }

        private static int ToInt(object v)
        {
            if (v == null || v == DBNull.Value) return 0;
            try { return Convert.ToInt32(v, CultureInfo.InvariantCulture); } catch { return 0; }
        }

        private static string Trunc(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return s;
            if (s.Length <= max) return s;
            return s.Substring(0, max);
        }
    }
}