using System;
using System.Data;
using System.Windows.Forms;

namespace LEGYAS
{
    public partial class AltaProveedorForm : Form
    {
        private readonly int _empresaId;
        private readonly bool _modoEdicion;
        private readonly int _idEdicion;
        private readonly string _cuenta400Edicion;

        public int? ProveedorIdCreado { get; private set; }

        public AltaProveedorForm(int empresaId)
        {
            InitializeComponent();
            _empresaId = empresaId;

            this.Text = "Alta proveedor";
            btnAceptar.Text = "Crear";
            chkActivo.Checked = true;
        }

        public AltaProveedorForm(int empresaId, DataRow proveedorEditar)
        {
            InitializeComponent();
            _empresaId = empresaId;

            _modoEdicion = true;
            _idEdicion = Convert.ToInt32(proveedorEditar["ID"]);
            _cuenta400Edicion = proveedorEditar.Table.Columns.Contains("CUENTA_400") ? proveedorEditar["CUENTA_400"].ToString() : "";

            this.Text = "Editar proveedor";
            btnAceptar.Text = "Guardar";

            txtCodigo.Text = proveedorEditar.Table.Columns.Contains("CODIGO") ? proveedorEditar["CODIGO"].ToString() : "";
            txtNombre.Text = proveedorEditar.Table.Columns.Contains("NOMBRE") ? proveedorEditar["NOMBRE"].ToString() : "";
            txtCif.Text = proveedorEditar.Table.Columns.Contains("CIF") ? proveedorEditar["CIF"].ToString() : "";
            txtDireccion.Text = proveedorEditar.Table.Columns.Contains("DIRECCION") ? proveedorEditar["DIRECCION"].ToString() : "";
            txtTelefono.Text = proveedorEditar.Table.Columns.Contains("TELEFONO") ? proveedorEditar["TELEFONO"].ToString() : "";
            txtEmail.Text = proveedorEditar.Table.Columns.Contains("EMAIL") ? proveedorEditar["EMAIL"].ToString() : "";
            chkActivo.Checked = proveedorEditar.Table.Columns.Contains("ACTIVO") && proveedorEditar["ACTIVO"] != DBNull.Value &&
                               Convert.ToBoolean(proveedorEditar["ACTIVO"]);
        }

        private bool ValidarCampos()
        {
            if (string.IsNullOrWhiteSpace(txtNombre.Text))
            {
                MessageBox.Show("El nombre es obligatorio.", "Proveedor", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
                    // 1) Sugerir cuenta 400xxxxxx
                    string sugerida = CuentaProveedoresService.GetSiguienteCuenta400(_empresaId);

                    // 2) Confirmar / permitir editar la cuenta antes de guardar
                    using (var fCuenta = new CuentaProveedorForm(sugerida))
                    {
                        if (fCuenta.ShowDialog(this) != DialogResult.OK)
                            return;

                        string cuentaFinal = (fCuenta.Cuenta400 ?? "").Trim();

                        DbHelper.InsertProveedor(_empresaId, codigo, nombre, cif, direccion, telefono, email, cuentaFinal, activo);
                    }

                    DataTable dt = DbHelper.ExecuteQuery(
                        "SAMOA.MDB",
                        "SELECT TOP 1 ID FROM PROVEEDORES WHERE EMPRESA_ID = ? ORDER BY ID DESC",
                        new System.Data.OleDb.OleDbParameter("@EMPRESA_ID", System.Data.OleDb.OleDbType.Integer) { Value = _empresaId }
                    );

                    if (dt != null && dt.Rows.Count > 0)
                        ProveedorIdCreado = Convert.ToInt32(dt.Rows[0]["ID"]);
                }
                else
                {
                    DbHelper.UpdateProveedor(_idEdicion, codigo, nombre, cif, direccion, telefono, email, _cuenta400Edicion, activo);
                }

                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error guardando proveedor: " + ex.Message, "Proveedor", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
