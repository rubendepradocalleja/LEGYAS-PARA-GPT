using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using LEGYAS.Core;

namespace LEGYAS.Tools
{
    public sealed class VbsirParityLauncherForm : Form
    {
        private sealed class ActionDef
        {
            public string Module;
            public string Group;
            public string Title;
            public bool RequiresEmpresa;
            public bool UseSamoa;
            public string FallbackTable;
            public string[] FormTypes;
            public override string ToString() => Title;
        }

        private readonly List<ActionDef> _actions = new List<ActionDef>();

        private TabControl _tabs;
        private TreeView _treeRec;
        private TreeView _treeTal;
        private TreeView _treeRcb;
        private TreeView _treeFac;

        public VbsirParityLauncherForm()
        {
            Text = "VBSIR Paridad (Launcher) – Accesos directos";
            Width = 980;
            Height = 720;
            StartPosition = FormStartPosition.CenterScreen;

            BuildUi();
            BuildCatalogFromPantallazos();
            Render();
        }

        private void BuildUi()
        {
            _tabs = new TabControl { Dock = DockStyle.Fill };

            _treeRec = MakeTree();
            _treeTal = MakeTree();
            _treeRcb = MakeTree();
            _treeFac = MakeTree();

            _tabs.TabPages.Add(new TabPage("Recambios") { Controls = { _treeRec } });
            _tabs.TabPages.Add(new TabPage("Taller") { Controls = { _treeTal } });
            _tabs.TabPages.Add(new TabPage("Recibos") { Controls = { _treeRcb } });
            _tabs.TabPages.Add(new TabPage("Facturación") { Controls = { _treeFac } });

            Controls.Add(_tabs);
        }

