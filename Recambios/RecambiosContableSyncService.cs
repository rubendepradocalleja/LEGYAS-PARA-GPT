// Archivo: Recambios/RecambiosContableSyncService.cs
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Globalization;
using System.Linq;
using LEGYAS.Data;
using LEGYAS.Config;
using LEGYAS.Contabilidad;
namespace LEGYAS.Recambios
{
    /// <summary>
    /// Cierre de circuito: genera PreAsientos desde movimientos de Recambios (batch).
    /// No depende del punto exacto donde se crean movimientos: ideal para QA funcional.
    /// </summary>
    public static class RecambiosContableSyncService
    {
        public static void Ensure(AccessDb db)
        {
            try
            {
                db.Execute(
                    "CREATE TABLE RC_PreAsientoMap (" +
                    "Id AUTOINCREMENT PRIMARY KEY, " +
                    "EmpresaId LONG, " +
                    "OrigenId LONG, " +
                    "PreAsientoId LONG, " +
                    "Fecha DATETIME, " +
                    "Importe DOUBLE, " +
                    "Info TEXT(255)" +
                    ")");
            }
            catch { }

            try
            {
                db.Execute("CREATE UNIQUE INDEX UX_RC_PreAsientoMap ON RC_PreAsientoMap (EmpresaId, OrigenId)");
            }
            catch { }
        }

        public static DataTable Preview(AccessDb db, int empresaId, DateTime desde, DateTime hasta)
        {
            Ensure(db);

            var movTable = FindMovimientosTable(db);
            if (string.IsNullOrWhiteSpace(movTable))
                return Info("No se encontró tabla de movimientos de recambios.");

            var mov = db.Query($"SELECT * FROM {RecambiosIntrospection.Bracket(movTable)}");

            var idCol = RecambiosIntrospection.FindColumn(mov, "Id", "ID");
            var fechaCol = RecambiosIntrospection.FindColumn(mov, "Fecha", "FECHA", "FechaMov", "FechaMovimiento");
            var tipoCol = RecambiosIntrospection.FindColumn(mov, "Tipo", "TIPO", "TipoMovimiento", "TIPOMOV");
            var impCol = RecambiosIntrospection.FindColumn(mov, "Importe", "IMPORTE", "Total", "TOTAL");
            var cantCol = RecambiosIntrospection.FindColumn(mov, "Cantidad", "CANTIDAD", "Unidades", "UNIDADES");
            var precioCol = RecambiosIntrospection.FindColumn(mov, "Precio", "PRECIO", "Coste", "COSTE", "PrecioUnit", "PRECIOUNIT");

            var outDt = new DataTable();
            outDt.Columns.Add("OrigenId", typeof(long));
            outDt.Columns.Add("Fecha", typeof(DateTime));
            outDt.Columns.Add("Tipo", typeof(string));
            outDt.Columns.Add("Importe", typeof(decimal));
            outDt.Columns.Add("TienePreAsiento", typeof(bool));

            foreach (DataRow r in mov.Rows)
            {
                var f = string.IsNullOrWhiteSpace(fechaCol) ? DateTime.MinValue : ToDate(r[fechaCol]);
                if (f != DateTime.MinValue && (f < desde || f > hasta)) continue;

                var origenId = string.IsNullOrWhiteSpace(idCol) ? 0L : ToLong(r[idCol]);
                if (origenId <= 0) continue;

                var tipo = string.IsNullOrWhiteSpace(tipoCol) ? "RECAMBIOS" : (Convert.ToString(r[tipoCol]) ?? "RECAMBIOS");
                var imp = 0m;

                if (!string.IsNullOrWhiteSpace(impCol))
                    imp = ToDec(r[impCol]);

                if (imp == 0m && !string.IsNullOrWhiteSpace(cantCol) && !string.IsNullOrWhiteSpace(precioCol))
                    imp = ToDec(r[cantCol]) * ToDec(r[precioCol]);

                var existe = ExistsMap(db, empresaId, origenId);

                outDt.Rows.Add(origenId, f == DateTime.MinValue ? (object)DBNull.Value : f, tipo, imp, existe);
            }

            return outDt;
        }

