// Archivo: Recambios/RecambiosDocumentosListForm.cs
using System;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Data;
using LEGYAS.Utils;

namespace LEGYAS.Recambios
{
    public partial class RecambiosDocumentosListForm : Form
    {
        private DateTimePicker _dtDesde;
        private DateTimePicker _dtHasta;
        private ComboBox _cboTipo;
        private TextBox _txtSerie;

        private Button _btnCargar;
        private Button _btnAbrir;
        private Button _btnNuevo;
        private Button _btnExcel;
        private Button _btnPdf;

        private DataGridView _grid;
        private Label _lblInfo;

        private int EmpresaIdSafe => (AppState.EmpresaId > 0) ? AppState.EmpresaId : 0;

        public RecambiosDocumentosListForm()
        {
            Text = "Recambios - Documentos";
            Width = 1200;
            Height = 700;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Preset();
            LoadData();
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

            _cboTipo = new ComboBox { Width = 140, DropDownStyle = ComboBoxStyle.DropDownList };
            _cboTipo.Items.Add("(Todos)");
            _cboTipo.Items.Add("VENTA");
            _cboTipo.Items.Add("ENTRADA");
            _cboTipo.Items.Add("SALIDA");
            _cboTipo.Items.Add("DEVOLUCION");
            _cboTipo.Items.Add("ENTCEN");
            _cboTipo.Items.Add("SALCEN");
            _cboTipo.Items.Add("SALINT");
            _cboTipo.SelectedIndex = 0;

            _txtSerie = new TextBox { Width = 70, Text = "" };

            _btnCargar = new Button { Text = "Cargar", Width = 90 };
            _btnCargar.Click += (s, e) => LoadData();

            _btnNuevo = new Button { Text = "Nuevo", Width = 90 };
            _btnNuevo.Click += (s, e) => NewDoc();

            _btnAbrir = new Button { Text = "Abrir", Width = 90 };
            _btnAbrir.Click += (s, e) => OpenSelected();

            _btnExcel = new Button { Text = "Excel", Width = 80 };
            _btnExcel.Click += (s, e) => ExportExcel();

            _btnPdf = new Button { Text = "PDF", Width = 80 };
            _btnPdf.Click += (s, e) => ExportPdf();

            top.Controls.Add(new Label { Text = "Desde:", AutoSize = true, Padding = new Padding(6, 10, 0, 0) });
            top.Controls.Add(_dtDesde);
            top.Controls.Add(new Label { Text = "Hasta:", AutoSize = true, Padding = new Padding(6, 10, 0, 0) });
            top.Controls.Add(_dtHasta);
            top.Controls.Add(new Label { Text = "Tipo:", AutoSize = true, Padding = new Padding(10, 10, 0, 0) });
            top.Controls.Add(_cboTipo);
            top.Controls.Add(new Label { Text = "Serie:", AutoSize = true, Padding = new Padding(10, 10, 0, 0) });
            top.Controls.Add(_txtSerie);

            top.Controls.Add(_btnCargar);
            top.Controls.Add(_btnNuevo);
            top.Controls.Add(_btnAbrir);
            top.Controls.Add(_btnExcel);
            top.Controls.Add(_btnPdf);

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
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

        private void LoadData()
        {
            try
            {
                using (var db = OpenDbSmart())
                {
                    var tipo = _cboTipo.SelectedIndex <= 0 ? "" : (Convert.ToString(_cboTipo.SelectedItem) ?? "");
                    var serie = (_txtSerie.Text ?? "").Trim();

                    var dt = RecambiosDocService.GetDocumentos(
                        db,
                        EmpresaIdSafe,
                        _dtDesde.Value.Date,
                        _dtHasta.Value.Date.AddDays(1).AddSeconds(-1),
                        tipo,
                        serie);

                    _grid.DataSource = dt;
                    _lblInfo.Text = $"Registros: {dt.Rows.Count}";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Cargar", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void NewDoc()
        {
            using (var f = new RecambiosDocumentoForm())
                f.ShowDialog(this);

            LoadData();
        }

        private void OpenSelected()
        {
            try
            {
                if (_grid.CurrentRow == null) return;
                var drv = _grid.CurrentRow.DataBoundItem as DataRowView;
                if (drv == null) return;

                var id = Convert.ToInt64(drv["Id"]);
                using (var f = new RecambiosDocumentoForm(id, true))
                    f.ShowDialog(this);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Abrir", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportExcel()
        {
            var dt = _grid.DataSource as DataTable;
            if (dt == null || dt.Rows.Count == 0) return;

            using (var sfd = new SaveFileDialog { Filter = "Excel|*.xlsx", FileName = "Recambios_Documentos.xlsx" })
            {
                if (sfd.ShowDialog(this) == DialogResult.OK)
                    ExcelExport.ExportDataTableToXlsx(dt, sfd.FileName, "Documentos");
            }
        }

        private void ExportPdf()
        {
            var dt = _grid.DataSource as DataTable;
            if (dt == null || dt.Rows.Count == 0) return;

            using (var sfd = new SaveFileDialog { Filter = "PDF|*.pdf", FileName = "Recambios_Documentos.pdf" })
            {
                if (sfd.ShowDialog(this) == DialogResult.OK)
                    PdfExport.ExportDataTableToPdf(dt, sfd.FileName, "Recambios - Documentos");
            }
        }
    }
}
