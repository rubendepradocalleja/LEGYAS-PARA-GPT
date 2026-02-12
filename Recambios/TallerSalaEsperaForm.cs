// NUEVO: Taller/TallerSalaEsperaForm.cs
using System;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Config;
using LEGYAS.Data;

namespace LEGYAS.Taller
{
    /// <summary>
    /// Sala de espera (VBSIR) - vista de citas del día y cambio rápido de estado.
    /// Texto de publicidad: parámetro TALLER_SALA_TEXTO.
    /// </summary>
    public sealed class TallerSalaEsperaForm : Form
    {
        private DataGridView _grid;
        private TextBox _txtMensaje;
        private Button _btnGuardarMensaje;
        private Button _btnRefrescar;

        private Button _btnEspera;
        private Button _btnTaller;
        private Button _btnFinalizar;

        public TallerSalaEsperaForm()
        {
            Text = "Taller - Sala de espera";
            Width = 1200;
            Height = 720;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Load += (s, e) => { LoadMensaje(); LoadCitasHoy(); };
        }

        private static AccessDb OpenDbSmart()
        {
            if (DbSession.IsReady) return DbSession.OpenDb();
            return AccessDb.OpenMain();
        }

        private void BuildUi()
        {
            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, AutoScroll = true, WrapContents = false, Padding = new Padding(8) };

            _btnRefrescar = new Button { Text = "Refrescar", Width = 100 };
            _btnRefrescar.Click += (s, e) => LoadCitasHoy();

            _btnEspera = new Button { Text = "Marcar EN_ESPERA", Width = 150 };
            _btnEspera.Click += (s, e) => SetEstadoSeleccion("EN_ESPERA");

            _btnTaller = new Button { Text = "Marcar EN_TALLER", Width = 150 };
            _btnTaller.Click += (s, e) => SetEstadoSeleccion("EN_TALLER");

            _btnFinalizar = new Button { Text = "Marcar FINALIZADA", Width = 160 };
            _btnFinalizar.Click += (s, e) => SetEstadoSeleccion("FINALIZADA");

            top.Controls.Add(_btnRefrescar);
            top.Controls.Add(_btnEspera);
            top.Controls.Add(_btnTaller);
            top.Controls.Add(_btnFinalizar);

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

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 140, Padding = new Padding(8) };

            _txtMensaje = new TextBox { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical };
            _btnGuardarMensaje = new Button { Text = "Guardar texto publicidad", Dock = DockStyle.Right, Width = 200 };
            _btnGuardarMensaje.Click += (s, e) => SaveMensaje();

            bottom.Controls.Add(_txtMensaje);
            bottom.Controls.Add(_btnGuardarMensaje);

            Controls.Add(_grid);
            Controls.Add(bottom);
            Controls.Add(top);
        }

        private void LoadCitasHoy()
        {
            if (AppState.EmpresaId <= 0)
            {
                _grid.DataSource = null;
                return;
            }

            using (var db = OpenDbSmart())
            {
                TallerCitasBootstrap.Ensure(db);

                var d1 = DateTime.Today;
                var d2 = DateTime.Today.AddDays(1).AddSeconds(-1);

                var dt = db.Query(
                    "SELECT Id, Hora, Estado, ClienteNombre, Telefono, VehiculoMatricula, VehiculoModelo, Km, OrdenId, Observ " +
                    "FROM TL_Citas WHERE EmpresaId=? AND Fecha>=? AND Fecha<=? " +
                    "AND (Nz(Estado,'')<>'ANULADA') " +
                    "ORDER BY Hora, Id",
                    AccessDb.P("@e", AppState.EmpresaId),
                    AccessDb.P("@d1", d1),
                    AccessDb.P("@d2", d2)
                );

                _grid.DataSource = dt;
            }
        }

        private long SelectedId()
        {
            try
            {
                if (_grid.CurrentRow == null) return 0;
                var drv = _grid.CurrentRow.DataBoundItem as DataRowView;
                if (drv == null) return 0;
                return Convert.ToInt64(drv["Id"]);
            }
            catch { return 0; }
        }

        private void SetEstadoSeleccion(string estado)
        {
            var id = SelectedId();
            if (id <= 0) return;

            using (var db = OpenDbSmart())
            {
                TallerCitasBootstrap.Ensure(db);
                db.ExecuteNonQuery(
                    "UPDATE TL_Citas SET Estado=?, UpdatedAt=? WHERE Id=?",
                    AccessDb.P("@st", estado),
                    AccessDb.P("@u", DateTime.Now),
                    AccessDb.P("@id", id)
                );
            }

            LoadCitasHoy();
        }

        private void LoadMensaje()
        {
            if (AppState.EmpresaId <= 0) return;

            using (var db = OpenDbSmart())
            {
                var ps = new ParametrosService(db);
                ps.Ensure();
                _txtMensaje.Text = ps.GetString(AppState.EmpresaId, "TALLER_SALA_TEXTO", "");
            }
        }

        private void SaveMensaje()
        {
            if (AppState.EmpresaId <= 0)
            {
                MessageBox.Show(this, "Selecciona una empresa.", "Sala de espera", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var db = OpenDbSmart())
            {
                var ps = new ParametrosService(db);
                ps.Ensure();
                ps.Set(AppState.EmpresaId, "TALLER_SALA_TEXTO", _txtMensaje.Text ?? "");
            }

            MessageBox.Show(this, "Guardado.", "Sala de espera", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
