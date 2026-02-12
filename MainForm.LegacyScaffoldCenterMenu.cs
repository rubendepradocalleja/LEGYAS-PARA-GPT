using System;
using System.Windows.Forms;
using LEGYAS.Legacy;

namespace LEGYAS
{
    public partial class MainForm
    {
        private bool _legacyScaffoldCenterInstalled;

        private void InstallLegacyScaffoldCenter()
        {
            if (_legacyScaffoldCenterInstalled) return;
            _legacyScaffoldCenterInstalled = true;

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

                var item = new ToolStripMenuItem("Generador masivo (Scaffold Center)...");
                item.Click += (s, e) =>
                {
                    TryOpen("Scaffold Center", () =>
                    {
                        ShowInHost(new LegacyScaffoldCenterForm());
                    });
                };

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
    }
}
