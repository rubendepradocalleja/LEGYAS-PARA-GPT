using System;
using System.Data.OleDb;
using LEGYAS.Data;

namespace LEGYAS.Facturacion
{
    public sealed class FiscalConfigService
    {
        private const string MDB = "SAMOA.MDB";

        public sealed class FiscalEmpresaConfig
        {
            public int EmpresaId { get; set; }

            // Flags
            public bool SiiActivo { get; set; }
            public bool TbaiActivo { get; set; }
            public bool SifActivo { get; set; }

            // SII
            public string SiiEntorno { get; set; } = "PRUEBAS";
            public string SiiTerritorio { get; set; } = "COMUN";
            public string SiiCertRuta { get; set; } = "";
            public string SiiCertPassword { get; set; } = "";

            // TicketBAI
            public string TbaiEntorno { get; set; } = "PRUEBAS";
            public string TbaiTerritorio { get; set; } = "BIZKAIA";
            public string TbaiCertRuta { get; set; } = "";
            public string TbaiCertPassword { get; set; } = "";

            // TicketBAI software garante
            public string TbaiLicencia { get; set; } = "";
            public string TbaiSwNombre { get; set; } = "LEGYAS";
            public string TbaiSwVersion { get; set; } = "1.0";
            public string TbaiSwNumInst { get; set; } = "1";
            public string TbaiSwNifDes { get; set; } = "";
            public string TbaiSwNombreDes { get; set; } = "";

            // Política firma
            public string TbaiPolicyUrl { get; set; } = "http://ticketbai.eus/politicafirma";
            public string TbaiPolicyHashB64 { get; set; } = "6NrKAm60o7u62FUQwzZew24ra2ve9PRQYwC21AM6In0=";
            public string TbaiPolicyHashAlg { get; set; } = "http://www.w3.org/2001/04/xmlenc#sha256";
            public string TbaiPolicyQualifierUrl { get; set; } = "https://www.gipuzkoa.eus/ticketbai/sinadura";

            // LROE
            public string LroeRutaExport { get; set; } = "";

            // SIF
            public string SifCertRuta { get; set; } = "";
            public string SifCertPassword { get; set; } = "";
        }

