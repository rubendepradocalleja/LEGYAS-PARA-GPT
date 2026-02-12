using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Text;
using LEGYAS.Config;
using LEGYAS.Data;

namespace LEGYAS.Recibos
{
    public sealed class RecibosRemesasService
    {
        // Keys de configuración (por empresa; fallback global lo gestiona ParametrosService)
        public const string K_SEPA_P_NIF = "SEPA_P_NIF";
        public const string K_SEPA_P_NOMBRE = "SEPA_P_NOMBRE";
        public const string K_SEPA_O_NIF = "SEPA_O_NIF";
        public const string K_SEPA_O_NOMBRE = "SEPA_O_NOMBRE";
        public const string K_SEPA_ORIGEN_IBAN = "SEPA_ORIGEN_IBAN";

        private readonly AccessDb _db;

        public RecibosRemesasService(AccessDb db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
        }

        public void Ensure()
        {
            RecibosBootstrap.Ensure(_db);
            RecibosRemesasBootstrap.Ensure(_db);
        }

        public SepaConfig LoadConfig(int empresaId)
        {
            var ps = new ParametrosService(_db);
            ps.Ensure();

            var cfg = new SepaConfig
            {
                PresentadorNif = ps.GetString(empresaId, K_SEPA_P_NIF, ""),
                PresentadorNombre = ps.GetString(empresaId, K_SEPA_P_NOMBRE, ""),
                OrdenanteNif = ps.GetString(empresaId, K_SEPA_O_NIF, ""),
                OrdenanteNombre = ps.GetString(empresaId, K_SEPA_O_NOMBRE, ""),
                OrigenIban = ps.GetString(empresaId, K_SEPA_ORIGEN_IBAN, "")
            };

            // fallback: si no hay presentador, usa ordenante (comportamiento típico)
            if (string.IsNullOrWhiteSpace(cfg.PresentadorNif)) cfg.PresentadorNif = cfg.OrdenanteNif;
            if (string.IsNullOrWhiteSpace(cfg.PresentadorNombre)) cfg.PresentadorNombre = cfg.OrdenanteNombre;

            return cfg;
        }

        public void SaveConfig(int empresaId, SepaConfig cfg)
        {
            if (cfg == null) throw new ArgumentNullException(nameof(cfg));

            var ps = new ParametrosService(_db);
            ps.Ensure();

            ps.Set(empresaId, K_SEPA_P_NIF, (cfg.PresentadorNif ?? "").Trim());
            ps.Set(empresaId, K_SEPA_P_NOMBRE, (cfg.PresentadorNombre ?? "").Trim());
            ps.Set(empresaId, K_SEPA_O_NIF, (cfg.OrdenanteNif ?? "").Trim());
            ps.Set(empresaId, K_SEPA_O_NOMBRE, (cfg.OrdenanteNombre ?? "").Trim());
            ps.Set(empresaId, K_SEPA_ORIGEN_IBAN, NormalizeIban(cfg.OrigenIban));
        }

        public DataTable ListRemesas(int empresaId, int top = 200)
        {
            Ensure();
            try
            {
                return _db.Query(
                    "SELECT TOP " + top + " " +
                    "Id, FechaCreacion, Desde, Hasta, TotalRecibos, TotalImporte, OrigenIBAN, Usuario, File1914, File1915, File1944 " +
                    "FROM R_Remesas WHERE EmpresaId=? ORDER BY FechaCreacion DESC",
                    AccessDb.P("@p1", empresaId)
                );
            }
            catch
            {
                var dt = new DataTable();
                dt.Columns.Add("Id", typeof(long));
                dt.Columns.Add("FechaCreacion", typeof(DateTime));
                dt.Columns.Add("Desde", typeof(DateTime));
                dt.Columns.Add("Hasta", typeof(DateTime));
                dt.Columns.Add("TotalRecibos", typeof(long));
                dt.Columns.Add("TotalImporte", typeof(decimal));
                dt.Columns.Add("OrigenIBAN", typeof(string));
                dt.Columns.Add("Usuario", typeof(string));
                dt.Columns.Add("File1914", typeof(string));
                dt.Columns.Add("File1915", typeof(string));
                dt.Columns.Add("File1944", typeof(string));
                return dt;
            }
        }

