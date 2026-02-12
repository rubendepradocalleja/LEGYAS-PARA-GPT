// UI/Vbsir/RecambiosHubForm.cs  (REEMPLAZAR ENTERO)
using System;
using System.Windows.Forms;
using LEGYAS.Importacion;
using LEGYAS.Tools;

namespace LEGYAS.UI.Vbsir
{
    public partial class RecambiosHubForm : VbsirHubBaseForm
    {
        public RecambiosHubForm()
        {
            Text = "Recambios";
            TitleLabel.Text = "RECAMBIOS";

            try { LEGYAS.Recambios.RecambiosBootstrap.Ensure(); } catch { }
            try { LEGYAS.Recambios.RecambiosVbsirParityBootstrap.Ensure(); } catch { }

            // ========= MOVIMIENTOS =========
            Add("Venta mostrador (Salida)", () => OpenDyn(new[]
            {
                "Legyas.Recambios.RecambiosSalidaEditorForm",
                "LEGYAS.Recambios.RecambiosSalidaEditorForm"
            }, 0L, "MOSTRADOR"));

            Add("Salida interna", () => OpenDyn(new[]
            {
                "Legyas.Recambios.RecambiosSalidaEditorForm",
                "LEGYAS.Recambios.RecambiosSalidaEditorForm"
            }, 0L, "INTERNA"));

            Add("Intercentro (Salida)", () => OpenDyn(new[]
            {
                "Legyas.Recambios.RecambiosSalidaEditorForm",
                "LEGYAS.Recambios.RecambiosSalidaEditorForm"
            }, 0L, "INTERCENTRO"));

            Add("Salidas a Taller", () => OpenDyn(new[]
            {
                "Legyas.Recambios.RecambiosSalidasATallerForm",
                "LEGYAS.Recambios.RecambiosSalidasATallerForm"
            }));

            Add("Pendientes de facturar (Albaranes)", () => RequestOpen(new LEGYAS.Recambios.RecambiosPendientesFacturarForm()));
            Add("Pendientes de recibir (Pedidos)", () => OpenDyn(new[] { "LEGYAS.Recambios.RecambiosPendientesRecibirForm", "Legyas.Recambios.RecambiosPendientesRecibirForm" }));

            Add("Movimientos de almacén", () => OpenDyn(new[] { "Legyas.Recambios.RecambiosMovimientosForm", "LEGYAS.Recambios.RecambiosMovimientosForm" }));
            Add("Documentos (entradas/salidas/albaranes)", () => OpenDyn(new[] { "Legyas.Recambios.RecambiosDocumentosListForm", "LEGYAS.Recambios.RecambiosDocumentosListForm" }));

            // ========= SUMINISTRO (VBSIR 1:1) =========
            Add("Recalculo de Parámetros", () => RequestOpen(new LEGYAS.Recambios.RecambiosRecalculoParametrosForm()));
            Add("Alisamiento Coeficiente", () => RequestOpen(new LEGYAS.Recambios.RecambiosAlisamientoCoeficienteForm()));

            Add("Propuesta de Pedido", () => RequestOpen(new LEGYAS.Recambios.RecambiosRepoPropuestaForm()));
            Add("Listado de Propuesta", () => RequestOpen(new LEGYAS.Recambios.RecambiosListadoPropuestaForm()));
            Add("Modificación de Propuesta", () => RequestOpen(new LEGYAS.Recambios.RecambiosModificarPropuestaForm()));
            Add("Confirmación de Propuesta", () => RequestOpen(new LEGYAS.Recambios.RecambiosConfirmarPropuestaForm()));

            Add("Recepción de Pedidos", () => RequestOpen(new LEGYAS.Recambios.RecambiosRecepcionPedidosForm()));

            Add("Imprimir Pedido Normal", () => RequestOpen(new LEGYAS.Recambios.RecambiosImprimirPedidoNormalForm()));
            Add("Imprimir Pedido Campaña", () => RequestOpen(new LEGYAS.Recambios.RecambiosImprimirPedidoCampanaForm()));

            // ========= ALERTAS =========
            Add("Alertas (general)", () => RequestOpen(new LEGYAS.Recambios.RecambiosAlertasForm()));
            Add("Faltas de Almacén", () => RequestOpen(new LEGYAS.Recambios.RecambiosFaltasAlmacenForm()));
            Add("Grado de Servicio", () => RequestOpen(new LEGYAS.Recambios.RecambiosGradoServicioForm()));
            Add("Stock Contractual", () => RequestOpen(new LEGYAS.Recambios.RecambiosStockContractualForm()));
            Add("Gran Rotación", () => RequestOpen(new LEGYAS.Recambios.RecambiosGranRotacionForm()));

            // ========= CIERRES =========
            Add("Cierre mensual", () => OpenDyn(new[] { "Legyas.Recambios.RecambiosCierresMensualForm", "LEGYAS.Recambios.RecambiosCierresMensualForm" }));
            Add("Cierre anual", () => OpenDyn(new[] { "Legyas.Recambios.RecambiosCierresAnualForm", "LEGYAS.Recambios.RecambiosCierresAnualForm" }));

            // ========= INFORMES =========
            Add("Informes (centro)", () => OpenDyn(new[] { "Legyas.Recambios.RecambiosInformesForm", "LEGYAS.Recambios.RecambiosInformesForm" }));
            Add("Centro informes VBSIR (.rpt)", () => RequestOpen(new LEGYAS.Tools.VbsirReportBrowserForm()));

            // ========= EXPORT =========
            Add("Export Mov. stock (CIPRE)", () => RequestOpen(new LEGYAS.Recambios.RecambiosMovimientosExportForm("CIPRE")));
            Add("Export Mov. stock (SPEEDER / SAP)", () => RequestOpen(new LEGYAS.Recambios.RecambiosMovimientosExportForm("SPEEDER_SAP")));

            // ========= MAESTROS =========
            Add("Clientes / Proveedores", () => OpenDyn(new[] { "Legyas.Recambios.RecambiosClientesProveedoresForm", "LEGYAS.Recambios.RecambiosClientesProveedoresForm" }));
            Add("Artículos", () => OpenDyn(new[] { "Legyas.Recambios.RecambiosArticulosForm", "LEGYAS.Recambios.RecambiosArticulosForm" }));
            Add("Precios múltiples (Tarifas)", () => OpenDyn(new[] { "Legyas.Recambios.RecambiosPreciosMultiplesForm", "LEGYAS.Recambios.RecambiosPreciosMultiplesForm" }));
            Add("Listas de precios", () => OpenDyn(new[] { "Legyas.Recambios.RecambiosListaPreciosForm", "LEGYAS.Recambios.RecambiosListaPreciosForm" }));
            Add("Inventarios", () => OpenDyn(new[] { "Legyas.Recambios.RecambiosInventariosForm", "LEGYAS.Recambios.RecambiosInventariosForm" }));
            Add("Importación tarifas (ZIP/DAT/CSV)", () => RequestOpen(new ImportTarifasForm()));

            ApplyPermissions();
        }

        private void Add(string text, Action act)
        {
            var b = AddMenuButton(text, "MOD.RECAMBIOS");
            b.Click += (s, e) => act();
        }

        private void OpenDyn(string[] typeNames, params object[] args)
        {
            if (!DynFormOpener.TryCreateForm(typeNames, args, out var frm, out var err))
            {
                MessageBox.Show(this, err, "Recambios", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            RequestOpen(frm);
        }
    }
}