        public FiscalEmpresaConfig GetOrCreate(int empresaId)
        {
            if (empresaId <= 0) empresaId = 1;
            FiscalSchemaService.EnsureFiscalSchemas();

            var cfg = new FiscalEmpresaConfig { EmpresaId = empresaId };

            using (var cn = DbHelper.OpenConnection(MDB))
            {
                // 1) Load
                using (var cmd = cn.CreateCommand())
                {
                    cmd.CommandText = "SELECT TOP 1 * FROM FC_EMPRESA_CONFIG WHERE EMPRESA_ID=?";
                    cmd.Parameters.Add(AccessDb.P("@p1", empresaId));

                    using (var rd = cmd.ExecuteReader())
                    {
                        if (rd != null && rd.Read())
                        {
                            cfg.SiiActivo = NzBool(rd["SII_ACTIVO"]);
                            cfg.TbaiActivo = NzBool(rd["TBAI_ACTIVO"]);
                            cfg.SifActivo = NzBool(rd["SIF_ACTIVO"]);

                            cfg.SiiEntorno = Nz(rd["SII_ENTORNO"], cfg.SiiEntorno);
                            cfg.SiiTerritorio = Nz(rd["SII_TERRITORIO"], cfg.SiiTerritorio);
                            cfg.SiiCertRuta = Nz(rd["SII_CERT_RUTA"], cfg.SiiCertRuta);
                            cfg.SiiCertPassword = Nz(rd["SII_CERT_PASS"], cfg.SiiCertPassword);

                            cfg.TbaiEntorno = Nz(rd["TBAI_ENTORNO"], cfg.TbaiEntorno);
                            cfg.TbaiTerritorio = Nz(rd["TBAI_TERRITORIO"], cfg.TbaiTerritorio);
                            cfg.TbaiCertRuta = Nz(rd["TBAI_CERT_RUTA"], cfg.TbaiCertRuta);
                            cfg.TbaiCertPassword = Nz(rd["TBAI_CERT_PASS"], cfg.TbaiCertPassword);

                            cfg.TbaiLicencia = Nz(rd["TBAI_LICENCIA"], cfg.TbaiLicencia);
                            cfg.TbaiSwNombre = Nz(rd["TBAI_SW_NOMBRE"], cfg.TbaiSwNombre);
                            cfg.TbaiSwVersion = Nz(rd["TBAI_SW_VERSION"], cfg.TbaiSwVersion);
                            cfg.TbaiSwNumInst = Nz(rd["TBAI_SW_NUM_INST"], cfg.TbaiSwNumInst);
                            cfg.TbaiSwNifDes = Nz(rd["TBAI_SW_NIF_DES"], cfg.TbaiSwNifDes);
                            cfg.TbaiSwNombreDes = Nz(rd["TBAI_SW_NOMBRE_DES"], cfg.TbaiSwNombreDes);

                            cfg.TbaiPolicyUrl = Nz(rd["TBAI_POLICY_URL"], cfg.TbaiPolicyUrl);
                            cfg.TbaiPolicyHashB64 = Nz(rd["TBAI_POLICY_HASH_B64"], cfg.TbaiPolicyHashB64);
                            cfg.TbaiPolicyHashAlg = Nz(rd["TBAI_POLICY_HASH_ALG"], cfg.TbaiPolicyHashAlg);
                            cfg.TbaiPolicyQualifierUrl = Nz(rd["TBAI_POLICY_QUALIFIER_URL"], cfg.TbaiPolicyQualifierUrl);

                            cfg.LroeRutaExport = Nz(rd["LROE_RUTA_EXPORT"], cfg.LroeRutaExport);

                            cfg.SifCertRuta = Nz(rd["SIF_CERT_RUTA"], cfg.SifCertRuta);
                            cfg.SifCertPassword = Nz(rd["SIF_CERT_PASS"], cfg.SifCertPassword);

                            return cfg;
                        }
                    }
                }

                // 2) Create default row
                using (var cmd = cn.CreateCommand())
                {
                    cmd.CommandText =
                        "INSERT INTO FC_EMPRESA_CONFIG (" +
                        "EMPRESA_ID," +
                        "SII_ACTIVO, SII_ENTORNO, SII_TERRITORIO, SII_CERT_RUTA, SII_CERT_PASS," +
                        "TBAI_ACTIVO, TBAI_ENTORNO, TBAI_TERRITORIO, TBAI_CERT_RUTA, TBAI_CERT_PASS," +
                        "TBAI_LICENCIA, TBAI_SW_NOMBRE, TBAI_SW_VERSION, TBAI_SW_NUM_INST, TBAI_SW_NIF_DES, TBAI_SW_NOMBRE_DES," +
                        "TBAI_POLICY_URL, TBAI_POLICY_HASH_B64, TBAI_POLICY_HASH_ALG, TBAI_POLICY_QUALIFIER_URL," +
                        "LROE_RUTA_EXPORT," +
                        "SIF_ACTIVO, SIF_CERT_RUTA, SIF_CERT_PASS," +
                        "CREATED_AT) VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?)";

                    cmd.Parameters.Add(AccessDb.P("@p1", empresaId));

                    cmd.Parameters.Add(AccessDb.P("@p2", false));
                    cmd.Parameters.Add(AccessDb.P("@p3", (cfg.SiiEntorno ?? "PRUEBAS").Trim()));
                    cmd.Parameters.Add(AccessDb.P("@p4", (cfg.SiiTerritorio ?? "COMUN").Trim()));
                    cmd.Parameters.Add(AccessDb.P("@p5", (cfg.SiiCertRuta ?? "").Trim()));
                    cmd.Parameters.Add(AccessDb.P("@p6", cfg.SiiCertPassword ?? ""));

                    cmd.Parameters.Add(AccessDb.P("@p7", false));
                    cmd.Parameters.Add(AccessDb.P("@p8", (cfg.TbaiEntorno ?? "PRUEBAS").Trim()));
                    cmd.Parameters.Add(AccessDb.P("@p9", (cfg.TbaiTerritorio ?? "BIZKAIA").Trim()));
                    cmd.Parameters.Add(AccessDb.P("@p10", (cfg.TbaiCertRuta ?? "").Trim()));
                    cmd.Parameters.Add(AccessDb.P("@p11", cfg.TbaiCertPassword ?? ""));

                    cmd.Parameters.Add(AccessDb.P("@p12", cfg.TbaiLicencia ?? ""));
                    cmd.Parameters.Add(AccessDb.P("@p13", cfg.TbaiSwNombre ?? "LEGYAS"));
                    cmd.Parameters.Add(AccessDb.P("@p14", cfg.TbaiSwVersion ?? "1.0"));
                    cmd.Parameters.Add(AccessDb.P("@p15", cfg.TbaiSwNumInst ?? "1"));
                    cmd.Parameters.Add(AccessDb.P("@p16", cfg.TbaiSwNifDes ?? ""));
                    cmd.Parameters.Add(AccessDb.P("@p17", cfg.TbaiSwNombreDes ?? ""));

                    cmd.Parameters.Add(AccessDb.P("@p18", cfg.TbaiPolicyUrl ?? "http://ticketbai.eus/politicafirma"));
                    cmd.Parameters.Add(AccessDb.P("@p19", cfg.TbaiPolicyHashB64 ?? ""));
                    cmd.Parameters.Add(AccessDb.P("@p20", cfg.TbaiPolicyHashAlg ?? "http://www.w3.org/2001/04/xmlenc#sha256"));
                    cmd.Parameters.Add(AccessDb.P("@p21", cfg.TbaiPolicyQualifierUrl ?? ""));

                    cmd.Parameters.Add(AccessDb.P("@p22", cfg.LroeRutaExport ?? ""));

                    cmd.Parameters.Add(AccessDb.P("@p23", false));
                    cmd.Parameters.Add(AccessDb.P("@p24", cfg.SifCertRuta ?? ""));
                    cmd.Parameters.Add(AccessDb.P("@p25", cfg.SifCertPassword ?? ""));

                    cmd.Parameters.Add(AccessDb.P("@p26", DateTime.Now));

                    cmd.ExecuteNonQuery();
                }

                return cfg;
            }
        }

