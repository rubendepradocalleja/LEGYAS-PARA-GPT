// REEMPLAZAR ENTERO
using System;
using System.Drawing;
using System.Windows.Forms;
using LEGYAS.Core;
using LEGYAS.Security;
using LEGYAS.Tools.Export;

namespace LEGYAS.UI.Vbsir
{
    /// <summary>
    /// Hub estilo VBSIR.
    /// FIX BESTIAL: al abrir un módulo desde un hub, se inyecta Empresa (SetEmpresa) automáticamente
    /// para que TODO el circuito multiempresa funcione desde los hubs.
    /// </summary>
    public abstract partial class VbsirHubBaseForm : Form
    {
        protected readonly Panel LeftPanel;
        protected readonly Panel RightPanel;
        protected readonly Label TitleLabel;

        public event Action<Form> OpenFormRequested;

        protected VbsirHubBaseForm()
        {
            Font = SystemFonts.MessageBoxFont;
            BackColor = SystemColors.Control;

            var root = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterWidth = 6,
                SplitterDistance = 320
            };

            LeftPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = Color.FromArgb(220, 220, 230),
                Padding = new Padding(12)
            };

            RightPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = SystemColors.Control,
                Padding = new Padding(12)
            };

            root.Panel1.Controls.Add(LeftPanel);
            root.Panel2.Controls.Add(RightPanel);

            Controls.Add(root);

            TitleLabel = new Label
            {
                AutoSize = false,
                Dock = DockStyle.Top,
                Height = 56,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 14f, FontStyle.Bold),
                Padding = new Padding(12, 0, 12, 0),
                BackColor = Color.FromArgb(70, 74, 118),
                ForeColor = Color.White
            };

            Controls.Add(TitleLabel);
            TitleLabel.BringToFront();
        }

        protected Button AddMenuButton(string text, string permissionCode = null)
        {
            var b = new Button
            {
                Text = text,
                Height = 44,
                Dock = DockStyle.Top,
                TextAlign = ContentAlignment.MiddleCenter,
                FlatStyle = FlatStyle.Standard,
                Tag = string.IsNullOrWhiteSpace(permissionCode) ? null : permissionCode
            };

            LeftPanel.Controls.Add(b);
            LeftPanel.Controls.SetChildIndex(b, 0);

            var sep = new Panel { Height = 6, Dock = DockStyle.Top };
            LeftPanel.Controls.Add(sep);
            LeftPanel.Controls.SetChildIndex(sep, 0);

            UiPermissionApplier.Apply(b);
            return b;
        }

        protected void AddSectionTitle(string text)
        {
            var lbl = new Label
            {
                Text = text ?? "",
                Dock = DockStyle.Top,
                Height = 26,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 30, 40)
            };

            var sep = new Panel { Height = 8, Dock = DockStyle.Top };
            LeftPanel.Controls.Add(sep);
            LeftPanel.Controls.SetChildIndex(sep, 0);

            LeftPanel.Controls.Add(lbl);
            LeftPanel.Controls.SetChildIndex(lbl, 0);
        }

        protected void RequestOpen(Form f)
        {
            if (f == null) return;

            // Export/layout automático en cualquier grid de cualquier form
            try { GridAutoExport.Enable(f); } catch { }

            // ✅ FIX: inyectar empresa si el módulo lo soporta
            try
            {
                var aware = f as IModuleEmpresaAware;
                if (aware != null)
                {
                    aware.SetEmpresa(AppState.EmpresaId, AppState.EmpresaCodigo, AppState.EmpresaNombre);
                    // refresh best-effort
                    var refresh = f as IRefreshableModule;
                    if (refresh != null) refresh.Refrescar();
                }
            }
            catch { }

            if (OpenFormRequested != null)
            {
                OpenFormRequested.Invoke(f);
                return;
            }

            // Fallback (por si se usa el hub suelto)
            try
            {
                f.StartPosition = FormStartPosition.CenterParent;
                f.ShowDialog(this);
            }
            catch { }
        }

        protected void InfoNotImplemented(string featureName)
        {
            MessageBox.Show(
                this,
                "Función pendiente en LEGYAS: " + featureName +
                "\n\nDe momento puedes usar export CSV/PDF desde cualquier listado.",
                "LEGYAS",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information
            );
        }

        protected void ApplyPermissions()
        {
            UiPermissionApplier.Apply(this);
        }
    }
}
