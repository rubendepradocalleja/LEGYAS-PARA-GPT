// Archivo: Taller/TallerCierreDiaForm.cs  (NUEVO)
using System;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Data;
using LEGYAS.Utils;

namespace LEGYAS.Taller
{
    public sealed class TallerCierreDiaForm : Form
    {
        private DateTimePicker _dtDia;
        private ComboBox _cmbModo;
        private DateTimePicker _dtDesdeHora, _dtHastaHora;
        private Button _btnEjecutar, _btnPdfResumen;

        private TabControl _tabs;
        private DataGridView _gResumen, _gCerradas, _gCheck;

        public TallerCierreDiaForm()
        {
            Text = "Taller - Cierre de día";
            Width = 1200;
            Height = 760;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            ApplyModo();
        }

        private static AccessDb OpenDbSmart() => DbSession.IsReady ? DbSession.OpenDb() : AccessDb.OpenMain();

        private void BuildUi()
        {
            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 50, AutoScroll = true, WrapContents = false };

            _dtDia = new DateTimePicker { Width = 140, Format = DateTimePickerFormat.Short, Value = DateTime.Today };
            _cmbModo = new ComboBox { Width = 140, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbModo.Items.AddRange(new object[] { "Normal", "Matinal", "Especial" });
            _cmbModo.SelectedIndex = 0;
            _cmbModo.SelectedIndexChanged += (s, e) => ApplyModo();

            _dtDesdeHora = new DateTimePicker { Width = 110, Format = DateTimePickerFormat.Time, ShowUpDown = true };
            _dtHastaHora = new DateTimePicker { Width = 110, Format = DateTimePickerFormat.Time, ShowUpDown = true };

            _btnEjecutar = new Button { Text = "Comprobar", Width = 120 };
            _btnEjecutar.Click += (s, e) => Run();

            _btnPdfResumen = new Button { Text = "PDF Resumen", Width = 130 };
            _btnPdfResumen.Click += (s, e) => ExportPdfResumen();

            top.Controls.Add(new Label { Text = "Día:", AutoSize = true, Padding = new Padding(6, 10, 0, 0) });
            top.Controls.Add(_dtDia);
            top.Controls.Add(new Label { Text = "Modo:", AutoSize = true, Padding = new Padding(10, 10, 0, 0) });
            top.Controls.Add(_cmbModo);
            top.Controls.Add(new Label { Text = "Desde:", AutoSize = true, Padding = new Padding(10, 10, 0, 0) });
            top.Controls.Add(_dtDesdeHora);
            top.Controls.Add(new Label { Text = "Hasta:", AutoSize = true, Padding = new Padding(10, 10, 0, 0) });
            top.Controls.Add(_dtHastaHora);
            top.Controls.Add(_btnEjecutar);
            top.Controls.Add(_btnPdfResumen);

            _tabs = new TabControl { Dock = DockStyle.Fill };

            _gResumen = MakeGrid();
            _gCerradas = MakeGrid();
            _gCheck = MakeGrid();

            _tabs.TabPages.Add(new TabPage("Resumen") { Controls = { _gResumen } });
            _tabs.TabPages.Add(new TabPage("Órdenes cerradas") { Controls = { _gCerradas } });
            _tabs.TabPages.Add(new TabPage("Comprobaciones") { Controls = { _gCheck } });

            Controls.Add(_tabs);
            Controls.Add(top);
        }

        private DataGridView MakeGrid()
        {
            return new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells
            };
        }

        private void ApplyModo()
        {
            var day = _dtDia.Value.Date;

            if ((_cmbModo.SelectedItem?.ToString() ?? "Normal") == "Matinal")
            {
                _dtDesdeHora.Value = day.AddHours(6);
                _dtHastaHora.Value = day.AddHours(14);
                _dtDesdeHora.Enabled = false;
                _dtHastaHora.Enabled = false;
            }
            else if ((_cmbModo.SelectedItem?.ToString() ?? "Normal") == "Especial")
            {
                _dtDesdeHora.Enabled = true;
                _dtHastaHora.Enabled = true;

                if (_dtDesdeHora.Value.Date != day) _dtDesdeHora.Value = day.AddHours(8);
                if (_dtHastaHora.Value.Date != day) _dtHastaHora.Value = day.AddHours(20);
            }
            else // Normal
            {
                _dtDesdeHora.Value = day.AddHours(8);
                _dtHastaHora.Value = day.AddHours(20);
                _dtDesdeHora.Enabled = false;
                _dtHastaHora.Enabled = false;
            }
        }

        private (DateTime desde, DateTime hasta) GetRango()
        {
            var day = _dtDia.Value.Date;
            var desde = day.AddHours(_dtDesdeHora.Value.Hour).AddMinutes(_dtDesdeHora.Value.Minute);
            var hasta = day.AddHours(_dtHastaHora.Value.Hour).AddMinutes(_dtHastaHora.Value.Minute);
            if (hasta < desde) hasta = desde.AddHours(8);
            return (desde, hasta);
        }

        private void Run()
        {
            if (AppState.EmpresaId <= 0)
            {
                MessageBox.Show("Selecciona una empresa primero.", "Cierre día", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var (desde, hasta) = GetRango();

            using (var db = OpenDbSmart())
            {
                var svc = new TallerCierreDiaService(db, AppState.EmpresaId);

                _gResumen.DataSource = svc.Resumen(desde, hasta);
                _gCerradas.DataSource = svc.OrdenesCerradas(desde, hasta);
                _gCheck.DataSource = svc.Comprobaciones(desde, hasta);
            }
        }

        private void ExportPdfResumen()
        {
            var dt = _gResumen.DataSource as DataTable;
            if (dt == null || dt.Rows.Count == 0) return;

            using (var sfd = new SaveFileDialog { Filter = "PDF|*.pdf", FileName = "Taller_CierreDia_Resumen.pdf" })
            {
                if (sfd.ShowDialog(this) != DialogResult.OK) return;
                PdfExport.ExportDataTableToPdf(dt, sfd.FileName, "Cierre de día - Resumen");
            }
        }
    }
}
