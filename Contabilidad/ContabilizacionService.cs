using System;
using System.Data;
using LEGYAS.Data;
using LEGYAS.Taller;

namespace LEGYAS.Contabilidad
{
    public sealed class ContabilizacionService
    {
        // BD de negocio (empresa): C_PreAsientos, C_PreAsientoLineas + orígenes (FAC/REC/T/RC)
        private readonly AccessDb _dbBiz;

        public ContabilizacionService(AccessDb db)
        {
            _dbBiz = db ?? throw new ArgumentNullException(nameof(db));
        }

        public long ContabilizarPreAsiento(long preAsientoId)
        {
            if (preAsientoId <= 0) throw new ArgumentException("PreAsientoId inválido.");

            // Asegurar esquema de integración (BD empresa)
            ContabilidadBootstrap.Ensure(_dbBiz);

            // Asegurar esquema contable (SAMOA.MDB -> CT_*)
            // (idempotente: no rompe si ya existe)
            try { DbHelper.EnsureTablasContabilidad(); } catch { }

            // ✅ trazabilidad garantizada (no “best-effort”)
            TrazabilidadContableBootstrap.Ensure(_dbBiz);

            var pre = _dbBiz.Query(
                "SELECT Id, EmpresaId, Fecha, Origen, OrigenId, Descripcion, ImporteTotal, Estado FROM C_PreAsientos WHERE Id=?",
                AccessDb.P("@p1", preAsientoId));

            if (pre.Rows.Count == 0) throw new InvalidOperationException("No existe el pre-asiento.");

            var r = pre.Rows[0];
            var estado = (Convert.ToString(r["Estado"]) ?? "").Trim().ToUpperInvariant();
            if (estado == "CONTABILIZADO")
                throw new InvalidOperationException("Este pre-asiento ya está contabilizado.");

            DateTime fecha = ToDate(r["Fecha"], DateTime.Today);
            string origen = Convert.ToString(r["Origen"] ?? "") ?? "";
            long? origenId = ToLongNullable(r["OrigenId"]);
            string desc = Convert.ToString(r["Descripcion"] ?? "") ?? "";

            int empresaId = 0;
            try
            {
                if (pre.Columns.Contains("EmpresaId"))
                    empresaId = ToInt(r["EmpresaId"]);
            }
            catch { }

            if (empresaId <= 0)
                empresaId = AppState.EmpresaId > 0 ? AppState.EmpresaId : 0;

            if (empresaId <= 0)
                throw new InvalidOperationException("EmpresaId no disponible para contabilizar el pre-asiento.");

            // Asegura columnas extras (FECHA/DEPARTAMENTO_ID, CONFIRMADO, etc.) en CT_* (SAMOA)
            try { global::LEGYAS.ContabilidadService.Ensure(empresaId); } catch { }

            string usuario = string.IsNullOrWhiteSpace(AppState.UsuarioLogin) ? (AppState.UsuarioNombre ?? "") : AppState.UsuarioLogin;
            if (string.IsNullOrWhiteSpace(usuario)) usuario = Environment.UserName;

            // Líneas (BD empresa)
            var lineas = _dbBiz.Query(
                "SELECT Id, Cuenta, Concepto, Debe, Haber FROM C_PreAsientoLineas WHERE PreAsientoId=? ORDER BY Id",
                AccessDb.P("@p1", preAsientoId));

            if (lineas.Rows.Count == 0)
                throw new InvalidOperationException("El pre-asiento no tiene líneas.");

            // Validación Debe == Haber
            decimal debe = 0m, haber = 0m;
            foreach (DataRow lr in lineas.Rows)
            {
                debe += ToDec(lr["Debe"]);
                haber += ToDec(lr["Haber"]);
            }
            if (Math.Round(debe, 2) != Math.Round(haber, 2))
                throw new InvalidOperationException($"Descuadre: Debe={debe:0.00} Haber={haber:0.00}");

            // ==========================
            // CONTABILIDAD REAL (CT_* en SAMOA.MDB)
            // ==========================
            using (var dbCt = new AccessDb("SAMOA.MDB"))
            {
                // CT_ASIENTO
                long numero = NextNumeroAsientoCt(dbCt, empresaId);
                long asientoId = InsertCtAsiento(dbCt, empresaId, fecha, numero, desc, origen, origenId, usuario);

                // CT_APUNTES
                object facturaIdObj = DBNull.Value;
                try
                {
                    if (!string.IsNullOrWhiteSpace(origen) &&
                        string.Equals(origen, "FACTURACION", StringComparison.OrdinalIgnoreCase))
                    {
                        if (origenId.HasValue && origenId.Value > 0) facturaIdObj = (object)origenId.Value;
                    }
                }
                catch { }

                foreach (DataRow lr in lineas.Rows)
                {
                    string cuenta = Convert.ToString(lr["Cuenta"] ?? "") ?? "";
                    string conceptoLinea = Convert.ToString(lr["Concepto"] ?? "") ?? "";
                    decimal d = ToDec(lr["Debe"]);
                    decimal h = ToDec(lr["Haber"]);

                    string cuentaNombre = TryGetCuentaNombre(dbCt, empresaId, cuenta);

                    try
                {
dbCt.ExecuteNonQuery(
                        "INSERT INTO CT_APUNTES (ASIENTO_ID, EMPRESA_ID, FECHA, DEPARTAMENTO_ID, CUENTA_CODIGO, CUENTA_NOMBRE, DEBE, HABER, CLIENTE_ID, FACTURA_ID, BASE_IMP, TIPO_IVA, CUOTA_IVA) " +
                        "VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?)",
                        AccessDb.P("@p1", asientoId),
                        AccessDb.P("@p2", empresaId),
                        AccessDb.P("@p2b", fecha.Date),
                        AccessDb.P("@p2c", DBNull.Value),
                        AccessDb.P("@p3", (cuenta ?? "").Trim()),
                        AccessDb.P("@p4", string.IsNullOrWhiteSpace(cuentaNombre) ? (conceptoLinea ?? "") : cuentaNombre),
                        AccessDb.P("@p5", d),
                        AccessDb.P("@p6", h),
                        AccessDb.P("@p7", DBNull.Value),
                        AccessDb.P("@p8", facturaIdObj),
                        AccessDb.P("@p9", DBNull.Value),
                        AccessDb.P("@p10", DBNull.Value),
                        AccessDb.P("@p11", DBNull.Value)
                    );
                }
                catch (System.Data.OleDb.OleDbException ex) when (IsTypeMismatch(ex))
                {
                    // Fallback: EMPRESA_ID como texto (SAMOA legacy)
                    dbCt.ExecuteNonQuery(
                        "INSERT INTO CT_APUNTES (ASIENTO_ID, EMPRESA_ID, FECHA, DEPARTAMENTO_ID, CUENTA_CODIGO, CUENTA_NOMBRE, DEBE, HABER, CLIENTE_ID, FACTURA_ID, BASE_IMP, TIPO_IVA, CUOTA_IVA) " +
                        "VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?)",
                        AccessDb.P("@p1", asientoId),
                        AccessDb.P("@p2", empresaId.ToString()),
                        AccessDb.P("@p2b", fecha.Date),
                        AccessDb.P("@p2c", DBNull.Value),
                        AccessDb.P("@p3", (cuenta ?? "").Trim()),
                        AccessDb.P("@p4", string.IsNullOrWhiteSpace(cuentaNombre) ? (conceptoLinea ?? "") : cuentaNombre),
                        AccessDb.P("@p5", d),
                        AccessDb.P("@p6", h),
                        AccessDb.P("@p7", DBNull.Value),
                        AccessDb.P("@p8", facturaIdObj),
                        AccessDb.P("@p9", DBNull.Value),
                        AccessDb.P("@p10", DBNull.Value),
                        AccessDb.P("@p11", DBNull.Value)
                    );
                }
}

                // Marcar pre-asiento (BD empresa)
                _dbBiz.ExecuteNonQuery("UPDATE C_PreAsientos SET Estado='CONTABILIZADO' WHERE Id=?",
                    AccessDb.P("@p1", preAsientoId));

                // ✅ ENLACE FUERTE: origen <- (PreAsientoId, AsientoId) en BD empresa
                TryLinkOrigen(origen, origenId, preAsientoId, asientoId, empresaId);

                return asientoId;
            }
        }

