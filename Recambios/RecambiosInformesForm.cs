// Archivo: Recambios/RecambiosInformesForm.cs (REEMPLAZAR ENTERO)
using System;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Data;
using LEGYAS.Utils;

namespace LEGYAS.Recambios
{
    /// <summary>
    /// Informes clave de Recambios (modo VBSIR).
    /// Incluye:
    /// - Diario actividad, Inventario, Excedentes, ABC
    /// - Albaranes pendientes, Piezas pendientes recibir, Movimientos por referencia
    /// - Ventas contado/crédito, Ventas por cliente, Faltas de almacén
    /// - Backorder, Grado servicio (stock vs mínimos), Stock contractual, Gran rotación
    /// </summary>
    public sealed class RecambiosInformesForm : Form
    {
        private DateTimePicker _dtDesde;
        private DateTimePicker _dtHasta;
        private NumericUpDown _numMesesSinMov;
        private TextBox _txtRef;
        private NumericUpDown _numTop;

        private Button _btnCargar;
        private Button _btnExcel;
        private Button _btnPdf;

        private TabControl _tabs;
        private DataGridView _grid;

        private Label _lblInfo;

        public RecambiosInformesForm()
        {
            Text = "Recambios - Informes";
            Width = 1280;
            Height = 740;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Preset();
            LoadCurrentTab();
        }

        private static AccessDb OpenDbSmart()
        {
            if (DbSession.IsReady) return DbSession.OpenDb();
            return AccessDb.OpenMain();
        }

        private void BuildUi()
        {
            var top = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 48,
                AutoScroll = true,
                WrapContents = false,
                Padding = new Padding(8)
            };

