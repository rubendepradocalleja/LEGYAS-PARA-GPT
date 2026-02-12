using System;
using System.Linq;
using System.Windows.Forms;

namespace LEGYAS.Tools.Export
{
    /// <summary>
    /// Auto-inyección de:
    /// - Export CSV / PDF
    /// - Aplicar / Guardar layout
    /// en TODOS los DataGridView de un formulario.
    /// </summary>
    public static class GridAutoExport
    {
        public static void Enable(Form form, string keyPrefix = null)
        {
            if (form == null) return;

            var prefix = string.IsNullOrWhiteSpace(keyPrefix)
                ? form.GetType().Name.ToUpperInvariant()
                : keyPrefix.Trim();

            AttachRecursive(form, prefix, form.Text);
        }

        private static void AttachRecursive(Control root, string prefix, string formTitle)
        {
            if (root == null) return;

            if (root is DataGridView grid)
            {
                AttachGrid(grid, prefix, formTitle);
                return;
            }

            foreach (Control c in root.Controls)
                AttachRecursive(c, prefix, formTitle);
        }

        private static void AttachGrid(DataGridView grid, string prefix, string formTitle)
        {
            if (grid == null) return;

            // Clave por form + nombre del control
            var gridName = string.IsNullOrWhiteSpace(grid.Name) ? "GRID" : grid.Name;
            var key = $"{prefix}.{gridName}".ToUpperInvariant();

            // Aplicar layout cuando termine el binding
            grid.DataBindingComplete -= Grid_DataBindingComplete;
            grid.DataBindingComplete += Grid_DataBindingComplete;

            // Context menu (no pisamos si ya existe; añadimos items)
            var cms = grid.ContextMenuStrip ?? new ContextMenuStrip();
            if (cms.Items.OfType<ToolStripItem>().Any(i => (i.Tag as string) == "LEGYAS_AUTOEXPORT"))
            {
                grid.ContextMenuStrip = cms;
                return;
            }

            var miExportCsv = new ToolStripMenuItem("Exportar CSV…");
            var miExportPdf = new ToolStripMenuItem("Exportar PDF…");
            var miApplyLayout = new ToolStripMenuItem("Aplicar layout");
            var miSaveLayout = new ToolStripMenuItem("Guardar layout");

            miExportCsv.Click += (s, e) =>
            {
                var owner = grid.FindForm();
                var defName = SafeName(formTitle) + "_" + SafeName(gridName);
                ExportUi.ExportGridToCsv(owner, grid, defName, key);
            };

            miExportPdf.Click += (s, e) =>
            {
                var owner = grid.FindForm();
                var defName = SafeName(formTitle) + "_" + SafeName(gridName);
                ExportUi.ExportGridToPdf(owner, grid, formTitle, defName, key, "");
            };

            miApplyLayout.Click += (s, e) =>
            {
                try { GridLayoutStore.Apply(key, grid); } catch { }
            };

            miSaveLayout.Click += (s, e) =>
            {
                try { GridLayoutStore.Save(key, grid); MessageBox.Show("Layout guardado: " + key, "LEGYAS"); } catch { }
            };

            cms.Items.Insert(0, new ToolStripSeparator());
            cms.Items.Insert(0, miSaveLayout);
            cms.Items.Insert(0, miApplyLayout);
            cms.Items.Insert(0, new ToolStripSeparator());
            cms.Items.Insert(0, miExportPdf);
            cms.Items.Insert(0, miExportCsv);

            // Marca para evitar duplicados
            miExportCsv.Tag = "LEGYAS_AUTOEXPORT";
            miExportPdf.Tag = "LEGYAS_AUTOEXPORT";
            miApplyLayout.Tag = "LEGYAS_AUTOEXPORT";
            miSaveLayout.Tag = "LEGYAS_AUTOEXPORT";

            grid.ContextMenuStrip = cms;

            // Auto-aplicar layout ahora (si ya hay columnas)
            try { GridLayoutStore.Apply(key, grid); } catch { }
        }

        private static void Grid_DataBindingComplete(object sender, DataGridViewBindingCompleteEventArgs e)
        {
            var grid = sender as DataGridView;
            if (grid == null) return;

            // Re-aplica layout tras binding (si existe)
            var form = grid.FindForm();
            var prefix = (form != null ? form.GetType().Name.ToUpperInvariant() : "FORM");
            var gridName = string.IsNullOrWhiteSpace(grid.Name) ? "GRID" : grid.Name;
            var key = $"{prefix}.{gridName}".ToUpperInvariant();

            try { GridLayoutStore.Apply(key, grid); } catch { }
        }

        private static string SafeName(string s)
        {
            s = (s ?? "").Trim();
            if (s.Length == 0) s = "export";
            foreach (var ch in System.IO.Path.GetInvalidFileNameChars())
                s = s.Replace(ch, '_');
            s = s.Replace(' ', '_');
            return s.ToLowerInvariant();
        }
    }
}
