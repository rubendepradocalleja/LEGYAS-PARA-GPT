// Archivo: Taller/OrdenesReparacionForm.cs
// Reemplaza tu Taller/OrdenesReparacionForm.cs por ESTE.
// Módulo REAL (lectura):
// - Carga RORDEN (top) usando DbSession
// - Al seleccionar una orden, carga líneas de RORDENLI
// - Buscador por nº de orden (columna detectada automáticamente)

using System;
using System.Data;
using System.Windows.Forms;

namespace LEGYAS.Taller
{
    public partial class OrdenesReparacionForm : LEGYAS.Core.LegyasModuleForm
    {
        private LEGYAS.Taller.Repos.OrdenesRepository _repo;
        private string _ordenKeyColumn;

        public OrdenesReparacionForm()
        {
            InitializeComponent();
        }

        protected override void OnEmpresaChanged()
        {
            lblEmpresa.Text = $"Empresa: {EmpresaCodigo} - {EmpresaNombre} (ID={EmpresaId})";
        }

        public override void Refrescar()
        {
            CargarOrdenes();
        }

        private void OrdenesReparacionForm_Load(object sender, EventArgs e)
        {
            try
            {
                if (!LEGYAS.Data.DbSession.IsReady)
                {
                    lblEstado.Text = "BD no seleccionada. Abre 'DB Explorer' y selecciona V_SIRIO.accdb.";
                    return;
                }

                using (var db = LEGYAS.Data.DbSession.OpenDb())
                {
                    _repo = new LEGYAS.Taller.Repos.OrdenesRepository(db);
                    _ordenKeyColumn = _repo.DetectOrdenKeyColumn();
                }

                lblKey.Text = $"Clave detectada: {_ordenKeyColumn}";
                CargarOrdenes();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Órdenes", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void CargarOrdenes()
        {
            if (!LEGYAS.Data.DbSession.IsReady || _repo == null)
            {
                lblEstado.Text = "BD no seleccionada (usa DB Explorer).";
                return;
            }

            try
            {
                using (var db = LEGYAS.Data.DbSession.OpenDb())
                {
                    _repo = new LEGYAS.Taller.Repos.OrdenesRepository(db);
                    DataTable dt;

                    var q = (txtBuscar.Text ?? "").Trim();
                    if (string.IsNullOrWhiteSpace(q))
                        dt = _repo.GetOrdenesTop(200);
                    else
                        dt = _repo.BuscarOrdenes(q, 200);

                    gridOrdenes.DataSource = dt;
                    lblEstado.Text = $"Órdenes: {dt.Rows.Count} (TOP 200). Selecciona una para ver líneas.";
                }

                CargarLineasSeleccionActual();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Cargar órdenes", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void CargarLineasSeleccionActual()
        {
            if (gridOrdenes.CurrentRow == null || gridOrdenes.DataSource == null)
            {
                gridLineas.DataSource = null;
                return;
            }

            try
            {
                var row = ((DataRowView)gridOrdenes.CurrentRow.DataBoundItem).Row;

                object keyVal;
                if (row.Table.Columns.Contains(_ordenKeyColumn))
                    keyVal = row[_ordenKeyColumn];
                else
                    keyVal = row.ItemArray.Length > 0 ? row[0] : null;

                using (var db = LEGYAS.Data.DbSession.OpenDb())
                {
                    _repo = new LEGYAS.Taller.Repos.OrdenesRepository(db);
                    var dtLin = _repo.GetLineasPorOrden(keyVal, 2000);
                    gridLineas.DataSource = dtLin;
                    lblLineas.Text = $"Líneas: {dtLin.Rows.Count}";
                }
            }
            catch
            {
                // si la tabla cabecera no tiene lo que esperamos, no rompemos la UI
                gridLineas.DataSource = null;
                lblLineas.Text = "Líneas: -";
            }
        }

        private void btnBuscar_Click(object sender, EventArgs e)
        {
            CargarOrdenes();
        }

        private void txtBuscar_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                CargarOrdenes();
            }
        }

        private void gridOrdenes_SelectionChanged(object sender, EventArgs e)
        {
            CargarLineasSeleccionActual();
        }
    }
}
