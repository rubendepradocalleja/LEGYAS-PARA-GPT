using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace LEGYAS.Tools.Export
{
    /// <summary>
    /// Layout persistente (orden, ancho, visible) por clave.
    /// Se guarda en %ProgramData%\LEGYAS\Layouts\<key>.ini
    /// Formato: Name|DisplayIndex|Width|Visible
    /// </summary>
    public static class GridLayoutStore
    {
        public static string LayoutDir =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "LEGYAS", "Layouts");

        private static string PathFor(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("key vacío.");
            Directory.CreateDirectory(LayoutDir);
            var safe = key.Replace(":", "_").Replace("/", "_").Replace("\\", "_").Replace(" ", "_");
            return System.IO.Path.Combine(LayoutDir, safe + ".ini");
        }

        public static void Save(string key, DataGridView grid)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));

            var p = PathFor(key);

            using (var sw = new StreamWriter(p, false))
            {
                foreach (DataGridViewColumn c in grid.Columns)
                {
                    sw.WriteLine($"{c.Name}|{c.DisplayIndex}|{c.Width}|{(c.Visible ? "1" : "0")}");
                }
            }
        }

        public static bool Apply(string key, DataGridView grid)
        {
            if (grid == null) return false;

            var p = PathFor(key);
            if (!File.Exists(p)) return false;

            try
            {
                var lines = File.ReadAllLines(p);
                var states = new List<(string Name, int DisplayIndex, int Width, bool Visible)>();

                foreach (var line in lines)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    var parts = line.Split('|');
                    if (parts.Length < 4) continue;

                    var name = parts[0];
                    int di, w;
                    bool vis;

                    if (!int.TryParse(parts[1], out di)) di = 0;
                    if (!int.TryParse(parts[2], out w)) w = 80;
                    vis = parts[3].Trim() == "1";

                    states.Add((name, di, w, vis));
                }

                // aplica tamaño/visibilidad
                foreach (var s in states)
                {
                    if (!grid.Columns.Contains(s.Name)) continue;
                    var c = grid.Columns[s.Name];
                    try { c.Visible = s.Visible; } catch { }
                    try { c.Width = Math.Max(20, s.Width); } catch { }
                }

                // aplica displayindex al final
                foreach (var s in states.OrderBy(x => x.DisplayIndex))
                {
                    if (!grid.Columns.Contains(s.Name)) continue;
                    try { grid.Columns[s.Name].DisplayIndex = s.DisplayIndex; } catch { }
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        public static void AttachContextMenu(DataGridView grid, string key)
        {
            if (grid == null || string.IsNullOrWhiteSpace(key)) return;

            var cms = new ContextMenuStrip();
            var miLoad = new ToolStripMenuItem("Aplicar layout");
            var miSave = new ToolStripMenuItem("Guardar layout");

            miLoad.Click += (s, e) => { try { Apply(key, grid); } catch { } };
            miSave.Click += (s, e) =>
            {
                try { Save(key, grid); MessageBox.Show("Layout guardado: " + key, "LEGYAS"); } catch { }
            };

            cms.Items.Add(miLoad);
            cms.Items.Add(miSave);

            grid.ContextMenuStrip = cms;
        }
    }
}
