using System;
using System.Data;
using System.Globalization;
using System.Windows.Forms;
using Legyas.Core;
using LEGYAS.Data;
using LEGYAS.Recambios;

namespace Legyas.Recambios
{
    public partial class RecambiosInventarioReportForm : LegyasModuleForm
    {
        private readonly long _inventarioId;

        private Label _lblHeader;
        private Button _btnCsv, _btnPdf, _btnCerrar;
        private DataGridView _grid;
        private Label _lblTotales;

        private DataTable _dt;

        public RecambiosInventarioReportForm(long inventarioId)
        {
            _inventarioId = inventarioId;

            Text = "Informe Inventario";
            Width = 1200;
            Height = 720;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Load += (s, e) => LoadReport();
        }

        protected override void OnEmpresaChanged()
        {
            LoadReport();
        }

        private void BuildUi()
        {
            var top = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 48,
                Padding = new Padding(10),
                WrapContents = false,
                AutoScroll = true
            };

            _lblHeader = new Label { AutoSize = true, Padding = new Padding(0, 10, 16, 0) };

            _btnCsv = new Button { Text = "Exportar CSV (Excel)", Width = 160 };
            _btnPdf = new Button { Text = "Exportar PDF", Width = 120 };
            _btnCerrar = new Button { Text = "Cerrar", Width = 100 };

            _btnCsv.Click += (s, e) => ExportCsv();
            _btnPdf.Click += (s, e) => ExportPdf();
            _btnCerrar.Click += (s, e) => Close();

            top.Controls.Add(_lblHeader);
            top.Controls.Add(_btnCsv);
            top.Controls.Add(_btnPdf);
            top.Controls.Add(_btnCerrar);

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

            _lblTotales = new Label { Dock = DockStyle.Bottom, Height = 26, Padding = new Padding(10, 4, 0, 0) };

            Controls.Add(_grid);
            Controls.Add(_lblTotales);
            Controls.Add(top);
        }

        private void LoadReport()
        {
            try
            {
                var path = AppDb.ResolveMainDbPath();
                if (string.IsNullOrWhiteSpace(path))
                {
                    _grid.DataSource = null;
                    _lblHeader.Text = "Sin base de datos";
                    _lblTotales.Text = "";
                    return;
                }

                using (var db = new AccessDb(path))
                {
                    var cab = RecambiosInventarioReportService.LoadHeaderOrNull(db, _inventarioId);
                    var fecha = cab != null ? SafeDate(cab["Fecha"], DateTime.MinValue) : DateTime.MinValue;
                    var motivo = cab != null ? Convert.ToString(cab["Motivo"]) ?? "" : "";
                    var estado = cab != null ? Convert.ToString(cab["Estado"]) ?? "" : "";
                    var refe = cab != null ? Convert.ToString(cab["Ref"]) ?? "" : "";

                    _lblHeader.Text =
                        $"Inventario #{_inventarioId}  |  " +
                        (fecha == DateTime.MinValue ? "" : fecha.ToString("dd/MM/yyyy")) +
                        $"  |  {estado}  |  {refe}  |  {motivo}";

                    _dt = RecambiosInventarioReportService.BuildReport(db, _inventarioId);
                }

                _grid.DataSource = _dt;

                // Ocultar ArticuloId si molesta (pero se deja para trazabilidad)
                try
                {
                    if (_grid.Columns.Contains("ArticuloId"))
                        _grid.Columns["ArticuloId"].Visible = false;
                }
                catch { }

                UpdateTotals();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Informe Inventario", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void UpdateTotals()
        {
            if (_dt == null)
            {
                _lblTotales.Text = "";
                return;
            }

            decimal vSistema = 0m, vConteo = 0m, vDif = 0m;

            foreach (DataRow r in _dt.Rows)
            {
                vSistema += SafeDec(r["ValorSistema"]);
                vConteo += SafeDec(r["ValorConteo"]);
                vDif += SafeDec(r["ValorDiferencia"]);
            }

            _lblTotales.Text =
                $"Líneas: {_dt.Rows.Count}   |   " +
                $"Valor sistema: {vSistema.ToString("N2", CultureInfo.CurrentCulture)}   |   " +
                $"Valor conteo: {vConteo.ToString("N2", CultureInfo.CurrentCulture)}   |   " +
                $"Diferencia: {vDif.ToString("N2", CultureInfo.CurrentCulture)}";
        }

        private void ExportCsv()
        {
            if (_dt == null || _dt.Rows.Count == 0)
            {
                MessageBox.Show(this, "No hay datos para exportar.", "CSV", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var sfd = new SaveFileDialog())
            {
                sfd.Filter = "CSV (Excel) (*.csv)|*.csv";
                sfd.FileName = $"Inventario_{_inventarioId}.csv";
                if (sfd.ShowDialog(this) != DialogResult.OK) return;

                TabularExport.ExportCsv(_dt, sfd.FileName, ';');
                MessageBox.Show(this, "CSV exportado correctamente.", "CSV", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void ExportPdf()
        {
            if (_dt == null || _dt.Rows.Count == 0)
            {
                MessageBox.Show(this, "No hay datos para exportar.", "PDF", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var sfd = new SaveFileDialog())
            {
                sfd.Filter = "PDF (*.pdf)|*.pdf";
                sfd.FileName = $"Inventario_{_inventarioId}.pdf";
                if (sfd.ShowDialog(this) != DialogResult.OK) return;

                var title = $"Inventario #{_inventarioId}";
                var subtitle = _lblHeader.Text;

                TabularExport.ExportPdfMonospace(title, subtitle, _dt, sfd.FileName);
                MessageBox.Show(this, "PDF exportado correctamente.", "PDF", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private static decimal SafeDec(object o)
        {
            try
            {
                if (o == null || o == DBNull.Value) return 0m;
                return Convert.ToDecimal(o);
            }
            catch { return 0m; }
        }

        private static DateTime SafeDate(object o, DateTime fallback)
        {
            try
            {
                if (o == null || o == DBNull.Value) return fallback;
                return Convert.ToDateTime(o);
            }
            catch { return fallback; }
        }
    }
}
