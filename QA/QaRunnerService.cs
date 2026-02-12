using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Reflection;
using System.IO;
using LEGYAS.Data;
using LEGYAS.Facturacion;
using LEGYAS.Recibos;
using LEGYAS.Bancos;
using LEGYAS.Config;

namespace LEGYAS.QA
{
    public sealed class QaRunnerService
    {
        public sealed class QaResult
        {
            public string Circuito;
            public bool Ok;
            public string Mensaje;
            public long? Ref1;
            public long? Ref2;
        }

        public IList<QaResult> RunAll(bool cleanup)
        {
            // QA Runner = "señal 100%" de que los circuitos core están OK.
            // Metemos 3 circuitos duros:
            // 1) Factura -> Recibo -> Cobro -> Contabilizar
            // 2) Remesa SEPA PAIN.008 end-to-end (con Mandato/Banco)
            // 3) Fiscal: auto-enqueue al emitir + procesado (simulado) SII/TBAI
            return new List<QaResult>
            {
                RunFacturaReciboCobroContabilizar(cleanup),
                RunRemesaSepaPain008(cleanup),
                RunFiscalAutoEnqueueYProcesado(cleanup)
            };
        }

        private QaResult RunFacturaReciboCobroContabilizar(bool cleanup)
        {
            string circuito = "FACTURA → RECIBO → COBRO → CONTABILIZAR";
            long facturaId = 0;
            long reciboId = 0;

            try
            {
                int empresaId = LEGYAS.Core.EmpresaScope.EmpresaIdSafe;
                string path = AppDb.ResolveMainDbPath();
                if (string.IsNullOrWhiteSpace(path))
                    throw new Exception("BD principal no configurada (AppDb.ResolveMainDbPath vacío).");

                // 1) Crear borrador mínimo
                var f = new Factura
                {
                    EmpresaId = empresaId,
                    Serie = "",
                    Fecha = DateTime.Today,
                    Estado = "BORRADOR",
                    ClienteId = 1,
                    ClienteNombre = "QA",
                    Direccion = "",
                    Nif = "",
                    Observaciones = "QA RUNNER"
                };
                f.Lineas.Add(new FacturaLinea
                {
                    Orden = 1,
                    Concepto = "QA - Servicio",
                    Cantidad = 1m,
                    PrecioUnitario = 100m,
                    DtoPct = 0m,
                    IvaPct = 21m
                });

                var facSvc = new FacturacionService(empresaId);
                facturaId = facSvc.SaveBorrador(f, BuildLineasDt(f));

                // 2) Emitir
                facSvc.Emitir(facturaId);

                // 3) Encontrar recibo generado
                using (var db = new AccessDb(path))
                {
                    reciboId = FindReciboByFacturaId(db, facturaId);
                    if (reciboId <= 0)
                        throw new Exception("No se generó recibo (REC_Recibos) desde la factura emitida.");
                }

                // 4) Cobrar recibo por reflexión (usa el CobrarRecibo real que exista)
                using (var db = new AccessDb(path))
                {
                    InvokeCobrarRecibo(db, empresaId, reciboId, DateTime.Today, "QA Cobro");
                }

                // 5) Verificar PreAsientoId en recibo
                long preId;
                using (var db = new AccessDb(path))
                {
                    preId = GetPreAsientoIdFromRecibo(db, reciboId);
                }
                if (preId <= 0)
                    throw new Exception("No se generó PreAsientoId de cobro en el recibo.");

                // 6) Contabilizar preasiento (por reflexión)
                long asientoId = InvokeContabilizarPreAsiento(empresaId, preId);
                if (asientoId <= 0)
                    throw new Exception("No se generó asiento al contabilizar el PreAsiento.");

                if (cleanup)
                {
                    TryMarkFacturaAnulada(facturaId);
                    TryMarkReciboAnulado(reciboId);
                }

                return new QaResult { Circuito = circuito, Ok = true, Mensaje = "PASS", Ref1 = facturaId, Ref2 = reciboId };
            }
            catch (Exception ex)
            {
                return new QaResult { Circuito = circuito, Ok = false, Mensaje = ex.Message, Ref1 = facturaId, Ref2 = reciboId };
            }
        }