        private void TryLinkOrigen(string origen, long? origenId, long preAsientoId, long asientoId, int empresaId)
        {
            if (string.IsNullOrWhiteSpace(origen) || !origenId.HasValue || origenId.Value <= 0) return;

            var o = origen.Trim();

            try
            {
                if (o.Equals("TALLER", StringComparison.OrdinalIgnoreCase))
                {
                    // Intento directo (más completo que solo Contabilizado)
                    TrySetLong("T_MovimientosTaller", "PreAsientoId", preAsientoId, "Id", origenId.Value);
                    TrySetLong("T_MovimientosTaller", "AsientoId", asientoId, "Id", origenId.Value);
                    TrySetBool("T_MovimientosTaller", "Contabilizado", true, "Id", origenId.Value);

                    // Mantener compatibilidad con repositorio existente
                    try
                    {
                        var movRepo = new TallerMovimientoRepository(_dbBiz);
                        movRepo.MarkContabilizado(origenId.Value);
                    }
                    catch { }
                }
                else if (o.Equals("FACTURACION", StringComparison.OrdinalIgnoreCase))
                {
                    TrySetLong("FAC_Facturas", "PreAsientoId", preAsientoId, "Id", origenId.Value);
                    TrySetLong("FAC_Facturas", "AsientoId", asientoId, "Id", origenId.Value);
                }
                else if (o.Equals("RECIBOS", StringComparison.OrdinalIgnoreCase))
                {
                    TrySetLong("REC_Recibos", "PreAsientoId", preAsientoId, "Id", origenId.Value);
                    TrySetLong("REC_Recibos", "AsientoId", asientoId, "Id", origenId.Value);
                }
                else if (o.Equals("RECAMBIOS", StringComparison.OrdinalIgnoreCase))
                {
                    // Puede ser Documento o Movimiento: intentamos ambos sin romper
                    TrySetLongEmpresa("RC_Documentos", "PreAsientoId", preAsientoId, "Id", origenId.Value, empresaId);
                    TrySetLongEmpresa("RC_Documentos", "AsientoId", asientoId, "Id", origenId.Value, empresaId);

                    TrySetLongEmpresa("RC_Movimientos", "PreAsientoId", preAsientoId, "Id", origenId.Value, empresaId);
                    TrySetLongEmpresa("RC_Movimientos", "AsientoId", asientoId, "Id", origenId.Value, empresaId);
                    TrySetBoolEmpresa("RC_Movimientos", "Contabilizado", true, "Id", origenId.Value, empresaId);
                }
            }
            catch
            {
                // NO bloqueamos: el asiento ya existe.
            }
        }

