// NUEVO: Recibos/RecibosConceptosService.cs
using System;
using System.Data;
using System.Globalization;
using LEGYAS.Config;
using LEGYAS.Data;

namespace LEGYAS.Recibos
{
    /// <summary>
    /// Plantillas de concepto de recibo (VBSIR: Conceptos recibo).
    /// - Tabla: REC_Conceptos (EmpresaId, Codigo, Template...)
    /// - Render: reemplaza placeholders del template.
    /// </summary>
    public sealed class RecibosConceptosService
    {
        private readonly AccessDb _db;

        public RecibosConceptosService(AccessDb db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            RecibosBootstrap.Ensure(_db);
        }

        public void EnsureDefaults(int empresaId)
        {
            if (empresaId <= 0) return;

            // Si ya hay conceptos, no duplicamos
            try
            {
                var o = _db.ExecuteScalar("SELECT COUNT(*) FROM REC_Conceptos WHERE EmpresaId=?", AccessDb.P("@e", empresaId));
                if (int.TryParse(Convert.ToString(o), out var n) && n > 0) return;
            }
            catch { }

            // Defaults mínimos (se pueden editar desde la tabla)
            TryInsert(empresaId, "FAC", "Factura", "Factura {FACTURA_SERIE}-{FACTURA_NUMERO}", "FACTURACION", 10);
            TryInsert(empresaId, "TAL", "Taller", "Taller {FACTURA_SERIE}-{FACTURA_NUMERO}", "TALLER", 20);
            TryInsert(empresaId, "REC", "Recibo genérico", "Recibo {SERIE}-{NUMERO} {CLIENTE}", "GENERAL", 90);
        }

        private void TryInsert(int empresaId, string codigo, string nombre, string template, string origen, int orden)
        {
            try
            {
                _db.ExecuteNonQuery(
                    "INSERT INTO REC_Conceptos (EmpresaId, Codigo, Nombre, Template, Origen, Activo, Orden) VALUES (?,?,?,?,?,?,?)",
                    AccessDb.P("@p1", empresaId),
                    AccessDb.P("@p2", codigo),
                    AccessDb.P("@p3", nombre ?? ""),
                    AccessDb.P("@p4", template ?? ""),
                    AccessDb.P("@p5", origen ?? "GENERAL"),
                    AccessDb.P("@p6", true),
                    AccessDb.P("@p7", orden)
                );
            }
            catch { }
        }

        public string GetTemplate(int empresaId, string codigo, string fallbackTemplate)
        {
            codigo = (codigo ?? "").Trim().ToUpperInvariant();
            if (empresaId <= 0 || codigo.Length == 0) return fallbackTemplate ?? "";

            try
            {
                var dt = _db.Query(
                    "SELECT TOP 1 Template FROM REC_Conceptos WHERE EmpresaId=? AND UCASE(Codigo)=? AND (Activo=TRUE OR Activo IS NULL) ORDER BY Nz(Orden,999), Id",
                    AccessDb.P("@e", empresaId),
                    AccessDb.P("@c", codigo)
                );

                if (dt.Rows.Count > 0 && dt.Rows[0]["Template"] != DBNull.Value)
                    return Convert.ToString(dt.Rows[0]["Template"]) ?? (fallbackTemplate ?? "");
            }
            catch { }

            return fallbackTemplate ?? "";
        }

        public string RenderConcepto(
            int empresaId,
            string codigo,
            string serieRecibo,
            long numeroRecibo,
            string cliente,
            long facturaId,
            string facturaSerie,
            long facturaNumero,
            int plazoIndex,
            int plazos,
            decimal importe,
            DateTime fechaEmision,
            DateTime fechaVencimiento)
        {
            // 1) Template
            var defaultTpl = plazos <= 1
                ? "Factura {FACTURA_SERIE}-{FACTURA_NUMERO}"
                : "Factura {FACTURA_SERIE}-{FACTURA_NUMERO} ({PLAZO}/{PLAZOS})";

            var tpl = GetTemplate(empresaId, codigo, defaultTpl);

            // 2) Tokens
            string Safe(string s) => (s ?? "").Trim();

            var sFacSerie = Safe(facturaSerie);
            var sFacNum = facturaNumero > 0 ? facturaNumero.ToString(CultureInfo.InvariantCulture) : "";
            var sFacKey = (!string.IsNullOrWhiteSpace(sFacSerie) && !string.IsNullOrWhiteSpace(sFacNum))
                ? (sFacSerie + "-" + sFacNum)
                : (facturaId > 0 ? facturaId.ToString(CultureInfo.InvariantCulture) : "");

            var sRecSerie = Safe(serieRecibo);
            var sRecNum = numeroRecibo > 0 ? numeroRecibo.ToString(CultureInfo.InvariantCulture) : "";

            var res = tpl;

            res = res.Replace("{FACTURA_ID}", facturaId > 0 ? facturaId.ToString(CultureInfo.InvariantCulture) : "");
            res = res.Replace("{FACTURA_SERIE}", sFacSerie);
            res = res.Replace("{FACTURA_NUMERO}", sFacNum);
            res = res.Replace("{FACTURA}", sFacKey);

            res = res.Replace("{SERIE}", sRecSerie);
            res = res.Replace("{NUMERO}", sRecNum);

            res = res.Replace("{CLIENTE}", Safe(cliente));

            res = res.Replace("{PLAZO}", plazoIndex > 0 ? plazoIndex.ToString(CultureInfo.InvariantCulture) : "");
            res = res.Replace("{PLAZOS}", plazos > 0 ? plazos.ToString(CultureInfo.InvariantCulture) : "");

            res = res.Replace("{IMPORTE}", importe.ToString("N2", CultureInfo.InvariantCulture));
            res = res.Replace("{FECHA}", fechaEmision.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            res = res.Replace("{VTO}", fechaVencimiento.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

            // 3) Limpieza y límite Access
            res = (res ?? "").Trim();
            if (res.Length > 255) res = res.Substring(0, 255);

            return res;
        }

        public string GetCodigoDefault(int empresaId)
        {
            // Param: RECIBO_CONCEPTO_COD (default FAC)
            try
            {
                var ps = new ParametrosService(_db);
                ps.Ensure();
                var cod = ps.GetString(empresaId, "RECIBO_CONCEPTO_COD", "FAC");
                cod = (cod ?? "FAC").Trim().ToUpperInvariant();
                return cod.Length == 0 ? "FAC" : cod;
            }
            catch { return "FAC"; }
        }
    }
}
