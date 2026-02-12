using System;
using System.Drawing;
using System.ComponentModel;
using System.Linq;
using System.Windows.Forms;

using LEGYAS.Contabilidad;
using LEGYAS.Facturacion;
using LEGYAS.Legacy;

using LEGYAS.Tools;

namespace LEGYAS
{
    public partial class MainForm : Form
    {
        private int _empresaId;
        private string _empresaCodigo;
        private string _empresaNombre;
        public MainForm()
        {
            // ------------------------------------------------------------
            // ⚠️ CRÍTICO PARA EL DISEÑADOR :
            // El diseñador instancia el Form y ejecuta InitializeComponent().
            // Si dentro de InitializeComponent() hay algún fallo (Resources, strings, etc.),
            // el diseñador se rompe y enseña la pantalla de error.
            // Para desbloquear: en DesignTime atrapamos el error y retornamos.
            // ------------------------------------------------------------
            bool designTime = (LicenseManager.UsageMode == LicenseUsageMode.Designtime);

            if (designTime)
            {
                try
                {
                    InitializeComponent();
                }
                catch
                {
                    // No bloquear el diseñador.
                }
                return;
            }

            // Runtime normal
            InitializeComponent();

            // Legacy: buscador (Ctrl+K) + menú VBSIR autogenerado
            InstallLegacyCommandPalette();
            InstallLegacyAutoMenu();
            InstallLegacyScaffoldCenter();
            // Si el diseñador no está en uso, aquí ya podemos enganchar eventos con seguridad.
            InitRuntime();
        }

        void InitRuntime()
        {
            _empresaId = 0;
            _empresaCodigo = string.Empty;
            _empresaNombre = string.Empty;

            HookMenu();

            // ✅ Seguridad/permisos (menú + estados)
            try { InstallPermissions(); } catch { }

            // ✅ Nueva navegación única (todo accesible desde aquí)
            try { BuildNavigation(); } catch { }

            Shown += (s, e) =>
            {
                TryLoadEmpresaFromAppState();
                UpdateEmpresaUI();

                // Landing: dashboard (sin InicioForm)
                ShowDashboard();
                ApplyPermissionsToUi();
                InitLicenseWarnings();
            };
        }


        private void HookMenu()
        {
            if (menuStrip1 == null) return;

            HookMenuClick("Archivo", "Salir", (s, e) => Close());
            HookMenuClick("Empresa", "Seleccionar", (s, e) => CambiarEmpresa());

            HookMenuClick("Herramientas", "Buscador", (s, e) => AbrirBuscadorGlobal());

            HookMenuClick("Fiscal", "Configuración", (s, e) => AbrirConfiguracionFiscal());
            HookMenuClick("Fiscal", "Listado", (s, e) => AbrirIvaListado());

            HookMenuClick("Administración", "Usuarios", (s, e) => AbrirUsuarios());
        }

        private void HookMenuClick(string topTextContains, string itemTextContains, EventHandler handler)
        {
            try
            {
                var top = menuStrip1.Items
                    .OfType<ToolStripMenuItem>()
                    .FirstOrDefault(mi => (mi.Text ?? "")
                        .IndexOf(topTextContains, StringComparison.OrdinalIgnoreCase) >= 0);

                if (top == null) return;

                var item = top.DropDownItems
                    .OfType<ToolStripItem>()
                    .FirstOrDefault(it => (it.Text ?? "")
                        .IndexOf(itemTextContains, StringComparison.OrdinalIgnoreCase) >= 0);

                if (item == null) return;

                item.Click -= handler;
                item.Click += handler;
            }
            catch
            {
                // Nunca reventar por el menú
            }
        }

        // -----------------------------
        // EMPRESA
        // -----------------------------
        private void TryLoadEmpresaFromAppState()
        {
            try
            {
                if (AppState.EmpresaId > 0)
                {
                    _empresaId = AppState.EmpresaId;
                    _empresaCodigo = AppState.EmpresaCodigo ?? "";
                    _empresaNombre = AppState.EmpresaNombre ?? "";
                }
            }
            catch { }
        }

        private bool EnsureEmpresaSeleccionada()
        {
            if (_empresaId > 0) return true;

            TryLoadEmpresaFromAppState();
            if (_empresaId > 0) return true;

            return CambiarEmpresa();
        }

