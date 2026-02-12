using System;
using System.Windows.Forms;
using LEGYAS.Data;

namespace LEGYAS.Recambios
{
    public partial class RecambiosMovimientosPorReferenciaForm : Form
    {
        private DataGridView _grid;
        private DateTimePicker _dtDesde, _dtHasta;
        private TextBox _txtRef;
        private Button _btnBuscar, _btnCerrar;

        public RecambiosMovimientosPorReferenciaForm()
        {
            Text = "Recambios - Movimientos por referencia";
            Width = 1200;
            Height = 720;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
        }

        private static AccessDb OpenDbSmart()
        {
            if (DbSession.IsReady) return DbSession.OpenDb();
            return AccessDb.OpenMain();
        }

        private int EmpresaId { get { return AppState.EmpresaId; } }

        private void BuildUi()
        {
            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(8), WrapContents = false, AutoScroll = true };

            _txtRef = new TextBox { Width = 180 };
            _dtDesde = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddMonths(-3) };
            _dtHasta = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short, Value = DateTime.Today };
            _btnBuscar = new Button { Text = "Buscar" };
            _btnCerrar = new Button { Text = "Cerrar" };

            _btnBuscar.Click += delegate { LoadData(); };
            _txtRef.KeyDown += delegate (object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) LoadData(); };
            _btnCerrar.Click += delegate { Close(); };

            top.Controls.Add(new Label { Text = "Ref:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            top.Controls.Add(_txtRef);
            top.Controls.Add(new Label { Text = "Desde:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            top.Controls.Add(_dtDesde);
            top.Controls.Add(new Label { Text = "Hasta:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            top.Controls.Add(_dtHasta);
            top.Controls.Add(_btnBuscar);
            top.Controls.Add(_btnCerrar);

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect
            };

            Controls.Add(_grid);
            Controls.Add(top);
        }

        private void LoadData()
        {
            string rf = (_txtRef.Text ?? "").Trim();
            if (string.IsNullOrWhiteSpace(rf))
            {
                MessageBox.Show("Indica una referencia.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var db = OpenDbSmart())
            {
                var dt = RecambiosReportQueries.MovimientosPorReferencia(
                    db,
                    EmpresaId,
                    rf,
                    _dtDesde.Value.Date,
                    _dtHasta.Value.Date.AddDays(1).AddSeconds(-1)
                );
                _grid.DataSource = dt;
            }
        }
    }
}