        private QaResult RunRemesaSepaPain008(bool cleanup)
        {
            string circuito = "REMESA SEPA PAIN.008 (END-TO-END)";
            long facturaId = 0;
            long reciboId = 0;
            long bancoId = 0;
            long mandatoId = 0;
            long remesaId = 0;

            try
            {
                int empresaId = LEGYAS.Core.EmpresaScope.EmpresaIdSafe;
                string path = AppDb.ResolveMainDbPath();
                if (string.IsNullOrWhiteSpace(path))
                    throw new Exception("BD principal no configurada.");

                // Crear datos SEPA mínimos (creditor config) y Banco/Mandato deudor.
                using (var db = new AccessDb(path))
                {
                    // creditor params
                    var ps = new ParametrosService(db);
                    ps.Ensure();
                    ps.Set(empresaId, "SEPA_CREDITOR_NAME", "LEGYAS QA");
                    ps.Set(empresaId, "SEPA_CREDITOR_IBAN", "ES7921000813610123456789"); // IBAN válido demo
                    ps.Set(empresaId, "SEPA_CREDITOR_BIC", "CAIXESBBXXX");
                    ps.Set(empresaId, "SEPA_CREDITOR_ID", "ES00ZZZ000000000");
                    ps.Set(empresaId, "SEPA_MSG_PREFIX", "LEGYASQA");
                    ps.Set(empresaId, "SEPA_PMTINF_PREFIX", "LQA");

                    // crear banco + mandato (deudor)
                    var bancos = new BancosService(db);
                    bancoId = bancos.Create("QA", "Banco QA", "ES7921000813610123456789", "CAIXESBBXXX", "", true);

                    mandatoId = bancos.UpsertMandato(
                        0, empresaId, "QA", bancoId,
                        "ES7921000813610123456789", "QA TITULAR", "00000000T",
                        DateTime.Today, "QA-" + DateTime.Now.ToString("yyyyMMddHHmmss"), true);
                }

                // Crear factura y emitir (genera recibo)
                var f = new Factura
                {
                    EmpresaId = empresaId,
                    Serie = "",
                    Fecha = DateTime.Today,
                    Estado = "BORRADOR",
                    ClienteId = 1,
                    ClienteNombre = "QA",
                    Observaciones = "QA REMESA"
                };
                f.Lineas.Add(new FacturaLinea
                {
                    Orden = 1,
                    Concepto = "QA - Remesa",
                    Cantidad = 1m,
                    PrecioUnitario = 10m,
                    DtoPct = 0m,
                    IvaPct = 21m
                });

                var facSvc = new FacturacionService(empresaId);
                facturaId = facSvc.SaveBorrador(f, BuildLineasDt(f));
                facSvc.Emitir(facturaId);

                using (var db = new AccessDb(path))
                {
                    reciboId = FindReciboByFacturaId(db, facturaId);
                    if (reciboId <= 0) throw new Exception("No se generó recibo para remesa.");

                    // set MandatoId/BancoId en recibo (necesario para builder PAIN.008)
                    db.ExecuteNonQuery("UPDATE REC_Recibos SET Domiciliado=True, BancoId=?, MandatoId=? WHERE Id=?",
                        AccessDb.P("@p1", bancoId),
                        AccessDb.P("@p2", mandatoId),
                        AccessDb.P("@p3", reciboId));

                    // DataTable mínimo para builder
                    var dt = new DataTable();
                    dt.Columns.Add("Id", typeof(long));
                    dt.Columns.Add("MandatoId", typeof(long));
                    dt.Columns.Add("Importe", typeof(decimal));
                    dt.Columns.Add("Domiciliado", typeof(bool));

                    var r = dt.NewRow();
                    r["Id"] = reciboId;
                    r["MandatoId"] = mandatoId;
                    r["Importe"] = Convert.ToDecimal(db.ExecuteScalar("SELECT Importe FROM REC_Recibos WHERE Id=?", AccessDb.P("@p1", reciboId)) ?? 0m);
                    r["Domiciliado"] = true;
                    dt.Rows.Add(r);

                    // build xml
                    var builder = new SepaPain008Builder(db);
                    string msgId, pmtId;
                    decimal total;
                    int count;
                    string xml = builder.BuildPain008Xml(empresaId, dt, out msgId, out pmtId, out total, out count);

                    // guardar
                    string outFolder = Path.Combine(Path.GetTempPath(), "LEGYAS_QA");
                    Directory.CreateDirectory(outFolder);
                    string xmlPath = Path.Combine(outFolder, "PAIN008_QA_" + DateTime.Now.ToString("yyyyMMddHHmmss") + ".xml");
                    File.WriteAllText(xmlPath, xml);

                    // registrar remesa
                    var reg = new RecibosRemesasPain008Service(db);
                    remesaId = reg.RegisterRemesa(empresaId, "QA Remesa", "SEPA_CORE", msgId, pmtId, total, count, xmlPath, dt);

                    // verificar marcado en recibo
                    var remIdObj = db.ExecuteScalar("SELECT RemesaId FROM REC_Recibos WHERE Id=?", AccessDb.P("@p1", reciboId));
                    long remId = remIdObj == null || remIdObj == DBNull.Value ? 0 : Convert.ToInt64(remIdObj);
                    if (remId <= 0) throw new Exception("El recibo no quedó marcado con RemesaId.");
                }

                if (cleanup)
                {
                    using (var db = new AccessDb(path))
                    {
                        // desmarcar recibo y borrar remesa si se puede
                        try { db.ExecuteNonQuery("UPDATE REC_Recibos SET RemesaId=NULL, FechaRemesa=NULL WHERE Id=?", AccessDb.P("@p1", reciboId)); } catch { }
                        try { db.ExecuteNonQuery("DELETE FROM REC_RemesaLineas WHERE RemesaId=?", AccessDb.P("@p1", remesaId)); } catch { }
                        try { db.ExecuteNonQuery("DELETE FROM REC_Remesas WHERE Id=?", AccessDb.P("@p1", remesaId)); } catch { }
                        try { db.ExecuteNonQuery("DELETE FROM B_Mandatos WHERE Id=?", AccessDb.P("@p1", mandatoId)); } catch { }
                        try { db.ExecuteNonQuery("DELETE FROM B_Bancos WHERE Id=?", AccessDb.P("@p1", bancoId)); } catch { }
                    }

                    TryMarkFacturaAnulada(facturaId);
                    TryMarkReciboAnulado(reciboId);
                }

                return new QaResult { Circuito = circuito, Ok = true, Mensaje = "PASS", Ref1 = remesaId, Ref2 = reciboId };
            }
            catch (Exception ex)
            {
                return new QaResult { Circuito = circuito, Ok = false, Mensaje = ex.Message, Ref1 = remesaId, Ref2 = reciboId };
            }
        }

