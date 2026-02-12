using LEGYAS.Clientes;
using System;
using System.Windows.Forms;

namespace LEGYAS
{
    public partial class CuentaClienteForm : Form
    {
        public string Cuenta430 { get; private set; }

        public CuentaClienteForm(string sugerida)
        {
            InitializeComponent();
            txtCuenta.Text = (sugerida ?? "").Trim();
            this.Load += CuentaClienteForm_Load;
        }

        private void CuentaClienteForm_Load(object sender, EventArgs e)
        {
            txtCuenta.SelectAll();
            txtCuenta.Focus();
        }

        private void btnOk_Click(object sender, EventArgs e)
        {
            string cuenta = (txtCuenta.Text ?? "").Trim();

            string error;
            if (!CuentaClientesService.ValidarCuenta430(cuenta, out error))
            {
                MessageBox.Show(error, "Cuenta cliente (430)", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtCuenta.Focus();
                txtCuenta.SelectAll();
                return;
            }

            Cuenta430 = cuenta;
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
