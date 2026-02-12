// REEMPLAZAR ENTERO: Recibos/RecibosService.cs
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using LEGYAS.Config;
using LEGYAS.Contabilidad;
using LEGYAS.Data;
using LEGYAS.Facturacion;

namespace LEGYAS.Recibos
{
    public sealed class RecibosService
    {
        private readonly AccessDb _db;
        public RecibosService(AccessDb db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            FacturacionBootstrap.Ensure(_db);
            RecibosBootstrap.Ensure(_db);
        }

        // =========================================================
        // FACTURA -> RECIBOS (1..N plazos) (NO DUPLICAR)
        // =========================================================

        public long CreateFromFactura(int empresaId, long facturaId)
        {
            if (facturaId <= 0) return 0;

            var fac = new FacturasService(_db);
            var cab = fac.LoadFactura(facturaId);
            if (cab.Rows.Count == 0) throw new InvalidOperationException("Factura no existe.");

            var r0 = cab.Rows[0];

            var cliente = SafeStr(r0, "Cliente");
            var total = SafeDec(r0, "Total");
            var fecha = SafeDate(r0, "Fecha", DateTime.Today);

            if (total == 0m) return 0;

            var ps = new ParametrosService(_db);
            ps.Ensure();

            var dias = ps.GetInt(empresaId, "RECIBO_VENCIMIENTO_DIAS", 30);
            var serie = ps.GetString(empresaId, "SERIE_RECIBO_DEF", "R");
            var domic = ps.GetBool(empresaId, "RECIBO_DOMICILIADO_DEF", true);
            var bancoTxt = ps.GetString(empresaId, "RECIBO_BANCO_DEF", "");

            var fVto = fecha.AddDays(dias);

            // Concepto (plantilla)
            var csvc = new RecibosConceptosService(_db);
            csvc.EnsureDefaults(empresaId);

            var facSerie = SafeStr(r0, "Serie");
            var facNumero = SafeLong(r0, "Numero");

            var codConcepto = csvc.GetCodigoDefault(empresaId);
            var concepto = csvc.RenderConcepto(
                empresaId,
                codConcepto,
                serie,
                0,
                cliente,
                facturaId,
                facSerie,
                facNumero,
                1,
                1,
                total,
                fecha,
                fVto);

            _db.ExecuteNonQuery(
                "INSERT INTO REC_Recibos (EmpresaId, FechaEmision, FechaVencimiento, Serie, Numero, Cliente, FacturaId, Importe, Estado, Banco, Concepto, Domiciliado, Archivado, CreatedAt) " +
                "VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?)",
                AccessDb.P("@p1", empresaId),
                AccessDb.P("@p2", fecha),
                AccessDb.P("@p3", fVto),
                AccessDb.P("@p4", serie),
                AccessDb.P("@p5", 0L),
                AccessDb.P("@p6", cliente),
                AccessDb.P("@p7", facturaId),
                AccessDb.P("@p8", (double)total),
                AccessDb.P("@p9", "PENDIENTE"),
                AccessDb.P("@p10", bancoTxt ?? ""),
                AccessDb.P("@p11", concepto),
                AccessDb.P("@p12", domic),
                AccessDb.P("@p13", false),
                AccessDb.P("@p14", DateTime.Now)
            );

            var id = LastIdentity();

            try { AutoAsignarBancoMandato(empresaId, id, cliente); } catch { }

            // (opcional) si existe parámetro BancoId por defecto, lo aplicamos
            try
            {
                var bancoIdDef = ps.GetInt(empresaId, "RECIBO_BANCO_ID_DEF", 0);
                if (bancoIdDef > 0)
                    SetBanco(id, bancoIdDef);
            }
            catch { }

            return id;
        }

