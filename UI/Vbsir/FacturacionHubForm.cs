// Archivo: UI/Vbsir/FacturacionHubForm.cs  (REEMPLAZAR ENTERO)
using System.Windows.Forms;
using LEGYAS.Facturacion;

namespace LEGYAS.UI.Vbsir
{
    // IMPORTANTE: partial porque existe FacturacionHubForm.Designer.cs
    public partial class FacturacionHubForm : VbsirHubBaseForm
    {
        private readonly int _empresaId;

        public FacturacionHubForm(int empresaId)
        {
            _empresaId = empresaId;

            Text = "Facturación";
            TitleLabel.Text = "FACTURACIÓN";

            // =========================
            // VBSIR: FACTURAR (por tipo)
            // =========================
            var bFactExt = AddMenuButton("Facturar (Externas)", "MOD.FACTURACION");
            bFactExt.Click += (s, e) => RequestOpen(new FacturasForm(_empresaId, tipo: "EXTERNA"));

            var bFactInt = AddMenuButton("Facturar (Internas)", "MOD.FACTURACION");
            bFactInt.Click += (s, e) => RequestOpen(new FacturasForm(_empresaId, tipo: "INTERNA"));

            var bFactSeg = AddMenuButton("Facturar (Seguros)", "MOD.FACTURACION");
            bFactSeg.Click += (s, e) => RequestOpen(new FacturasForm(_empresaId, tipo: "SEGURO"));

            var bFactGar = AddMenuButton("Facturar (Garantías)", "MOD.FACTURACION");
            bFactGar.Click += (s, e) => RequestOpen(new FacturasForm(_empresaId, tipo: "GARANTIA"));

            var bFactExp = AddMenuButton("Facturar (Servicio exprés)", "MOD.FACTURACION");
            bFactExp.Click += (s, e) => RequestOpen(new FacturasForm(_empresaId, tipo: "EXPRESS"));

            var bFactRec = AddMenuButton("Facturar (Recambios)", "MOD.FACTURACION");
            bFactRec.Click += (s, e) => RequestOpen(new FacturasForm(_empresaId, tipo: "RECAMBIOS"));

            var bFactTall = AddMenuButton("Facturar (Taller)", "MOD.FACTURACION");
            bFactTall.Click += (s, e) => RequestOpen(new FacturasForm(_empresaId, tipo: "TALLER"));

            var bCredito = AddMenuButton("Facturas a crédito", "MOD.FACTURACION");
            bCredito.Click += (s, e) => RequestOpen(new FacturasForm(_empresaId, tipo: null, formaPago: "CREDITO"));

            // =========================
            // VBSIR: IMPRIMIR (por tipo)
            // =========================
            var bImpExt = AddMenuButton("Imprimir (Externas)", "MOD.FACTURACION");
            bImpExt.Click += (s, e) => RequestOpen(new FacturasPrintListForm(_empresaId, tipo: "EXTERNA", soloEmitidas: true));

            var bImpInt = AddMenuButton("Imprimir (Internas)", "MOD.FACTURACION");
            bImpInt.Click += (s, e) => RequestOpen(new FacturasPrintListForm(_empresaId, tipo: "INTERNA", soloEmitidas: true));

            var bImpSeg = AddMenuButton("Imprimir (Seguros)", "MOD.FACTURACION");
            bImpSeg.Click += (s, e) => RequestOpen(new FacturasPrintListForm(_empresaId, tipo: "SEGURO", soloEmitidas: true));

            var bImpGar = AddMenuButton("Imprimir (Garantías)", "MOD.FACTURACION");
            bImpGar.Click += (s, e) => RequestOpen(new FacturasPrintListForm(_empresaId, tipo: "GARANTIA", soloEmitidas: true));

            var bImpExp = AddMenuButton("Imprimir (Servicio exprés)", "MOD.FACTURACION");
            bImpExp.Click += (s, e) => RequestOpen(new FacturasPrintListForm(_empresaId, tipo: "EXPRESS", soloEmitidas: true));

            var bImpCred = AddMenuButton("Imprimir (Crédito)", "MOD.FACTURACION");
            bImpCred.Click += (s, e) => RequestOpen(new FacturasPrintListForm(_empresaId, tipo: null, formaPago: "CREDITO", soloEmitidas: true));

            var bImpTodas = AddMenuButton("Imprimir (Todas)", "MOD.FACTURACION");
            bImpTodas.Click += (s, e) => RequestOpen(new FacturasPrintListForm(_empresaId, soloEmitidas: true));

            // =========================
            // VBSIR: LISTADOS (equivalentes)
            // =========================
            var bAgrup = AddMenuButton("Listado: Facturas agrupadas", "MOD.FACTURACION");
            bAgrup.Click += (s, e) => RequestOpen(new FacturasAgrupadasForm(_empresaId));

            var bLineas = AddMenuButton("Listado: Facturas por líneas", "MOD.FACTURACION");
            bLineas.Click += (s, e) => RequestOpen(new FacturasPorLineasForm(_empresaId));

            // =========================
            // VBSIR: DUPLICACIÓN
            // =========================
            var bDup = AddMenuButton("Duplicación de facturas", "MOD.FACTURACION");
            bDup.Click += (s, e) => RequestOpen(new FacturaDuplicarForm(_empresaId));

            // =========================
            // LEGACY / resto de módulos
            // =========================
            var bFacturas = AddMenuButton("Facturas (listado general)", "MOD.FACTURACION");
            bFacturas.Click += (s, e) => RequestOpen(new FacturasForm(_empresaId));

            var bAlbaranes = AddMenuButton("Albaranes", "MOD.FACTURACION");
            bAlbaranes.Click += (s, e) => RequestOpen(new AlbaranesForm());

            var bEnvios = AddMenuButton("Envíos fiscales", "MOD.FACTURACION");
            bEnvios.Click += (s, e) => RequestOpen(new EnviosFiscalesForm());

            var bErrores = AddMenuButton("Últimos errores fiscales", "MOD.FACTURACION");
            bErrores.Click += (s, e) => RequestOpen(new UltimosErroresFiscalesForm());

            var bLogs = AddMenuButton("Logs fiscales", "MOD.FACTURACION");
            bLogs.Click += (s, e) => RequestOpen(new FiscalLogsForm("FACTURACION"));

            var bSupport = AddMenuButton("Centro de soporte", "MOD.FACTURACION");
            bSupport.Click += (s, e) => RequestOpen(new SupportCenterForm());

            ApplyPermissions();
        }
    }
}
