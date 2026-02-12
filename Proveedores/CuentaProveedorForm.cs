using System;
using System.Windows.Forms;

namespace LEGYAS
{
    public partial class CuentaProveedorForm : Form
    {
        public string Cuenta400 { get; private set; }

        public CuentaProveedorForm(string sugerida)
        {
            InitializeComponent();
            txtCuenta.Text = (sugerida ?? "").Trim();
            this.Load += CuentaProveedorForm_Load;
        }

        private void CuentaProveedorForm_Load(object sender, EventArgs e)
        {
            txtCuenta.Focus();
            txtCuenta.SelectAll();
        }

        private void btnOk_Click(object sender, EventArgs e)
        {
            string cuenta = (txtCuenta.Text ?? "").Trim();

            string error;
            if (!CuentaProveedoresService.ValidarCuenta400(cuenta, out error))
            {
                MessageBox.Show(error, "Cuenta proveedor (400)", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtCuenta.Focus();
                txtCuenta.SelectAll();
                return;
            }

            Cuenta400 = cuenta;
            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
    }
}
