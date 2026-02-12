// Archivo: Facturacion/FacturasPorLineasForm.cs  (NUEVO)
using System;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Data;
using LEGYAS.Tools.Export;
using LEGYAS.Utils;

namespace LEGYAS.Facturacion
{
    public sealed class FacturasPorLineasForm : Form
    {
        private readonly int _empresaId;

        private DataGridView _grid;
        private DateTimePicker _dtDesde;
        private DateTimePicker _dtHasta;
        private CheckBox _chkSoloEmitidas;
        private Button _btnBuscar;
        private Button _btnXlsx;
        private Button _btnPdf;

        public FacturasPorLineasForm(int empresaId)
        {
            _empresaId = empresaId;

            Text = "Facturación - Facturas por líneas";
            Width = 1400;
            Height = 760;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Load += (s, e) => Buscar();
        }

        private void BuildUi()
        {
            var top = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 56,
                Padding = new Padding(8),
                AutoScroll = true,
                WrapContents = false
            };

            _dtDesde = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddMonths(-1) };
            _dtHasta = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short, Value = DateTime.Today };
            _chkSoloEmitidas = new CheckBox { Text = "Solo emitidas", AutoSize = true, Checked = true };

            _btnBuscar = new Button { Text = "Buscar", Width = 100 };
            _btnBuscar.Click += (s, e) => Buscar();

            _btnXlsx = new Button { Text = "Export XLSX", Width = 110 };
            _btnXlsx.Click += (s, e) => ExportXlsx();

            _btnPdf = new Button { Text = "Export PDF", Width = 110 };
            _btnPdf.Click += (s, e) => ExportPdf();

            top.Controls.Add(new Label { Text = "Desde:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            top.Controls.Add(_dtDesde);
            top.Controls.Add(new Label { Text = "Hasta:", AutoSize = true, Padding = new Padding(12, 8, 0, 0) });
            top.Controls.Add(_dtHasta);
            top.Controls.Add(_chkSoloEmitidas);
            top.Controls.Add(_btnBuscar);
            top.Controls.Add(_btnXlsx);
            top.Controls.Add(_btnPdf);

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                MultiSelect = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoGenerateColumns = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false
            };

            Controls.Add(_grid);
            Controls.Add(top);
        }

        private void Buscar()
        {
            try
            {
                using (var db = DbSession.OpenDb())
                {
                    try { FacturacionBootstrap.Ensure(db); } catch { }

                    var desde = _dtDesde.Value.Date;
                    var hasta = _dtHasta.Value.Date.AddDays(1).AddSeconds(-1);

                    var sql = @"
SELECT
    f.Id AS FacturaId,
    f.Fecha,
    f.Serie,
    f.Numero,
    f.Cliente,
    f.Tipo,
    f.FormaPago,
    l.Orden,
    l.Concepto,
    l.Cantidad,
    l.Precio,
    l.DtoPct,
    l.IvaPct,
    (NZ(l.Cantidad,0) * NZ(l.Precio,0) * (1 - NZ(l.DtoPct,0)/100)) AS BaseLinea,
    (NZ(l.Cantidad,0) * NZ(l.Precio,0) * (1 - NZ(l.DtoPct,0)/100) * (NZ(l.IvaPct,0)/100)) AS IvaLinea,
    (NZ(l.Cantidad,0) * NZ(l.Precio,0) * (1 - NZ(l.DtoPct,0)/100) * (1 + NZ(l.IvaPct,0)/100)) AS TotalLinea
FROM FAC_Facturas AS f
INNER JOIN FAC_FacturaLineas AS l ON f.Id = l.FacturaId
WHERE f.EmpresaId=? AND f.Fecha>=? AND f.Fecha<=?";

                    if (_chkSoloEmitidas.Checked)
                        sql += " AND (f.Estado='EMITIDA' OR f.Estado='CONTABILIZADA')";

                    sql += " ORDER BY f.Fecha DESC, f.Serie, f.Numero, l.Orden, l.Id";

                    var dt = db.Query(sql,
                        AccessDb.P("@p1", _empresaId),
                        AccessDb.P("@p2", desde),
                        AccessDb.P("@p3", hasta));

                    _grid.DataSource = dt;
                    _grid.AutoResizeColumns();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Facturas por líneas", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private DataTable CurrentTable() => _grid.DataSource as DataTable;

        private void ExportXlsx()
        {
            var dt = CurrentTable();
            if (dt == null || dt.Rows.Count == 0) { MessageBox.Show(this, "No hay datos.", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }

            using (var sfd = new SaveFileDialog { Filter = "Excel (*.xlsx)|*.xlsx", FileName = "facturas_por_lineas.xlsx" })
            {
                if (sfd.ShowDialog(this) != DialogResult.OK) return;
                ExcelExport.ExportDataTableToXlsx(dt, sfd.FileName, "Lineas");
            }
        }

        private void ExportPdf()
        {
            var dt = CurrentTable();
            if (dt == null || dt.Rows.Count == 0) { MessageBox.Show(this, "No hay datos.", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }

            using (var sfd = new SaveFileDialog { Filter = "PDF (*.pdf)|*.pdf", FileName = "facturas_por_lineas.pdf" })
            {
                if (sfd.ShowDialog(this) != DialogResult.OK) return;

                var layout = ReportLayout.FromGrid(_grid, "Facturas por líneas", $"EmpresaId={_empresaId}  {_dtDesde.Value:dd/MM/yyyy} - {_dtHasta.Value:dd/MM/yyyy}");
                PdfTableExporter.Export(dt, layout, sfd.FileName, new PdfExportOptions { Landscape = true });
            }
        }
    }
}
