// Archivo: MainForm.Navigation.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using LEGYAS.Security;

namespace LEGYAS
{
    public partial class MainForm
    {
        private sealed class NavEntry
        {
            public string[] Path;
            public string Title;
            public string PermissionCode;
            public bool RequiresEmpresa;
            public Action Exec;
        }

        private sealed class NodePayload
        {
            public NavEntry Entry;
            public bool Allowed;
        }

        private readonly List<NavEntry> _nav = new List<NavEntry>();
        private bool _navBuilt;

        private void BuildNavigation()
        {
            if (_navBuilt) return;
            _navBuilt = true;            // Search + tree events
            try
            {
                if (txtNavSearch != null)
                {
                    txtNavSearch.TextChanged += (s, e) => RenderNavigation(txtNavSearch.Text);
                    txtNavSearch.KeyDown += (s, e) =>
                    {
                        if (e.KeyCode == Keys.Down)
                        {
                            treeNav?.Focus();
                            e.Handled = true;
                        }
                    };
                }

                if (treeNav != null)
                {
                    treeNav.NodeMouseDoubleClick += (s, e) => ExecuteNode(e.Node);
                    treeNav.KeyDown += (s, e) =>
                    {
                        if (e.KeyCode == Keys.Enter)
                        {
                            ExecuteNode(treeNav.SelectedNode);
                            e.Handled = true;
                        }
                    };
                }
            }
            catch { }

            // Construir catálogo
            BuildNavEntries();

            // Render inicial
            RenderNavigation("");
        }

        private void BuildNavEntries()
        {
            _nav.Clear();

            // Seguridad: refrescamos permisos del rol actual (por si acaso)
            try { PermissionManager.Refresh(AppState.UsuarioRol); } catch { }

            // --------------------------
            // HOME / MODULOS (HUBS)
            // --------------------------
            Add("Inicio", "Panel principal", null, false, () => ShowDashboard());
            Add("Inicio", "Buscador global", null, true, () => AbrirBuscadorGlobal());

            Add("Módulos", "Taller (Hub)", "MOD.TALLER", false, () => OpenHubWindow(new UI.Vbsir.TallerHubForm(), requiresEmpresa: false));
            Add("Módulos", "Recambios (Hub)", "MOD.RECAMBIOS", false, () => OpenHubWindow(new UI.Vbsir.RecambiosHubForm(), requiresEmpresa: false));
            Add("Módulos", "Facturación (Hub)", "MOD.FACTURACION", true, () => OpenHubWindow(new UI.Vbsir.FacturacionHubForm(AppState.EmpresaId), requiresEmpresa: true));
            Add("Módulos", "Recibos (Hub)", "MOD.RECIBOS", true, () => OpenHubWindow(new UI.Vbsir.RecibosHubForm(), requiresEmpresa: true));
            Add("Módulos", "Contabilidad (Hub)", "MOD.CONTABILIDAD", true, () => OpenHubWindow(new UI.Vbsir.ContabilidadHubForm(_empresaId, AppState.EmpresaCodigo), requiresEmpresa: true));
            Add("Módulos", "Comercial (Hub)", "MOD.COMERCIAL", true, () => OpenHubWindow(new UI.Vbsir.ComercialHubForm(), requiresEmpresa: true));
            Add("Módulos", "Estadística (Hub)", "MOD.ESTADISTICA", false, () => OpenHubWindow(new UI.Vbsir.EstadisticaHubForm(), requiresEmpresa: false));
            Add("Módulos", "Centro de informes (Hub)", null, false, () => OpenHubWindow(new UI.Vbsir.ReportCenterHubForm(), requiresEmpresa: false));
            Add("Módulos", "Integración contable (Hub)", "MOD.CONTABILIDAD", true, () => OpenHubWindow(new UI.Vbsir.IntegracionContableHubForm(), requiresEmpresa: true));
            Add("Módulos", "Info de módulos / cobertura", null, false, () => OpenHubWindow(new UI.Vbsir.VbsirModuleInfoHubForm(), requiresEmpresa: false));

            // --------------------------
            // GESTION
            // --------------------------
            Add("Gestión", "Clientes", null, true, () => AbrirClientes());
            Add("Gestión", "Expedientes", null, true, () => AbrirExpedientes());
            Add("Gestión", "Agenda", null, true, () => AbrirAgenda());
            Add("Gestión", "Pendientes", null, true, () => AbrirPendientes());
            Add("Gestión", "Proveedores", null, true, () => AbrirProveedores());
            Add("Gestión", "Compras", null, true, () => AbrirCompras());

            // --------------------------
            // CONTABILIDAD (accesos directos)
            // --------------------------
            Add("Contabilidad", "Diario contable (Hub)", "MOD.CONTABILIDAD", true, () => OpenHubWindow(new UI.Vbsir.ContabilidadHubForm(_empresaId, AppState.EmpresaCodigo), requiresEmpresa: true));
            Add("Contabilidad", "Asientos (listado)", "MOD.CONTABILIDAD", true, () => AbrirAsientos());
            Add("Contabilidad", "Plan de cuentas", "MOD.CONTABILIDAD", true, () => AbrirPlanCuentas());
            Add("Contabilidad", "Balance", "MOD.CONTABILIDAD", true, () => AbrirBalance());
            Add("Contabilidad", "Pérdidas y ganancias", "MOD.CONTABILIDAD", true, () => AbrirPyG());
            Add("Contabilidad", "Listado IVA", "MOD.CONTABILIDAD", true, () => AbrirIvaListado());
            Add("Contabilidad", "Configuración fiscal", "MOD.FISCAL", true, () => AbrirConfiguracionFiscal());
            Add("Contabilidad", "Departamentos", "CONTAB.DEPARTAMENTOS", true,
    () => OpenWindow(new LEGYAS.Contabilidad.DepartamentosForm(_empresaId)));

            Add("Contabilidad", "PyG por departamento", "CONTAB.PYG_DEP", true,
                () => OpenWindow(new LEGYAS.Contabilidad.PyGDepartamentoForm(_empresaId)));

            // --------------------------
            // SOPORTE / ADMIN / SEGURIDAD
            // --------------------------
            Add("Sistema", "Soporte", null, false, () => AbrirSoporte());
            Add("Sistema", "Usuarios", "SECURITY.USUARIOS", false, () => AbrirUsuarios());
            Add("Sistema", "Permisos por rol", "SECURITY.PERMISOS", false, () => new Usuarios.PermisosRolForm().ShowDialog(this));
            Add("Sistema", "QA Runner (Circuitos)", "SYS.QA", false,
    () => OpenWindow(new LEGYAS.QA.QaRunnerForm()));

        }

