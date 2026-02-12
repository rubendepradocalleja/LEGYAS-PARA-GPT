// Core/FinalFinalHooks.cs
using System;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace LEGYAS
{
    /// <summary>
    /// Hook FINAL FINAL:
    /// - Inyecta accesos a "Cierre 100%" y "Fiscal Worker" sin tocar hubs/menús existentes.
    /// - Añade atajos de teclado por si la inyección visual no encuentra contenedor.
    /// </summary>
    public static class FinalFinalHooks
    {
        private static bool _attached;

        public static void Attach(Form mainForm)
        {
            if (mainForm == null) return;
            if (_attached) return;
            _attached = true;

            // Hotkeys globales (aunque no se encuentre panel para botones)
            mainForm.KeyPreview = true;
            mainForm.KeyDown += (s, e) =>
            {
                // Ctrl+Shift+F12 => Cierre 100%
                if (e.Control && e.Shift && e.KeyCode == Keys.F12)
                {
                    e.Handled = true;
                    TryOpenToolForm(mainForm, "LEGYAS.Tools.CierreFinalForm");
                }

                // Ctrl+Shift+F11 => Fiscal Worker
                if (e.Control && e.Shift && e.KeyCode == Keys.F11)
                {
                    e.Handled = true;
                    TryOpenToolForm(mainForm, "LEGYAS.Facturacion.FiscalWorkerMonitorForm");
                }
            };

            // Inyección visual al mostrarse
            mainForm.Shown += (s, e) =>
            {
                try
                {
                    InjectButtons(mainForm);
                }
                catch
                {
                    // best-effort
                }
            };
        }

        private static void InjectButtons(Form mainForm)
        {
            // Buscamos un contenedor razonable (FlowLayoutPanel/Panel con botones) donde meter accesos.
            Control host = FindBestButtonHost(mainForm);
            if (host == null) return;

            // Tamaño/estilo base si ya hay botones
            var sampleBtn = host.Controls.OfType<Button>().FirstOrDefault();

            var btnCierre = new Button();
            btnCierre.Text = "Cierre 100%";
            btnCierre.AutoSize = false;
            btnCierre.Width = sampleBtn != null ? sampleBtn.Width : 160;
            btnCierre.Height = sampleBtn != null ? sampleBtn.Height : 34;

            var btnFiscal = new Button();
            btnFiscal.Text = "Fiscal Worker";
            btnFiscal.AutoSize = false;
            btnFiscal.Width = btnCierre.Width;
            btnFiscal.Height = btnCierre.Height;

            if (sampleBtn != null)
            {
                btnCierre.Font = sampleBtn.Font;
                btnFiscal.Font = sampleBtn.Font;
                btnCierre.FlatStyle = sampleBtn.FlatStyle;
                btnFiscal.FlatStyle = sampleBtn.FlatStyle;
            }

            btnCierre.Click += (s, e) => TryOpenToolForm(mainForm, "LEGYAS.Tools.CierreFinalForm");
            btnFiscal.Click += (s, e) => TryOpenToolForm(mainForm, "LEGYAS.Facturacion.FiscalWorkerMonitorForm");

            host.Controls.Add(btnCierre);
            host.Controls.Add(btnFiscal);
        }

        private static void TryOpenToolForm(Form owner, string fullTypeName)
        {
            try
            {
                var t = FindType(fullTypeName);
                if (t == null) return;

                // constructor vacío
                var ctor0 = t.GetConstructor(Type.EmptyTypes);
                if (ctor0 != null)
                {
                    var f = ctor0.Invoke(null) as Form;
                    if (f != null)
                    {
                        f.StartPosition = FormStartPosition.CenterParent;
                        f.Show(owner);
                    }
                    return;
                }

                // si pide Form owner
                var ctor1 = t.GetConstructor(new[] { typeof(Form) });
                if (ctor1 != null)
                {
                    var f = ctor1.Invoke(new object[] { owner }) as Form;
                    if (f != null)
                    {
                        f.StartPosition = FormStartPosition.CenterParent;
                        f.Show(owner);
                    }
                    return;
                }
            }
            catch
            {
                // best-effort
            }
        }

        private static Type FindType(string fullName)
        {
            try
            {
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    try
                    {
                        var t = asm.GetType(fullName, false, true);
                        if (t != null) return t;
                    }
                    catch { }
                }
            }
            catch { }
            return null;
        }

        private static Control FindBestButtonHost(Control root)
        {
            // 1) si hay un contenedor con nombre típico
            var byName =
                FindControlRecursive(root, "pnlTools") ??
                FindControlRecursive(root, "panelTools") ??
                FindControlRecursive(root, "flpTools") ??
                FindControlRecursive(root, "flowTools");

            if (byName != null) return byName;

            // 2) si hay un FlowLayoutPanel con botones
            var flp = FindFirst(root, typeof(FlowLayoutPanel)) as FlowLayoutPanel;
            if (flp != null && flp.Controls.OfType<Button>().Any()) return flp;

            // 3) si hay algún panel con botones
            var panel = FindFirstPanelWithButtons(root);
            return panel;
        }

        private static Control FindFirstPanelWithButtons(Control root)
        {
            foreach (Control c in root.Controls)
            {
                if (c is Panel || c is GroupBox || c is FlowLayoutPanel)
                {
                    if (c.Controls.OfType<Button>().Any())
                        return c;
                }

                var sub = FindFirstPanelWithButtons(c);
                if (sub != null) return sub;
            }
            return null;
        }

        private static Control FindFirst(Control root, Type t)
        {
            foreach (Control c in root.Controls)
            {
                if (t.IsAssignableFrom(c.GetType())) return c;
                var sub = FindFirst(c, t);
                if (sub != null) return sub;
            }
            return null;
        }

        private static Control FindControlRecursive(Control root, string name)
        {
            try
            {
                foreach (Control c in root.Controls)
                {
                    if (string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase))
                        return c;

                    var sub = FindControlRecursive(c, name);
                    if (sub != null) return sub;
                }
            }
            catch { }
            return null;
        }
    }
}