        public RemesaResult GenerarSepaTxt(int empresaId, DateTime desde, DateTime hasta, string outputDir, bool marcarRecibos = true)
        {
            Ensure();

            if (empresaId < 0) empresaId = 0;
            if (string.IsNullOrWhiteSpace(outputDir)) throw new InvalidOperationException("Carpeta de salida vacía.");
            Directory.CreateDirectory(outputDir);

            var cfg = LoadConfig(empresaId);
            ValidateConfig(cfg);

            // Selección de recibos elegibles (no remesados)
            var dt = _db.Query(
                "SELECT Id, EmpresaId, FechaVencimiento, Cliente, Importe, Serie, Numero, Concepto, BancoId, MandatoId, Estado, Domiciliado, RemesaId " +
                "FROM REC_Recibos " +
                "WHERE EmpresaId=? AND Domiciliado=TRUE " +
                "AND FechaVencimiento IS NOT NULL " +
                "AND FechaVencimiento>=? AND FechaVencimiento<=? " +
                "AND (RemesaId IS NULL OR RemesaId=0) " +
                "AND (Estado IS NULL OR Estado <> 'ANULADO') " +
                "ORDER BY FechaVencimiento, Cliente",
                AccessDb.P("@p1", empresaId),
                AccessDb.P("@p2", desde.Date),
                AccessDb.P("@p3", hasta.Date.AddDays(1).AddSeconds(-1))
            );

            if (dt.Rows.Count == 0)
                throw new InvalidOperationException("No hay recibos domiciliados en ese rango (o ya están remesados).");

            // Creamos cabecera de remesa (para obtener Id y usarlo en nombres)
            var now = DateTime.Now;
            long remesaId = InsertRemesaHeader(empresaId, desde, hasta, cfg, now);

            try
            {
                // Construimos líneas + ficheros
                var lines = BuildRemesaLines(dt, cfg);

                if (lines.ValidCount <= 0)
                    throw new InvalidOperationException("No hay líneas válidas (faltan IBAN deudor en mandatos/bancos).");

                var stamp = now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
                var f1914 = Path.Combine(outputDir, "Reci1914_R" + remesaId + "_" + stamp + ".txt");
                var f1915 = Path.Combine(outputDir, "Reci1915_R" + remesaId + "_" + stamp + ".txt");
                var f1944 = Path.Combine(outputDir, "Reci1944_R" + remesaId + "_" + stamp + ".txt");

                WriteSepaTxtFiles(cfg, lines.Items, f1914, f1915, f1944);

                // Persistimos líneas + marcamos recibos
                InsertRemesaLines(remesaId, lines.Items);

                if (marcarRecibos)
                {
                    foreach (var it in lines.Items)
                    {
                        _db.ExecuteNonQuery(
                            "UPDATE REC_Recibos SET RemesaId=? WHERE Id=?",
                            AccessDb.P("@p1", remesaId),
                            AccessDb.P("@p2", it.ReciboId)
                        );
                    }
                }

                // Actualizamos cabecera con totales y paths
                _db.ExecuteNonQuery(
                    "UPDATE R_Remesas SET TotalImporte=?, TotalRecibos=?, File1914=?, File1915=?, File1944=? WHERE Id=?",
                    AccessDb.P("@p1", lines.TotalImporte),
                    AccessDb.P("@p2", lines.ValidCount),
                    AccessDb.P("@p3", f1914),
                    AccessDb.P("@p4", f1915),
                    AccessDb.P("@p5", f1944),
                    AccessDb.P("@p6", remesaId)
                );

                return new RemesaResult
                {
                    RemesaId = remesaId,
                    File1914 = f1914,
                    File1915 = f1915,
                    File1944 = f1944,
                    TotalImporte = lines.TotalImporte,
                    TotalRecibos = lines.ValidCount,
                    Warnings = lines.Warnings
                };
            }
            catch
            {
                // best effort cleanup cabecera si algo falla
                try { _db.ExecuteNonQuery("DELETE FROM R_RemesaLineas WHERE RemesaId=?", AccessDb.P("@p1", remesaId)); } catch { }
                try { _db.ExecuteNonQuery("DELETE FROM R_Remesas WHERE Id=?", AccessDb.P("@p1", remesaId)); } catch { }
                throw;
            }
        }