        private void TrySetLong(string table, string col, long value, string idCol, long id)
        {
            try
            {
                if (!AccessSchema.TableExists(_dbBiz, table)) return;
                if (!AccessSchema.ColumnExists(_dbBiz, table, col)) return;
                _dbBiz.ExecuteNonQuery($"UPDATE {table} SET {col}=? WHERE {idCol}=?",
                    AccessDb.P("@p1", value),
                    AccessDb.P("@p2", id));
            }
            catch { }
        }

        private void TrySetBool(string table, string col, bool value, string idCol, long id)
        {
            try
            {
                if (!AccessSchema.TableExists(_dbBiz, table)) return;
                if (!AccessSchema.ColumnExists(_dbBiz, table, col)) return;
                _dbBiz.ExecuteNonQuery($"UPDATE {table} SET {col}=? WHERE {idCol}=?",
                    AccessDb.P("@p1", value),
                    AccessDb.P("@p2", id));
            }
            catch { }
        }

        private void TrySetLongEmpresa(string table, string col, long value, string idCol, long id, int empresaId)
        {
            try
            {
                if (!AccessSchema.TableExists(_dbBiz, table)) return;
                if (!AccessSchema.ColumnExists(_dbBiz, table, col)) return;

                if (AccessSchema.ColumnExists(_dbBiz, table, "EmpresaId") && empresaId > 0)
                {
                    _dbBiz.ExecuteNonQuery($"UPDATE {table} SET {col}=? WHERE {idCol}=? AND EmpresaId=?",
                        AccessDb.P("@p1", value),
                        AccessDb.P("@p2", id),
                        AccessDb.P("@p3", empresaId));
                }
                else
                {
                    TrySetLong(table, col, value, idCol, id);
                }
            }
            catch { }
        }

        private void TrySetBoolEmpresa(string table, string col, bool value, string idCol, long id, int empresaId)
        {
            try
            {
                if (!AccessSchema.TableExists(_dbBiz, table)) return;
                if (!AccessSchema.ColumnExists(_dbBiz, table, col)) return;

                if (AccessSchema.ColumnExists(_dbBiz, table, "EmpresaId") && empresaId > 0)
                {
                    _dbBiz.ExecuteNonQuery($"UPDATE {table} SET {col}=? WHERE {idCol}=? AND EmpresaId=?",
                        AccessDb.P("@p1", value),
                        AccessDb.P("@p2", id),
                        AccessDb.P("@p3", empresaId));
                }
                else
                {
                    TrySetBool(table, col, value, idCol, id);
                }
            }
            catch { }
        }

        // ==== resto: helpers originales (sin cambios funcionales) ====

