using System;
using System.Data;
using System.Windows.Forms;

namespace LEGYAS
{
    public partial class EmpresaForm : Form
    {
        /// <summary>
        /// Fila seleccionada por el usuario. La usaremos en MainForm.
        /// </summary>
        public DataRow EmpresaSeleccionada { get; private set; }

        public EmpresaForm()
        {
            InitializeComponent();
            this.Load += EmpresaForm_Load;

            // Para poder usar teclas rápidas a nivel de formulario si lo necesitas en el futuro
            this.KeyPreview = true;
        }

        private void EmpresaForm_Load(object sender, EventArgs e)
        {
            CargarEmpresas();
        }

        /// <summary>
        /// Carga las empresas desde SAMOA.MDB y actualiza el DataGridView.
        /// </summary>
        private void CargarEmpresas(int? seleccionarId = null)
        {
            try
            {
                DbHelper.EnsureTablaEmpresas();
                DataTable dt = DbHelper.GetEmpresas();

                dgvEmpresas.DataSource = dt;
                dgvEmpresas.AutoResizeColumns();

                lblTitulo.Text = dt.Rows.Count == 0
                    ? "Empresas (0 registros - cree nuevas empresas)"
                    : $"Empresas ({dt.Rows.Count} registros)";

                // Si queremos seleccionar una empresa concreta tras alta/edición
                if (dt.Rows.Count > 0)
                {
                    int rowToSelect = 0;

                    if (seleccionarId.HasValue)
                    {
                        for (int i = 0; i < dt.Rows.Count; i++)
                        {
                            if (Convert.ToInt32(dt.Rows[i]["ID"]) == seleccionarId.Value)
                            {
                                rowToSelect = i;
                                break;
                            }
                        }
                    }

                    if (rowToSelect >= 0 && rowToSelect < dgvEmpresas.Rows.Count)
                    {
                        dgvEmpresas.ClearSelection();
                        dgvEmpresas.Rows[rowToSelect].Selected = true;
                        dgvEmpresas.CurrentCell = dgvEmpresas.Rows[rowToSelect].Cells[0];
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Error al leer las empresas desde SAMOA.MDB:\n" + ex.Message,
                    "Error de datos",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);

                this.DialogResult = DialogResult.Cancel;
                this.Close();
            }
        }

        /// <summary>
        /// Devuelve la DataRow actualmente seleccionada en la rejilla, o null.
        /// </summary>
        private DataRow GetEmpresaSeleccionadaEnGrid()
        {
            if (dgvEmpresas.CurrentRow == null ||
                dgvEmpresas.CurrentRow.DataBoundItem == null)
                return null;

            var rowView = dgvEmpresas.CurrentRow.DataBoundItem as DataRowView;
            return rowView?.Row;
        }

        /// <summary>
        /// Botón Aceptar → Devuelve la empresa seleccionada al MainForm.
        /// </summary>
        private void btnAceptar_Click(object sender, EventArgs e)
        {
            var row = GetEmpresaSeleccionadaEnGrid();
            if (row == null)
            {
                MessageBox.Show("Debe seleccionar una empresa.", "Aviso",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            EmpresaSeleccionada = row;

            // Actualizamos estado global de empresa (para circuitos/hubs)
            try { AppState.SetEmpresa(row); } catch { }
            try { DbHelper.SetEmpresaActivaId(AppState.EmpresaId); } catch { }
            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        /// <summary>
        /// Botón Cancelar → Cierra sin seleccionar empresa.
        /// </summary>
        private void btnCancelar_Click(object sender, EventArgs e)
        {
            EmpresaSeleccionada = null;
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        /// <summary>
        /// Botón Nueva → abre formulario de alta.
        /// </summary>
        private void btnNuevaEmpresa_Click(object sender, EventArgs e)
        {
            using (var frm = new AltaEmpresaForm())
            {
                if (frm.ShowDialog(this) == DialogResult.OK && frm.EmpresaCreada)
                {
                    // Recargamos la lista; no sabemos el ID nuevo, así que dejamos selección por defecto
                    CargarEmpresas();
                }
            }
        }

        /// <summary>
        /// Botón Editar → abre AltaEmpresaForm en modo edición.
        /// </summary>
        private void btnEditar_Click(object sender, EventArgs e)
        {
            var row = GetEmpresaSeleccionadaEnGrid();
            if (row == null)
            {
                MessageBox.Show("Seleccione una empresa para editar.", "Aviso",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int id = Convert.ToInt32(row["ID"]);

            using (var f = new AltaEmpresaForm(row))
            {
                if (f.ShowDialog(this) == DialogResult.OK)
                {
                    // Recargar y volver a seleccionar la empresa editada
                    CargarEmpresas(id);
                }
            }
        }

        /// <summary>
        /// Botón Eliminar → borra la empresa seleccionada tras confirmación.
        /// </summary>
        private void btnEliminar_Click(object sender, EventArgs e)
        {
            var row = GetEmpresaSeleccionadaEnGrid();
            if (row == null)
            {
                MessageBox.Show("Seleccione una empresa para eliminar.", "Aviso",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int id = Convert.ToInt32(row["ID"]);
            string codigo = row["CODIGO"].ToString().Trim();
            string nombre = row["NOMBRE FISCAL"].ToString().Trim();

            var r = MessageBox.Show(
                $"¿Está seguro de eliminar la empresa:\n\n{codigo} - {nombre} ?",
                "Confirmar eliminación",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);

            if (r != DialogResult.Yes)
                return;

            try
            {
                DbHelper.DeleteEmpresa(id);
                CargarEmpresas();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al eliminar la empresa:\n" + ex.Message,
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Doble clic en la rejilla = Aceptar (seleccionar empresa).
        /// </summary>
        private void dgvEmpresas_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                btnAceptar_Click(sender, EventArgs.Empty);
            }
        }

        /// <summary>
        /// Teclas rápidas en la rejilla:
        /// Enter = Aceptar, Supr = Eliminar, F2 = Editar, Insert = Nueva.
        /// </summary>
        private void dgvEmpresas_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                btnAceptar_Click(sender, EventArgs.Empty);
            }
            else if (e.KeyCode == Keys.Delete)
            {
                e.Handled = true;
                btnEliminar_Click(sender, EventArgs.Empty);
            }
            else if (e.KeyCode == Keys.F2)
            {
                e.Handled = true;
                btnEditar_Click(sender, EventArgs.Empty);
            }
            else if (e.KeyCode == Keys.Insert)
            {
                e.Handled = true;
                btnNuevaEmpresa_Click(sender, EventArgs.Empty);
            }
        }

        private void dgvEmpresas_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }
    }
}