            _dtDesde = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short };
            _dtHasta = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short };
            _numMesesSinMov = new NumericUpDown { Width = 70, Minimum = 0, Maximum = 120, Value = 6 };
            _txtRef = new TextBox { Width = 140 };
            _numTop = new NumericUpDown { Width = 70, Minimum = 10, Maximum = 500, Value = 50 };

            _btnCargar = new Button { Text = "Cargar", Width = 110 };
            _btnExcel = new Button { Text = "Excel", Width = 90 };
            _btnPdf = new Button { Text = "PDF", Width = 90 };

            top.Controls.Add(new Label { Text = "Desde:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            top.Controls.Add(_dtDesde);
            top.Controls.Add(new Label { Text = "Hasta:", AutoSize = true, Padding = new Padding(8, 8, 0, 0) });
            top.Controls.Add(_dtHasta);
            top.Controls.Add(new Label { Text = "Meses sin mov:", AutoSize = true, Padding = new Padding(8, 8, 0, 0) });
            top.Controls.Add(_numMesesSinMov);
            top.Controls.Add(new Label { Text = "Ref:", AutoSize = true, Padding = new Padding(8, 8, 0, 0) });
            top.Controls.Add(_txtRef);
            top.Controls.Add(new Label { Text = "Top:", AutoSize = true, Padding = new Padding(8, 8, 0, 0) });
            top.Controls.Add(_numTop);
            top.Controls.Add(_btnCargar);
            top.Controls.Add(_btnExcel);
            top.Controls.Add(_btnPdf);

            _tabs = new TabControl
            {
                Dock = DockStyle.Top,
                Height = 44
            };

            _tabs.TabPages.Add("Diario actividad (valorado)");
            _tabs.TabPages.Add("Inventario (valorado)");
            _tabs.TabPages.Add("Excedentes sin movimiento");
            _tabs.TabPages.Add("Clasificación ABC");
            _tabs.TabPages.Add("Albaranes pendientes facturar");
            _tabs.TabPages.Add("Piezas pendientes recibir");
            _tabs.TabPages.Add("Backorder (pendiente recibir)");
            _tabs.TabPages.Add("Movimientos por referencia");
            _tabs.TabPages.Add("Ventas contado/crédito");
            _tabs.TabPages.Add("Ventas por cliente");
            _tabs.TabPages.Add("Faltas de almacén");
            _tabs.TabPages.Add("Grado servicio (stock)");
            _tabs.TabPages.Add("Stock contractual");
            _tabs.TabPages.Add("Gran rotación (salidas)");

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };

            _lblInfo = new Label { Dock = DockStyle.Bottom, Height = 26, Padding = new Padding(10, 6, 0, 0) };

            Controls.Add(_grid);
            Controls.Add(_lblInfo);
            Controls.Add(_tabs);
            Controls.Add(top);

            _btnCargar.Click += (s, e) => LoadCurrentTab();
            _btnExcel.Click += (s, e) => ExportExcel();
            _btnPdf.Click += (s, e) => ExportPdf();
            _tabs.SelectedIndexChanged += (s, e) => LoadCurrentTab();
        }

        private void Preset()
        {
            var today = DateTime.Today;
            _dtHasta.Value = today;
            _dtDesde.Value = new DateTime(today.Year, today.Month, 1);
        }

        private void LoadCurrentTab()
        {
            try
            {
                var empresaId = AppState.EmpresaId;
                if (empresaId <= 0)
                {
                    _grid.DataSource = null;
                    _lblInfo.Text = "Empresa no seleccionada.";
                    return;
                }

                using (var db = OpenDbSmart())
                {
                    RecambiosBootstrapPlus.Ensure(db);

                    DataTable dt;

                    switch (_tabs.SelectedIndex)
                    {
                        case 0:
                            dt = RecambiosReportQueries.DiarioActividadValorado(db, empresaId, _dtDesde.Value.Date, _dtHasta.Value.Date);
                            break;
                        case 1:
                            dt = RecambiosReportQueries.InventarioValorado(db, empresaId);
                            break;
                        case 2:
                            dt = RecambiosReportQueries.ExcedentesSinMovimiento(db, empresaId, (int)_numMesesSinMov.Value);
                            break;
                        case 3:
                            dt = RecambiosReportQueries.ClasificacionABC(db, empresaId, _dtDesde.Value.Date, _dtHasta.Value.Date);
                            break;

                        case 4:
                            dt = RecambiosReportQueries.AlbaranesPendientesFacturar(db, empresaId, _dtDesde.Value.Date, _dtHasta.Value.Date);
                            break;
                        case 5:
                            dt = RecambiosReportQueries.PiezasPendientesRecibir(db, empresaId, _dtDesde.Value.Date, _dtHasta.Value.Date);
                            break;
                        case 6:
                            dt = RecambiosReportQueries.Backorder(db, empresaId);
                            break;
                        case 7:
                            dt = RecambiosReportQueries.MovimientosPorReferencia(db, empresaId, _txtRef.Text ?? "", _dtDesde.Value.Date, _dtHasta.Value.Date);
                            break;
                        case 8:
                            dt = RecambiosReportQueries.VentasDiariasContadoCredito(db, empresaId, _dtDesde.Value.Date, _dtHasta.Value.Date);
                            break;
                        case 9:
                            dt = RecambiosReportQueries.VentasPorCliente(db, empresaId, _dtDesde.Value.Date, _dtHasta.Value.Date);
                            break;
                        case 10:
                            dt = RecambiosReportQueries.FaltasAlmacen(db, empresaId);
                            break;
                        case 11:
                            dt = RecambiosReportQueries.GradoServicioStock(db, empresaId);
                            break;
                        case 12:
                            dt = RecambiosReportQueries.StockContractual(db, empresaId);
                            break;
                        default:
                            dt = RecambiosReportQueries.GranRotacion(db, empresaId, _dtDesde.Value.Date, _dtHasta.Value.Date, (int)_numTop.Value);
                            break;
                    }

                    _grid.DataSource = dt;
                    _lblInfo.Text = $"{dt.Rows.Count} filas.";
                }
            }
            catch (Exception ex)
            {
                _grid.DataSource = null;
                _lblInfo.Text = "Error: " + ex.Message;
            }
        }

        private void ExportExcel()
        {
            var dt = _grid.DataSource as DataTable;
            if (dt == null || dt.Rows.Count == 0) return;

            using (var sfd = new SaveFileDialog { Filter = "Excel|*.xlsx", FileName = "Recambios_" + _tabs.SelectedTab.Text + ".xlsx" })
            {
                if (sfd.ShowDialog(this) == DialogResult.OK)
                    ExcelExport.ExportDataTableToXlsx(dt, sfd.FileName, "Recambios");
            }
        }

        private void ExportPdf()
        {
            var dt = _grid.DataSource as DataTable;
            if (dt == null || dt.Rows.Count == 0) return;

            using (var sfd = new SaveFileDialog { Filter = "PDF|*.pdf", FileName = "Recambios_" + _tabs.SelectedTab.Text + ".pdf" })
            {
                if (sfd.ShowDialog(this) == DialogResult.OK)
                    PdfExport.ExportDataTableToPdf(dt, sfd.FileName, "Recambios - " + _tabs.SelectedTab.Text);
            }
        }
    }
}
