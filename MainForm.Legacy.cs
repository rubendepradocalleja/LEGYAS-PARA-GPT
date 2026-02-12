using System;
using System.Linq;
using System.Windows.Forms;
using LEGYAS.Legacy;

using System.ComponentModel;
using System.Reflection;
using LEGYAS.UI.Vbsir;
namespace LEGYAS
{
    /// <summary>
    /// Menú Herramientas: accesos Legacy (sin tocar Designer).
    /// IMPORTANTE: solo hay UN override de OnShown aquí para evitar CS0111.
    /// </summary>
    public partial class MainForm
    {
        private bool _legacyMenusAdded;
        private bool _hubGuardsInstalled;

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);

            if (_legacyMenusAdded) return;
            _legacyMenusAdded = true;

            InstallHubGuardsOnce();

            AddLegacyToolsMenu();
            AddLegacyLauncherMenu();
        }

        private void AddLegacyToolsMenu()
        {
            var herramientas = FindHerramientasMenu();
            if (herramientas == null) return;

            // evitar duplicados
            if (herramientas.DropDownItems.Cast<ToolStripItem>().Any(x => x != null && x.Text == "Cobertura VBSIR (Legacy)"))
                return;

            if (herramientas.DropDownItems.Count > 0 && !(herramientas.DropDownItems[herramientas.DropDownItems.Count - 1] is ToolStripSeparator))
                herramientas.DropDownItems.Add(new ToolStripSeparator());

            var itemCoverage = new ToolStripMenuItem("Cobertura VBSIR (Legacy)");
            itemCoverage.Click += (s, e) => TryOpen("Cobertura VBSIR (Legacy)", () => ShowInHost(new LegacyCoverageForm()));
            herramientas.DropDownItems.Add(itemCoverage);

            var itemPend = new ToolStripMenuItem("Pendientes VBSIR (Legacy)");
            itemPend.Click += (s, e) => TryOpen("Pendientes VBSIR (Legacy)", () => ShowInHost(new LegacyPendientesForm()));
            herramientas.DropDownItems.Add(itemPend);

            var itemImport = new ToolStripMenuItem("Legacy: importar fuentes VB6 y generar CSV…");
            itemImport.Click += (s, e) => TryOpen("Importar VB6 (Legacy)", () => ShowInHost(new LegacyImportVb6SourcesForm()));
            herramientas.DropDownItems.Add(itemImport);
        }

        private void AddLegacyLauncherMenu()
        {
            var herramientas = FindHerramientasMenu();
            if (herramientas == null) return;

            // evitar duplicados
            if (herramientas.DropDownItems.Cast<ToolStripItem>().Any(x => x != null && x.Text == "Legacy: Lanzador completo…"))
                return;

            if (herramientas.DropDownItems.Count > 0 && !(herramientas.DropDownItems[herramientas.DropDownItems.Count - 1] is ToolStripSeparator))
                herramientas.DropDownItems.Add(new ToolStripSeparator());

            var launcher = new ToolStripMenuItem("Legacy: Lanzador completo…");
            launcher.Click += (s, e) => TryOpen("Legacy Launcher", () => ShowInHost(new LegacyLauncherForm()));
            herramientas.DropDownItems.Add(launcher);
        }

        /// <summary>
        /// Recta final: proteger hubs que requieren empresa (Taller/Recambios).
        /// Se ejecuta una sola vez y rehace los Click de los botones.
        /// </summary>
        private void InstallHubGuardsOnce()
        {
            if (_hubGuardsInstalled) return;
            _hubGuardsInstalled = true;

            try
            {
                // NOTA: estos campos/métodos existen en MainForm.VbsirHubs.cs (misma clase parcial)
                RewireClick(_btnHubTaller, () =>
                {
                    if (!EnsureEmpresaSeleccionada()) return;
                    OpenHub(new TallerHubForm());
                });

                RewireClick(_btnHubRecambios, () =>
                {
                    if (!EnsureEmpresaSeleccionada()) return;
                    OpenHub(new RecambiosHubForm());
                });
            }
            catch
            {
                // no romper por guard
            }
        }

        private static void RewireClick(Control control, Action action)
        {
            if (control == null || action == null) return;

            // Eliminar handlers previos de Click.
            try
            {
                object eventClickKey =
                    typeof(Control).GetField("EventClick", BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null);

                PropertyInfo eventsProp =
                    typeof(Component).GetProperty("Events", BindingFlags.Instance | BindingFlags.NonPublic);

                var list = eventsProp?.GetValue(control) as EventHandlerList;

                if (eventClickKey != null && list != null)
                {
                    var existing = list[eventClickKey];
                    if (existing != null)
                        list.RemoveHandler(eventClickKey, existing);
                }
            }
            catch
            {
                // si no se puede limpiar, seguimos
            }

            control.Click += (s, e) => action();
        }

        private ToolStripMenuItem FindHerramientasMenu()
        {
            if (MainMenuStrip == null) return null;

            foreach (ToolStripMenuItem item in MainMenuStrip.Items)
            {
                if (item == null) continue;

                if (string.Equals(item.Name, "herramientasToolStripMenuItem", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(item.Text, "Herramientas", StringComparison.OrdinalIgnoreCase))
                    return item;
            }

            return null;
        }
    }
}