        /// <summary>
        /// Crea un plan de recibos desde una factura (1..N plazos) si no existen ya recibos para esa factura.
        /// Parametrizable con:
        /// - RECIBO_PLAZOS_DEF (int, default 1)
        /// - RECIBO_VENCIMIENTO_DIAS (int, default 30) -> primer vencimiento
        /// - RECIBO_PLAZOS_INTERVALO_DIAS (int, default 30) -> entre plazos
        /// - SERIE_RECIBO_DEF (string, default "R")
        /// - RECIBO_CONCEPTO_COD (string, default "FAC")
        /// </summary>
        public int EnsureRecibosPlanDesdeFactura(int empresaId, long facturaId, bool emitirRecibos = false)
        {
            if (facturaId <= 0) return 0;

            // si ya hay recibos para esa factura, no duplicamos
            try
            {
                var o = _db.ExecuteScalar(
                    "SELECT COUNT(*) FROM REC_Recibos WHERE EmpresaId=? AND FacturaId=?",
                    AccessDb.P("@p1", empresaId),
                    AccessDb.P("@p2", facturaId));

                if (int.TryParse(Convert.ToString(o), out var n0) && n0 > 0)
                    return 0;
            }
            catch { }

            var fac = new FacturasService(_db);
            var cab = fac.LoadFactura(facturaId);
            if (cab.Rows.Count == 0) return 0;

            var r0 = cab.Rows[0];
            var cliente = SafeStr(r0, "Cliente");
            var total = SafeDec(r0, "Total");
            var fecha = SafeDate(r0, "Fecha", DateTime.Today);

            if (total == 0m) return 0;

            var facSerie = SafeStr(r0, "Serie");
            var facNumero = SafeLong(r0, "Numero");

            var ps = new ParametrosService(_db);
            ps.Ensure();

            var plazos = ps.GetInt(empresaId, "RECIBO_PLAZOS_DEF", 1);
            if (plazos < 1) plazos = 1;
            if (plazos > 36) plazos = 36;

            var diasPrimerVto = ps.GetInt(empresaId, "RECIBO_VENCIMIENTO_DIAS", 30);
            var intervalo = ps.GetInt(empresaId, "RECIBO_PLAZOS_INTERVALO_DIAS", 30);

            var serie = ps.GetString(empresaId, "SERIE_RECIBO_DEF", "R");
            var domic = ps.GetBool(empresaId, "RECIBO_DOMICILIADO_DEF", true);
            var bancoTxt = ps.GetString(empresaId, "RECIBO_BANCO_DEF", "");

            // Conceptos
            var csvc = new RecibosConceptosService(_db);
            csvc.EnsureDefaults(empresaId);
            var codConcepto = csvc.GetCodigoDefault(empresaId);

            decimal basePlazo = Math.Round(total / plazos, 2, MidpointRounding.AwayFromZero);
            decimal acum = 0m;

            int created = 0;

            for (int i = 1; i <= plazos; i++)
            {
                decimal imp = (i == plazos) ? (total - acum) : basePlazo;
                imp = Math.Round(imp, 2, MidpointRounding.AwayFromZero);
                acum += imp;

                var fVto = fecha.AddDays(diasPrimerVto + (i - 1) * intervalo);

                var concepto = csvc.RenderConcepto(
                    empresaId,
                    codConcepto,
                    serie,
                    0,
                    cliente,
                    facturaId,
                    facSerie,
                    facNumero,
                    i,
                    plazos,
                    imp,
                    fecha,
                    fVto);

                _db.ExecuteNonQuery(
                    "INSERT INTO REC_Recibos (EmpresaId, FechaEmision, FechaVencimiento, Serie, Numero, Cliente, FacturaId, Importe, Estado, Banco, Concepto, Domiciliado, Archivado, CreatedAt) " +
                    "VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?)",
                    AccessDb.P("@p1", empresaId),
                    AccessDb.P("@p2", fecha),
                    AccessDb.P("@p3", fVto),
                    AccessDb.P("@p4", serie),
                    AccessDb.P("@p5", 0L),
                    AccessDb.P("@p6", cliente),
                    AccessDb.P("@p7", facturaId),
                    AccessDb.P("@p8", (double)imp),
                    AccessDb.P("@p9", "PENDIENTE"),
                    AccessDb.P("@p10", bancoTxt ?? ""),
                    AccessDb.P("@p11", concepto),
                    AccessDb.P("@p12", domic),
                    AccessDb.P("@p13", false),
                    AccessDb.P("@p14", DateTime.Now)
                );

                var id = LastIdentity();
                created++;
                try { AutoAsignarBancoMandato(empresaId, id, cliente); } catch { }

                if (emitirRecibos && id > 0)
                {
                    try { Emitir(empresaId, id); } catch { }
                }
            }

            return created;
        }

        // =========================================================
        // EMISIÓN / NUMERACIÓN
        // =========================================================

