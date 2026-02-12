// Archivo: Facturacion/FacturasAgrupadasForm.cs  (NUEVO)
using System;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Data;
using LEGYAS.Tools.Export;
using LEGYAS.Utils;

namespace LEGYAS.Facturacion
{
    public sealed class FacturasAgrupadasForm : Form
    {
        private readonly int _empresaId;

        private DataGridView _grid;
        private DateTimePicker _dtDesde;
        private DateTimePicker _dtHasta;
        private CheckBox _chkSoloEmitidas;
        private Button _btnBuscar;
        private Button _btnXlsx;
        private Button _btnPdf;

        public FacturasAgrupadasForm(int empresaId)
        {
            _empresaId = empresaId;

            Text = "Facturación - Facturas agrupadas";
            Width = 1200;
            Height = 700;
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
    Cliente,
    Tipo,
    FormaPago,
    Serie,
    COUNT(*) AS NumFacturas,
    SUM(NZ(Base,0)) AS Base,
    SUM(NZ(Iva,0)) AS Iva,
    SUM(NZ(Total,0)) AS Total
FROM FAC_Facturas
WHERE EmpresaId=? AND Fecha>=? AND Fecha<=?";

                    if (_chkSoloEmitidas.Checked)
                        sql += " AND (Estado='EMITIDA' OR Estado='CONTABILIZADA')";

                    sql += @"
GROUP BY Cliente, Tipo, FormaPago, Serie
ORDER BY Cliente, Tipo, FormaPago, Serie";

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
                MessageBox.Show(this, ex.Message, "Facturas agrupadas", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private DataTable CurrentTable()
        {
            return _grid.DataSource as DataTable;
        }

        private void ExportXlsx()
        {
            var dt = CurrentTable();
            if (dt == null || dt.Rows.Count == 0) { MessageBox.Show(this, "No hay datos.", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }

            using (var sfd = new SaveFileDialog { Filter = "Excel (*.xlsx)|*.xlsx", FileName = "facturas_agrupadas.xlsx" })
            {
                if (sfd.ShowDialog(this) != DialogResult.OK) return;
                ExcelExport.ExportDataTableToXlsx(dt, sfd.FileName, "Agrupadas");
            }
        }

        private void ExportPdf()
        {
            var dt = CurrentTable();
            if (dt == null || dt.Rows.Count == 0) { MessageBox.Show(this, "No hay datos.", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }

            using (var sfd = new SaveFileDialog { Filter = "PDF (*.pdf)|*.pdf", FileName = "facturas_agrupadas.pdf" })
            {
                if (sfd.ShowDialog(this) != DialogResult.OK) return;

                var layout = ReportLayout.FromGrid(_grid, "Facturas agrupadas", $"EmpresaId={_empresaId}  {_dtDesde.Value:dd/MM/yyyy} - {_dtHasta.Value:dd/MM/yyyy}");
                PdfTableExporter.Export(dt, layout, sfd.FileName, new PdfExportOptions { Landscape = true });
            }
        }
    }
}
