// Archivo: Contabilidad/IntegracionContableService.cs
using System;
using System.Data;
using LEGYAS.Config;
using LEGYAS.Data;
using LEGYAS.Facturacion;
using LEGYAS.Recambios;

namespace LEGYAS.Contabilidad
{
    /// <summary>
    /// Motor de Integración Contable (circuito VBSIR completo):
    /// - Genera PreAsientos (cabecera + líneas) desde módulos operativos.
    /// - Enlaza PreAsientoId / AsientoId con el origen.
    ///
    /// Orígenes soportados:
    /// - FACTURACION  (FAC_Facturas EMITIDA)
    /// - TALLER       (T_MovimientosTaller facturada / pendiente)
    /// - RECAMBIOS    (RC_Movimientos mediante RecambiosContableSyncService)
    /// - RECIBOS      (REC_Recibos Estado='COBRADO')
    /// </summary>
    public static class IntegracionContableService
    {
        public static int GeneratePeriodo(AccessDb db, int empresaId, DateTime desde, DateTime hasta, string origenFiltro = null)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            if (empresaId <= 0) throw new InvalidOperationException("EmpresaId inválida.");

            ContabilidadBootstrap.Ensure(db);
            FacturacionBootstrap.Ensure(db);
            IntegracionContableBootstrap.EnsureDefaults(db, empresaId);
            TrazabilidadContableBootstrap.Ensure(db);


            var ps = new ParametrosService(db);
            ps.Ensure();

            try { DbHelper.EnsureTablasContabilidad(); } catch { }

            int created = 0;

            var o = (origenFiltro ?? "").Trim();
            var all = string.IsNullOrWhiteSpace(o) || o.Equals("(Todos)", StringComparison.OrdinalIgnoreCase) || o.Equals("TODOS", StringComparison.OrdinalIgnoreCase);

            if (all || o.Equals("FACTURACION", StringComparison.OrdinalIgnoreCase) || o.Equals("FACTURACIÓN", StringComparison.OrdinalIgnoreCase))
                created += GenerateFacturas(db, empresaId, desde, hasta);

            if (all || o.Equals("TALLER", StringComparison.OrdinalIgnoreCase))
                created += GenerateTaller(db, empresaId, desde, hasta);

            if (all || o.Equals("RECAMBIOS", StringComparison.OrdinalIgnoreCase))
                created += GenerateRecambios(db, empresaId, desde, hasta);

            if (all || o.Equals("RECIBOS", StringComparison.OrdinalIgnoreCase))
                created += GenerateRecibos(db, empresaId, desde, hasta);

            return created;
        }

        public static long EnsurePreAsientoFactura(AccessDb db, int empresaId, long facturaId)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            if (empresaId <= 0) throw new InvalidOperationException("EmpresaId inválida.");
            if (facturaId <= 0) return 0;

            ContabilidadBootstrap.Ensure(db);
            FacturacionBootstrap.Ensure(db);
            IntegracionContableBootstrap.EnsureDefaults(db, empresaId);

            var ps = new ParametrosService(db);
            ps.Ensure();

            try
            {
                var o = db.ExecuteScalar("SELECT PreAsientoId FROM FAC_Facturas WHERE Id=?", AccessDb.P("@p1", facturaId));
                var existing = ToLong(o);
                if (existing > 0) return existing;
            }
            catch { }

            var cab = db.Query("SELECT * FROM FAC_Facturas WHERE Id=?", AccessDb.P("@p1", facturaId));
            if (cab.Rows.Count == 0) return 0;

            var r = cab.Rows[0];
            var estado = GetStr(r, "Estado");
            if (!estado.Equals("EMITIDA", StringComparison.OrdinalIgnoreCase))
                return 0;

            var fecha = GetDate(r, "Fecha", DateTime.Today);
            var serie = GetStr(r, "Serie");
            var numero = GetLong(r, "Numero");
            var cliente = GetStr(r, "Cliente");
            var baseImp = GetDec(r, "Base");
            var iva = GetDec(r, "Iva");
            var total = GetDec(r, "Total");

            var ctaClientes = ps.GetString(empresaId, "CTA_CLIENTES_430", "430000");
            var ctaVentas = ps.GetString(empresaId, "CTA_VENTAS_PIEZAS_700", "700000");
            var ctaIvaRep = ps.GetString(empresaId, "CTA_IVA_REP_477", "477000");

            var desc = $"Factura {serie}-{numero} {cliente}".Trim();
            var preId = EnsurePreAsiento(db, empresaId, fecha, "FACTURACION", facturaId, desc, total);

            if (!HasLineas(db, preId))
            {
                InsertLinea(db, preId, ctaClientes, "Cliente", total, 0m);
                if (baseImp != 0m) InsertLinea(db, preId, ctaVentas, "Ventas", 0m, baseImp);
                if (iva != 0m) InsertLinea(db, preId, ctaIvaRep, "IVA repercutido", 0m, iva);
            }