        public void Emitir(int empresaId, long reciboId)
        {
            var dt = _db.Query("SELECT * FROM REC_Recibos WHERE Id=?", AccessDb.P("@p1", reciboId));
            if (dt.Rows.Count == 0) throw new InvalidOperationException("Recibo no existe.");

            var r0 = dt.Rows[0];
            var estado = Convert.ToString(r0["Estado"]) ?? "";
            if (estado == "EMITIDO" || estado == "COBRADO" || estado == "ANULADO") return;

            var serie = Convert.ToString(r0["Serie"]) ?? "R";
            long numero = (r0["Numero"] == DBNull.Value) ? 0 : Convert.ToInt64(r0["Numero"]);

            if (numero <= 0)
            {
                var m = _db.Query(
                    "SELECT MAX(Numero) AS MaxNum FROM REC_Recibos WHERE EmpresaId=? AND Serie=?",
                    AccessDb.P("@e", empresaId),
                    AccessDb.P("@s", serie)
                );

                long max = 0;
                if (m.Rows.Count > 0 && m.Rows[0]["MaxNum"] != DBNull.Value)
                    max = Convert.ToInt64(m.Rows[0]["MaxNum"]);
                numero = max + 1;

                _db.ExecuteNonQuery("UPDATE REC_Recibos SET Numero=? WHERE Id=?",
                    AccessDb.P("@p1", numero),
                    AccessDb.P("@p2", reciboId));
            }

            _db.ExecuteNonQuery("UPDATE REC_Recibos SET Estado='EMITIDO' WHERE Id=?",
                AccessDb.P("@p1", reciboId));

            TryInsertMov(reciboId, "EMITIDO", "Emisión");
        }

        // =========================================================
        // LISTADOS / CARTERA
        // =========================================================

        public DataTable List(int empresaId)
        {
            return _db.Query("SELECT * FROM REC_Recibos WHERE EmpresaId=? ORDER BY FechaVencimiento DESC, Id DESC",
                AccessDb.P("@p1", empresaId));
        }

        // =========================================================
        // BANCO / ESTADOS
        // =========================================================

        public void SetBanco(long reciboId, long bancoId)
        {
            if (reciboId <= 0) return;

            // también rellenamos el campo "Banco" texto para compatibilidad (y para que se vea)
            string nombreBanco = "";
            try
            {
                var dt = _db.Query("SELECT TOP 1 Nombre FROM B_Bancos WHERE Id=?", AccessDb.P("@p1", bancoId));
                if (dt.Rows.Count > 0 && dt.Rows[0]["Nombre"] != DBNull.Value)
                    nombreBanco = Convert.ToString(dt.Rows[0]["Nombre"]) ?? "";
            }
            catch { nombreBanco = ""; }

            try
            {
                _db.ExecuteNonQuery("UPDATE REC_Recibos SET BancoId=?, Banco=? WHERE Id=?",
                    AccessDb.P("@p1", bancoId),
                    AccessDb.P("@p2", nombreBanco),
                    AccessDb.P("@p3", reciboId));
            }
            catch
            {
                // si BancoId no existe (DB muy antigua), al menos guardamos texto
                try
                {
                    _db.ExecuteNonQuery("UPDATE REC_Recibos SET Banco=? WHERE Id=?",
                        AccessDb.P("@p1", nombreBanco),
                        AccessDb.P("@p2", reciboId));
                }
                catch { }
            }
        }

        public void SetBancoBulk(IEnumerable<long> reciboIds, long bancoId)
        {
            if (reciboIds == null) return;
            foreach (var id in reciboIds) SetBanco(id, bancoId);
        }

        public void MarcarPendiente(long reciboId)
        {
            if (reciboId <= 0) return;
            _db.ExecuteNonQuery("UPDATE REC_Recibos SET Estado='PENDIENTE' WHERE Id=?",
                AccessDb.P("@p1", reciboId));
            TryInsertMov(reciboId, "PENDIENTE", "Cambio estado");
        }

        public void MarcarImpagado(long reciboId, DateTime? fechaImpago = null, string motivo = null)
        {
            if (reciboId <= 0) return;

            var fi = (fechaImpago ?? DateTime.Today).Date;

            try
            {
                _db.ExecuteNonQuery(
                    "UPDATE REC_Recibos SET Estado='IMPAGADO', FechaImpago=?, MotivoImpago=? WHERE Id=?",
                    AccessDb.P("@p1", fi),
                    AccessDb.P("@p2", (motivo ?? "").Trim()),
                    AccessDb.P("@p3", reciboId)
                );
            }
            catch
            {
                _db.ExecuteNonQuery("UPDATE REC_Recibos SET Estado='IMPAGADO' WHERE Id=?",
                    AccessDb.P("@p1", reciboId));
            }

            TryInsertMov(reciboId, "IMPAGADO", "Impago");
        }