        public static DataTable Generate(AccessDb db, int empresaId, DateTime desde, DateTime hasta, string usuario)
        {
            Ensure(db);
            ContabilidadBootstrap.Ensure(db);

            var psCfg = new ParametrosService(db);
            psCfg.Ensure();

            var preview = Preview(db, empresaId, desde, hasta);
            if (preview.Columns.Contains("INFO")) return preview;

            var preTable = FindPreAsientosTable(db);
            if (string.IsNullOrWhiteSpace(preTable))
                return Info("No se encontró tabla de PreAsientos (C_PreAsientos / CT_PREASIENTOS).");

            // Detectar columnas disponibles para insertar
            var meta = db.Query($"SELECT * FROM {RecambiosIntrospection.Bracket(preTable)} WHERE 1=0");

            var colEmpresa = RecambiosIntrospection.FindColumn(meta, "EmpresaId", "EMPRESAID");
            var colFecha = RecambiosIntrospection.FindColumn(meta, "Fecha", "FECHA", "FechaDoc", "FechaDocumento");
            var colOrigen = RecambiosIntrospection.FindColumn(meta, "Origen", "ORIGEN");
            var colOrigenId = RecambiosIntrospection.FindColumn(meta, "OrigenId", "ORIGENID");
            var colImporte = RecambiosIntrospection.FindColumn(meta, "Importe", "IMPORTE", "Total", "TOTAL");
            var colEstado = RecambiosIntrospection.FindColumn(meta, "Estado", "ESTADO");
            var colDesc = RecambiosIntrospection.FindColumn(meta, "Descripcion", "DESCRIPCION", "Concepto", "CONCEPTO");
            var colUsuario = RecambiosIntrospection.FindColumn(meta, "Usuario", "USUARIO", "User", "USER");

            var inserted = new DataTable();
            inserted.Columns.Add("PreAsientoId", typeof(long));
            inserted.Columns.Add("OrigenId", typeof(long));
            inserted.Columns.Add("Fecha", typeof(DateTime));
            inserted.Columns.Add("Importe", typeof(decimal));
            inserted.Columns.Add("Descripcion", typeof(string));

            foreach (DataRow r in preview.Rows)
            {
                var origenId = ToLong(r["OrigenId"]);
                var tiene = ToBool(r["TienePreAsiento"]);
                if (tiene) continue;

                var f = r["Fecha"] == DBNull.Value ? DateTime.Today : (DateTime)r["Fecha"];
                var imp = ToDec(r["Importe"]);
                var tipo = Convert.ToString(r["Tipo"]) ?? "RECAMBIOS";

                var desc = $"Recambios - {tipo} (mov {origenId})";

                var cols = new List<string>();
                var ps = new List<OleDbParameter>();

                if (!string.IsNullOrWhiteSpace(colEmpresa)) { cols.Add(colEmpresa); ps.Add(AccessDb.P("@p1", empresaId)); }
                if (!string.IsNullOrWhiteSpace(colFecha)) { cols.Add(colFecha); ps.Add(AccessDb.P("@p2", f)); }
                if (!string.IsNullOrWhiteSpace(colOrigen)) { cols.Add(colOrigen); ps.Add(AccessDb.P("@p3", "RECAMBIOS")); }
                if (!string.IsNullOrWhiteSpace(colOrigenId)) { cols.Add(colOrigenId); ps.Add(AccessDb.P("@p4", origenId)); }
                if (!string.IsNullOrWhiteSpace(colImporte)) { cols.Add(colImporte); ps.Add(AccessDb.P("@p5", (double)imp)); }
                if (!string.IsNullOrWhiteSpace(colEstado)) { cols.Add(colEstado); ps.Add(AccessDb.P("@p6", "PENDIENTE")); }
                if (!string.IsNullOrWhiteSpace(colDesc)) { cols.Add(colDesc); ps.Add(AccessDb.P("@p7", desc)); }
                if (!string.IsNullOrWhiteSpace(colUsuario)) { cols.Add(colUsuario); ps.Add(AccessDb.P("@p8", usuario ?? "")); }

                if (cols.Count == 0) continue;

                var colList = string.Join(",", cols.Select(RecambiosIntrospection.Bracket));
                var qList = string.Join(",", cols.Select(_ => "?"));

                db.Execute($"INSERT INTO {RecambiosIntrospection.Bracket(preTable)} ({colList}) VALUES ({qList})", ps.ToArray());

                long preId = 0;
                try
                {
                    var idDt = db.Query("SELECT @@IDENTITY AS NewId");
                    if (idDt.Rows.Count > 0)
                        preId = ToLong(idDt.Rows[0]["NewId"]);
                }
                catch { preId = 0; }

                // 🔗 Cierre de circuito: crear líneas contables del pre-asiento (si el origen es RECAMBIOS)
                try
                {
                    if (preId > 0)
                        InsertLineasRecambios(db, empresaId, psCfg, preId, tipo, imp, desc);
                }
                catch { }

                // map
                db.Execute(
                    "INSERT INTO RC_PreAsientoMap (EmpresaId, OrigenId, PreAsientoId, Fecha, Importe, Info) VALUES (?,?,?,?,?,?)",
                    AccessDb.P("@m1", empresaId),
                    AccessDb.P("@m2", origenId),
                    AccessDb.P("@m3", preId),
                    AccessDb.P("@m4", f),
                    AccessDb.P("@m5", (double)imp),
                    AccessDb.P("@m6", desc)
                );

                inserted.Rows.Add(preId, origenId, f, imp, desc);
            }

            if (inserted.Rows.Count == 0)
                return Info("No hay nada nuevo que generar (todo ya tenía pre-asiento o no hay movimientos en rango).");

            return inserted;
        }