        private TreeView MakeTree()
        {
            var t = new TreeView
            {
                Dock = DockStyle.Fill
            };
            t.NodeMouseDoubleClick += (s, e) => ExecuteNode(e.Node);
            t.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    ExecuteNode(t.SelectedNode);
                    e.Handled = true;
                }
            };
            return t;
        }

        private void Add(string module, string group, string title, bool requiresEmpresa, bool useSamoa, string fallbackTable, params string[] formTypes)
        {
            _actions.Add(new ActionDef
            {
                Module = module,
                Group = group,
                Title = title,
                RequiresEmpresa = requiresEmpresa,
                UseSamoa = useSamoa,
                FallbackTable = fallbackTable,
                FormTypes = (formTypes ?? Array.Empty<string>()).Where(x => !string.IsNullOrWhiteSpace(x)).ToArray()
            });
        }

        /// <summary>
        /// Catálogo basado 1:1 en los pantallazos VBSIR (menús).
        /// Recambios/Taller/Recibos/Facturación.
        /// </summary>
        private void BuildCatalogFromPantallazos()
        {
            _actions.Clear();

            // =========================
            // RECAMBIOS (pantallazos)
            // =========================
            // TABLAS
            Add("Recambios", "Tablas", "Clientes / Proveedores", true, false, null,
                "LEGYAS.Recambios.RecambiosClientesProveedoresForm");
            Add("Recambios", "Tablas", "Artículos", true, false, "R_Articulos",
                "LEGYAS.Recambios.RecambiosArticulosForm",
                "LEGYAS.Recambios.RecambiosArticulosListForm");
            Add("Recambios", "Tablas", "Pedidos", true, false, "R_PedidosCompra",
                "LEGYAS.Recambios.RecambiosPedidosCompraForm",
                "LEGYAS.Recambios.RecambiosPedidosForm");
            Add("Recambios", "Tablas", "Lista de Precios", true, false, "R_Tarifas",
                "LEGYAS.Recambios.RecambiosTarifasForm",
                "LEGYAS.Recambios.RecambiosListaPreciosForm");
            Add("Recambios", "Tablas", "Baja Global de Artículos", true, false, null,
                "LEGYAS.Recambios.RecambiosBajaGlobalArticulosForm");
            Add("Recambios", "Tablas", "Precios Múltiples", true, false, "R_TarifaPrecios",
                "LEGYAS.Recambios.RecambiosPreciosMultiplesForm",
                "LEGYAS.Recambios.RecambiosTarifasMultiplesForm");

            // MOVIMIENTOS
            Add("Recambios", "Movimientos", "Entradas de Almacén", true, false, "R_Entradas",
                "LEGYAS.Recambios.RecambiosEntradasForm",
                "LEGYAS.Recambios.RecambiosEntradaEditorForm");
            Add("Recambios", "Movimientos", "Corrección de Stock", true, false, "R_Movimientos",
                "LEGYAS.Recambios.RecambiosCorreccionStockForm");
            Add("Recambios", "Movimientos", "Recepción de Pedidos", true, false, "R_EntradaLineas",
                "LEGYAS.Recambios.RecambiosRecepcionPedidosForm");
            Add("Recambios", "Movimientos", "Ventas Mostrador", true, false, "RC_Documentos",
                "LEGYAS.Recambios.RecambiosVentaMostradorForm",
                "LEGYAS.Recambios.RecambiosDocumentoForm");
            Add("Recambios", "Movimientos", "Salidas a Taller", true, false, "R_ConsumosTaller",
                "LEGYAS.Recambios.RecambiosSalidasTallerForm");
            Add("Recambios", "Movimientos", "Entradas Intercentro", true, false, "R_Entradas",
                "LEGYAS.Recambios.RecambiosEntradasIntercentroForm");
            Add("Recambios", "Movimientos", "Salidas Intercentro", true, false, "R_Salidas",
                "LEGYAS.Recambios.RecambiosSalidasIntercentroForm");
            Add("Recambios", "Movimientos", "Salidas Internas", true, false, "R_Salidas",
                "LEGYAS.Recambios.RecambiosSalidasInternasForm");
            Add("Recambios", "Movimientos", "Anulaciones", true, false, "RC_Documentos",
                "LEGYAS.Recambios.RecambiosAnulacionesForm");
            Add("Recambios", "Movimientos", "Duplicar Anulación", true, false, "RC_Documentos",
                "LEGYAS.Recambios.RecambiosDuplicarAnulacionForm");
            Add("Recambios", "Movimientos", "Presupuesto Recambios", true, false, "RC_Documentos",
                "LEGYAS.Recambios.RecambiosPresupuestoForm");

            // SUMINISTRO
            Add("Recambios", "Suministro", "Recalculo de Parámetros", true, false, "R_ArticulosCfg",
                "LEGYAS.Recambios.RecambiosRecalculoParametrosForm");
            Add("Recambios", "Suministro", "Alisamiento Coeficiente", true, false, "R_ArticulosCfg",
                "LEGYAS.Recambios.RecambiosAlisamientoCoeficienteForm");
            Add("Recambios", "Suministro", "Propuesta de Pedido", true, false, "R_RepoPropuestas",
                "LEGYAS.Recambios.RecambiosRepoPropuestaForm",
                "LEGYAS.Recambios.RecambiosPropuestaPedidoForm");
            Add("Recambios", "Suministro", "Listado de Propuesta", true, false, "R_RepoPropuestas",
                "LEGYAS.Recambios.RecambiosListadoPropuestaForm");
            Add("Recambios", "Suministro", "Modificación de Propuesta", true, false, "R_RepoPropuestaLineas",
                "LEGYAS.Recambios.RecambiosModificarPropuestaForm");
            Add("Recambios", "Suministro", "Confirmación de Propuesta", true, false, "R_RepoPropuestas",
                "LEGYAS.Recambios.RecambiosConfirmarPropuestaForm");
            Add("Recambios", "Suministro", "Imprimir Pedido Normal", true, false, "R_PedidosCompra",
                "LEGYAS.Recambios.RecambiosImprimirPedidoNormalForm");
            Add("Recambios", "Suministro", "Imprimir Pedido Campaña", true, false, "R_PedidosCompra",
                "LEGYAS.Recambios.RecambiosImprimirPedidoCampanaForm");

            // ALERTAS
            Add("Recambios", "Alertas", "Faltas de Almacén", true, false, "R_Articulos",
                "LEGYAS.Recambios.RecambiosFaltasAlmacenForm");
            Add("Recambios", "Alertas", "Alertas de Almacén", true, false, null,
                "LEGYAS.Recambios.RecambiosAlertasForm");
            Add("Recambios", "Alertas", "Grado de Servicio", true, false, "R_Movimientos",
                "LEGYAS.Recambios.RecambiosGradoServicioForm");
            Add("Recambios", "Alertas", "Refers. Stock Contractual", true, false, "R_Articulos",
                "LEGYAS.Recambios.RecambiosStockContractualForm");
            Add("Recambios", "Alertas", "Refers. Gran Rotación", true, false, "R_Movimientos",
                "LEGYAS.Recambios.RecambiosGranRotacionForm");

            // CIERRES
            Add("Recambios", "Cierres", "Mensual", true, false, null,
                "LEGYAS.Recambios.RecambiosCierresMensualForm");
            Add("Recambios", "Cierres", "Anual", true, false, null,
                "LEGYAS.Recambios.RecambiosCierresAnualForm");

            // INFORMES (VBSIR eran .rpt; en LEGYAS abrimos browser si no hay form)
            Add("Recambios", "Informes", "Diario Vtas-Almacén-Kit", true, false, null,
                "LEGYAS.Recambios.RecambiosInformeDiarioVentasForm",
                "LEGYAS.Tools.VbsirReportBrowserForm");
            Add("Recambios", "Informes", "Clientes", true, false, null,
                "LEGYAS.Recambios.RecambiosInformeClientesForm",
                "LEGYAS.Tools.VbsirReportBrowserForm");
            Add("Recambios", "Informes", "Vtas. Mensuales Clientes", true, false, null,
                "LEGYAS.Tools.VbsirReportBrowserForm");
            Add("Recambios", "Informes", "Albaranes pendientes de Fact.", true, false, null,
                "LEGYAS.Facturacion.AlbaranesForm",
                "LEGYAS.Tools.VbsirReportBrowserForm");
            Add("Recambios", "Informes", "Movimientos de Referencias", true, false, "R_Movimientos",
                "LEGYAS.Recambios.RecambiosMovimientosReferenciasForm",
                "LEGYAS.Tools.VbsirReportBrowserForm");
            Add("Recambios", "Informes", "Relación Artículos por Código", true, false, "R_Articulos",
                "LEGYAS.Tools.VbsirReportBrowserForm");
            Add("Recambios", "Informes", "Backorder", true, false, "R_PedidosCompraLineas",
                "LEGYAS.Tools.VbsirReportBrowserForm");
            Add("Recambios", "Informes", "Generador de Informes", false, false, null,
                "LEGYAS.Reports.ReportDesignerForm",
                "LEGYAS.Tools.VbsirReportBrowserForm");
            Add("Recambios", "Informes", "Clasificación ABC", true, false, "R_Movimientos",
                "LEGYAS.Tools.VbsirReportBrowserForm");
            Add("Recambios", "Informes", "Inf. Análisis", true, false, null,
                "LEGYAS.Tools.VbsirReportBrowserForm");
            Add("Recambios", "Informes", "Mov. STOCK Fichero CIPRE", true, false, null,
                "LEGYAS.Tools.VbsirReportBrowserForm");
            Add("Recambios", "Informes", "SPEEDER - SAP", true, false, null,
                "LEGYAS.Tools.VbsirReportBrowserForm");

            // =========================
            // TALLER (pantallazos)
            // =========================
            Add("Taller", "Ficheros", "Vehículos", true, false, "TL_Vehiculos",
                "LEGYAS.Taller.VehiculosForm");
            Add("Taller", "Ficheros", "Operarios", true, false, "TL_Operarios",
                "LEGYAS.Taller.TallerControlOperarioForm",
                "LEGYAS.Tools.OperariosForm");
            Add("Taller", "Ficheros", "Baremo de Operaciones", true, false, "TL_Baremo",
                "LEGYAS.Taller.TallerBaremoOperacionesForm");
            Add("Taller", "Órdenes", "Órdenes de Reparación", true, false, "TL_Ordenes",
                "LEGYAS.Taller.OrdenesListForm",
                "LEGYAS.Taller.OrdenesReparacionForm");
            Add("Taller", "Planning", "Planning de Taller", true, false, null,
                "LEGYAS.Taller.PlaningTallerForm");
            Add("Taller", "Informes", "Informes", true, false, null,
                "LEGYAS.Tools.VbsirReportBrowserForm");
            Add("Taller", "Cierre", "Cierre de Día", true, false, null,
                "LEGYAS.Taller.TallerCierreDiaForm");
            Add("Taller", "Servicios", "Servicio Expres", true, false, null,
                "LEGYAS.Taller.TallerExpressForm");
            Add("Taller", "Servicios", "Relación Seguros", true, false, "TL_Seguros",
                "LEGYAS.Taller.TallerSegurosForm");
            Add("Taller", "Servicios", "Proceso Garantías", true, false, "TL_Garantias",
                "LEGYAS.Taller.TallerGarantiasForm");
            Add("Taller", "Servicios", "Cita Previa", true, false, "TL_Citas",
                "LEGYAS.Taller.TallerCitasForm");
            Add("Taller", "Servicios", "Servicio Grúa", true, false, "TL_ServiciosGrua",
                "LEGYAS.Taller.ServicioGruaForm",
                "LEGYAS.Taller.TallerGruaForm");

            // =========================
            // RECIBOS (pantallazos)
            // =========================
            Add("Recibos", "Maestros", "Sociedad", true, false, null,
                "LEGYAS.Recibos.RecibosSociedadForm");
            Add("Recibos", "Maestros", "Conceptos", true, false, "REC_Conceptos",
                "LEGYAS.Recibos.RecibosConceptosForm");
            Add("Recibos", "Gestión", "Recibos", true, false, "REC_Recibos",
                "LEGYAS.Recibos.RecibosForm");
            Add("Recibos", "Gestión", "Histórico", true, false, null,
                "LEGYAS.Recibos.RecibosHistoricoForm");
            Add("Recibos", "Gestión", "Bancos", true, false, "B_Bancos",
                "LEGYAS.Bancos.BancosForm",
                "LEGYAS.Bancos.BancosHubForm");

            Add("Recibos", "Procesos", "Informe Cartera", true, false, null,
                "LEGYAS.Recibos.RecibosCarteraAvanzadaForm",
                "LEGYAS.Tools.VbsirReportBrowserForm");
            Add("Recibos", "Procesos", "Ficheros SEPA", true, false, "REC_Remesas",
                "LEGYAS.Recibos.RecibosRemesasWizardForm",
                "LEGYAS.Recibos.RecibosRemesasForm");
            Add("Recibos", "Procesos", "Emisión Recibos Papel", true, false, null,
                "LEGYAS.Recibos.RecibosProcesosVbsirForm");
            Add("Recibos", "Procesos", "Emisión Recibos Disquette", true, false, null,
                "LEGYAS.Recibos.RecibosProcesosVbsirForm");

            // =========================
            // FACTURACIÓN (pantallazos)
            // =========================
            Add("Facturación", "Facturar", "Facturar Externas", true, false, "FAC_Facturas",
                "LEGYAS.Facturacion.FacturasForm");
            Add("Facturación", "Facturar", "Facturar Seguros", true, false, "FAC_Facturas",
                "LEGYAS.Facturacion.FacturasForm");
            Add("Facturación", "Facturar", "Facturar Internas", true, false, "FAC_Facturas",
                "LEGYAS.Facturacion.FacturasForm");
            Add("Facturación", "Facturar", "Facturar Garantías", true, false, "FAC_Facturas",
                "LEGYAS.Facturacion.FacturasForm");
            Add("Facturación", "Facturar", "Facturar Servicio Expres", true, false, "FAC_Facturas",
                "LEGYAS.Facturacion.FacturasForm");

            Add("Facturación", "Imprimir", "Imprimir Externas", true, false, null,
                "LEGYAS.Facturacion.FacturasPrintListForm",
                "LEGYAS.Tools.VbsirReportBrowserForm");
            Add("Facturación", "Imprimir", "Imprimir Seguros", true, false, null,
                "LEGYAS.Facturacion.FacturasPrintListForm",
                "LEGYAS.Tools.VbsirReportBrowserForm");
            Add("Facturación", "Imprimir", "Imprimir Internas", true, false, null,
                "LEGYAS.Facturacion.FacturasPrintListForm",
                "LEGYAS.Tools.VbsirReportBrowserForm");
            Add("Facturación", "Imprimir", "Imprimir Garantías", true, false, null,
                "LEGYAS.Facturacion.FacturasPrintListForm",
                "LEGYAS.Tools.VbsirReportBrowserForm");
            Add("Facturación", "Imprimir", "Imprimir Servicio Expres", true, false, null,
                "LEGYAS.Facturacion.FacturasPrintListForm",
                "LEGYAS.Tools.VbsirReportBrowserForm");

            Add("Facturación", "Otros", "Facturas a Crédito", true, false, "FAC_Facturas",
                "LEGYAS.Facturacion.FacturasForm");
            Add("Facturación", "Otros", "Imprimir Facturas", true, false, null,
                "LEGYAS.Facturacion.FacturasPrintListForm");
            Add("Facturación", "Otros", "Duplicación Facturas", true, false, null,
                "LEGYAS.Facturacion.FacturaDuplicarForm");
        }

        private void Render()
        {
            RenderTree(_treeRec, "Recambios");
            RenderTree(_treeTal, "Taller");
            RenderTree(_treeRcb, "Recibos");
            RenderTree(_treeFac, "Facturación");
        }

        private void RenderTree(TreeView tree, string module)
        {
            tree.BeginUpdate();
            try
            {
                tree.Nodes.Clear();

                var groups = _actions
                    .Where(a => string.Equals(a.Module, module, StringComparison.OrdinalIgnoreCase))
                    .GroupBy(a => a.Group)
                    .OrderBy(g => g.Key);

                foreach (var g in groups)
                {
                    var gn = new TreeNode(g.Key) { Tag = null };
                    foreach (var a in g.OrderBy(x => x.Title))
                    {
                        var n = new TreeNode(a.Title) { Tag = a };
                        gn.Nodes.Add(n);
                    }
                    tree.Nodes.Add(gn);
                }

                tree.ExpandAll();
            }
            finally { tree.EndUpdate(); }
        }

        private void ExecuteNode(TreeNode node)
        {
            if (node == null) return;
            if (!(node.Tag is ActionDef a)) return;

            if (a.RequiresEmpresa && LEGYAS.AppState.EmpresaId <= 0)
            {
                MessageBox.Show(this, "Selecciona una empresa antes de ejecutar esta opción.", "LEGYAS",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // 1) abrir form existente (sin duplicar)
            var form = TryOpenExistingForm(a);

            // 2) fallback: tabla (circuito)
            if (form == null && !string.IsNullOrWhiteSpace(a.FallbackTable))
                form = new SimpleTableBrowserForm(a.FallbackTable, a.UseSamoa, a.Title);

            if (form == null)
            {
                MessageBox.Show(this,
                    "No se encontró implementación para:\n\n" + a.Title + "\n\n" +
                    "Sugerencia: revisa si existe el form o asigna una tabla fallback.",
                    "LEGYAS",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            try
            {
                form.Show(this);
                form.BringToFront();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "No se pudo abrir:\n" + ex.Message, "LEGYAS",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private Form TryOpenExistingForm(ActionDef a)
        {
            foreach (var ft in a.FormTypes ?? Array.Empty<string>())
            {
                var t = ReflectionUtil.FindType(ft);
                if (t == null) continue;

                // “smart ctor”: probamos varias firmas comunes
                object inst =
                    ReflectionUtil.TryCreateInstance(t, LEGYAS.AppState.EmpresaId, LEGYAS.AppState.EmpresaCodigo, LEGYAS.AppState.EmpresaNombre)
                    ?? ReflectionUtil.TryCreateInstance(t, LEGYAS.AppState.EmpresaId, LEGYAS.AppState.EmpresaCodigo)
                    ?? ReflectionUtil.TryCreateInstance(t, LEGYAS.AppState.EmpresaId)
                    ?? ReflectionUtil.TryCreateInstance(t);

                if (inst is Form f)
                    return f;
            }

            return null;
        }
    }
}
