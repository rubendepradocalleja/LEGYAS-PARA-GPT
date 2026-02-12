using System;
using System.Data;
using System.IO;
using System.Windows.Forms;

namespace LEGYAS
{
    public partial class AltaPlantillaForm : Form
    {
        private readonly bool _edicion;
        private readonly int _id;

        public int? PlantillaIdCreada { get; private set; }

        // Alta
        public AltaPlantillaForm()
        {
            InitializeComponent();
            _edicion = false;
            _id = 0;
            this.Load += AltaPlantillaForm_Load;
        }

        // Edición
        public AltaPlantillaForm(int idPlantilla)
        {
            InitializeComponent();
            _edicion = true;
            _id = idPlantilla;
            this.Load += AltaPlantillaForm_Load;
        }

        private void AltaPlantillaForm_Load(object sender, EventArgs e)
        {
            DbHelper.EnsurePlantillasSeed();

            if (_edicion)
            {
                var row = DbHelper.GetPlantillaById(_id);
                if (row == null)
                {
                    MessageBox.Show("No se encontró la plantilla.", "Plantillas",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    this.Close();
                    return;
                }

                txtNombre.Text = row["NOMBRE"].ToString();
                txtTipo.Text = row["TIPO"].ToString();
                txtRuta.Text = row["RUTA_FICHERO"].ToString();
                chkActiva.Checked = row["ACTIVA"] != DBNull.Value && Convert.ToBoolean(row["ACTIVA"]);
                numOrden.Value = row["ORDEN"] == DBNull.Value ? 10 : Convert.ToDecimal(row["ORDEN"]);

                this.Text = "Editar plantilla";
            }
            else
            {
                chkActiva.Checked = true;
                numOrden.Value = DbHelper.GetNextOrdenPlantilla();
                txtTipo.Text = "DOCX";
                this.Text = "Nueva plantilla";
            }
        }

        private void btnExaminar_Click(object sender, EventArgs e)
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = "Seleccionar plantilla";
                dlg.Filter = "Plantillas Word (*.docx)|*.docx|Todos (*.*)|*.*";

                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    txtRuta.Text = dlg.FileName;

                    if (string.IsNullOrWhiteSpace(txtNombre.Text))
                        txtNombre.Text = Path.GetFileNameWithoutExtension(dlg.FileName);

                    if (string.IsNullOrWhiteSpace(txtTipo.Text))
                        txtTipo.Text = "DOCX";
                }
            }
        }

        private bool Validar()
        {
            if (string.IsNullOrWhiteSpace(txtNombre.Text))
            {
                MessageBox.Show("Indique un nombre.", "Plantillas",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (string.IsNullOrWhiteSpace(txtRuta.Text))
            {
                MessageBox.Show("Seleccione un fichero.", "Plantillas",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            return true;
        }

        private void btnAceptar_Click(object sender, EventArgs e)
        {
            if (!Validar()) return;

            try
            {
                string nombre = txtNombre.Text.Trim();
                string tipo = txtTipo.Text.Trim();
                string ruta = txtRuta.Text.Trim();
                bool activa = chkActiva.Checked;
                int orden = Convert.ToInt32(numOrden.Value);

                // Si el usuario eligió un fichero fuera de la carpeta Plantillas, lo copiamos dentro.
                // En edición: si la ruta ya está dentro, no copiamos.
                string dirPlantillas = DbHelper.GetPlantillasPath();
                bool yaDentro = ruta.StartsWith(dirPlantillas, StringComparison.OrdinalIgnoreCase);

                if (!yaDentro)
                {
                    ruta = DbHelper.CopiarPlantillaAlDirectorio(ruta);
                    txtRuta.Text = ruta;
                }

                if (!_edicion)
                {
                    DbHelper.InsertPlantilla(nombre, tipo, ruta, activa, orden);

                    // Recuperar ID (último)
                    DataTable dt = DbHelper.ExecuteQuery("SAMOA.MDB", "SELECT TOP 1 ID FROM PLANTILLAS ORDER BY ID DESC");
                    if (dt.Rows.Count > 0) PlantillaIdCreada = Convert.ToInt32(dt.Rows[0]["ID"]);

                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
                else
                {
                    DbHelper.UpdatePlantilla(_id, nombre, tipo, ruta, activa, orden);
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error guardando plantilla:\n" + ex.Message, "Plantillas",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCancelar_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
    }
}
