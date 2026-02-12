using System;
using System.Data;
using System.Windows.Forms;

namespace LEGYAS
{
    public partial class RecoveryForm : Form
    {
        public RecoveryForm()
        {
            InitializeComponent();
            this.Load += RecoveryForm_Load;
        }

        private void RecoveryForm_Load(object sender, EventArgs e)
        {
            DbHelper.EnsureTablaUsuarios();
            DbHelper.EnsureTablaConfig();
            DbHelper.EnsureRecoveryCodeInicializado();

            // Mensaje informativo
            if (!DbHelper.HayRecoveryCode())
            {
                lblInfo.Text = "No hay código de recuperación configurado.\r\n" +
                               "Si en BDPARAM existe la clave REC, se usa como inicial.";
            }
            else
            {
                lblInfo.Text = "Introduce el código de recuperación para habilitar el reseteo de contraseña.";
            }

            pnlReset.Enabled = false;
            txtCodigo.Focus();
        }

        private void btnVerificar_Click(object sender, EventArgs e)
        {
            if (!DbHelper.VerificarRecoveryCode(txtCodigo.Text))
            {
                MessageBox.Show("Código de recuperación incorrecto.", "Recuperación",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtCodigo.SelectAll();
                txtCodigo.Focus();
                return;
            }

            pnlReset.Enabled = true;
            CargarUsuarios();
            MessageBox.Show("Código correcto. Ya puedes resetear contraseñas.", "Recuperación",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void CargarUsuarios()
        {
            DataTable dt = DbHelper.GetUsuariosBasico();
            cboUsuario.DisplayMember = "USUARIO";
            cboUsuario.ValueMember = "ID";
            cboUsuario.DataSource = dt;
        }

        private void btnReset_Click(object sender, EventArgs e)
        {
            if (!pnlReset.Enabled)
                return;

            if (cboUsuario.SelectedValue == null)
            {
                MessageBox.Show("Seleccione un usuario.", "Recuperación",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string p1 = txtNueva1.Text;
            string p2 = txtNueva2.Text;

            if (string.IsNullOrWhiteSpace(p1) || p1.Length < 4)
            {
                MessageBox.Show("La nueva contraseña debe tener al menos 4 caracteres.", "Recuperación",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!string.Equals(p1, p2, StringComparison.Ordinal))
            {
                MessageBox.Show("Las contraseñas no coinciden.", "Recuperación",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int id = Convert.ToInt32(cboUsuario.SelectedValue);
            DbHelper.ResetPasswordUsuario(id, p1);

            MessageBox.Show("Contraseña actualizada correctamente.", "Recuperación",
                MessageBoxButtons.OK, MessageBoxIcon.Information);

            // Limpieza
            txtNueva1.Text = "";
            txtNueva2.Text = "";
            txtNueva1.Focus();
        }

        private void btnCerrar_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}