        private bool CambiarEmpresa()
        {
            using (var f = new EmpresaForm())
            {
                if (f.ShowDialog(this) != DialogResult.OK)
                    return false;

                var dr = f.EmpresaSeleccionada;
                if (dr == null)
                {
                    MessageBox.Show("No se ha seleccionado empresa.", "LEGYAS",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }

                _empresaId = SafeInt(dr, "ID", "Id", "EMPRESA_ID");
                _empresaCodigo = SafeString(dr, "CODIGO", "Codigo", "COD", "EMPRESA_CODIGO");
                _empresaNombre = SafeString(dr, "NOMBRE", "Nombre", "EMPRESA_NOMBRE");

                UpdateEmpresaUI();
                try { RenderNavigation(txtNavSearch != null ? txtNavSearch.Text : ""); } catch { }
                try { ShowDashboard(); } catch { }
                return true;
            }
        }

        private void UpdateEmpresaUI()
        {
            var txt = (_empresaId > 0)
                ? ("Empresa: " + _empresaCodigo + " - " + _empresaNombre)
                : "Empresa: (no seleccionada)";

            try
            {
                // En el Designer: toolStripStatusLabelEmpresa
                var lbl = FindStatusLabelByName("toolStripStatusLabelEmpresa") ?? FindStatusLabelByName("toolStripStatusEmpresa");
                if (lbl != null) lbl.Text = txt;
            }
            catch { }

            try
            {
                Text = (_empresaId > 0)
                    ? ("LEGYAS  -  " + _empresaCodigo + " - " + _empresaNombre)
                    : "LEGYAS";
            }
            catch { }
        }

        private static int SafeInt(System.Data.DataRow dr, params string[] names)
        {
            foreach (var n in names)
            {
                if (dr == null || dr.Table == null) continue;
                if (dr.Table.Columns.Contains(n) && dr[n] != System.DBNull.Value)
                {
                    int v;
                    if (int.TryParse(Convert.ToString(dr[n]), out v)) return v;
                }
            }
            return 0;
        }

        private static string SafeString(System.Data.DataRow dr, params string[] names)
        {
            foreach (var n in names)
            {
                if (dr == null || dr.Table == null) continue;
                if (dr.Table.Columns.Contains(n) && dr[n] != System.DBNull.Value)
                    return Convert.ToString(dr[n]) ?? "";
            }
            return "";
        }


        private ToolStripStatusLabel FindStatusLabelByName(string name)
        {
            if (statusStrip1 == null) return null;

            foreach (ToolStripItem it in statusStrip1.Items)
            {
                var lbl = it as ToolStripStatusLabel;
                if (lbl != null && string.Equals(lbl.Name, name, StringComparison.Ordinal))
                    return lbl;
            }
            return null;
        }

        private void ShowDashboard()
        {
            if (pnlHost == null) return;

            pnlHost.SuspendLayout();
            try
            {
                pnlHost.Controls.Clear();

                var root = new Panel
                {
                    Dock = DockStyle.Fill,
                    Padding = new Padding(18),
                    AutoScroll = true
                };

                var title = new Label
                {
                    Dock = DockStyle.Top,
                    Height = 46,
                    TextAlign = System.Drawing.ContentAlignment.MiddleLeft,
                    Font = new System.Drawing.Font(SystemFonts.MessageBoxFont.FontFamily, 16f, System.Drawing.FontStyle.Bold),
                    Text = "Panel principal"
                };

                var subtitle = new Label
                {
                    Dock = DockStyle.Top,
                    Height = 30,
                    ForeColor = System.Drawing.Color.DimGray,
                    TextAlign = System.Drawing.ContentAlignment.MiddleLeft,
                    Text = (_empresaId > 0)
                        ? $"Empresa activa: {_empresaCodigo} - {_empresaNombre} (ID={_empresaId})"
                        : "Empresa activa: (no seleccionada)  •  Pulsa \"Empresa\" para seleccionar."
                };

                var tiles = new FlowLayoutPanel
                {
                    Dock = DockStyle.Top,
                    AutoSize = true,
                    WrapContents = true,
                    FlowDirection = FlowDirection.LeftToRight,
                    Padding = new Padding(0),
                    Margin = new Padding(0)
                };

                tiles.Controls.Add(MakeTile("🛠  Taller", () => OpenHubWindow(new LEGYAS.UI.Vbsir.TallerHubForm(), requiresEmpresa: false), requiresEmpresa: false));
                tiles.Controls.Add(MakeTile("📦  Recambios", () => OpenHubWindow(new LEGYAS.UI.Vbsir.RecambiosHubForm(), requiresEmpresa: false), requiresEmpresa: false));
                tiles.Controls.Add(MakeTile("🧾  Facturación", () =>
                {
                    if (!EnsureEmpresaSeleccionada()) return;
                    OpenHubWindow(new LEGYAS.UI.Vbsir.FacturacionHubForm(AppState.EmpresaId), requiresEmpresa: true);
                }, requiresEmpresa: true));
                tiles.Controls.Add(MakeTile("🏦  Recibos", () =>
                {
                    if (!EnsureEmpresaSeleccionada()) return;
                    OpenHubWindow(new LEGYAS.UI.Vbsir.RecibosHubForm(), requiresEmpresa: true);
                }, requiresEmpresa: true));
                tiles.Controls.Add(MakeTile("🧾  Contabilidad", () =>
                {
                    if (!EnsureEmpresaSeleccionada()) return;
                    OpenHubWindow(new LEGYAS.UI.Vbsir.ContabilidadHubForm(_empresaId, AppState.EmpresaCodigo), requiresEmpresa: true);
                }, requiresEmpresa: true));
                tiles.Controls.Add(MakeTile("🚗  Comercial", () =>
                {
                    if (!EnsureEmpresaSeleccionada()) return;
                    OpenHubWindow(new LEGYAS.UI.Vbsir.ComercialHubForm(), requiresEmpresa: true);
                }, requiresEmpresa: true));
                tiles.Controls.Add(MakeTile("📊  Estadística", () => OpenHubWindow(new LEGYAS.UI.Vbsir.EstadisticaHubForm(), requiresEmpresa: false), requiresEmpresa: false));
                tiles.Controls.Add(MakeTile("📑  Centro de informes", () => OpenHubWindow(new LEGYAS.UI.Vbsir.ReportCenterHubForm(), requiresEmpresa: false), requiresEmpresa: false));

                var quick = new FlowLayoutPanel
                {
                    Dock = DockStyle.Top,
                    AutoSize = true,
                    WrapContents = true,
                    FlowDirection = FlowDirection.LeftToRight,
                    Padding = new Padding(0),
                    Margin = new Padding(0)
                };

                quick.Controls.Add(MakeSmallTile("🔎 Buscador global", () => AbrirBuscadorGlobal(), requiresEmpresa: true));
                // orden: title, subtitle, tiles, quick
                root.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 18 });
                root.Controls.Add(quick);
                root.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 12 });
                root.Controls.Add(tiles);
                root.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 14 });
                root.Controls.Add(subtitle);
                root.Controls.Add(title);

                pnlHost.Controls.Add(root);

                ApplyPermissionsToUi();
            }
            finally
            {
                pnlHost.ResumeLayout(true);
            }
        }

        private Button MakeTile(string text, Action onClick, bool requiresEmpresa)
        {
            var b = new Button
            {
                Text = text,
                Width = 260,
                Height = 72,
                Margin = new Padding(6),
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft,
                FlatStyle = FlatStyle.Standard
            };

            b.Click += (s, e) =>
            {
                if (requiresEmpresa && !EnsureEmpresaSeleccionada()) return;
                TryOpen(text, onClick);
            };

            return b;
        }

        private Button MakeSmallTile(string text, Action onClick, bool requiresEmpresa)
        {
            var b = new Button
            {
                Text = text,
                Width = 260,
                Height = 52,
                Margin = new Padding(6),
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft,
                FlatStyle = FlatStyle.Standard
            };

            b.Click += (s, e) =>
            {
                if (requiresEmpresa && !EnsureEmpresaSeleccionada()) return;
                TryOpen(text, onClick);
            };

            return b;
        }

        // -----------------------------
        // HOST
        // -----------------------------
        
        // -----------------------------
        // VENTANAS (modo solicitado: abrir en nueva ventana)
        // -----------------------------
        private void OpenWindow(Form f, bool modal, bool maximize)
        {
            if (f == null) return;

            try
            {
                f.StartPosition = FormStartPosition.CenterScreen;
                if (maximize) f.WindowState = FormWindowState.Maximized;

                if (modal) f.ShowDialog(this);
                else f.Show(this);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OpenWindow(Form f) => OpenWindow(f, modal: false, maximize: true);

        private void OpenHubWindow(LEGYAS.UI.Vbsir.VbsirHubBaseForm hub, bool requiresEmpresa)
        {
            if (hub == null) return;
            if (requiresEmpresa && !EnsureEmpresaSeleccionada()) return;

            // Si el hub pide abrir formularios, los abrimos también como ventana independiente.
            hub.OpenFormRequested += (f) =>
            {
                if (f == null) return;
                OpenWindow(f, modal: false, maximize: true);
            };

            OpenWindow(hub, modal: false, maximize: true);

            try { LEGYAS.Security.UiPermissionApplier.Apply(hub); } catch { }
        }

private void ShowInHost(Control c)
        {
            if (c == null) return;

            // Si no existe host, lo mostramos modal.
            if (pnlHost == null)
            {
                var f0 = c as Form;
                if (f0 != null)
                {
                    f0.StartPosition = FormStartPosition.CenterParent;
                    f0.ShowDialog(this);
                }
                return;
            }

            pnlHost.SuspendLayout();
            try
            {
                pnlHost.Controls.Clear();

                var f = c as Form;
                if (f != null)
                {
                    f.TopLevel = false;
                    f.FormBorderStyle = FormBorderStyle.None;
                    f.Dock = DockStyle.Fill;
                    pnlHost.Controls.Add(f);
                    f.Show();
                    f.BringToFront();
                }
                else
                {
                    c.Dock = DockStyle.Fill;
                    pnlHost.Controls.Add(c);
                    c.BringToFront();
                }
            }
            finally
            {
                pnlHost.ResumeLayout(true);
            }
        }

        private void ShowInHost(Form f) => ShowInHost((Control)f);

        private void TryOpen(string titulo, Action openAction)
        {
            try { openAction(); }
            catch (Exception ex)
            {
                MessageBox.Show(titulo + ": " + ex.Message, "LEGYAS",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // -----------------------------
        // MÓDULOS
        // -----------------------------
        private void AbrirClientes()
        {
            TryOpen("Clientes", () =>
            {
                if (!EnsureEmpresaSeleccionada()) return;
                OpenWindow(new ClientesForm(_empresaId), modal: false, maximize: true);
            });
        }

        private void AbrirExpedientes()
        {
            TryOpen("Expedientes", () =>
            {
                if (!EnsureEmpresaSeleccionada()) return;
                OpenWindow(new ExpedientesForm(_empresaId, _empresaCodigo), modal: false, maximize: true);
            });
        }

        private void AbrirFacturas()
        {
            TryOpen("Facturación", () =>
            {
                if (!EnsureEmpresaSeleccionada()) return;

                LEGYAS.Core.CircuitBootstrapper.EnsureEmpresaCircuit(_empresaId);

                // fiscal (SII/TBAI config/colas) -> OK mantener
                FiscalSchemaService.EnsureFiscalSchemas();

                OpenWindow(new FacturasForm(_empresaId), modal: false, maximize: true);
            });
        }

        private void AbrirProveedores()
        {
            TryOpen("Proveedores", () =>
            {
                if (!EnsureEmpresaSeleccionada()) return;
                OpenWindow(new ProveedoresForm(_empresaId), modal: false, maximize: true);
            });
        }

        private void AbrirCompras()
        {
            TryOpen("Compras", () =>
            {
                if (!EnsureEmpresaSeleccionada()) return;
                OpenWindow(new ComprasForm(_empresaId), modal: false, maximize: true);
            });
        }

        private void AbrirAgenda()
        {
            TryOpen("Agenda", () =>
            {
                if (!EnsureEmpresaSeleccionada()) return;
                OpenWindow(new AgendaForm(_empresaId, _empresaCodigo), modal: false, maximize: true);
            });
        }

        private void AbrirPendientes()
        {
            TryOpen("Pendientes", () =>
            {
                if (!EnsureEmpresaSeleccionada()) return;
                OpenWindow(new PendientesForm(_empresaId, _empresaCodigo), modal: false, maximize: true);
            });
        }

        private void AbrirDiario()
        {
            TryOpen("Diario", () =>
            {
                if (!EnsureEmpresaSeleccionada()) return;
                OpenWindow(new DiarioContableForm(_empresaId, _empresaCodigo), modal: false, maximize: true);
            });
        }

        private void AbrirMayor()
        {
            TryOpen("Mayor", () =>
            {
                if (!EnsureEmpresaSeleccionada()) return;
                OpenWindow(new MayorForm(_empresaId), modal: false, maximize: true);
            });
        }

        private void AbrirSumasSaldos()
        {
            TryOpen("Sumas y Saldos", () =>
            {
                if (!EnsureEmpresaSeleccionada()) return;
                OpenWindow(new SumasSaldosForm(_empresaId), modal: false, maximize: true);
            });
        }



        private void AbrirAsientos()
        {
            TryOpen("Asientos", () =>
            {
                if (!EnsureEmpresaSeleccionada()) return;
                OpenWindow(new AsientosForm(), modal: false, maximize: true);
            });
        }

        private void AbrirPlanCuentas()
        {
            TryOpen("Plan de cuentas", () =>
            {
                if (!EnsureEmpresaSeleccionada()) return;
                OpenWindow(new PlanCuentasForm(_empresaId, _empresaCodigo), modal: false, maximize: true);
            });
        }

        private void AbrirBalance()
        {
            TryOpen("Balance", () =>
            {
                if (!EnsureEmpresaSeleccionada()) return;
                OpenWindow(new BalanceForm(_empresaId), modal: false, maximize: true);
            });
        }

        private void AbrirPyG()
        {
            TryOpen("Pérdidas y Ganancias", () =>
            {
                if (!EnsureEmpresaSeleccionada()) return;
                OpenWindow(new PyGForm(_empresaId), modal: false, maximize: true);
            });
        }

        private void AbrirConfiguracionFiscal()
        {
            TryOpen("Configuración fiscal", () =>
            {
                if (!EnsureEmpresaSeleccionada()) return;
                OpenWindow(new ConfiguracionFiscalForm(_empresaId), modal: true, maximize: false);
            });
        }

        private void AbrirIvaListado()
        {
            TryOpen("Listado IVA", () =>
            {
                if (!EnsureEmpresaSeleccionada()) return;
                OpenWindow(new IvaListadoForm(_empresaId), modal: false, maximize: true);
            });
        }

        private void AbrirUsuarios()
        {
            TryOpen("Usuarios", () => { OpenWindow(new UsuariosForm(), modal: false, maximize: true); });
        }

        private void AbrirBackup()
        {
            TryOpen("Backup", () => { OpenWindow(new BackupForm(), modal: false, maximize: true); });
        }

        private void AbrirBuscadorGlobal()
        {
            TryOpen("Buscador global", () =>
            {
                if (!EnsureEmpresaSeleccionada()) return;
                OpenWindow(new BuscadorGlobalForm(_empresaId, _empresaCodigo), modal: false, maximize: true);
            });
        }

        private void AbrirSoporte()
        {
            TryOpen("Soporte", () => { OpenWindow(new SupportCenterForm(), modal: false, maximize: true); });
        }

        private void AbrirDbExplorer()
        {
            TryOpen("Explorador Access (VBSIR)", () =>
            {
                // Herramienta BESTIAL: abre cualquier MDB/ACCDB, lista tablas, preview y export CSV.
                OpenWindow(new LEGYAS.Tools.AccessDbExplorerForm(), modal: false, maximize: true);
            });
        }
        private void AbrirLegacyLauncher()
        {
            TryOpen("Legacy Launcher", () =>
            {
                var launcher = new LEGYAS.Legacy.LegacyLauncherForm();

                // El launcher ya abre Forms reales o placeholders por su cuenta.
                // No hace falta enganchar eventos aquí.
                ShowInHost(launcher);
            });
        }


    }
}