        public void AnularRecibo(long reciboId)
        {
            if (reciboId <= 0) return;
            _db.ExecuteNonQuery("UPDATE REC_Recibos SET Estado='ANULADO' WHERE Id=?",
                AccessDb.P("@p1", reciboId));
            TryInsertMov(reciboId, "ANULADO", "Cambio estado");
        }
        /// <summary>
        /// Anula recibos asociados a una factura (para mantener coherencia de cartera).
        /// - Por defecto NO toca cobrados ni remesados.
        /// - No duplica: si ya está ANULADO no hace nada.
        /// </summary>
        public int AnularRecibosDeFactura(int empresaId, long facturaId, bool incluirRemesados = false, bool incluirCobrados = false)
        {
            if (empresaId <= 0 || facturaId <= 0) return 0;

            int n = 0;

            DataTable dt;
            try
            {
                dt = _db.Query("SELECT Id, Estado FROM REC_Recibos WHERE EmpresaId=? AND FacturaId=?",
                    AccessDb.P("@p1", empresaId),
                    AccessDb.P("@p2", facturaId));
            }
            catch
            {
                dt = _db.Query("SELECT Id, Estado FROM REC_Recibos WHERE FacturaId=?",
                    AccessDb.P("@p1", facturaId));
            }

            foreach (DataRow r in dt.Rows)
            {
                long id = 0;
                try { if (r["Id"] != DBNull.Value) id = Convert.ToInt64(r["Id"]); } catch { }
                if (id <= 0) continue;

                var est = "";
                try { if (r.Table.Columns.Contains("Estado") && r["Estado"] != DBNull.Value) est = Convert.ToString(r["Estado"]) ?? ""; } catch { }
                est = (est ?? "").Trim().ToUpperInvariant();

                if (est == "ANULADO") continue;
                if (!incluirCobrados && est == "COBRADO") continue;
                if (!incluirRemesados && est == "REMESADO") continue;

                try
                {
                    _db.ExecuteNonQuery("UPDATE REC_Recibos SET Estado='ANULADO' WHERE Id=?",
                        AccessDb.P("@p1", id));
                }
                catch { }

                TryInsertMov(id, "ANULADO", "Anulación por factura #" + facturaId);
                n++;
            }

            return n;
        }


        public void MarcarRemesado(long reciboId, long remesaId, DateTime fechaEnvio)
        {
            if (reciboId <= 0) return;
            try
            {
                _db.ExecuteNonQuery(
                    "UPDATE REC_Recibos SET Estado='REMESADO', RemesaId=?, FechaRemesa=? WHERE Id=?",
                    AccessDb.P("@p1", remesaId),
                    AccessDb.P("@p2", fechaEnvio),
                    AccessDb.P("@p3", reciboId)
                );
            }
            catch
            {
                _db.ExecuteNonQuery("UPDATE REC_Recibos SET RemesaId=?, FechaRemesa=? WHERE Id=?",
                    AccessDb.P("@p1", remesaId),
                    AccessDb.P("@p2", fechaEnvio),
                    AccessDb.P("@p3", reciboId)
                );
            }
            TryInsertMov(reciboId, "REMESADO", "Remesa");
        }

        // =========================================================
        // COBRO (MASIVO) + AJUSTE CONTABLE POR BANCO
        // =========================================================

        public long CobrarRecibo(long reciboId) => CobrarRecibo(reciboId, null);