        private void Add(string category, string title, string permission, bool requiresEmpresa, Action exec)
        {
            _nav.Add(new NavEntry
            {
                Path = (category ?? "General").Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).ToArray(),
                Title = title,
                PermissionCode = permission,
                RequiresEmpresa = requiresEmpresa,
                Exec = exec
            });
        }

        private void RenderNavigation(string filter)
        {
            if (treeNav == null) return;

            filter = (filter ?? "").Trim();

            treeNav.BeginUpdate();
            try
            {
                treeNav.Nodes.Clear();

                // Si hay filtro, lista plana en "Resultados"
                if (!string.IsNullOrWhiteSpace(filter))
                {
                    var root = new TreeNode("Resultados");
                    treeNav.Nodes.Add(root);

                    foreach (var e in Filtered(filter))
                        root.Nodes.Add(MakeNode(e));

                    root.Expand();
                    if (root.Nodes.Count > 0)
                        treeNav.SelectedNode = root.Nodes[0];

                    return;
                }

                // Sin filtro: árbol por categorías
                foreach (var grp in AllEntries().GroupBy(e => e.Path.Length > 0 ? e.Path[0] : "General").OrderBy(g => g.Key))
                {
                    var cat = new TreeNode(grp.Key);
                    treeNav.Nodes.Add(cat);

                    foreach (var e in grp.OrderBy(x => x.Title))
                        cat.Nodes.Add(MakeNode(e));

                    cat.Expand();
                }

                if (treeNav.Nodes.Count > 0 && treeNav.Nodes[0].Nodes.Count > 0)
                    treeNav.SelectedNode = treeNav.Nodes[0].Nodes[0];
            }
            finally
            {
                treeNav.EndUpdate();
            }
        }

        private IEnumerable<NavEntry> AllEntries()
        {
            foreach (var e in _nav)
                yield return e;
        }

        private IEnumerable<NavEntry> Filtered(string q)
        {
            q = (q ?? "").Trim().ToLowerInvariant();
            foreach (var e in AllEntries())
            {
                if ((e.Title ?? "").ToLowerInvariant().Contains(q) ||
                    string.Join(" / ", e.Path ?? new string[0]).ToLowerInvariant().Contains(q))
                    yield return e;
            }
        }

        private TreeNode MakeNode(NavEntry e)
        {
            var allowed = IsAllowed(e.PermissionCode);

            var n = new TreeNode(e.Title ?? "")
            {
                Tag = new NodePayload { Entry = e, Allowed = allowed }
            };

            // indicador de empresa requerida
            if (e.RequiresEmpresa) n.Text = n.Text + "  🔒";

            // si no hay permiso, lo dejamos visible pero “gris”
            if (!allowed)
            {
                n.ForeColor = System.Drawing.Color.DimGray;
                n.Text = n.Text + "  ⛔";
            }

            return n;
        }

        private void ExecuteNode(TreeNode node)
        {
            if (node == null) return;

            var payload = node.Tag as NodePayload;
            var e = payload != null ? payload.Entry : (node.Tag as NavEntry);
            var allowed = payload != null ? payload.Allowed : IsAllowed(e != null ? e.PermissionCode : null);

            if (e == null) return;

            if (!allowed)
            {
                MessageBox.Show("No tienes permisos para acceder a: " + e.Title, "LEGYAS",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (e.RequiresEmpresa && !EnsureEmpresaSeleccionada())
                return;

            try
            {
                e.Exec?.Invoke();
                ApplyPermissionsToUi();
            }
            catch (Exception ex)
            {
                MessageBox.Show(e.Title + ": " + ex.Message, "LEGYAS",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool IsAllowed(string code)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(code)) return true;
                return PermissionManager.IsAllowed(code);
            }
            catch
            {
                return true;
            }
        }
    }
}