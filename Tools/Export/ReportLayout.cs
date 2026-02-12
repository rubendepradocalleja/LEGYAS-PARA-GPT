using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace LEGYAS.Tools.Export
{
    public enum CellAlign { Left, Center, Right }

    public sealed class ReportColumn
    {
        public string Name { get; set; } = "";
        public string Header { get; set; } = "";
        public float WidthWeight { get; set; } = 1f;
        public CellAlign Align { get; set; } = CellAlign.Left;
        public string Format { get; set; } = ""; // opcional: "0.00", "dd/MM/yyyy", etc.
    }

    public sealed class ReportLayout
    {
        public string Title { get; set; } = "";
        public string Subtitle { get; set; } = "";
        public List<ReportColumn> Columns { get; set; } = new List<ReportColumn>();

        public static ReportLayout FromGrid(DataGridView grid, string title, string subtitle = "")
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));

            // Respeta orden visual + visibles
            var cols = grid.Columns
                .Cast<DataGridViewColumn>()
                .Where(c => c.Visible)
                .OrderBy(c => c.DisplayIndex)
                .ToList();

            var layout = new ReportLayout { Title = title ?? "", Subtitle = subtitle ?? "" };

            foreach (var c in cols)
            {
                var align = CellAlign.Left;
                if (c.DefaultCellStyle.Alignment == DataGridViewContentAlignment.MiddleRight
                    || c.DefaultCellStyle.Alignment == DataGridViewContentAlignment.TopRight
                    || c.DefaultCellStyle.Alignment == DataGridViewContentAlignment.BottomRight)
                    align = CellAlign.Right;
                else if (c.DefaultCellStyle.Alignment == DataGridViewContentAlignment.MiddleCenter
                    || c.DefaultCellStyle.Alignment == DataGridViewContentAlignment.TopCenter
                    || c.DefaultCellStyle.Alignment == DataGridViewContentAlignment.BottomCenter)
                    align = CellAlign.Center;

                layout.Columns.Add(new ReportColumn
                {
                    Name = c.DataPropertyName?.Trim().Length > 0 ? c.DataPropertyName : c.Name,
                    Header = string.IsNullOrWhiteSpace(c.HeaderText) ? c.Name : c.HeaderText,
                    WidthWeight = Math.Max(10f, c.Width), // peso basado en ancho visual
                    Align = align
                });
            }

            // normaliza pesos para evitar números gigantes
            var sum = layout.Columns.Sum(x => x.WidthWeight);
            if (sum > 0)
            {
                foreach (var col in layout.Columns)
                    col.WidthWeight = col.WidthWeight / sum;
            }

            return layout;
        }
    }
}
