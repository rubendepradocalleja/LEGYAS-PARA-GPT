using LEGYAS.Clientes;
using LEGYAS.Services;
using System;
using System.Data;
using System.Windows.Forms;

namespace LEGYAS
{
    public partial class AltaClienteForm : Form
    {
        private readonly int _empresaId;
        private readonly bool _modoEdicion;
        private readonly int _idEdicion;

        public int? ClienteIdCreado { get; private set; }

        public AltaClienteForm(int empresaId)
        {
            InitializeComponent();
            _empresaId = empresaId;
            _modoEdicion = false;
            _idEdicion = 0;
            this.Load += AltaClienteForm_Load;
        }

        public AltaClienteForm(int empresaId, DataRow clienteEditar)
        {
            InitializeComponent();
            _empresaId = empresaId;

            _modoEdicion = true;
            _idEdicion = Convert.ToInt32(clienteEditar["ID"]);

            txtCodigo.Text = clienteEditar.Table.Columns.Contains("CODIGO") ? clienteEditar["CODIGO"].ToString() : "";
            txtNombre.Text = clienteEditar["NOMBRE"].ToString();
            txtCif.Text = clienteEditar.Table.Columns.Contains("CIF") ? clienteEditar["CIF"].ToString() : "";
            txtTelefono.Text = clienteEditar.Table.Columns.Contains("TELEFONO") ? clienteEditar["TELEFONO"].ToString() : "";
            txtEmail.Text = clienteEditar.Table.Columns.Contains("EMAIL") ? clienteEditar["EMAIL"].ToString() : "";
            chkActivo.Checked = clienteEditar.Table.Columns.Contains("ACTIVO") && clienteEditar["ACTIVO"] != DBNull.Value && Convert.ToBoolean(clienteEditar["ACTIVO"]);

            txtDireccion.Text = ""; // (si quieres, en la siguiente iteración lo cargamos de BD)

            this.Text = "Editar cliente";
            this.Load += AltaClienteForm_Load;
        }

        private void AltaClienteForm_Load(object sender, EventArgs e)
        {
            if (!_modoEdicion)
            {
                chkActivo.Checked = true;
                this.Text = "Nuevo cliente";
            }

            txtNombre.Focus();
        }

        private bool ValidarCampos()
        {
            if (string.IsNullOrWhiteSpace(txtNombre.Text))
            {
                MessageBox.Show("El nombre es obligatorio.", "Clientes", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtNombre.Focus();
                return false;
            }
            return true;
        }

        private void btnAceptar_Click(object sender, EventArgs e)
        {
            if (!ValidarCampos()) return;

            string codigo = txtCodigo.Text.Trim();
            string nombre = txtNombre.Text.Trim();
            string cif = txtCif.Text.Trim();
            string direccion = txtDireccion.Text.Trim();
            string telefono = txtTelefono.Text.Trim();
            string email = txtEmail.Text.Trim();
            bool activo = chkActivo.Checked;

            try
            {
                if (!_modoEdicion)
                {
                    // 1) Sugerir cuenta 430xxxxxx
                    string sugerida = CuentaClientesService.GetSiguienteCuenta430(_empresaId);

                    // 2) Confirmar / permitir editar la cuenta antes de guardar
                    using (var fCuenta = new CuentaClienteForm(sugerida))
                    {
                        if (fCuenta.ShowDialog(this) != DialogResult.OK)
                            return;

                        string cuentaFinal = (fCuenta.Cuenta430 ?? "").Trim();

                        DbHelper.InsertCliente(_empresaId, codigo, nombre, cif, direccion, telefono, email, cuentaFinal, activo);
                    }

                    DataTable dt = DbHelper.ExecuteQuery(
                                            "SAMOA.MDB",
                                            "SELECT TOP 1 ID FROM CLIENTES WHERE EMPRESA_ID = ? ORDER BY ID DESC",
                                            new System.Data.OleDb.OleDbParameter("@EMPRESA_ID", System.Data.OleDb.OleDbType.Integer) { Value = _empresaId }
                                        );
                    if (dt.Rows.Count > 0)
                        ClienteIdCreado = Convert.ToInt32(dt.Rows[0]["ID"]);

                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
                else
                {
                    DbHelper.UpdateCliente(_idEdicion, codigo, nombre, cif, direccion, telefono, email, activo);
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error guardando cliente:\n" + ex.Message, "Clientes", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCancelar_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        private void lblNombre_Click(object sender, EventArgs e)
        {

        }
    }
}