        /// <summary>
        /// Marca COBRADO, genera pre-asiento de cobro, y si hay BancoId con CuentaContable,
        /// fuerza la cuenta de tesorería del pre-asiento al 572xxx real del banco.
        /// </summary>
        public long CobrarRecibo(long reciboId, DateTime? fechaCobro)
        {
            if (reciboId <= 0) return 0;

            var fc = (fechaCobro ?? DateTime.Today).Date;

            // Leemos info del recibo
            int empresaId = AppState.EmpresaId;
            long bancoId = 0;
            string cuentaTesForzada = "";

            try
            {
                var dt = _db.Query("SELECT * FROM REC_Recibos WHERE Id=?", AccessDb.P("@p1", reciboId));
                if (dt.Rows.Count > 0)
                {
                    var r = dt.Rows[0];
                    try { if (r["EmpresaId"] != DBNull.Value) empresaId = Convert.ToInt32(r["EmpresaId"]); } catch { }
                    try { if (dt.Columns.Contains("BancoId") && r["BancoId"] != DBNull.Value) bancoId = Convert.ToInt64(r["BancoId"]); } catch { }
                    try { if (dt.Columns.Contains("CuentaTesoreria") && r["CuentaTesoreria"] != DBNull.Value) cuentaTesForzada = Convert.ToString(r["CuentaTesoreria"]) ?? ""; } catch { }
                }
            }
            catch { }

            // Estado + fecha cobro (si existe columna)
            try
            {
                _db.ExecuteNonQuery("UPDATE REC_Recibos SET Estado='COBRADO', FechaCobro=? WHERE Id=?",
                    AccessDb.P("@p1", fc),
                    AccessDb.P("@p2", reciboId));
            }
            catch
            {
                _db.ExecuteNonQuery("UPDATE REC_Recibos SET Estado='COBRADO' WHERE Id=?",
                    AccessDb.P("@p1", reciboId));
            }

            TryInsertMov(reciboId, "COBRADO", "Cobro");

            // Genera pre-asiento (lógica existente del circuito)
            long preId = 0;
            try
            {
                preId = IntegracionContableService.EnsurePreAsientoReciboCobrado(_db, empresaId, reciboId);
            }
            catch
            {
                preId = 0;
            }

            if (preId <= 0) return 0;

            // Ajuste fino: si hay banco con cuenta contable (o cuenta forzada), ajustamos la cuenta del DEBE del pre-asiento
            try
            {
                var ps = new ParametrosService(_db);
                ps.Ensure();

                var ctaCaja = ps.GetString(empresaId, "CTA_CAJA_570", "570000");
                var ctaBancoDef = ps.GetString(empresaId, "CTA_BANCO_572", "572000");

                string ctaTes = "";
                if (!string.IsNullOrWhiteSpace(cuentaTesForzada))
                {
                    ctaTes = cuentaTesForzada.Trim();
                }
                else if (bancoId > 0)
                {
                    try
                    {
                        var dtB = _db.Query("SELECT TOP 1 CuentaContable FROM B_Bancos WHERE Id=?", AccessDb.P("@p1", bancoId));
                        if (dtB.Rows.Count > 0 && dtB.Rows[0]["CuentaContable"] != DBNull.Value)
                        {
                            ctaTes = (Convert.ToString(dtB.Rows[0]["CuentaContable"]) ?? "").Trim();
                        }
                    }
                    catch { ctaTes = ""; }
                }

                if (!string.IsNullOrWhiteSpace(ctaTes))
                {
                    // Ajustamos línea DEBE que esté en caja o banco genérico
                    _db.ExecuteNonQuery(
                        "UPDATE C_PreAsientoLineas SET Cuenta=? " +
                        "WHERE PreAsientoId=? AND Debe>0 AND (Cuenta=? OR Cuenta=?)",
                        AccessDb.P("@p1", ctaTes),
                        AccessDb.P("@p2", preId),
                        AccessDb.P("@p3", ctaCaja),
                        AccessDb.P("@p4", ctaBancoDef)
                    );
                }
            }
            catch
            {
                // no bloqueamos por ajuste fino
            }

            return preId;
        }

