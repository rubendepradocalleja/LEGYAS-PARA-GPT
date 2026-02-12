using System;
using System.Data;
using System.Windows.Forms;

namespace LEGYAS.Tools.Export
{
    public static class ExportUi
    {
        public static void ExportGridToCsv(IWin32Window owner, DataGridView grid, string defaultName, string layoutKey = null)
        {
            if (grid == null) return;

            if (!string.IsNullOrWhiteSpace(layoutKey))
                GridLayoutStore.Apply(layoutKey, grid);

            var dt = GridToTable(grid);
            if (dt.Rows.Count == 0) { MessageBox.Show("No hay datos."); return; }

            using (var sfd = new SaveFileDialog())
            {
                sfd.Filter = "CSV (*.csv)|*.csv";
                sfd.FileName = (defaultName ?? "export") + ".csv";
                if (sfd.ShowDialog(owner) != DialogResult.OK) return;

                CsvExporter.Export(dt, sfd.FileName);
                MessageBox.Show("Exportado: " + sfd.FileName, "LEGYAS");
            }
        }

        public static void ExportGridToPdf(IWin32Window owner, DataGridView grid, string title, string defaultName, string layoutKey = null, string subtitle = "")
        {
            if (grid == null) return;

            if (!string.IsNullOrWhiteSpace(layoutKey))
                GridLayoutStore.Apply(layoutKey, grid);

            var dt = GridToTable(grid);
            if (dt.Rows.Count == 0) { MessageBox.Show("No hay datos."); return; }

            using (var sfd = new SaveFileDialog())
            {
                sfd.Filter = "PDF (*.pdf)|*.pdf";
                sfd.FileName = (defaultName ?? "export") + ".pdf";
                if (sfd.ShowDialog(owner) != DialogResult.OK) return;

                var layout = ReportLayout.FromGrid(grid, title ?? "", subtitle ?? "");
                PdfTableExporter.Export(dt, layout, sfd.FileName);

                MessageBox.Show("Exportado: " + sfd.FileName, "LEGYAS");
            }
        }

        public static void AttachLayoutMenu(DataGridView grid, string layoutKey)
        {
            GridLayoutStore.AttachContextMenu(grid, layoutKey);
        }

        private static DataTable GridToTable(DataGridView grid)
        {
            var dt = new DataTable("Export");

            var cols = new System.Collections.Generic.List<DataGridViewColumn>();
            foreach (DataGridViewColumn c in grid.Columns)
                if (c.Visible) cols.Add(c);

            cols.Sort((a, b) => a.DisplayIndex.CompareTo(b.DisplayIndex));

            foreach (var c in cols)
            {
                var name = string.IsNullOrWhiteSpace(c.DataPropertyName) ? c.Name : c.DataPropertyName;
                if (!dt.Columns.Contains(name))
                    dt.Columns.Add(name, typeof(string));
            }

            foreach (DataGridViewRow r in grid.Rows)
            {
                if (r.IsNewRow) continue;
                var nr = dt.NewRow();
                for (int i = 0; i < cols.Count; i++)
                {
                    var c = cols[i];
                    var v = r.Cells[c.Name].Value;
                    nr[i] = v == null ? "" : v.ToString();
                }
                dt.Rows.Add(nr);
            }

            return dt;
        }
    }
}
