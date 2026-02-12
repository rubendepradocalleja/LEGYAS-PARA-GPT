using System;
using System.Data;
using System.IO;
using System.Windows.Forms;

namespace LEGYAS
{
    public partial class AltaEmpresaForm : Form
    {
        // Indica si estamos editando una empresa existente
        private DataRow _empresaEditar = null;

        // Para saber si se ha creado una empresa nueva
        public bool EmpresaCreada { get; private set; } = false;

        // Constructor para ALTA
        public AltaEmpresaForm()
        {
            InitializeComponent();
            this.Load += AltaEmpresaForm_Load;
        }

        // Constructor para EDICIÓN – recibe la fila a editar
        public AltaEmpresaForm(DataRow empresaEditar) : this()
        {
            _empresaEditar = empresaEditar;
        }

        private void AltaEmpresaForm_Load(object sender, EventArgs e)
        {
            chkActiva.Checked = true;

            if (_empresaEditar != null)
            {
                // MODO EDICIÓN: rellenar campos
                txtCodigo.Text = _empresaEditar["CODIGO"].ToString();
                txtNombre.Text = _empresaEditar["NOMBRE"].ToString();
                txtCIF.Text = _empresaEditar["CIF"].ToString();
                txtRutaDatos.Text = _empresaEditar["RUTA_DATOS"].ToString();
                chkActiva.Checked = Convert.ToBoolean(_empresaEditar["ACTIVA"]);

                txtCodigo.Enabled = false; // No permitir cambiar código
            }
            else
            {
                txtCodigo.Focus(); // Modo alta
            }
        }

        private void btnAceptar_Click(object sender, EventArgs e)
        {
            if (!ValidarCampos())
                return;

            string codigo = txtCodigo.Text.Trim();
            string nombre = txtNombre.Text.Trim();
            string cif = txtCIF.Text.Trim();
            string ruta = txtRutaDatos.Text.Trim();
            bool activa = chkActiva.Checked;

            // Si no se ha indicado ruta, proponemos y creamos una por defecto
            if (string.IsNullOrWhiteSpace(ruta))
            {
                string rutaDefecto = DbHelper.GetEmpresaDefaultDataPath(codigo);
                ruta = rutaDefecto;
                txtRutaDatos.Text = rutaDefecto;
            }
            else
            {
                // Si el usuario ha puesto una ruta, intentamos crearla si no existe
                try
                {
                    string dir = ruta;
                    if (!Directory.Exists(dir))
                        Directory.CreateDirectory(dir);
                }
                catch
                {
                    // Si falla, seguimos; el insert usará la ruta tal cual
                }
            }

            try
            {
                if (_empresaEditar == null)
                {
                    // ==============================
                    //         MODO ALTA
                    // ==============================
                    if (DbHelper.ExisteEmpresaPorCodigo(codigo))
                    {
                        MessageBox.Show("Ya existe una empresa con ese código.", "Código duplicado",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        txtCodigo.Focus();
                        txtCodigo.SelectAll();
                        return;
                    }

                    DbHelper.InsertEmpresa(codigo, nombre, cif, ruta, DateTime.Now, activa);
                    EmpresaCreada = true;

                    MessageBox.Show("Empresa creada correctamente.", "Alta",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    // ==============================
                    //       MODO EDICIÓN
                    // ==============================
                    int id = Convert.ToInt32(_empresaEditar["ID"]);

                    DbHelper.UpdateEmpresa(id, nombre, cif, ruta, activa);

                    MessageBox.Show("Empresa actualizada correctamente.", "Edición",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }

                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al guardar:\n" + ex.Message,
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool ValidarCampos()
        {
            if (string.IsNullOrWhiteSpace(txtCodigo.Text))
            {
                MessageBox.Show("El código es obligatorio.", "Validación",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtCodigo.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(txtNombre.Text))
            {
                MessageBox.Show("El nombre es obligatorio.", "Validación",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtNombre.Focus();
                return false;
            }

            return true;
        }

        private void btnCancelar_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        private void btnBuscarRuta_Click(object sender, EventArgs e)
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Selecciona la carpeta de datos de la empresa";
                dlg.ShowNewFolderButton = true;

                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    txtRutaDatos.Text = dlg.SelectedPath;
                }
            }
        }
    }
}
