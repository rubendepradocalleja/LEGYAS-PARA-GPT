using System;
using System.Windows.Forms;
using LEGYAS.Legacy;

namespace LEGYAS
{
    public partial class MainForm
    {
        private bool _legacyPaletteInstalled;

        private void InstallLegacyCommandPalette()
        {
            if (_legacyPaletteInstalled) return;
            _legacyPaletteInstalled = true;

            try
            {
                KeyPreview = true;
                KeyDown += MainForm_KeyDown_LegacyPalette;
            }
            catch { }

            try
            {
                if (menuStrip1 == null) return;

                ToolStripMenuItem tools = null;
                foreach (ToolStripItem it in menuStrip1.Items)
                {
                    var mi = it as ToolStripMenuItem;
                    if (mi == null) continue;

                    if ((mi.Text ?? "").IndexOf("Herramientas", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        tools = mi;
                        break;
                    }
                }

                if (tools == null) return;

                var item = new ToolStripMenuItem("Buscar función... (Ctrl+K)");
                item.Click += (s, e) => OpenLegacyCommandPalette();

                // Evitar duplicados si recompilas mucho
                foreach (ToolStripItem it in tools.DropDownItems)
                {
                    if (string.Equals(it.Text, item.Text, StringComparison.OrdinalIgnoreCase))
                        return;
                }

                tools.DropDownItems.Insert(0, item);
            }
            catch
            {
            }
        }

        private void MainForm_KeyDown_LegacyPalette(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.K)
            {
                e.Handled = true;
                OpenLegacyCommandPalette();
            }
        }

        private void OpenLegacyCommandPalette()
        {
            TryOpen("Buscar función", () =>
            {
                using (var dlg = new LegacyCommandPaletteForm())
                {
                    dlg.FeatureChosen += (feature) =>
                    {
                        LegacyActionRouter.Open(feature, f => ShowInHost(f), this);
                    };

                    dlg.ShowDialog(this);
                }
            });
        }
    }
}