            try
            {
                db.ExecuteNonQuery("UPDATE FAC_Facturas SET PreAsientoId=? WHERE Id=?",
                    AccessDb.P("@p1", preId),
                    AccessDb.P("@p2", facturaId));
            }
            catch { }

            return preId;
        }

        public static long EnsurePreAsientoReciboCobrado(AccessDb db, int empresaId, long reciboId)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            if (empresaId <= 0) throw new InvalidOperationException("EmpresaId inválida.");
            if (reciboId <= 0) return 0;

            ContabilidadBootstrap.Ensure(db);
            FacturacionBootstrap.Ensure(db);
            IntegracionContableBootstrap.EnsureDefaults(db, empresaId);

            var ps = new ParametrosService(db);
            ps.Ensure();

            try
            {
                var o = db.ExecuteScalar("SELECT PreAsientoId FROM REC_Recibos WHERE Id=?", AccessDb.P("@p1", reciboId));
                var existing = ToLong(o);
                if (existing > 0) return existing;
            }
            catch { }

            var dt = db.Query("SELECT * FROM REC_Recibos WHERE Id=?", AccessDb.P("@p1", reciboId));
            if (dt.Rows.Count == 0) return 0;

            var r = dt.Rows[0];
            var estado = GetStr(r, "Estado");
            if (!estado.Equals("COBRADO", StringComparison.OrdinalIgnoreCase))
                return 0;

            var fecha = GetDate(r, "FechaEmision", DateTime.Today);
            var total = GetDec(r, "Importe");
            var cliente = GetStr(r, "Cliente");
            var banco = GetStr(r, "Banco");
            var dom = GetBool(r, "Domiciliado");

            var ctaClientes = ps.GetString(empresaId, "CTA_CLIENTES_430", "430000");
            var ctaCaja = ps.GetString(empresaId, "CTA_CAJA_570", "570000");
            var ctaBanco = ps.GetString(empresaId, "CTA_BANCO_572", "572000");

            var cuentaTes = (!string.IsNullOrWhiteSpace(banco) || dom) ? ctaBanco : ctaCaja;

            var desc = $"Cobro recibo {reciboId} {cliente}".Trim();
            var preId = EnsurePreAsiento(db, empresaId, fecha, "RECIBOS", reciboId, desc, total);

            if (!HasLineas(db, preId))
            {
                InsertLinea(db, preId, cuentaTes, "Tesorería", total, 0m);
                InsertLinea(db, preId, ctaClientes, "Cliente", 0m, total);
            }

            try
            {
                db.ExecuteNonQuery("UPDATE REC_Recibos SET PreAsientoId=? WHERE Id=?",
                    AccessDb.P("@p1", preId),
                    AccessDb.P("@p2", reciboId));
            }
            catch { }

            return preId;
        }

        private static int GenerateFacturas(AccessDb db, int empresaId, DateTime desde, DateTime hasta)
        {
            int n = 0;

            var dt = db.Query(
                "SELECT Id FROM FAC_Facturas " +
                "WHERE EmpresaId=? AND Estado='EMITIDA' AND Fecha>=? AND Fecha<=? " +
                "AND (PreAsientoId Is Null OR PreAsientoId=0) " +
                "ORDER BY Fecha, Serie, Numero",
                AccessDb.P("@p1", empresaId),
                AccessDb.P("@p2", desde),
                AccessDb.P("@p3", hasta));

            foreach (DataRow r in dt.Rows)
            {
                var id = ToLong(r["Id"]);
                if (id <= 0) continue;

                var pre = EnsurePreAsientoFactura(db, empresaId, id);
                if (pre > 0) n++;
            }

            return n;
        }

        private static int GenerateRecibos(AccessDb db, int empresaId, DateTime desde, DateTime hasta)
        {
            int n = 0;

            var dt = db.Query(
                "SELECT Id FROM REC_Recibos " +
                "WHERE EmpresaId=? AND FechaEmision>=? AND FechaEmision<=? " +
                "AND UCASE(Estado)='COBRADO' " +
                "AND (PreAsientoId Is Null OR PreAsientoId=0) " +
                "ORDER BY FechaEmision, Serie, Numero",
                AccessDb.P("@p1", empresaId),
                AccessDb.P("@p2", desde),
                AccessDb.P("@p3", hasta));

            foreach (DataRow r in dt.Rows)
            {
                var id = ToLong(r["Id"]);
                if (id <= 0) continue;

                var pre = EnsurePreAsientoReciboCobrado(db, empresaId, id);
                if (pre > 0) n++;
            }

            return n;
        }

        private static int GenerateTaller(AccessDb db, int empresaId, DateTime desde, DateTime hasta)
        {
            int n = 0;

            try { Taller.TallerBootstrap.Ensure(db); } catch { }

            var all = db.Query("SELECT * FROM T_MovimientosTaller");

            var ps = new ParametrosService(db);
            ps.Ensure();

            var ctaClientes = ps.GetString(empresaId, "CTA_CLIENTES_430", "430000");
            var ctaMo = ps.GetString(empresaId, "CTA_VENTAS_MO_705", "705000");
            var ctaPz = ps.GetString(empresaId, "CTA_VENTAS_PIEZAS_700", "700000");

            foreach (DataRow r in all.Rows)
            {
                var fecha = GetDateAny(r, new[] { "Fecha", "FECHA", "FechaMov", "FechaMovimiento" }, DateTime.MinValue);
                if (fecha != DateTime.MinValue && (fecha < desde || fecha > hasta)) continue;

                var tipo = GetStrAny(r, new[] { "Tipo", "TIPO" }, "");
                if (tipo.Length > 0 && !tipo.Equals("FACTURADA", StringComparison.OrdinalIgnoreCase))
                    continue;

                var contab = GetBoolAny(r, new[] { "Contabilizado" }, false);
                if (contab) continue;

                var preIdTmp = GetLongAny(r, new[] { "PreAsientoId" }, 0);
                if (preIdTmp > 0) continue;

                var id = GetLongAny(r, new[] { "Id", "ID" }, 0);
                if (id <= 0) continue;

                var mo = GetDecAny(r, new[] { "ImporteMO", "ImporteMo" }, 0m);
                var pz = GetDecAny(r, new[] { "ImportePiezas" }, 0m);
                var total = GetDecAny(r, new[] { "ImporteTotal", "Importe" }, mo + pz);
                if (total == 0m) continue;

                var ordenNum = GetLongAny(r, new[] { "OrdenNumero", "OrdenNum" }, 0);
                var desc = (ordenNum > 0) ? $"Taller OR {ordenNum} (mov {id})" : $"Taller (mov {id})";

                var preId = EnsurePreAsiento(db, empresaId, fecha == DateTime.MinValue ? DateTime.Today : fecha, "TALLER", id, desc, total);

                if (!HasLineas(db, preId))
                {
                    InsertLinea(db, preId, ctaClientes, "Cliente", total, 0m);
                    if (mo != 0m) InsertLinea(db, preId, ctaMo, "Ventas MO", 0m, mo);
                    if (pz != 0m) InsertLinea(db, preId, ctaPz, "Ventas piezas", 0m, pz);
                }

                TryUpdate(db, "T_MovimientosTaller", "PreAsientoId", preId, "Id", id);

                n++;
            }

            return n;
        }

        private static int GenerateRecambios(AccessDb db, int empresaId, DateTime desde, DateTime hasta)
        {
            try
            {
                var usuario = !string.IsNullOrWhiteSpace(AppState.UsuarioLogin) ? AppState.UsuarioLogin : Environment.UserName;
                var dt = RecambiosContableSyncService.Generate(db, empresaId, desde, hasta, usuario);
                if (dt != null && dt.Columns.Contains("PreAsientoId"))
                    return dt.Rows.Count;
            }
            catch { }

            return 0;
        }

        private static long EnsurePreAsiento(AccessDb db, int empresaId, DateTime fecha, string origen, long origenId, string desc, decimal total)
        {
            try
            {
                var o = db.ExecuteScalar(
                    "SELECT TOP 1 Id FROM C_PreAsientos WHERE EmpresaId=? AND Origen=? AND OrigenId=?",
                    AccessDb.P("@p1", empresaId),
                    AccessDb.P("@p2", (origen ?? "").Trim().ToUpperInvariant()),
                    AccessDb.P("@p3", origenId));

                var existing = ToLong(o);
                if (existing > 0) return existing;
            }
            catch { }

            db.ExecuteNonQuery(
                "INSERT INTO C_PreAsientos (EmpresaId, Fecha, Origen, OrigenId, Descripcion, ImporteTotal, Estado) VALUES (?,?,?,?,?,?,'PENDIENTE')",
                AccessDb.P("@p1", empresaId),
                AccessDb.P("@p2", fecha),
                AccessDb.P("@p3", (origen ?? "").Trim().ToUpperInvariant()),
                AccessDb.P("@p4", origenId),
                AccessDb.P("@p5", desc ?? ""),
                AccessDb.P("@p6", total));

            return ToLong(db.ExecuteScalar("SELECT @@IDENTITY"));
        }

        private static void InsertLinea(AccessDb db, long preId, string cuenta, string concepto, decimal debe, decimal haber)
        {
            if (debe < 0m || haber < 0m)
            {
                var net = debe - haber;
                if (net >= 0m) { debe = net; haber = 0m; }
                else { debe = 0m; haber = -net; }
            }

            if (debe == 0m && haber == 0m) return;

            db.ExecuteNonQuery(
                "INSERT INTO C_PreAsientoLineas (PreAsientoId, Cuenta, Concepto, Debe, Haber) VALUES (?,?,?,?,?)",
                AccessDb.P("@p1", preId),
                AccessDb.P("@p2", (cuenta ?? "").Trim()),
                AccessDb.P("@p3", concepto ?? ""),
                AccessDb.P("@p4", debe),
                AccessDb.P("@p5", haber));
        }

        private static bool HasLineas(AccessDb db, long preId)
        {
            try
            {
                var o = db.ExecuteScalar("SELECT Count(*) FROM C_PreAsientoLineas WHERE PreAsientoId=?", AccessDb.P("@p1", preId));
                return Convert.ToInt32(o) > 0;
            }
            catch { return false; }
        }

        private static void TryUpdate(AccessDb db, string table, string col, long value, string idCol, long id)
        {
            try { db.ExecuteNonQuery($"UPDATE {table} SET {col}=? WHERE {idCol}=?", AccessDb.P("@p1", value), AccessDb.P("@p2", id)); } catch { }
        }

        // Helpers DataRow
        private static string GetStr(DataRow r, string col)
        {
            try
            {
                if (!r.Table.Columns.Contains(col)) return "";
                var o = r[col];
                return (o == null || o == DBNull.Value) ? "" : (Convert.ToString(o) ?? "");
            }
            catch { return ""; }
        }

        private static string GetStrAny(DataRow r, string[] cols, string def)
        {
            foreach (var c in cols)
            {
                if (r.Table.Columns.Contains(c))
                {
                    var s = Convert.ToString(r[c]) ?? "";
                    if (!string.IsNullOrWhiteSpace(s)) return s.Trim();
                }
            }
            return def;
        }

        private static DateTime GetDate(DataRow r, string col, DateTime def)
        {
            try
            {
                if (!r.Table.Columns.Contains(col)) return def;
                var o = r[col];
                if (o == null || o == DBNull.Value) return def;
                return Convert.ToDateTime(o);
            }
            catch { return def; }
        }

        private static DateTime GetDateAny(DataRow r, string[] cols, DateTime def)
        {
            foreach (var c in cols)
            {
                if (r.Table.Columns.Contains(c))
                {
                    try
                    {
                        var o = r[c];
                        if (o == null || o == DBNull.Value) continue;
                        return Convert.ToDateTime(o);
                    }
                    catch { }
                }
            }
            return def;
        }

        private static long GetLong(DataRow r, string col)
        {
            try
            {
                if (!r.Table.Columns.Contains(col)) return 0;
                return ToLong(r[col]);
            }
            catch { return 0; }
        }

        private static long GetLongAny(DataRow r, string[] cols, long def)
        {
            foreach (var c in cols)
            {
                if (r.Table.Columns.Contains(c))
                {
                    var v = ToLong(r[c]);
                    if (v != 0) return v;
                }
            }
            return def;
        }

        private static decimal GetDec(DataRow r, string col)
        {
            try
            {
                if (!r.Table.Columns.Contains(col)) return 0m;
                return ToDec(r[col]);
            }
            catch { return 0m; }
        }

        private static decimal GetDecAny(DataRow r, string[] cols, decimal def)
        {
            foreach (var c in cols)
            {
                if (r.Table.Columns.Contains(c))
                {
                    var v = ToDec(r[c]);
                    if (v != 0m) return v;
                }
            }
            return def;
        }

        private static bool GetBool(DataRow r, string col)
        {
            try
            {
                if (!r.Table.Columns.Contains(col)) return false;
                var o = r[col];
                if (o == null || o == DBNull.Value) return false;
                if (o is bool b) return b;
                return Convert.ToInt32(o) != 0;
            }
            catch { return false; }
        }

        private static bool GetBoolAny(DataRow r, string[] cols, bool def)
        {
            foreach (var c in cols)
            {
                if (r.Table.Columns.Contains(c))
                {
                    try
                    {
                        var o = r[c];
                        if (o == null || o == DBNull.Value) continue;
                        if (o is bool b) return b;
                        return Convert.ToInt32(o) != 0;
                    }
                    catch { }
                }
            }
            return def;
        }

        private static long ToLong(object o)
        {
            long n;
            long.TryParse(Convert.ToString(o), out n);
            return n;
        }

        private static decimal ToDec(object o)
        {
            if (o == null || o == DBNull.Value) return 0m;
            decimal n;
            return decimal.TryParse(Convert.ToString(o), out n) ? n : 0m;
        }
    }
}
