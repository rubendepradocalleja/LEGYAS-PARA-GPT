using System;
using System.IO;
using System.Windows.Forms;

using LEGYAS.Services;
namespace LEGYAS
{
    public partial class AltaDocumentoForm : Form
    {
        private readonly int _expedienteId;
        private readonly string _rutaExpediente;

        public AltaDocumentoForm(int expedienteId, string rutaExpediente)
        {
            InitializeComponent();
            _expedienteId = expedienteId;
            _rutaExpediente = rutaExpediente ?? "";
            this.Load += AltaDocumentoForm_Load;
        }

        private void AltaDocumentoForm_Load(object sender, EventArgs e)
        {
            txtNombre.Focus();
            txtRuta.Text = "";
        }

        private void btnExaminar_Click(object sender, EventArgs e)
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = "Seleccionar documento";
                dlg.Filter = "Documentos (*.pdf;*.doc;*.docx;*.xls;*.xlsx;*.png;*.jpg)|*.pdf;*.doc;*.docx;*.xls;*.xlsx;*.png;*.jpg|Todos (*.*)|*.*";

                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    txtRuta.Text = dlg.FileName;

                    if (string.IsNullOrWhiteSpace(txtNombre.Text))
                        txtNombre.Text = Path.GetFileName(dlg.FileName);

                    if (txtTipo != null && string.IsNullOrWhiteSpace(txtTipo.Text))
                        txtTipo.Text = DetectarTipo(dlg.FileName);
                }
            }
        }

        private bool Validar()
        {
            if (string.IsNullOrWhiteSpace(txtRuta.Text) || !File.Exists(txtRuta.Text))
            {
                MessageBox.Show("Seleccione un fichero válido.", "Documento", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (string.IsNullOrWhiteSpace(txtNombre.Text))
            {
                MessageBox.Show("Indique un nombre.", "Documento", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            return true;
        }

        private void btnAceptar_Click(object sender, EventArgs e)
        {
            if (!Validar()) return;

            try
            {
                string origen = txtRuta.Text.Trim();
                string nombre = txtNombre.Text.Trim();
                string tipo = (txtTipo != null && !string.IsNullOrWhiteSpace(txtTipo.Text)) ? txtTipo.Text.Trim() : DetectarTipo(origen);
                string notas = (txtNotas != null) ? (txtNotas.Text ?? "") : "";

                string destino = origen;

                if (!string.IsNullOrWhiteSpace(_rutaExpediente) && Directory.Exists(_rutaExpediente))
                {
                    string ext = Path.GetExtension(origen);

                    if (string.IsNullOrWhiteSpace(Path.GetExtension(nombre)))
                        nombre = nombre + ext;

                    string destPath = Path.Combine(_rutaExpediente, nombre);
                    destPath = AsegurarVersion(destPath);

                    File.Copy(origen, destPath, false);
                    destino = destPath;
                    nombre = Path.GetFileName(destino);
                }

                DbHelper.InsertDocumento(_expedienteId, nombre, tipo, destino, notas);

                // Histórico
                HistoricoService.RegistrarDocumento(_expedienteId, nombre, tipo);

                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error añadiendo documento:\n" + ex.Message, "Documento",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string AsegurarVersion(string path)
        {
            if (!File.Exists(path)) return path;

            string dir = Path.GetDirectoryName(path);
            string name = Path.GetFileNameWithoutExtension(path);
            string ext = Path.GetExtension(path);

            int v = 2;
            while (true)
            {
                string cand = Path.Combine(dir, $"{name} (v{v}){ext}");
                if (!File.Exists(cand)) return cand;
                v++;
            }
        }

        private string DetectarTipo(string path)
        {
            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext == ".pdf") return "PDF";
            if (ext == ".doc" || ext == ".docx") return "DOCX";
            if (ext == ".xls" || ext == ".xlsx") return "XLSX";
            if (ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".bmp") return "IMG";
            return ext.Trim('.').ToUpperInvariant();
        }

        private void btnCancelar_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
    }
}