        private QaResult RunFiscalAutoEnqueueYProcesado(bool cleanup)
        {
            string circuito = "FISCAL (AUTO-ENQUEUE + PROCESADO SIMULADO SII/TBAI)";
            long facturaId = 0;
            long siiRow = 0;
            long tbaiRow = 0;

            bool? oldSii = null, oldTbai = null;

            try
            {
                int empresaId = LEGYAS.Core.EmpresaScope.EmpresaIdSafe;
                string path = AppDb.ResolveMainDbPath();
                if (string.IsNullOrWhiteSpace(path))
                    throw new Exception("BD principal no configurada.");

                // activar flags solo para QA (y luego restaurar si cleanup)
                var cfgSvc = new FiscalConfigService();
                var cfg = cfgSvc.GetOrCreate(empresaId);
                oldSii = cfg.SiiActivo;
                oldTbai = cfg.TbaiActivo;

                cfg.SiiActivo = true;
                cfg.TbaiActivo = true;
                cfgSvc.Save(cfg);

                // crear factura y emitir (debe encolar)
                var f = new Factura
                {
                    EmpresaId = empresaId,
                    Serie = "",
                    Fecha = DateTime.Today,
                    Estado = "BORRADOR",
                    ClienteId = 1,
                    ClienteNombre = "QA",
                    Observaciones = "QA FISCAL"
                };
                f.Lineas.Add(new FacturaLinea
                {
                    Orden = 1,
                    Concepto = "QA - Fiscal",
                    Cantidad = 1m,
                    PrecioUnitario = 1m,
                    DtoPct = 0m,
                    IvaPct = 21m
                });

                var facSvc = new FacturacionService(empresaId);
                facturaId = facSvc.SaveBorrador(f, BuildLineasDt(f));
                facSvc.Emitir(facturaId);

                // verificar encolado (SAMOA.MDB)
                using (var cn = DbHelper.OpenConnection("SAMOA.MDB"))
                {
                    using (var cmd = cn.CreateCommand())
                    {
                        cmd.CommandText = "SELECT TOP 1 ID FROM FC_SII_ENVIO WHERE EMPRESA_ID=? AND FACTURA_ID=? ORDER BY ID DESC";
                        cmd.Parameters.Add(AccessDb.P("@p1", empresaId));
                        cmd.Parameters.Add(AccessDb.P("@p2", facturaId));
                        var o = cmd.ExecuteScalar();
                        siiRow = o == null || o == DBNull.Value ? 0 : Convert.ToInt64(o);
                    }
                    using (var cmd = cn.CreateCommand())
                    {
                        cmd.CommandText = "SELECT TOP 1 ID FROM FC_TBAI_ENVIO WHERE EMPRESA_ID=? AND FACTURA_ID=? ORDER BY ID DESC";
                        cmd.Parameters.Add(AccessDb.P("@p1", empresaId));
                        cmd.Parameters.Add(AccessDb.P("@p2", facturaId));
                        var o = cmd.ExecuteScalar();
                        tbaiRow = o == null || o == DBNull.Value ? 0 : Convert.ToInt64(o);
                    }
                }

                if (siiRow <= 0) throw new Exception("No se encoló SII al emitir (revisa FiscalAutoEnqueueService + config).");
                if (tbaiRow <= 0) throw new Exception("No se encoló TicketBAI al emitir (revisa FiscalAutoEnqueueService + config).");

                // procesar (simulado) SOLO empresa actual
                int ok1 = 0, err1 = 0, ok2 = 0, err2 = 0;
                FiscalProcesadorService.ProcesarPendientesSiiConProgreso(50, empresaId, _ => { }, () => false, ref ok1, ref err1);
                FiscalProcesadorService.ProcesarPendientesTbaiConProgreso(50, empresaId, _ => { }, () => false, ref ok2, ref err2);

                // comprobar estado enviado
                using (var cn = DbHelper.OpenConnection("SAMOA.MDB"))
                {
                    string estSii = GetEstado(cn, "FC_SII_ENVIO", siiRow);
                    string estTbai = GetEstado(cn, "FC_TBAI_ENVIO", tbaiRow);
                    if (!string.Equals(estSii, "ENVIADO", StringComparison.OrdinalIgnoreCase))
                        throw new Exception("SII no quedó ENVIADO (estado=" + estSii + ").");
                    if (!string.Equals(estTbai, "ENVIADO", StringComparison.OrdinalIgnoreCase))
                        throw new Exception("TBAI no quedó ENVIADO (estado=" + estTbai + ").");
                }

                if (cleanup)
                {
                    TryMarkFacturaAnulada(facturaId);

                    // limpiar filas fiscales de QA (best-effort)
                    try
                    {
                        using (var cn = DbHelper.OpenConnection("SAMOA.MDB"))
                        {
                            using (var cmd = cn.CreateCommand())
                            {
                                cmd.CommandText = "DELETE FROM FC_SII_ENVIO WHERE EMPRESA_ID=? AND FACTURA_ID=?";
                                cmd.Parameters.Add(AccessDb.P("@p1", empresaId));
                                cmd.Parameters.Add(AccessDb.P("@p2", facturaId));
                                cmd.ExecuteNonQuery();
                            }
                            using (var cmd = cn.CreateCommand())
                            {
                                cmd.CommandText = "DELETE FROM FC_TBAI_ENVIO WHERE EMPRESA_ID=? AND FACTURA_ID=?";
                                cmd.Parameters.Add(AccessDb.P("@p1", empresaId));
                                cmd.Parameters.Add(AccessDb.P("@p2", facturaId));
                                cmd.ExecuteNonQuery();
                            }
                        }
                    }
                    catch { }

                    // restaurar flags
                    try
                    {
                        var back = cfgSvc.GetOrCreate(empresaId);
                        if (oldSii.HasValue) back.SiiActivo = oldSii.Value;
                        if (oldTbai.HasValue) back.TbaiActivo = oldTbai.Value;
                        cfgSvc.Save(back);
                    }
                    catch { }
                }

                return new QaResult { Circuito = circuito, Ok = true, Mensaje = "PASS", Ref1 = facturaId, Ref2 = siiRow };
            }
            catch (Exception ex)
            {
                // restaurar flags si hemos tocado
                try
                {
                    int empresaId = LEGYAS.Core.EmpresaScope.EmpresaIdSafe;
                    var cfgSvc = new FiscalConfigService();
                    var back = cfgSvc.GetOrCreate(empresaId);
                    if (oldSii.HasValue) back.SiiActivo = oldSii.Value;
                    if (oldTbai.HasValue) back.TbaiActivo = oldTbai.Value;
                    cfgSvc.Save(back);
                }
                catch { }

                return new QaResult { Circuito = circuito, Ok = false, Mensaje = ex.Message, Ref1 = facturaId, Ref2 = siiRow };
            }
        }

