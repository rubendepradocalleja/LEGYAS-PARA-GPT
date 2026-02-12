using System;

namespace LEGYAS.Facturacion
{
    public sealed class FiscalContext
    {
        public int EmpresaId { get; }

        // Flags
        public bool SiiActivo { get; }
        public bool TbaiActivo { get; }
        public bool SifActivo { get; }

        // SII
        public string SiiEntorno { get; }
        public string SiiTerritorio { get; }
        public string SiiCertRuta { get; }
        public string SiiCertPassword { get; }

        // TicketBAI
        public string TbaiEntorno { get; }
        public string TbaiTerritorio { get; }
        public string TbaiCertRuta { get; }
        public string TbaiCertPassword { get; }

        public string TbaiLicencia { get; }
        public string TbaiSwNombre { get; }
        public string TbaiSwVersion { get; }
        public string TbaiSwNumInst { get; }
        public string TbaiSwNifDes { get; }
        public string TbaiSwNombreDes { get; }

        public string TbaiPolicyUrl { get; }
        public string TbaiPolicyHashB64 { get; }
        public string TbaiPolicyHashAlg { get; }
        public string TbaiPolicyQualifierUrl { get; }

        // LROE
        public string LroeRutaExport { get; }

        // SIF
        public string SifCertRuta { get; }
        public string SifCertPassword { get; }

        public FiscalContext(FiscalConfigService.FiscalEmpresaConfig cfg)
        {
            if (cfg == null) throw new ArgumentNullException(nameof(cfg));
            EmpresaId = cfg.EmpresaId;

            SiiActivo = cfg.SiiActivo;
            TbaiActivo = cfg.TbaiActivo;
            SifActivo = cfg.SifActivo;

            SiiEntorno = (cfg.SiiEntorno ?? "PRUEBAS").Trim();
            SiiTerritorio = (cfg.SiiTerritorio ?? "COMUN").Trim();
            SiiCertRuta = (cfg.SiiCertRuta ?? "").Trim();
            SiiCertPassword = cfg.SiiCertPassword ?? "";

            TbaiEntorno = (cfg.TbaiEntorno ?? "PRUEBAS").Trim();
            TbaiTerritorio = (cfg.TbaiTerritorio ?? "BIZKAIA").Trim();
            TbaiCertRuta = (cfg.TbaiCertRuta ?? "").Trim();
            TbaiCertPassword = cfg.TbaiCertPassword ?? "";

            TbaiLicencia = (cfg.TbaiLicencia ?? "").Trim();
            TbaiSwNombre = (cfg.TbaiSwNombre ?? "LEGYAS").Trim();
            TbaiSwVersion = (cfg.TbaiSwVersion ?? "1.0").Trim();
            TbaiSwNumInst = (cfg.TbaiSwNumInst ?? "1").Trim();
            TbaiSwNifDes = (cfg.TbaiSwNifDes ?? "").Trim();
            TbaiSwNombreDes = (cfg.TbaiSwNombreDes ?? "").Trim();

            TbaiPolicyUrl = (cfg.TbaiPolicyUrl ?? "http://ticketbai.eus/politicafirma").Trim();
            TbaiPolicyHashB64 = (cfg.TbaiPolicyHashB64 ?? "").Trim();
            TbaiPolicyHashAlg = (cfg.TbaiPolicyHashAlg ?? "http://www.w3.org/2001/04/xmlenc#sha256").Trim();
            TbaiPolicyQualifierUrl = (cfg.TbaiPolicyQualifierUrl ?? "").Trim();

            LroeRutaExport = (cfg.LroeRutaExport ?? "").Trim();

            SifCertRuta = (cfg.SifCertRuta ?? "").Trim();
            SifCertPassword = cfg.SifCertPassword ?? "";
        }
    

        // =========================================================
        // Aliases VBSIR (compatibilidad con código previo)
        // =========================================================
        public bool TBaiActivo => TbaiActivo;
        public string TBaiCertRuta => TbaiCertRuta;
        public string TBaiCertPassword => TbaiCertPassword;

        public string TBaiLicenciaTBAI => TbaiLicencia;
        public string TBaiSoftwareNombre => TbaiSwNombre;
        public string TBaiSoftwareVersion => TbaiSwVersion;

        // Identificadores "software garante" esperados por código viejo
        public string TBaiDeviceSerial => TbaiSwNumInst;
        public string TBaiDeveloperNif => TbaiSwNifDes;
        public string TBaiDeveloperNombre => TbaiSwNombreDes;

        // Versión de esquema TicketBAI (si en el futuro se parametriza, mover a config)
        public string TBaiVersion => "1.2.2";
}
}