        public RemesaResult ReexportarSepaTxt(long remesaId, string outputDir)
        {
            Ensure();
            if (remesaId <= 0) throw new ArgumentException("RemesaId inválido.");
            if (string.IsNullOrWhiteSpace(outputDir)) throw new InvalidOperationException("Carpeta de salida vacía.");
            Directory.CreateDirectory(outputDir);

            // Cabecera
            var cab = _db.Query("SELECT * FROM R_Remesas WHERE Id=?", AccessDb.P("@p1", remesaId));
            if (cab.Rows.Count == 0) throw new InvalidOperationException("No existe la remesa.");

            var empresaId = (cab.Rows[0]["EmpresaId"] == DBNull.Value) ? 0 : Convert.ToInt32(cab.Rows[0]["EmpresaId"]);
            var cfg = LoadConfig(empresaId);
            ValidateConfig(cfg);

            // Líneas
            var dt = _db.Query(
                "SELECT RemesaId, ReciboId, FechaVencimiento, Cliente, Importe, DebtorIBAN, MandatoId, Concepto " +
                "FROM R_RemesaLineas WHERE RemesaId=? ORDER BY FechaVencimiento, Cliente",
                AccessDb.P("@p1", remesaId)
            );

            if (dt.Rows.Count == 0)
                throw new InvalidOperationException("La remesa no tiene líneas.");

            var items = new List<RemesaItem>();
            decimal total = 0m;
            foreach (DataRow r in dt.Rows)
            {
                var it = new RemesaItem
                {
                    ReciboId = ToLong(r["ReciboId"]),
                    FechaVencimiento = ToDate(r["FechaVencimiento"]),
                    Cliente = Convert.ToString(r["Cliente"]) ?? "",
                    Concepto = Convert.ToString(r["Concepto"]) ?? "",
                    DebtorIBAN = NormalizeIban(Convert.ToString(r["DebtorIBAN"]) ?? ""),
                    MandatoId = ToLong(r["MandatoId"]),
                    Importe = ToDec(r["Importe"])
                };
                if (it.FechaVencimiento == DateTime.MinValue) continue;
                if (string.IsNullOrWhiteSpace(it.DebtorIBAN)) continue;

                total += it.Importe;
                items.Add(it);
            }

            if (items.Count == 0)
                throw new InvalidOperationException("No hay líneas válidas para re-exportar.");

            var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
            var f1914 = Path.Combine(outputDir, "Reci1914_R" + remesaId + "_" + stamp + ".txt");
            var f1915 = Path.Combine(outputDir, "Reci1915_R" + remesaId + "_" + stamp + ".txt");
            var f1944 = Path.Combine(outputDir, "Reci1944_R" + remesaId + "_" + stamp + ".txt");

            WriteSepaTxtFiles(cfg, items, f1914, f1915, f1944);

            return new RemesaResult
            {
                RemesaId = remesaId,
                File1914 = f1914,
                File1915 = f1915,
                File1944 = f1944,
                TotalImporte = total,
                TotalRecibos = items.Count,
                Warnings = new List<string>()
            };
        }

        // ----------------------------
        // Internals
        // ----------------------------

