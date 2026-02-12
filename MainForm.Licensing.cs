using System;
using System.Linq;
using System.Windows.Forms;
using LEGYAS.Security.Licensing;

namespace LEGYAS
{
    public partial class MainForm
    {
        private ToolStripStatusLabel _licStatusLabel;
        private Timer _licTimer;

        private void InitLicenseWarnings()
        {
            try
            {
                // 1) Aviso (1 vez al día) si caduca pronto
                LicenseNotice.TryShowDailyWarning(this);

                // 2) Menú: Sistema -> Licencia...
                InstallLicenseMenu();

                // 3) Indicador permanente abajo
                InstallLicenseStatusStrip();

                // 4) Blindaje: recheck periódico
                StartLicenseEnforcer();
            }
            catch { }
        }

        private void InstallLicenseMenu()
        {
            try
            {
                if (menuStrip1 == null) return;

                // Buscar/crear menú "Sistema"
                ToolStripMenuItem sistema = null;
                foreach (ToolStripItem it in menuStrip1.Items)
                {
                    var mi = it as ToolStripMenuItem;
                    if (mi == null) continue;

                    var t = (mi.Text ?? "").Replace("&", "").Trim();
                    if (string.Equals(t, "Sistema", StringComparison.OrdinalIgnoreCase))
                    {
                        sistema = mi;
                        break;
                    }
                }

                if (sistema == null)
                {
                    sistema = new ToolStripMenuItem("&Sistema");
                    menuStrip1.Items.Add(sistema);
                }

                // Evitar duplicados
                foreach (ToolStripItem it in sistema.DropDownItems)
                {
                    var mi = it as ToolStripMenuItem;
                    if (mi == null) continue;
                    var t = (mi.Text ?? "").Replace("&", "").Trim();
                    if (string.Equals(t, "Licencia...", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(t, "Licencia", StringComparison.OrdinalIgnoreCase))
                        return;
                }

                var licItem = new ToolStripMenuItem("Licencia...");
                licItem.Click += (s, e) => OpenLicenseManager();

                sistema.DropDownItems.Add(new ToolStripSeparator());
                sistema.DropDownItems.Add(licItem);

                // (Opcional) texto informativo del menú (no clickable)
                var check = LicenseService.CheckCurrentLicense();
                var info = new ToolStripMenuItem(LicenseUiText.BuildMenuInfo(check));
                info.Enabled = false;
                sistema.DropDownItems.Add(info);
            }
            catch { }
        }

        private void OpenLicenseManager()
        {
            try
            {
                var check = LicenseService.CheckCurrentLicense();
                using (var f = new LicenseForm(check))
                {
                    f.ShowDialog(this);
                }

                // refrescar estado tras cerrar
                RefreshLicenseUi();

                // si tras renovar queda inválida, forzamos circuito gate
                var after = LicenseService.CheckCurrentLicense();
                if (!after.IsValid)
                {
                    if (!LicenseGate.EnsureValidOrExit(this))
                    {
                        try { Close(); } catch { }
                    }
                }
            }
            catch { }
        }

        private void InstallLicenseStatusStrip()
        {
            try
            {
                // 1) Si ya existe un statusStrip en el diseñador, lo usamos.
                StatusStrip ss = null;
                foreach (Control c in this.Controls)
                {
                    ss = c as StatusStrip;
                    if (ss != null) break;
                }

                // 2) Si no existe, lo creamos (sin tocar Designer)
                if (ss == null)
                {
                    ss = new StatusStrip();
                    ss.Dock = DockStyle.Bottom;
                    this.Controls.Add(ss);
                }

                // Evitar duplicados
                foreach (ToolStripItem it in ss.Items)
                {
                    var lbl = it as ToolStripStatusLabel;
                    if (lbl != null && (lbl.Name == "lblLicStatus" || (lbl.Text ?? "").StartsWith("Licencia:", StringComparison.OrdinalIgnoreCase)))
                    {
                        _licStatusLabel = lbl;
                        RefreshLicenseUi();
                        return;
                    }
                }

                _licStatusLabel = new ToolStripStatusLabel();
                _licStatusLabel.Name = "lblLicStatus";
                _licStatusLabel.Spring = false;

                ss.Items.Add(new ToolStripStatusLabel { Spring = true }); // empuja a la derecha
                ss.Items.Add(_licStatusLabel);

                RefreshLicenseUi();
            }
            catch { }
        }

        private void RefreshLicenseUi()
        {
            try
            {
                if (_licStatusLabel == null) return;

                var check = LicenseService.CheckCurrentLicense();
                _licStatusLabel.Text = LicenseUiText.BuildStatusText(check);

                // Cambios suaves (sin colores agresivos). Si quieres colores, lo hacemos.
                // _licStatusLabel.ForeColor = (check.IsValid && check.DaysLeft <= 3) ? Color.DarkRed : SystemColors.ControlText;
            }
            catch { }
        }

        private void StartLicenseEnforcer()
        {
            try
            {
                if (_licTimer != null) return;

                _licTimer = new Timer();
                _licTimer.Interval = 5 * 60 * 1000; // cada 5 minutos
                _licTimer.Tick += (s, e) =>
                {
                    try
                    {
                        RefreshLicenseUi();

                        var check = LicenseService.CheckCurrentLicense();
                        if (!check.IsValid)
                        {
                            // Si se vuelve inválida en runtime, forzamos el circuito gate
                            if (!LicenseGate.EnsureValidOrExit(this))
                            {
                                try { Close(); } catch { }
                            }
                        }
                    }
                    catch { }
                };
                _licTimer.Start();
            }
            catch { }
        }
    }
}