        private static bool ExistsMap(AccessDb db, int empresaId, long origenId)
        {
            try
            {
                var dt = db.Query(
                    "SELECT Id FROM RC_PreAsientoMap WHERE EmpresaId=? AND OrigenId=?",
                    AccessDb.P("@p1", empresaId),
                    AccessDb.P("@p2", origenId));

                return dt.Rows.Count > 0;
            }
            catch { return false; }
        }

        private static string FindMovimientosTable(AccessDb db)
        {
            // Preferencias típicas
            var direct = RecambiosIntrospection.FindFirstExistingTable(db,
                "RC_Movimientos", "R_Movimientos", "RECAMBIOS_MOVIMIENTOS", "MOVIMIENTOS_RECAMBIOS");
            if (!string.IsNullOrWhiteSpace(direct)) return direct;

            var tables = RecambiosIntrospection.GetTableNames(db);

            foreach (var t in tables)
                if (t.IndexOf("MOV", StringComparison.OrdinalIgnoreCase) >= 0 &&
                    t.IndexOf("REC", StringComparison.OrdinalIgnoreCase) >= 0)
                    return t;

            foreach (var t in tables)
                if (t.IndexOf("MOV", StringComparison.OrdinalIgnoreCase) >= 0)
                    return t;

            return null;
        }