        public void Save(FiscalEmpresaConfig cfg)
        {
            if (cfg == null) throw new ArgumentNullException(nameof(cfg));
            if (cfg.EmpresaId <= 0) cfg.EmpresaId = 1;

            FiscalSchemaService.EnsureFiscalSchemas();

            // ✅ Garantiza fila (evita UPDATE a 0 filas)
            GetOrCreate(cfg.EmpresaId);

            using (var cn = DbHelper.OpenConnection(MDB))
            using (var cmd = cn.CreateCommand())
            {
                cmd.CommandText =
                    "UPDATE FC_EMPRESA_CONFIG SET " +
                    "SII_ACTIVO=?, SII_ENTORNO=?, SII_TERRITORIO=?, SII_CERT_RUTA=?, SII_CERT_PASS=?," +
                    "TBAI_ACTIVO=?, TBAI_ENTORNO=?, TBAI_TERRITORIO=?, TBAI_CERT_RUTA=?, TBAI_CERT_PASS=?," +
                    "TBAI_LICENCIA=?, TBAI_SW_NOMBRE=?, TBAI_SW_VERSION=?, TBAI_SW_NUM_INST=?, TBAI_SW_NIF_DES=?, TBAI_SW_NOMBRE_DES=?," +
                    "TBAI_POLICY_URL=?, TBAI_POLICY_HASH_B64=?, TBAI_POLICY_HASH_ALG=?, TBAI_POLICY_QUALIFIER_URL=?," +
                    "LROE_RUTA_EXPORT=?," +
                    "SIF_ACTIVO=?, SIF_CERT_RUTA=?, SIF_CERT_PASS=? " +
                    "WHERE EMPRESA_ID=?";

                cmd.Parameters.Add(AccessDb.P("@p1", cfg.SiiActivo));
                cmd.Parameters.Add(AccessDb.P("@p2", (cfg.SiiEntorno ?? "PRUEBAS").Trim()));
                cmd.Parameters.Add(AccessDb.P("@p3", (cfg.SiiTerritorio ?? "COMUN").Trim()));
                cmd.Parameters.Add(AccessDb.P("@p4", (cfg.SiiCertRuta ?? "").Trim()));
                cmd.Parameters.Add(AccessDb.P("@p5", cfg.SiiCertPassword ?? ""));

                cmd.Parameters.Add(AccessDb.P("@p6", cfg.TbaiActivo));
                cmd.Parameters.Add(AccessDb.P("@p7", (cfg.TbaiEntorno ?? "PRUEBAS").Trim()));
                cmd.Parameters.Add(AccessDb.P("@p8", (cfg.TbaiTerritorio ?? "BIZKAIA").Trim()));
                cmd.Parameters.Add(AccessDb.P("@p9", (cfg.TbaiCertRuta ?? "").Trim()));
                cmd.Parameters.Add(AccessDb.P("@p10", cfg.TbaiCertPassword ?? ""));

                cmd.Parameters.Add(AccessDb.P("@p11", cfg.TbaiLicencia ?? ""));
                cmd.Parameters.Add(AccessDb.P("@p12", cfg.TbaiSwNombre ?? "LEGYAS"));
                cmd.Parameters.Add(AccessDb.P("@p13", cfg.TbaiSwVersion ?? "1.0"));
                cmd.Parameters.Add(AccessDb.P("@p14", cfg.TbaiSwNumInst ?? "1"));
                cmd.Parameters.Add(AccessDb.P("@p15", cfg.TbaiSwNifDes ?? ""));
                cmd.Parameters.Add(AccessDb.P("@p16", cfg.TbaiSwNombreDes ?? ""));

                cmd.Parameters.Add(AccessDb.P("@p17", cfg.TbaiPolicyUrl ?? "http://ticketbai.eus/politicafirma"));
                cmd.Parameters.Add(AccessDb.P("@p18", cfg.TbaiPolicyHashB64 ?? ""));
                cmd.Parameters.Add(AccessDb.P("@p19", cfg.TbaiPolicyHashAlg ?? "http://www.w3.org/2001/04/xmlenc#sha256"));
                cmd.Parameters.Add(AccessDb.P("@p20", cfg.TbaiPolicyQualifierUrl ?? ""));

                cmd.Parameters.Add(AccessDb.P("@p21", cfg.LroeRutaExport ?? ""));

                cmd.Parameters.Add(AccessDb.P("@p22", cfg.SifActivo));
                cmd.Parameters.Add(AccessDb.P("@p23", cfg.SifCertRuta ?? ""));
                cmd.Parameters.Add(AccessDb.P("@p24", cfg.SifCertPassword ?? ""));

                cmd.Parameters.Add(AccessDb.P("@p25", cfg.EmpresaId));

                cmd.ExecuteNonQuery();
            }
        }

        private static string Nz(object v, string def)
        {
            try
            {
                if (v == null || v == DBNull.Value) return def ?? "";
                var s = Convert.ToString(v) ?? "";
                return string.IsNullOrWhiteSpace(s) ? (def ?? "") : s.Trim();
            }
            catch { return def ?? ""; }
        }

        private static bool NzBool(object v)
        {
            try
            {
                if (v == null || v == DBNull.Value) return false;
                if (v is bool b) return b;
                return Convert.ToInt32(v) != 0;
            }
            catch { return false; }
        }
    }
}
