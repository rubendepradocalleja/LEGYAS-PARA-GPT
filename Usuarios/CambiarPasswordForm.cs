using System;
using System.Windows.Forms;

namespace LEGYAS
{
    public partial class CambiarPasswordForm : Form
    {
        public string NuevaPassword { get; private set; } = "";

        public CambiarPasswordForm(string usuario)
        {
            InitializeComponent();
            lblInfo.Text = "Usuario: " + usuario;
        }

        private void btnAceptar_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtPassword.Text) || string.IsNullOrWhiteSpace(txtPassword2.Text))
            {
                MessageBox.Show("Debe indicar la contraseña y repetirla.", "Contraseña", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (txtPassword.Text != txtPassword2.Text)
            {
                MessageBox.Show("Las contraseñas no coinciden.", "Contraseña", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            NuevaPassword = txtPassword.Text;
            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void btnCancelar_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
    }
}