        private long InsertRemesaHeader(int empresaId, DateTime desde, DateTime hasta, SepaConfig cfg, DateTime now)
        {
            var idP = CalcIdentificadorAcreedor(cfg.PresentadorNif);
            var idO = CalcIdentificadorAcreedor(cfg.OrdenanteNif);

            var usuario = !string.IsNullOrWhiteSpace(AppState.UsuarioLogin) ? AppState.UsuarioLogin : Environment.UserName;

            _db.ExecuteNonQuery(
                "INSERT INTO R_Remesas (EmpresaId, FechaCreacion, Desde, Hasta, OrigenIBAN, PresentadorNIF, PresentadorNombre, OrdenanteNIF, OrdenanteNombre, IdentificadorPresentador, IdentificadorOrdenante, TotalImporte, TotalRecibos, Usuario) " +
                "VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?)",
                AccessDb.P("@p1", empresaId),
                AccessDb.P("@p2", now),
                AccessDb.P("@p3", desde.Date),
                AccessDb.P("@p4", hasta.Date),
                AccessDb.P("@p5", NormalizeIban(cfg.OrigenIban)),
                AccessDb.P("@p6", (cfg.PresentadorNif ?? "").Trim()),
                AccessDb.P("@p7", (cfg.PresentadorNombre ?? "").Trim()),
                AccessDb.P("@p8", (cfg.OrdenanteNif ?? "").Trim()),
                AccessDb.P("@p9", (cfg.OrdenanteNombre ?? "").Trim()),
                AccessDb.P("@p10", idP),
                AccessDb.P("@p11", idO),
                AccessDb.P("@p12", 0m),
                AccessDb.P("@p13", 0),
                AccessDb.P("@p14", usuario)
            );

            var o = _db.ExecuteScalar("SELECT @@IDENTITY");
            return ToLong(o);
        }

        private void InsertRemesaLines(long remesaId, List<RemesaItem> items)
        {
            foreach (var it in items)
            {
                _db.ExecuteNonQuery(
                    "INSERT INTO R_RemesaLineas (RemesaId, ReciboId, FechaVencimiento, Cliente, Importe, DebtorIBAN, MandatoId, Concepto) VALUES (?,?,?,?,?,?,?,?)",
                    AccessDb.P("@p1", remesaId),
                    AccessDb.P("@p2", it.ReciboId),
                    AccessDb.P("@p3", it.FechaVencimiento),
                    AccessDb.P("@p4", it.Cliente ?? ""),
                    AccessDb.P("@p5", it.Importe),
                    AccessDb.P("@p6", it.DebtorIBAN ?? ""),
                    AccessDb.P("@p7", it.MandatoId),
                    AccessDb.P("@p8", it.Concepto ?? "")
                );
            }
        }