        private static string FindPreAsientosTable(AccessDb db)
        {
            var t = RecambiosIntrospection.FindFirstExistingTable(db, "C_PreAsientos", "CT_PREASIENTOS", "C_PREASIENTOS");
            if (!string.IsNullOrWhiteSpace(t)) return t;

            var tables = RecambiosIntrospection.GetTableNames(db);
            foreach (var x in tables)
                if (x.IndexOf("PREAS", StringComparison.OrdinalIgnoreCase) >= 0)
                    return x;

            return null;
        }
        internal static void InsertLineasRecambios(AccessDb db, int empresaId, ParametrosService ps, long preId, string tipo, decimal importeTotal, string desc)
        {
            // Si ya tiene líneas, no tocamos (permite edición manual).
            try
            {
                var o = db.ExecuteScalar("SELECT COUNT(*) FROM C_PreAsientoLineas WHERE PreAsientoId=?", AccessDb.P("@p1", preId));
                if (Convert.ToInt32(o) > 0) return;
            }
            catch { }

            var t = (tipo ?? "").Trim().ToUpperInvariant();
            var conceptoBase = string.IsNullOrWhiteSpace(desc) ? ("Recambios - " + t) : desc;

            // Cuentas (parametrizables desde ParametrosForm)
            var ctaClientes = ps.GetString(empresaId, "CTA_CLIENTES_430", "430000");
            var ctaVentas = ps.GetString(empresaId, "CTA_VENTAS_PIEZAS_700", "700000");
            var ctaIvaRep = ps.GetString(empresaId, "CTA_IVA_REP_477", "477000");

            var ctaProveedores = ps.GetString(empresaId, "CTA_PROVEEDORES_400", "400000");
            var ctaCompras = ps.GetString(empresaId, "CTA_COMPRAS_600", "600000");
            var ctaIvaSop = ps.GetString(empresaId, "CTA_IVA_SOP_472", "472000");

            var ctaExist = ps.GetString(empresaId, "CTA_EXISTENCIAS_300", "300000");
            var ctaVarExist = ps.GetString(empresaId, "CTA_VAR_EXIST_610", "610000");

            var ctaPuente = ps.GetString(empresaId, "CTA_PUENTE_999", "999000");

            var splitIva = ps.GetBool(empresaId, "RC_IMPORTES_INCLUYEN_IVA", false);
            var ivaPct = ps.GetDecimal(empresaId, "RC_IVA_PCT", 21m) / 100m;

            // Clasificación
            var esSalida = t.Contains("SALIDA") || t.Contains("VENTA") || t.Contains("MOSTRADOR");
            var esEntrada = t.Contains("ENTRADA") || t.Contains("COMPRA") || t.Contains("RECEPC");
            var esDevol = t.Contains("DEVOL");
            var esInvent = t.Contains("INVENT") || t.Contains("AJUST");

            // Devoluciones invierten signo
            var sign = esDevol ? -1m : 1m;
            var total = Round2(importeTotal * sign);

            if (total == 0m)
                return;

            if (esInvent)
            {
                // Inventario / ajuste: 300 <-> 610
                if (total >= 0m)
                {
                    InsertLinea(db, preId, ctaExist, "Existencias (ajuste)", total, 0m);
                    InsertLinea(db, preId, ctaVarExist, "Variación existencias", 0m, total);
                }
                else
                {
                    var a = Math.Abs(total);
                    InsertLinea(db, preId, ctaVarExist, "Variación existencias", a, 0m);
                    InsertLinea(db, preId, ctaExist, "Existencias (ajuste)", 0m, a);
                }
                return;
            }

            // Si no es entrada/salida reconocible, lo dejamos en cuenta puente para revisión manual.
            if (!esSalida && !esEntrada)
            {
                var a = Math.Abs(total);
                InsertLinea(db, preId, ctaPuente, $"REVISAR ({t})", a, 0m);
                InsertLinea(db, preId, ctaPuente, $"REVISAR ({t})", 0m, a);
                return;
            }

            // IVA opcional
            decimal baseImp = total;
            decimal iva = 0m;

            if (splitIva && ivaPct > 0m)
            {
                baseImp = Round2(total / (1m + ivaPct));
                iva = Round2(total - baseImp);
            }

            if (esSalida)
            {
                // Venta: 430 Debe / 700 Haber (+477)
                InsertLinea(db, preId, ctaClientes, conceptoBase, total, 0m);
                if (baseImp != 0m) InsertLinea(db, preId, ctaVentas, "Ventas recambios", 0m, baseImp);
                if (iva != 0m) InsertLinea(db, preId, ctaIvaRep, "IVA repercutido", 0m, iva);
                return;
            }

            // Compra: 600 Debe (+472) / 400 Haber
            if (baseImp != 0m) InsertLinea(db, preId, ctaCompras, "Compras recambios", baseImp, 0m);
            if (iva != 0m) InsertLinea(db, preId, ctaIvaSop, "IVA soportado", iva, 0m);
            InsertLinea(db, preId, ctaProveedores, conceptoBase, 0m, total);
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
                AccessDb.P("@l1", preId),
                AccessDb.P("@l2", (cuenta ?? "").Trim()),
                AccessDb.P("@l3", concepto ?? ""),
                AccessDb.P("@l4", debe),
                AccessDb.P("@l5", haber));
        }

        private static decimal Round2(decimal x)
        {
            try { return Math.Round(x, 2, MidpointRounding.AwayFromZero); } catch { return x; }
        }

        private static DataTable Info(string msg)
        {
            var dt = new DataTable();
            dt.Columns.Add("INFO", typeof(string));
            dt.Rows.Add(msg);
            return dt;
        }

        private static decimal ToDec(object v)
        {
            if (v == null || v == DBNull.Value) return 0m;
            var s = Convert.ToString(v) ?? "0";
            decimal n;
            if (decimal.TryParse(s, NumberStyles.Any, CultureInfo.CurrentCulture, out n)) return n;
            if (decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out n)) return n;
            return 0m;
        }

        private static long ToLong(object v)
        {
            if (v == null || v == DBNull.Value) return 0;
            long n;
            return long.TryParse(Convert.ToString(v), out n) ? n : 0;
        }

        private static DateTime ToDate(object v)
        {
            if (v == null || v == DBNull.Value) return DateTime.MinValue;
            if (v is DateTime dt) return dt;
            DateTime x;
            return DateTime.TryParse(Convert.ToString(v), out x) ? x : DateTime.MinValue;
        }

        private static bool ToBool(object v)
        {
            try
            {
                if (v == null || v == DBNull.Value) return false;
                if (v is bool b) return b;
                var s = (Convert.ToString(v) ?? "").Trim();
                return s == "1" || s == "-1" || s.Equals("true", StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }
    }
}