        /// <summary>
        /// Cobro masivo con opción de contabilizar. Devuelve (cobrados, contabilizados).
        /// </summary>
        public (int cobrados, int contabilizados) CobrarMasivoYContabilizar(IEnumerable<long> reciboIds, long? bancoId, DateTime fechaCobro, bool contabilizar)
        {
            var ids = new List<long>();
            if (reciboIds != null)
            {
                foreach (var x in reciboIds)
                    if (x > 0) ids.Add(x);
            }

            if (ids.Count == 0) return (0, 0);

            int okCobro = 0;
            int okCont = 0;

            var cont = new ContabilizacionService(_db);

            foreach (var id in ids)
            {
                try
                {
                    if (bancoId.HasValue && bancoId.Value > 0) SetBanco(id, bancoId.Value);

                    var preId = CobrarRecibo(id, fechaCobro);
                    if (preId > 0) okCobro++;

                    if (contabilizar && preId > 0)
                    {
                        cont.ContabilizarPreAsiento(preId);
                        okCont++;

                        // Best-effort: reflejar AsientoId en el recibo (si el circuito lo pone en C_PreAsientos)
                        try
                        {
                            var a = _db.Query("SELECT TOP 1 AsientoId FROM C_PreAsientos WHERE Id=?", AccessDb.P("@p1", preId));
                            if (a.Rows.Count > 0 && a.Rows[0]["AsientoId"] != DBNull.Value)
                            {
                                _db.ExecuteNonQuery("UPDATE REC_Recibos SET AsientoId=? WHERE Id=?",
                                    AccessDb.P("@a", Convert.ToInt64(a.Rows[0]["AsientoId"])),
                                    AccessDb.P("@r", id));
                            }
                        }
                        catch { }
                    }
                }
                catch { }
            }

            return (okCobro, okCont);
        }

        public int MarcarImpagadoBulk(IEnumerable<long> reciboIds, DateTime fecha, string motivo)
        {
            int ok = 0;
            if (reciboIds == null) return ok;
            foreach (var id in reciboIds)
            {
                try { MarcarImpagado(id, fecha, motivo); ok++; } catch { }
            }
            return ok;
        }

        public int MarcarRemesadoBulk(IEnumerable<long> reciboIds, long remesaId, DateTime fechaEnvio)
        {
            int ok = 0;
            if (reciboIds == null) return ok;
            foreach (var id in reciboIds)
            {
                try { MarcarRemesado(id, remesaId, fechaEnvio); ok++; } catch { }
            }
            return ok;
        }

        // =========================================================
        // HISTÓRICO (ARCHIVO) - sin duplicar: flag en REC_Recibos
        // =========================================================

        public int ArchivarCobradoHasta(int empresaId, DateTime hastaInclusive)
        {
            try
            {
                return _db.ExecuteNonQuery(
                    "UPDATE REC_Recibos SET Archivado=TRUE, FechaArchivo=? " +
                    "WHERE EmpresaId=? AND (Archivado=FALSE OR Archivado IS NULL) " +
                    "AND UCASE(Nz(Estado,''))='COBRADO' AND FechaCobro IS NOT NULL AND FechaCobro<=?",
                    AccessDb.P("@fa", DateTime.Now),
                    AccessDb.P("@e", empresaId),
                    AccessDb.P("@h", hastaInclusive.Date.AddDays(1).AddSeconds(-1))
                );
            }
            catch { return 0; }
        }

        public int ArchivarAnuladoHasta(int empresaId, DateTime hastaInclusive)
        {
            try
            {
                return _db.ExecuteNonQuery(
                    "UPDATE REC_Recibos SET Archivado=TRUE, FechaArchivo=? " +
                    "WHERE EmpresaId=? AND (Archivado=FALSE OR Archivado IS NULL) " +
                    "AND UCASE(Nz(Estado,''))='ANULADO' AND FechaEmision IS NOT NULL AND FechaEmision<=?",
                    AccessDb.P("@fa", DateTime.Now),
                    AccessDb.P("@e", empresaId),
                    AccessDb.P("@h", hastaInclusive.Date.AddDays(1).AddSeconds(-1))
                );
            }
            catch { return 0; }
        }

        public int Desarchivar(IEnumerable<long> reciboIds)
        {
            int ok = 0;
            if (reciboIds == null) return ok;
            foreach (var id in reciboIds)
            {
                try
                {
                    _db.ExecuteNonQuery("UPDATE REC_Recibos SET Archivado=FALSE WHERE Id=?", AccessDb.P("@p1", id));
                    ok++;
                }
                catch { }
            }
            return ok;
        }

        // =========================================================
        // TryGenerar (compat)
        // =========================================================

        public long TryGenerarDesdeFactura(int empresaId, long facturaId) => TryGenerarDesdeFactura(empresaId, facturaId, false);