        private RemesaBuild BuildRemesaLines(DataTable recibos, SepaConfig cfg)
        {
            var outp = new RemesaBuild();
            var warnings = new List<string>();

            foreach (DataRow r in recibos.Rows)
            {
                var id = ToLong(r["Id"]);
                var fv = ToDate(r["FechaVencimiento"]);
                if (fv == DateTime.MinValue)
                {
                    warnings.Add("Recibo " + id + ": sin FechaVencimiento (ignorado).");
                    continue;
                }

                var cliente = Convert.ToString(r["Cliente"]) ?? "";
                var concepto = Convert.ToString(r["Concepto"]) ?? "";
                var importe = ToDec(r["Importe"]);

                var mandatoId = ToLong(r["MandatoId"]);
                var bancoId = ToLong(r["BancoId"]);

                var debtorIban = "";

                if (mandatoId > 0)
                {
                    try
                    {
                        var dtm = _db.Query("SELECT IBAN FROM B_Mandatos WHERE Id=?", AccessDb.P("@p1", mandatoId));
                        if (dtm.Rows.Count > 0) debtorIban = Convert.ToString(dtm.Rows[0]["IBAN"]) ?? "";
                    }
                    catch { }
                }

                if (string.IsNullOrWhiteSpace(debtorIban) && bancoId > 0)
                {
                    try
                    {
                        var dtb = _db.Query("SELECT IBAN FROM B_Bancos WHERE Id=?", AccessDb.P("@p1", bancoId));
                        if (dtb.Rows.Count > 0) debtorIban = Convert.ToString(dtb.Rows[0]["IBAN"]) ?? "";
                    }
                    catch { }
                }

                debtorIban = NormalizeIban(debtorIban);

                if (string.IsNullOrWhiteSpace(debtorIban))
                {
                    warnings.Add("Recibo " + id + ": sin IBAN deudor (Mandato/Banco). Ignorado.");
                    continue;
                }

                var serie = Convert.ToString(r["Serie"]) ?? "";
                var numero = (r["Numero"] == DBNull.Value) ? 0L : ToLong(r["Numero"]);

                var it = new RemesaItem
                {
                    ReciboId = id,
                    FechaVencimiento = fv.Date,
                    Cliente = cliente,
                    Concepto = concepto,
                    Importe = importe,
                    DebtorIBAN = debtorIban,
                    MandatoId = mandatoId,
                    Serie = serie,
                    Numero = numero
                };

                outp.Items.Add(it);
                outp.TotalImporte += importe;
            }

            outp.Warnings = warnings;
            outp.ValidCount = outp.Items.Count;
            return outp;
        }

        private void WriteSepaTxtFiles(SepaConfig cfg, List<RemesaItem> items, string file1914, string file1915, string file1944)
        {
            // Ordena por fecha (como VBSIR)
            items.Sort((a, b) =>
            {
                var c = a.FechaVencimiento.CompareTo(b.FechaVencimiento);
                if (c != 0) return c;
                return string.Compare(a.Cliente ?? "", b.Cliente ?? "", StringComparison.OrdinalIgnoreCase);
            });

            var enc = Encoding.GetEncoding(1252);

            using (var w1914 = new StreamWriter(file1914, false, enc))
            using (var w1915 = new StreamWriter(file1915, false, enc))
            using (var w1944 = new StreamWriter(file1944, false, enc))
            {
                WriteSepaTxtOne(cfg, items, "19143", w1914, w1915, w1944);
                WriteSepaTxtOne(cfg, items, "19154", w1914, w1915, w1944);
                WriteSepaTxtOne(cfg, items, "19445", w1914, w1915, w1944);
            }
        }

