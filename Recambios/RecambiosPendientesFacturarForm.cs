// Archivo: Recambios/RecambiosPendientesFacturarForm.cs  (REEMPLAZAR ENTERO)
// ✅ SALTO GIGANTE: desde aquí facturas albaranes pendientes -> factura + recibo + cobro en 1 click.
using System;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Data;
using LEGYAS.Facturacion;

namespace LEGYAS.Recambios
{
    public partial class RecambiosPendientesFacturarForm : Form
    {
        private DataGridView _grid;
        private DateTimePicker _dtDesde, _dtHasta;
        private Button _btnCargar, _btnAbrirAlb, _btnFactBorrador, _btnEmitirRecibo, _btnEmitirCobrar, _btnCerrar;

        public RecambiosPendientesFacturarForm()
        {
            Text = "Recambios - Albaranes pendientes de facturar";
            Width = 1260;
            Height = 740;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Load += (s, e) => LoadData();
        }

        private static AccessDb OpenDbSmart()
        {
            if (DbSession.IsReady) return DbSession.OpenDb();
            return AccessDb.OpenMain();
        }

        private int EmpresaId => AppState.EmpresaId;

        private void BuildUi()
        {
            var top = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 54,
                Padding = new Padding(8),
                WrapContents = false,
                AutoScroll = true
            };

            _dtDesde = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddMonths(-2) };
            _dtHasta = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short, Value = DateTime.Today };

            _btnCargar = new Button { Text = "Cargar", Width = 90 };
            _btnAbrirAlb = new Button { Text = "Abrir albarán", Width = 105 };
            _btnFactBorrador = new Button { Text = "Factura (borrador)", Width = 135 };
            _btnEmitirRecibo = new Button { Text = "Emitir + Recibo", Width = 120 };
            _btnEmitirCobrar = new Button { Text = "Emitir + Cobrar", Width = 120 };
            _btnCerrar = new Button { Text = "Cerrar", Width = 90 };

            _btnCargar.Click += (s, e) => LoadData();
            _btnAbrirAlb.Click += (s, e) => AbrirAlbaran();
            _btnFactBorrador.Click += (s, e) => Ejecutar(emitirFactura: false, crearRecibo: false, cobrar: false, exportPdf: false);
            _btnEmitirRecibo.Click += (s, e) => Ejecutar(emitirFactura: true, crearRecibo: true, cobrar: false, exportPdf: false);
            _btnEmitirCobrar.Click += (s, e) => Ejecutar(emitirFactura: true, crearRecibo: true, cobrar: true, exportPdf: false);
            _btnCerrar.Click += (s, e) => Close();

            top.Controls.Add(new Label { Text = "Desde:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            top.Controls.Add(_dtDesde);
            top.Controls.Add(new Label { Text = "Hasta:", AutoSize = true, Padding = new Padding(10, 8, 0, 0) });
            top.Controls.Add(_dtHasta);
            top.Controls.Add(_btnCargar);

            top.Controls.Add(new Label { Text = " | ", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            top.Controls.Add(_btnAbrirAlb);
            top.Controls.Add(_btnFactBorrador);
            top.Controls.Add(_btnEmitirRecibo);
            top.Controls.Add(_btnEmitirCobrar);
            top.Controls.Add(_btnCerrar);

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false
            };

            Controls.Add(_grid);
            Controls.Add(top);
        }

        private void LoadData()
        {
            if (EmpresaId <= 0)
            {
                MessageBox.Show(this, "Selecciona una empresa.", "Recambios", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var db = OpenDbSmart())
            {
                var dt = RecambiosReportQueries.AlbaranesPendientesFacturar(
                    db,
                    EmpresaId,
                    _dtDesde.Value.Date,
                    _dtHasta.Value.Date.AddDays(1).AddSeconds(-1)
                );
                _grid.DataSource = dt;
            }
        }

        private long SelectedAlbaranId()
        {
            if (_grid.CurrentRow == null) return 0;
            var rv = _grid.CurrentRow.DataBoundItem as DataRowView;
            if (rv == null) return 0;

            if (rv.Row.Table.Columns.Contains("Id"))
                return ToLong(rv.Row["Id"]);

            return 0;
        }

        private void AbrirAlbaran()
        {
            var albaranId = SelectedAlbaranId();
            if (albaranId <= 0) return;

            using (var f = new AlbaranBorradorForm(albaranId))
                f.ShowDialog(this);

            LoadData();
        }

        private void Ejecutar(bool emitirFactura, bool crearRecibo, bool cobrar, bool exportPdf)
        {
            var albaranId = SelectedAlbaranId();
            if (albaranId <= 0)
            {
                MessageBox.Show(this, "Selecciona un albarán.", "Recambios", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                long facturaId;

                using (var db = OpenDbSmart())
                {
                    facturaId = RecambiosFacturacionCircuitService.CrearFacturaDesdeAlbaran(
                        db,
                        EmpresaId,
                        albaranId,
                        emitirFactura,
                        crearRecibo,
                        cobrar,
                        usuario: AppState.UsuarioLogin
                    );

                    if (exportPdf && facturaId > 0)
                        RecambiosFacturacionCircuitService.ExportarPdfFacturaYRecibo(db, EmpresaId, facturaId);
                }

                if (facturaId > 0)
                {
                    using (var f = new FacturaEditorForm(facturaId))
                        f.ShowDialog(this);
                }

                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Facturar albarán", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static long ToLong(object v)
        {
            try { return Convert.ToInt64(v); } catch { return 0; }
        }
    }
}
