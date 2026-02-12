// Archivo: Recambios/RecambiosContableSyncForm.cs
using System;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Data;
using LEGYAS.Utils;

namespace LEGYAS.Recambios
{
    public partial class RecambiosContableSyncForm : Form
    {
        private DateTimePicker _dtDesde;
        private DateTimePicker _dtHasta;
        private Button _btnPreview;
        private Button _btnGenerar;
        private Button _btnExcel;
        private Button _btnPdf;

        private DataGridView _grid;
        private Label _lblInfo;

        private int EmpresaIdSafe => (AppState.EmpresaId > 0) ? AppState.EmpresaId : 0;

        public RecambiosContableSyncForm()
        {
            Text = "Recambios -> Contabilidad (PreAsientos)";
            Width = 1150;
            Height = 680;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Preset();
            Preview();
        }

        private static AccessDb OpenDbSmart()
        {
            if (DbSession.IsReady) return DbSession.OpenDb();
            return AccessDb.OpenMain();
        }

        private void BuildUi()
        {
            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, AutoScroll = true, WrapContents = false };

            _dtDesde = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short };
            _dtHasta = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short };

            _btnPreview = new Button { Text = "Previsualizar", Width = 110 };
            _btnPreview.Click += (s, e) => Preview();

            _btnGenerar = new Button { Text = "Generar PreAsientos", Width = 160 };
            _btnGenerar.Click += (s, e) => Generar();

            _btnExcel = new Button { Text = "Excel", Width = 80 };
            _btnExcel.Click += (s, e) => ExportExcel();

            _btnPdf = new Button { Text = "PDF", Width = 80 };
            _btnPdf.Click += (s, e) => ExportPdf();

            top.Controls.Add(new Label { Text = "Desde:", AutoSize = true, Padding = new Padding(6, 10, 0, 0) });
            top.Controls.Add(_dtDesde);
            top.Controls.Add(new Label { Text = "Hasta:", AutoSize = true, Padding = new Padding(6, 10, 0, 0) });
            top.Controls.Add(_dtHasta);
            top.Controls.Add(_btnPreview);
            top.Controls.Add(_btnGenerar);
            top.Controls.Add(_btnExcel);
            top.Controls.Add(_btnPdf);

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells
            };

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 28 };
            _lblInfo = new Label { Dock = DockStyle.Fill, TextAlign = System.Drawing.ContentAlignment.MiddleLeft };
            bottom.Controls.Add(_lblInfo);

            Controls.Add(_grid);
            Controls.Add(top);
            Controls.Add(bottom);
        }

        private void Preset()
        {
            var today = DateTime.Today;
            _dtHasta.Value = today;
            _dtDesde.Value = new DateTime(today.Year, today.Month, 1);
        }

        private void Preview()
        {
            try
            {
                using (var db = OpenDbSmart())
                {
                    var dt = RecambiosContableSyncService.Preview(
                        db,
                        EmpresaIdSafe,
                        _dtDesde.Value.Date,
                        _dtHasta.Value.Date.AddDays(1).AddSeconds(-1));

                    _grid.DataSource = dt;

                    if (dt.Columns.Contains("TienePreAsiento"))
                    {
                        int total = dt.Rows.Count, con = 0;
                        foreach (DataRow r in dt.Rows)
                            if (r["TienePreAsiento"] != DBNull.Value && (bool)r["TienePreAsiento"]) con++;

                        _lblInfo.Text = $"Registros: {total} | Con pre-asiento: {con} | Pendientes: {Math.Max(0, total - con)}";
                    }
                    else
                    {
                        _lblInfo.Text = $"Registros: {dt.Rows.Count}";
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Preview", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Generar()
        {
            try
            {
                var usuario = !string.IsNullOrWhiteSpace(AppState.UsuarioLogin) ? AppState.UsuarioLogin : Environment.UserName;

                using (var db = OpenDbSmart())
                {
                    var dt = RecambiosContableSyncService.Generate(
                        db,
                        EmpresaIdSafe,
                        _dtDesde.Value.Date,
                        _dtHasta.Value.Date.AddDays(1).AddSeconds(-1),
                        usuario);

                    _grid.DataSource = dt;

                    if (dt.Columns.Contains("INFO"))
                        _lblInfo.Text = Convert.ToString(dt.Rows[0]["INFO"]) ?? "";
                    else
                        _lblInfo.Text = $"Generados: {dt.Rows.Count}";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Generar", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportExcel()
        {
            try
            {
                var dt = _grid.DataSource as DataTable;
                if (dt == null || dt.Rows.Count == 0) return;

                using (var sfd = new SaveFileDialog { Filter = "Excel|*.xlsx", FileName = "Recambios_PreAsientos.xlsx" })
                {
                    if (sfd.ShowDialog(this) == DialogResult.OK)
                        ExcelExport.ExportDataTableToXlsx(dt, sfd.FileName, "Recambios-PreAsientos");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Export Excel", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportPdf()
        {
            try
            {
                var dt = _grid.DataSource as DataTable;
                if (dt == null || dt.Rows.Count == 0) return;

                using (var sfd = new SaveFileDialog { Filter = "PDF|*.pdf", FileName = "Recambios_PreAsientos.pdf" })
                {
                    if (sfd.ShowDialog(this) == DialogResult.OK)
                        PdfExport.ExportDataTableToPdf(dt, sfd.FileName, "Recambios -> PreAsientos");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Export PDF", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