        private void WriteSepaTxtOne(SepaConfig cfg, List<RemesaItem> items, string code, StreamWriter w1914, StreamWriter w1915, StreamWriter w1944)
        {
            // OJO: VBSIR genera 3 ficheros con el MISMO cuerpo pero distinto código en 01/02/03.
            // Para mantenerlo simple: llamamos 3 veces y escribimos cada vez en su writer.
            StreamWriter w = (code == "19143") ? w1914 : (code == "19154") ? w1915 : w1944;

            // Totales (replican el contador T1/T2 del VB6)
            decimal imAc = 0m, imGe = 0m;
            long t1Ac = 0, t2Ac = 0;
            long t1Ge = 0, t2Ge = 0;

            // Record 01 (cabecera)
            t2Ge += 1;

            var idP = PadR(CalcIdentificadorAcreedor(cfg.PresentadorNif), 35);
            var nombP = PadR((cfg.PresentadorNombre ?? "").ToUpperInvariant(), 70);

            var fecFile = DateTime.Today.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
            var fich = PadR("PRE" + fecFile + DateTime.Now.ToString("HHmmss", CultureInfo.InvariantCulture) + "00001", 22) + new string(' ', 13);
            fich = PadR(fich, 35);

            var entidad = "0000";
            var sucursal = "0000";

            ExtractEntidadSucursalFromIban(cfg.OrigenIban, ref entidad, ref sucursal);

            var cad01 = "001" + idP + nombP + fecFile + PadR(fich, 35) + PadR(entidad, 4) + PadR(sucursal, 4) + new string(' ', 434);
            cad01 = EnsureLen(cad01, 593);

            WriteLine(w, "01" + code + cad01);

            // Grupos por fecha
            DateTime? current = null;
            decimal imFe = 0m;
            long t1Fe = 0, t2Fe = 0;

            var idO = PadR(CalcIdentificadorAcreedor(cfg.OrdenanteNif), 35);
            var nombO = PadR((cfg.OrdenanteNombre ?? "").ToUpperInvariant(), 70);
            var origenIban = PadR(NormalizeIban(cfg.OrigenIban), 34);

            foreach (var it in items)
            {
                var f = it.FechaVencimiento.Date;

                if (current == null || current.Value != f)
                {
                    // cerrar grupo anterior
                    if (current != null)
                    {
                        // record 04 (resumen por fecha)
                        t2Fe += 1; t2Ac += 1; t2Ge += 1;
                        var fecH = current.Value.ToString("yyyyMMdd", CultureInfo.InvariantCulture);

                        var impo = Amt17(imFe);
                        var tot1 = Num8(t1Fe);
                        var tot2 = Num10(t2Fe);

                        var cad04 = "04" + idO + fecH + impo + tot1 + tot2 + new string(' ', 520);
                        cad04 = EnsureLen(cad04, 600);
                        WriteLine(w, cad04);
                    }

                    // nuevo grupo
                    current = f;
                    imFe = 0m;
                    t1Fe = 0;
                    t2Fe = 0;

                    // record 02 (cabecera de fecha)
                    t2Fe += 1; t2Ac += 1; t2Ge += 1;

                    var fecH2 = f.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
                    var cad02 = "002" + idO + fecH2 + nombO + new string(' ', 142) + origenIban + new string(' ', 301);
                    cad02 = EnsureLen(cad02, 593);

                    WriteLine(w, "02" + code + cad02);
                }

                // record 03 (línea)
                imFe += it.Importe;
                imAc += it.Importe;
                imGe += it.Importe;

                t1Fe += 1; t1Ac += 1; t1Ge += 1;
                t2Fe += 1; t2Ac += 1; t2Ge += 1;

                var fecH3 = it.FechaVencimiento.ToString("yyyyMMdd", CultureInfo.InvariantCulture);

                // RAde = “cliente+serie+numero+id” recortado
                var radeRaw = ((it.Cliente ?? "").Trim() + (it.Serie ?? "").Trim() + (it.Numero > 0 ? it.Numero.ToString() : "") + "R" + it.ReciboId).ToUpperInvariant();
                var rmanRaw = (it.MandatoId > 0 ? ("M" + it.MandatoId) : ("R" + it.ReciboId)).ToUpperInvariant();

                var RAde = PadR(radeRaw, 35);
                var RMan = PadR(rmanRaw, 35);
                var Secu = "OOFF";
                var ImpR = Amt11(it.Importe);
                var nombD = PadR((it.Cliente ?? "").ToUpperInvariant(), 70);
                var ibanD = PadR(it.DebtorIBAN ?? "", 34);
                var conc = PadR((it.Concepto ?? "").ToUpperInvariant(), 140);

                var cad03 =
                    "003" +
                    RAde +
                    RMan +
                    PadR(Secu, 4) +
                    new string(' ', 4) +
                    ImpR +
                    fecH3 +
                    new string(' ', 11) +
                    nombD +
                    new string(' ', 214) +
                    "A" +
                    ibanD +
                    new string(' ', 4) +
                    conc +
                    new string(' ', 19);

                cad03 = EnsureLen(cad03, 593);
                WriteLine(w, "03" + code + cad03);
            }

            // Cerrar último grupo
            if (current != null)
            {
                t2Fe += 1; t2Ac += 1; t2Ge += 1;

                var fecH = current.Value.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
                var cad04 = "04" + idO + fecH + Amt17(imFe) + Num8(t1Fe) + Num10(t2Fe) + new string(' ', 520);
                cad04 = EnsureLen(cad04, 600);
                WriteLine(w, cad04);
            }

            // record 05 (resumen acumulado)
            t2Ac += 1; t2Ge += 1;
            var cad05 = "05" + idO + Amt17(imAc) + Num8(t1Ac) + Num10(t2Ac) + new string(' ', 528);
            cad05 = EnsureLen(cad05, 600);
            WriteLine(w, cad05);

            // record 99 (resumen general)
            t2Ge += 1;
            var cad99 = "99" + Amt17(imGe) + Num8(t1Ge) + Num10(t2Ge) + new string(' ', 563);
            cad99 = EnsureLen(cad99, 600);
            WriteLine(w, cad99);
        }