        private static string GetEstado(System.Data.OleDb.OleDbConnection cn, string table, long id)
        {
            using (var cmd = cn.CreateCommand())
            {
                cmd.CommandText = "SELECT ESTADO FROM " + table + " WHERE ID=?";
                cmd.Parameters.Add(AccessDb.P("@p1", id));
                var o = cmd.ExecuteScalar();
                return Convert.ToString(o ?? "") ?? "";
            }
        }

        
        private static DataTable BuildLineasDt(Factura f)
        {
            var dt = new DataTable();
            dt.Columns.Add("Orden", typeof(int));
            dt.Columns.Add("ArticuloId", typeof(long));
            dt.Columns.Add("Concepto", typeof(string));
            dt.Columns.Add("Cantidad", typeof(decimal));
            dt.Columns.Add("Precio", typeof(decimal));
            dt.Columns.Add("DtoPct", typeof(decimal));
            dt.Columns.Add("IvaPct", typeof(decimal));

            if (f?.Lineas != null)
            {
                foreach (var ln in f.Lineas)
                {
                    dt.Rows.Add(
                        ln.Orden,
                        ln.ArticuloId,
                        ln.Concepto ?? "",
                        ln.Cantidad,
                        ln.Precio,   // PrecioUnitario es alias
                        ln.DtoPct,
                        ln.IvaPct
                    );
                }
            }

            return dt;
        }


// ==========================
        // Helpers (Factura/Recibo/Contabilidad) - existentes en el QA inicial
        // ==========================
        private static long FindReciboByFacturaId(AccessDb db, long facturaId)
        {
            var o = db.ExecuteScalar("SELECT TOP 1 Id FROM REC_Recibos WHERE FacturaId=? ORDER BY Id DESC", AccessDb.P("@p1", facturaId));
            if (o == null || o == DBNull.Value) return 0;
            return Convert.ToInt64(o);
        }

