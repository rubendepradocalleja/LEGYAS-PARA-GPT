using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace LEGYAS.Legacy
{
    /// <summary>
    /// Construye un menú completo (tipo VBSIR) a partir de pendientes_legacy.csv.
    /// Resultado: la app "parece completa" porque TODO está navegable desde menú.
    ///
    /// - Agrupa por Module
    /// - Cada item abre el Form real si existe, o placeholder si no
    /// - Muestra estado en el texto (✅ Implementado / ⏳ Pendiente)
    /// - Inserta el menú como "VBSIR" (o el nombre que quieras)
    ///
    /// Compatible .NET Framework 4.8.
    /// </summary>
    public static class LegacyMenuAutoBuilder
    {
        public static ToolStripMenuItem BuildMenu(Action<Form> hostShowInHost, IWin32Window owner, string rootCaption)
        {
            if (string.IsNullOrWhiteSpace(rootCaption)) rootCaption = "VBSIR";

            var root = new ToolStripMenuItem(rootCaption);

            var all = LegacyRegistry.GetAll();
            if (all == null || all.Count == 0)
            {
                root.DropDownItems.Add(new ToolStripMenuItem("(No hay pendientes_legacy.csv)"));
                return root;
            }

            var groups = all
                .GroupBy(f => NormalizeModule(f.Module))
                .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
                .ToList();

            foreach (var g in groups)
            {
                var moduleMenu = new ToolStripMenuItem(g.Key);

                var items = g
                    .OrderByDescending(f => f.Score)
                    .ThenBy(f => f.Caption ?? f.Vb6Form ?? "", StringComparer.OrdinalIgnoreCase)
                    .ToList();

                foreach (var f in items)
                {
                    var text = BuildItemText(f);
                    var mi = new ToolStripMenuItem(text);
                    mi.Tag = f;

                    mi.Click += (s, e) =>
                    {
                        var feat = (s as ToolStripMenuItem)?.Tag as LegacyFeature;
                        if (feat == null) return;
                        LegacyActionRouter.Open(feat, hostShowInHost, owner);
                    };

                    moduleMenu.DropDownItems.Add(mi);
                }

                moduleMenu.DropDownItems.Add(new ToolStripSeparator());
                moduleMenu.DropDownItems.Add(new ToolStripMenuItem("Total: " + items.Count) { Enabled = false });

                root.DropDownItems.Add(moduleMenu);
            }

            root.DropDownItems.Add(new ToolStripSeparator());
            var reload = new ToolStripMenuItem("Recargar pendientes_legacy.csv");
            reload.Click += (s, e) =>
            {
                LegacyRegistry.Reload();
                MessageBox.Show("Recargado. Para ver cambios, reinicia el menú (reinicia la app).",
                    "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };
            root.DropDownItems.Add(reload);

            var palette = new ToolStripMenuItem("Buscar función... (Ctrl+K)");
            palette.Click += (s, e) =>
            {
                using (var dlg = new LegacyCommandPaletteForm())
                {
                    dlg.FeatureChosen += (feature) => LegacyActionRouter.Open(feature, hostShowInHost, owner);
                    dlg.ShowDialog(owner);
                }
            };
            root.DropDownItems.Add(palette);

            return root;
        }

        public static void InstallInto(MenuStrip menuStrip, Action<Form> hostShowInHost, IWin32Window owner,
            string rootCaption, int insertIndex)
        {
            if (menuStrip == null) return;
            if (string.IsNullOrWhiteSpace(rootCaption)) rootCaption = "VBSIR";

            foreach (ToolStripItem it in menuStrip.Items)
            {
                if (string.Equals(it.Text, rootCaption, StringComparison.OrdinalIgnoreCase))
                    return;
            }

            var root = BuildMenu(hostShowInHost, owner, rootCaption);

            if (insertIndex < 0 || insertIndex > menuStrip.Items.Count)
                menuStrip.Items.Add(root);
            else
                menuStrip.Items.Insert(insertIndex, root);
        }

        private static string NormalizeModule(string module)
        {
            module = (module ?? "").Trim();
            return module.Length == 0 ? "(Sin módulo)" : module;
        }

        private static bool IsImplemented(string status)
        {
            if (string.IsNullOrWhiteSpace(status)) return false;
            return status.IndexOf("implement", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string BuildItemText(LegacyFeature f)
        {
            string caption = (f.Caption ?? "").Trim();
            string vb6 = (f.Vb6Form ?? "").Trim();

            string baseText = caption.Length > 0 ? caption : (vb6.Length > 0 ? vb6 : "(sin nombre)");

            string status = (f.Status ?? "").Trim();
            bool ok = IsImplemented(status);

            string badge = ok ? "✅" : "⏳";

            if (ok)
            {
                return badge + " " + baseText;
            }

            string sugg = (f.SuggestedForm ?? "").Trim();
            if (sugg.Length > 0)
                return badge + " " + baseText + "  [" + sugg + "]";

            return badge + " " + baseText;
        }
    }
}
