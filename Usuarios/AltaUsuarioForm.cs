using System;
using System.Data;
using System.Windows.Forms;

namespace LEGYAS
{
    public partial class AltaUsuarioForm : Form
    {
        private readonly bool _modoEdicion;
        private readonly int _idEdicion;
        private readonly string _usuarioEdicion;
        private readonly string _rolEdicion;

        public int? UsuarioIdCreado { get; private set; }

        // ALTA
        public AltaUsuarioForm()
        {
            InitializeComponent();
            _modoEdicion = false;
            _idEdicion = 0;
            _usuarioEdicion = "";
            _rolEdicion = "USER";
            this.Load += AltaUsuarioForm_Load;
        }

        // EDICIÓN
        public AltaUsuarioForm(DataRow usuarioEditar)
        {
            InitializeComponent();

            _modoEdicion = true;
            _idEdicion = Convert.ToInt32(usuarioEditar["ID"]);
            _usuarioEdicion = usuarioEditar["USUARIO"].ToString();

            // Si el DataRow trae ROL, lo respetamos; si no, USER.
            _rolEdicion = (usuarioEditar.Table.Columns.Contains("ROL") && usuarioEditar["ROL"] != DBNull.Value)
                ? usuarioEditar["ROL"].ToString()
                : "USER";
            if (string.IsNullOrWhiteSpace(_rolEdicion)) _rolEdicion = "USER";

            txtUsuario.Text = _usuarioEdicion;
            txtNombre.Text = usuarioEditar.Table.Columns.Contains("NOMBRE") ? usuarioEditar["NOMBRE"].ToString() : "";
            chkActivo.Checked = usuarioEditar.Table.Columns.Contains("ACTIVO") && usuarioEditar["ACTIVO"] != DBNull.Value && Convert.ToBoolean(usuarioEditar["ACTIVO"]);

            // En edición ocultamos/inhabilitamos el bloque de contraseña inicial
            grpPassword.Visible = false;
            this.Text = "Editar usuario";

            this.Load += AltaUsuarioForm_Load;
        }

        private void AltaUsuarioForm_Load(object sender, EventArgs e)
        {
            if (!_modoEdicion)
            {
                chkActivo.Checked = true;
                grpPassword.Visible = true;
                this.Text = "Nuevo usuario";
                txtUsuario.Focus();
            }
            else
            {
                txtUsuario.Enabled = false; // el login no se cambia
                txtUsuario.Focus();
            }
        }

        private bool ValidarCampos()
        {
            if (string.IsNullOrWhiteSpace(txtUsuario.Text))
            {
                MessageBox.Show("El campo Usuario es obligatorio.", "Usuarios", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtUsuario.Focus();
                return false;
            }

            if (!_modoEdicion)
            {
                if (string.IsNullOrWhiteSpace(txtPassword.Text) || string.IsNullOrWhiteSpace(txtPassword2.Text))
                {
                    MessageBox.Show("Debe indicar la contraseña y repetirla.", "Usuarios", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtPassword.Focus();
                    return false;
                }

                if (txtPassword.Text != txtPassword2.Text)
                {
                    MessageBox.Show("Las contraseñas no coinciden.", "Usuarios", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtPassword2.Focus();
                    return false;
                }
            }

            return true;
        }

        private void btnAceptar_Click(object sender, EventArgs e)
        {
            if (!ValidarCampos()) return;

            string usuario = txtUsuario.Text.Trim();
            string nombre = txtNombre.Text.Trim();
            bool activo = chkActivo.Checked;

            try
            {
                if (!_modoEdicion)
                {
                    // Duplicado (nuevo)
                    if (DbHelper.ExisteUsuario(usuario, 0))
                    {
                        MessageBox.Show("Ya existe un usuario con ese nombre.", "Usuarios", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        txtUsuario.Focus();
                        return;
                    }

                    // 🔐 NUEVO: alta segura (PBKDF2 + SALT). Como este form no tiene combo de rol, por defecto USER.
                    DbHelper.InsertUsuarioSeguro(usuario, txtPassword.Text, nombre, "USER", activo);

                    // Recuperar ID creado: reconsulta por usuario
                    DataTable dt = DbHelper.ExecuteQuery("SAMOA.MDB",
                        "SELECT TOP 1 ID FROM USUARIOS WHERE USUARIO = ? ORDER BY ID DESC",
                        new System.Data.OleDb.OleDbParameter("@USUARIO", System.Data.OleDb.OleDbType.VarChar, 30) { Value = usuario });

                    if (dt.Rows.Count > 0)
                        UsuarioIdCreado = Convert.ToInt32(dt.Rows[0]["ID"]);

                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
                else
                {
                    // En edición, NO se cambia contraseña aquí (se hace con CambiarPasswordForm)
                    // Si quisieras permitir cambiar el nombre de usuario, entonces sí haría falta un Exists excluyendo ID.
                    // De momento, el usuario está deshabilitado, así que basta con actualizar nombre/rol/activo.
                    string rol = string.IsNullOrWhiteSpace(_rolEdicion) ? "USER" : _rolEdicion.Trim().ToUpperInvariant();
                    DbHelper.UpdateUsuario(_idEdicion, nombre, rol, activo);

                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error guardando usuario:\n" + ex.Message, "Usuarios", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCancelar_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
    }
}