        public long TryGenerarDesdeFactura(int empresaId, long facturaId, bool emitirRecibo)
        {
            if (facturaId <= 0) return 0;

            // si existe devolvemos el último
            try
            {
                var ex = _db.Query(
                    "SELECT TOP 1 Id FROM REC_Recibos WHERE EmpresaId=? AND FacturaId=? ORDER BY Id DESC",
                    AccessDb.P("@e", empresaId),
                    AccessDb.P("@f", facturaId)
                );

                if (ex.Rows.Count > 0 && ex.Rows[0]["Id"] != DBNull.Value)
                    return Convert.ToInt64(ex.Rows[0]["Id"]);
            }
            catch { }

            long id = 0;
            try
            {
                id = CreateFromFactura(empresaId, facturaId);
                if (emitirRecibo && id > 0) Emitir(empresaId, id);
            }
            catch { return 0; }

            return id;
        }

        // =========================================================
        // Utils
        // =========================================================

        private void TryInsertMov(long reciboId, string estadoNuevo, string nota)
        {
            try
            {
                var usuario = !string.IsNullOrWhiteSpace(AppState.UsuarioLogin) ? AppState.UsuarioLogin : Environment.UserName;
                _db.ExecuteNonQuery(
                    "INSERT INTO R_MovRecibo (ReciboId, Fecha, EstadoNuevo, Usuario, Nota) VALUES (?,?,?,?,?)",
                    AccessDb.P("@p1", reciboId),
                    AccessDb.P("@p2", DateTime.Now),
                    AccessDb.P("@p3", estadoNuevo),
                    AccessDb.P("@p4", usuario),
                    AccessDb.P("@p5", nota ?? "")
                );
            }
            catch { }
        }

        private long LastIdentity()
        {
            var o = _db.ExecuteScalar("SELECT @@IDENTITY");
            return long.TryParse(Convert.ToString(o), out var n) ? n : 0;
        }

        // --- cierre de circuito Bancos/Mandatos ---
        private void AutoAsignarBancoMandato(int empresaId, long reciboId, string cliente)
        {
            if (empresaId <= 0 || reciboId <= 0) return;
            cliente = (cliente ?? "").Trim();
            if (cliente.Length == 0) return;

            var bsvc = new LEGYAS.Bancos.BancosService(_db);
            var m = bsvc.GetMandatoPreferente(empresaId, cliente);
            if (m == null) return;

            long mandatoId = SafeLong(m["Id"]);
            long bancoId = SafeLong(m["BancoId"]);
            if (mandatoId <= 0 || bancoId <= 0) return;

            // Set MandatoId + BancoId en el recibo
            try
            {
                _db.ExecuteNonQuery(
                    "UPDATE REC_Recibos SET MandatoId=?, BancoId=? WHERE Id=?",
                    AccessDb.P("@p1", mandatoId),
                    AccessDb.P("@p2", bancoId),
                    AccessDb.P("@p3", reciboId)
                );
            }
            catch { }

            // (opcional) campo Banco texto (si tu esquema lo usa)
            try
            {
                var bancoNombre = bsvc.GetBancoNombre(bancoId);
                if (!string.IsNullOrWhiteSpace(bancoNombre))
                {
                    _db.ExecuteNonQuery(
                        "UPDATE REC_Recibos SET Banco=? WHERE Id=?",
                        AccessDb.P("@p1", bancoNombre),
                        AccessDb.P("@p2", reciboId)
                    );
                }
            }
            catch { }
        }

        private static long SafeLong(object v)
        {
            try
            {
                if (v == null || v == DBNull.Value) return 0;
                return long.TryParse(Convert.ToString(v), out var x) ? x : 0;
            }
            catch { return 0; }
        }

        private static string SafeStr(DataRow r, string col)
        {
            try { return r.Table.Columns.Contains(col) && r[col] != DBNull.Value ? (Convert.ToString(r[col]) ?? "") : ""; }
            catch { return ""; }
        }

        private static decimal SafeDec(DataRow r, string col)
        {
            try { return r.Table.Columns.Contains(col) && r[col] != DBNull.Value ? Convert.ToDecimal(r[col], CultureInfo.InvariantCulture) : 0m; }
            catch { return 0m; }
        }

        private static long SafeLong(DataRow r, string col)
        {
            try { return r.Table.Columns.Contains(col) && r[col] != DBNull.Value ? Convert.ToInt64(r[col], CultureInfo.InvariantCulture) : 0L; }
            catch { return 0L; }
        }

        private static DateTime SafeDate(DataRow r, string col, DateTime def)
        {
            try { return r.Table.Columns.Contains(col) && r[col] != DBNull.Value ? Convert.ToDateTime(r[col], CultureInfo.InvariantCulture) : def; }
            catch { return def; }
        }
    }
}