        private long InsertCtAsiento(AccessDb dbCt, int empresaId, DateTime fecha, long numero, string concepto, string origenTipo, long? origenId, string usuario)
        {
            try
            {
                dbCt.ExecuteNonQuery(
                    "INSERT INTO CT_ASIENTOS (EMPRESA_ID, FECHA, NUMERO, CONCEPTO, ORIGEN_TIPO, ORIGEN_ID, USUARIO, CREADO_EN, CONFIRMADO, CONFIRMADO_EN) " +
                    "VALUES (?,?,?,?,?,?,?,?,?,?)",
                    AccessDb.P("@p1", empresaId),
                    AccessDb.P("@p2", fecha),
                    AccessDb.P("@p3", numero),
                    AccessDb.P("@p4", concepto ?? ""),
                    AccessDb.P("@p5", (origenTipo ?? "").Trim().ToUpperInvariant()),
                    AccessDb.P("@p6", (object)origenId ?? DBNull.Value),
                    AccessDb.P("@p7", usuario ?? ""),
                    AccessDb.P("@p8", DateTime.Now),
                    AccessDb.P("@p9", false),
                    AccessDb.P("@p10", DBNull.Value)
                );
            }
            catch (System.Data.OleDb.OleDbException ex) when (IsTypeMismatch(ex))
            {
                // Fallback: EMPRESA_ID como texto (SAMOA legacy)
                dbCt.ExecuteNonQuery(
                    "INSERT INTO CT_ASIENTOS (EMPRESA_ID, FECHA, NUMERO, CONCEPTO, ORIGEN_TIPO, ORIGEN_ID, USUARIO, CREADO_EN, CONFIRMADO, CONFIRMADO_EN) " +
                    "VALUES (?,?,?,?,?,?,?,?,?,?)",
                    AccessDb.P("@p1", empresaId.ToString()),
                    AccessDb.P("@p2", fecha),
                    AccessDb.P("@p3", numero),
                    AccessDb.P("@p4", concepto ?? ""),
                    AccessDb.P("@p5", (origenTipo ?? "").Trim().ToUpperInvariant()),
                    AccessDb.P("@p6", (object)origenId ?? DBNull.Value),
                    AccessDb.P("@p7", usuario ?? ""),
                    AccessDb.P("@p8", DateTime.Now),
                    AccessDb.P("@p9", false),
                    AccessDb.P("@p10", DBNull.Value)
                );
            }

            return ToLong(dbCt.ExecuteScalar("SELECT @@IDENTITY"));
        }

        private long NextNumeroAsientoCt(AccessDb dbCt, int empresaId)
        {
            object o;
            try
            {
                o = dbCt.ExecuteScalar("SELECT MAX(NUMERO) FROM CT_ASIENTOS WHERE EMPRESA_ID=?",
                    AccessDb.P("@p1", empresaId));
            }
            catch (System.Data.OleDb.OleDbException ex) when (IsTypeMismatch(ex))
            {
                // Fallback: EMPRESA_ID como texto
                o = dbCt.ExecuteScalar("SELECT MAX(NUMERO) FROM CT_ASIENTOS WHERE CStr(EMPRESA_ID)=?",
                    AccessDb.P("@p1", empresaId.ToString()));
            }

            var n = ToLong(o);
            return n + 1;
        }

        private string TryGetCuentaNombre(AccessDb dbCt, int empresaId, string codigo)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(codigo)) return "";
                var o = dbCt.ExecuteScalar(
                    "SELECT NOMBRE FROM CT_PLAN_CUENTAS WHERE EMPRESA_ID=? AND CODIGO=?",
                    AccessDb.P("@p1", empresaId),
                    AccessDb.P("@p2", codigo.Trim()));
                return Convert.ToString(o) ?? "";
            }
            catch (System.Data.OleDb.OleDbException ex) when (IsTypeMismatch(ex))
            {
                // Fallback: EMPRESA_ID como texto
                try
                {
                    var o = dbCt.ExecuteScalar(
                        "SELECT NOMBRE FROM CT_PLAN_CUENTAS WHERE CStr(EMPRESA_ID)=? AND CODIGO=?",
                        AccessDb.P("@p1", empresaId.ToString()),
                        AccessDb.P("@p2", codigo.Trim()));
                    return Convert.ToString(o) ?? "";
                }
                catch { return ""; }
            }
            catch { return ""; }
        }

        private static bool IsTypeMismatch(Exception ex)
        {
            var msg = (ex?.Message ?? "").ToLowerInvariant();
            return msg.Contains("no coinciden los tipos de datos") || msg.Contains("data type mismatch");
        }


        private static DateTime ToDate(object o, DateTime def)
        {
            try { return (o == null || o == DBNull.Value) ? def : Convert.ToDateTime(o); }
            catch { return def; }
        }

        private static decimal ToDec(object o)
        {
            try { return (o == null || o == DBNull.Value) ? 0m : Convert.ToDecimal(o); }
            catch { return 0m; }
        }

        private static long ToLong(object o)
        {
            try { return (o == null || o == DBNull.Value) ? 0L : Convert.ToInt64(o); }
            catch { return 0L; }
        }

        private static long? ToLongNullable(object o)
        {
            try
            {
                if (o == null || o == DBNull.Value) return null;
                var n = Convert.ToInt64(o);
                return n <= 0 ? (long?)null : n;
            }
            catch { return null; }
        }

        private static int ToInt(object o)
        {
            try { return (o == null || o == DBNull.Value) ? 0 : Convert.ToInt32(o); }
            catch { return 0; }
        }
    }
}