        private static void WriteLine(StreamWriter w, string s)
        {
            w.WriteLine(s);
        }

        private static string NormalizeIban(string iban)
        {
            iban = (iban ?? "").Trim().ToUpperInvariant().Replace(" ", "");
            return iban;
        }

        private static void ValidateConfig(SepaConfig cfg)
        {
            if (cfg == null) throw new InvalidOperationException("Config SEPA nula.");
            if (string.IsNullOrWhiteSpace(cfg.OrdenanteNif)) throw new InvalidOperationException("Falta SEPA Ordenante NIF.");
            if (string.IsNullOrWhiteSpace(cfg.OrdenanteNombre)) throw new InvalidOperationException("Falta SEPA Ordenante Nombre.");
            if (string.IsNullOrWhiteSpace(cfg.OrigenIban)) throw new InvalidOperationException("Falta SEPA Origen IBAN.");
        }

        private static void ExtractEntidadSucursalFromIban(string iban, ref string entidad, ref string sucursal)
        {
            var x = NormalizeIban(iban);
            // ESkk bbbb ssss dd cccccccccc -> bbbb en [4..7], ssss en [8..11] (0-based)
            if (x.StartsWith("ES") && x.Length >= 12)
            {
                try
                {
                    entidad = x.Substring(4, 4);
                    sucursal = x.Substring(8, 4);
                }
                catch { }
            }
        }

        // --- Fixed width helpers (VBSIR: 600 chars por línea) ---
        private static string PadR(string s, int len)
        {
            s = s ?? "";
            if (s.Length > len) return s.Substring(0, len);
            if (s.Length < len) return s + new string(' ', len - s.Length);
            return s;
        }

        private static string EnsureLen(string s, int len)
        {
            s = s ?? "";
            if (s.Length > len) return s.Substring(0, len);
            if (s.Length < len) return s + new string(' ', len - s.Length);
            return s;
        }

        private static string Num8(long n) => n < 0 ? "00000000" : n.ToString("00000000", CultureInfo.InvariantCulture);
        private static string Num10(long n) => n < 0 ? "0000000000" : n.ToString("0000000000", CultureInfo.InvariantCulture);

        private static string Amt11(decimal v)
        {
            var cents = (long)Math.Round(v * 100m, 0, MidpointRounding.AwayFromZero);
            if (cents < 0) cents = 0;
            // 11 dígitos
            return cents.ToString("00000000000", CultureInfo.InvariantCulture);
        }

        private static string Amt17(decimal v)
        {
            var cents = (long)Math.Round(v * 100m, 0, MidpointRounding.AwayFromZero);
            if (cents < 0) cents = 0;
            // 17 dígitos
            return cents.ToString("00000000000000000", CultureInfo.InvariantCulture);
        }

        // --- Identificador Acreedor SEPA estilo VBSIR: ES + CD + 000 + NIF ---
        private static string CalcIdentificadorAcreedor(string nif)
        {
            var clean = CleanNif(nif);
            if (string.IsNullOrWhiteSpace(clean)) return "";

            var baseStr = "000" + clean; // business code 000 + NIF
            var country = "ES";

            // mod97 de (baseStr + countryNumeric + "00")
            var countryNum = LettersToDigits(country) + "00"; // ES00 -> 142800
            var rem = Mod97(baseStr + countryNum);
            var cd = 98 - rem;
            if (cd <= 0) cd += 97;

            var cd2 = cd.ToString("00", CultureInfo.InvariantCulture);
            return country + cd2 + "000" + clean;
        }

