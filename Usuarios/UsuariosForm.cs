using System;
using System.Data;
using System.Windows.Forms;

namespace LEGYAS
{
    public partial class UsuariosForm : Form
    {
        public UsuariosForm()
        {
            InitializeComponent();
            this.Load += UsuariosForm_Load;
        }

        private void UsuariosForm_Load(object sender, EventArgs e)
        {
            // Carga inicial sin seleccionar nada
            CargarUsuarios(null);
        }

        /// <summary>
        /// Carga/recarga el grid de usuarios. Si seleccionarId tiene valor,
        /// re-selecciona ese usuario tras recargar.
        /// </summary>
        private void CargarUsuarios(int? seleccionarId)
        {
            DbHelper.EnsureTablaUsuarios();

            DataTable dt = DbHelper.GetUsuarios();
            dgvUsuarios.DataSource = dt;

            // Ajustes visuales básicos
            if (dgvUsuarios.Columns.Contains("ID"))
                dgvUsuarios.Columns["ID"].Visible = false;

            dgvUsuarios.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvUsuarios.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvUsuarios.MultiSelect = false;
            dgvUsuarios.ReadOnly = true;
            dgvUsuarios.AllowUserToAddRows = false;
            dgvUsuarios.AllowUserToDeleteRows = false;

            lblTitulo.Text = "Usuarios (" + dt.Rows.Count + ")";

            // Re-selección tras editar/crear
            if (seleccionarId.HasValue)
            {
                foreach (DataGridViewRow r in dgvUsuarios.Rows)
                {
                    if (r.DataBoundItem is DataRowView view)
                    {
                        int id = Convert.ToInt32(view.Row["ID"]);
                        if (id == seleccionarId.Value)
                        {
                            r.Selected = true;

                            // Selecciona una celda visible (la primera visible)
                            int colIndex = 0;
                            while (colIndex < dgvUsuarios.Columns.Count && !dgvUsuarios.Columns[colIndex].Visible)
                                colIndex++;
                            if (colIndex < dgvUsuarios.Columns.Count)
                                dgvUsuarios.CurrentCell = r.Cells[colIndex];

                            break;
                        }
                    }
                }
            }
        }

        private DataRow GetUsuarioSeleccionado()
        {
            if (dgvUsuarios.CurrentRow == null) return null;
            var drv = dgvUsuarios.CurrentRow.DataBoundItem as DataRowView;
            return drv != null ? drv.Row : null;
        }

        private void btnNuevo_Click(object sender, EventArgs e)
        {
            using (var f = new AltaUsuarioForm())
            {
                if (f.ShowDialog(this) == DialogResult.OK)
                {
                    CargarUsuarios(f.UsuarioIdCreado);
                }
            }
        }

        private void btnEditar_Click(object sender, EventArgs e)
        {
            DataRow row = GetUsuarioSeleccionado();
            if (row == null)
            {
                MessageBox.Show("Seleccione un usuario.", "Usuarios", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var f = new AltaUsuarioForm(row))
            {
                if (f.ShowDialog(this) == DialogResult.OK)
                {
                    int id = Convert.ToInt32(row["ID"]);
                    CargarUsuarios(id);
                }
            }
        }

        private void btnCambiarPassword_Click(object sender, EventArgs e)
        {
            DataRow row = GetUsuarioSeleccionado();
            if (row == null)
            {
                MessageBox.Show("Seleccione un usuario.", "Usuarios", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int id = Convert.ToInt32(row["ID"]);
            string usuario = row["USUARIO"].ToString();

            using (var f = new CambiarPasswordForm(usuario))
            {
                if (f.ShowDialog(this) == DialogResult.OK)
                {
                    // 🔐 NUEVO: contraseña segura (PBKDF2 + SALT)
                    DbHelper.UpdatePasswordSeguro(id, f.NuevaPassword);

                    MessageBox.Show("Contraseña actualizada.", "Usuarios", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    CargarUsuarios(id);
                }
            }
        }

        private void btnActivarDesactivar_Click(object sender, EventArgs e)
        {
            DataRow row = GetUsuarioSeleccionado();
            if (row == null)
            {
                MessageBox.Show("Seleccione un usuario.", "Usuarios", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int id = Convert.ToInt32(row["ID"]);
            string usuario = row["USUARIO"].ToString();

            bool activo = row.Table.Columns.Contains("ACTIVO") && row["ACTIVO"] != DBNull.Value && Convert.ToBoolean(row["ACTIVO"]);
            bool nuevoActivo = !activo;

            var r = MessageBox.Show(
                nuevoActivo ? "¿Activar el usuario '" + usuario + "'?" : "¿Desactivar el usuario '" + usuario + "'?",
                "Confirmar",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (r != DialogResult.Yes) return;

            string nombre = row.Table.Columns.Contains("NOMBRE") && row["NOMBRE"] != DBNull.Value ? row["NOMBRE"].ToString() : "";
            string rol = row.Table.Columns.Contains("ROL") && row["ROL"] != DBNull.Value ? row["ROL"].ToString() : "USER";
            if (string.IsNullOrWhiteSpace(rol)) rol = "USER";
            rol = rol.Trim().ToUpperInvariant();

            // ⚙️ NUEVO: UpdateUsuario con rol (si tu DbHelper mantiene wrapper antiguo también funcionaría, pero esto es lo correcto)
            DbHelper.UpdateUsuario(id, nombre, rol, nuevoActivo);

            CargarUsuarios(id);
        }

        private void btnEliminar_Click(object sender, EventArgs e)
        {
            DataRow row = GetUsuarioSeleccionado();
            if (row == null)
            {
                MessageBox.Show("Seleccione un usuario.", "Usuarios", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int id = Convert.ToInt32(row["ID"]);
            string usuario = row["USUARIO"].ToString();

            if (string.Equals(usuario, "admin", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show("No se puede eliminar el usuario 'admin'.", "Usuarios", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var r = MessageBox.Show(
                "¿Eliminar el usuario '" + usuario + "'?",
                "Confirmar eliminación",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (r != DialogResult.Yes) return;

            DbHelper.DeleteUsuario(id);
            CargarUsuarios(null);
        }

        private void btnCerrar_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void dgvUsuarios_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
                btnEditar_Click(sender, e);
        }

        private void dgvUsuarios_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F2) { btnEditar_Click(sender, e); e.Handled = true; }
            else if (e.KeyCode == Keys.Insert) { btnNuevo_Click(sender, e); e.Handled = true; }
            else if (e.KeyCode == Keys.Delete) { btnEliminar_Click(sender, e); e.Handled = true; }
        }
    }
}
