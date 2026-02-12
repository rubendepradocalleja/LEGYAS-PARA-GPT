using System;
using System.Windows.Forms;
using LEGYAS.Data;

namespace LEGYAS.Recambios
{
    public partial class RecambiosPendientesRecibirForm : Form
    {
        private DataGridView _grid;
        private DateTimePicker _dtDesde, _dtHasta;
        private Button _btnCargar, _btnCerrar;

        public RecambiosPendientesRecibirForm()
        {
            Text = "Recambios - Piezas pendientes de recibir";
            Width = 1200;
            Height = 720;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Load += delegate { LoadData(); };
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

            _dtDesde = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddMonths(-2) };
            _dtHasta = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short, Value = DateTime.Today };
            _btnCargar = new Button { Text = "Cargar" };
            _btnCerrar = new Button { Text = "Cerrar" };

            _btnCargar.Click += delegate { LoadData(); };
            _btnCerrar.Click += delegate { Close(); };

            top.Controls.Add(new Label { Text = "Desde:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            top.Controls.Add(_dtDesde);
            top.Controls.Add(new Label { Text = "Hasta:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            top.Controls.Add(_dtHasta);
            top.Controls.Add(_btnCargar);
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
            using (var db = OpenDbSmart())
            {
                var dt = RecambiosReportQueries.PiezasPendientesRecibir(
                    db,
                    EmpresaId,
                    _dtDesde.Value.Date,
                    _dtHasta.Value.Date.AddDays(1).AddSeconds(-1)
                );
                _grid.DataSource = dt;
            }
        }
    }
}