        private static string CleanNif(string s)
        {
            s = (s ?? "").Trim().ToUpperInvariant();
            s = s.Replace(" ", "").Replace("-", "").Replace("/", "");
            return s;
        }

        private static string LettersToDigits(string s)
        {
            var sb = new StringBuilder();
            foreach (var ch in (s ?? "").ToUpperInvariant())
            {
                if (ch >= 'A' && ch <= 'Z')
                {
                    sb.Append((ch - 'A' + 10).ToString(CultureInfo.InvariantCulture));
                }
                else if (ch >= '0' && ch <= '9')
                {
                    sb.Append(ch);
                }
            }
            return sb.ToString();
        }

        private static int Mod97(string s)
        {
            int rem = 0;
            foreach (var ch in s ?? "")
            {
                if (ch >= '0' && ch <= '9')
                {
                    rem = (rem * 10 + (ch - '0')) % 97;
                }
                else if (ch >= 'A' && ch <= 'Z')
                {
                    var v = (ch - 'A') + 10;
                    rem = (rem * 10 + (v / 10)) % 97;
                    rem = (rem * 10 + (v % 10)) % 97;
                }
                else if (ch >= 'a' && ch <= 'z')
                {
                    var v = (ch - 'a') + 10;
                    rem = (rem * 10 + (v / 10)) % 97;
                    rem = (rem * 10 + (v % 10)) % 97;
                }
            }
            return rem;
        }

        private static long ToLong(object o)
        {
            if (o == null || o == DBNull.Value) return 0;
            long n;
            return long.TryParse(Convert.ToString(o, CultureInfo.InvariantCulture), out n) ? n : 0;
        }

        private static DateTime ToDate(object o)
        {
            if (o == null || o == DBNull.Value) return DateTime.MinValue;
            DateTime d;
            return DateTime.TryParse(Convert.ToString(o, CultureInfo.InvariantCulture), out d) ? d : DateTime.MinValue;
        }

        private static decimal ToDec(object o)
        {
            if (o == null || o == DBNull.Value) return 0m;
            decimal d;
            return decimal.TryParse(Convert.ToString(o, CultureInfo.InvariantCulture), NumberStyles.Any, CultureInfo.InvariantCulture, out d) ? d : 0m;
        }
    }

    public sealed class SepaConfig
    {
        public string PresentadorNif { get; set; }
        public string PresentadorNombre { get; set; }
        public string OrdenanteNif { get; set; }
        public string OrdenanteNombre { get; set; }
        public string OrigenIban { get; set; }
    }

    public sealed class RemesaResult
    {
        public long RemesaId { get; set; }
        public int TotalRecibos { get; set; }
        public decimal TotalImporte { get; set; }
        public string File1914 { get; set; }
        public string File1915 { get; set; }
        public string File1944 { get; set; }
        public List<string> Warnings { get; set; } = new List<string>();
    }

    internal sealed class RemesaBuild
    {
        public List<RemesaItem> Items { get; } = new List<RemesaItem>();
        public int ValidCount { get; set; }
        public decimal TotalImporte { get; set; }
        public List<string> Warnings { get; set; } = new List<string>();
    }

    internal sealed class RemesaItem
    {
        public long ReciboId { get; set; }
        public DateTime FechaVencimiento { get; set; }
        public string Cliente { get; set; }
        public decimal Importe { get; set; }
        public string DebtorIBAN { get; set; }
        public long MandatoId { get; set; }
        public string Concepto { get; set; }

        // ayuda para referencias estilo VBSIR
        public string Serie { get; set; }
        public long Numero { get; set; }
    }
}