        private static long GetPreAsientoIdFromRecibo(AccessDb db, long reciboId)
        {
            try
            {
                var o = db.ExecuteScalar("SELECT PreAsientoId FROM REC_Recibos WHERE Id=?", AccessDb.P("@p1", reciboId));
                if (o == null || o == DBNull.Value) return 0;
                return Convert.ToInt64(o);
            }
            catch { return 0; }
        }

        private static void TryMarkFacturaAnulada(long facturaId)
        {
try
            {
                using (var db = DbSession.OpenDb())
                {
                    db.ExecuteNonQuery("UPDATE FAC_Facturas SET Estado='ANULADA' WHERE Id=?", AccessDb.P("@p1", facturaId));
                }
            }
            catch { }
        }

        private static void TryMarkReciboAnulado(long reciboId)
        {
            try
            {
                using (var db = DbSession.OpenDb())
                {
                    db.ExecuteNonQuery("UPDATE REC_Recibos SET Estado='ANULADO' WHERE Id=?", AccessDb.P("@p1", reciboId));
                }
            }
            catch { }
        }

        private static void InvokeCobrarRecibo(AccessDb db, int empresaId, long reciboId, DateTime fecha, string nota)
        {
            // Intentamos llamar a RecibosService.CobrarRecibo con firmas variables (compat VBSIR/LEGYAS).
            // Prioridad:
            //  1) CobrarRecibo(int empresaId, long reciboId, DateTime fecha, string nota/obs)
            //  2) CobrarRecibo(int empresaId, long reciboId, DateTime fecha)
            //  3) CobrarRecibo(long reciboId, DateTime? fechaCobro)
            //  4) CobrarRecibo(long reciboId)
            var t = typeof(RecibosService);
            var ms = t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(x => x.Name == "CobrarRecibo")
                .ToArray();

            if (ms == null || ms.Length == 0)
                throw new Exception("No se encontró RecibosService.CobrarRecibo.");

            MethodInfo Pick(Func<MethodInfo, bool> pred) => ms.FirstOrDefault(pred);

            // 1) (int,long,DateTime,string)
            var mi =
                Pick(x =>
                {
                    var ps = x.GetParameters();
                    return ps.Length == 4
                        && ps[0].ParameterType == typeof(int)
                        && ps[1].ParameterType == typeof(long)
                        && ps[2].ParameterType == typeof(DateTime)
                        && ps[3].ParameterType == typeof(string);
                })
                // 2) (int,long,DateTime)
                ?? Pick(x =>
                {
                    var ps = x.GetParameters();
                    return ps.Length == 3
                        && ps[0].ParameterType == typeof(int)
                        && ps[1].ParameterType == typeof(long)
                        && ps[2].ParameterType == typeof(DateTime);
                })
                // 3) (long, DateTime?)
                ?? Pick(x =>
                {
                    var ps = x.GetParameters();
                    return ps.Length == 2
                        && ps[0].ParameterType == typeof(long)
                        && (ps[1].ParameterType == typeof(DateTime?)
                            || (ps[1].ParameterType.IsGenericType &&
                                ps[1].ParameterType.GetGenericTypeDefinition() == typeof(Nullable<>) &&
                                ps[1].ParameterType.GetGenericArguments()[0] == typeof(DateTime)));
                })
                // 3b) (long, DateTime)
                ?? Pick(x =>
                {
                    var ps = x.GetParameters();
                    return ps.Length == 2
                        && ps[0].ParameterType == typeof(long)
                        && ps[1].ParameterType == typeof(DateTime);
                })
                // 4) (long)
                ?? Pick(x =>
                {
                    var ps = x.GetParameters();
                    return ps.Length == 1 && ps[0].ParameterType == typeof(long);
                });

            if (mi == null)
                throw new Exception("No se encontró RecibosService.CobrarRecibo (firma compatible).");

            // ❌ NO using: RecibosService no es IDisposable
            var svc = new RecibosService(db);

            var ps2 = mi.GetParameters();
            var args = new object[ps2.Length];

            for (int i = 0; i < ps2.Length; i++)
            {
                var pt = ps2[i].ParameterType;

                if (pt == typeof(int)) args[i] = empresaId;
                else if (pt == typeof(long)) args[i] = reciboId;
                else if (pt == typeof(DateTime)) args[i] = fecha;
                else if (pt == typeof(DateTime?)) args[i] = (DateTime?)fecha;
                else if (pt == typeof(string)) args[i] = nota ?? "";
                else args[i] = null;
            }

            mi.Invoke(svc, args);
        }


        private static long InvokeContabilizarPreAsiento(int empresaId, long preAsientoId)
        {
            // Circuito real: C_PreAsientos -> CT_ASIENTOS/CT_APUNTES (motor ContabilizacionService)
            string path = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(path))
                throw new Exception("BD principal no configurada (AppDb.ResolveMainDbPath vacío).");

            using (var db = new AccessDb(path))
            {
                var svc = new LEGYAS.Contabilidad.ContabilizacionService(db);
                return svc.ContabilizarPreAsiento(preAsientoId);
            }
        }
    }
}
