using System;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

using LEGYAS.Services;
namespace LEGYAS
{
    public partial class DocumentosForm : Form
    {
        private readonly int _expedienteId;
        private readonly string _rutaExpediente;
        private readonly string _codigoExpediente;
        private readonly bool _expedienteCerrado;

        public DocumentosForm(int expedienteId, string codigoExpediente, string rutaExpediente, bool expedienteCerrado)
        {
            InitializeComponent();
            _expedienteId = expedienteId;
            _codigoExpediente = codigoExpediente ?? "";
            _rutaExpediente = rutaExpediente ?? "";
            _expedienteCerrado = expedienteCerrado;
            this.Load += DocumentosForm_Load;
        }

        private void DocumentosForm_Load(object sender, EventArgs e)
        {
            DbHelper.EnsureTablaDocumentos();

            if (lblTitulo != null) lblTitulo.Text = "Documentos - " + _codigoExpediente;
            if (lblRuta != null)
            {
                lblRuta.Text = (!string.IsNullOrWhiteSpace(_rutaExpediente) && Directory.Exists(_rutaExpediente))
                    ? _rutaExpediente
                    : "(sin carpeta)";
            }

            btnNuevo.Enabled = !_expedienteCerrado;
            btnDesdePlantilla.Enabled = !_expedienteCerrado;
            btnEliminar.Enabled = !_expedienteCerrado;

            Cargar();
        }

        private void Cargar()
        {
            dgvDocs.DataSource = DbHelper.GetDocumentos(_expedienteId);
            if (dgvDocs.Columns.Contains("ID")) dgvDocs.Columns["ID"].Visible = false;

            dgvDocs.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvDocs.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvDocs.MultiSelect = false;
            dgvDocs.ReadOnly = true;
            dgvDocs.AllowUserToAddRows = false;
            dgvDocs.AllowUserToDeleteRows = false;
        }

        private DataRow GetSeleccionado()
        {
            if (dgvDocs.CurrentRow == null) return null;
            var drv = dgvDocs.CurrentRow.DataBoundItem as DataRowView;
            return drv?.Row;
        }

        private void dgvDocs_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0) btnAbrir_Click(sender, e);
        }

        private void btnAbrir_Click(object sender, EventArgs e)
        {
            var row = GetSeleccionado();
            if (row == null)
            {
                MessageBox.Show("Seleccione un documento.", "Documentos",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string ruta = row["RUTA_FICHERO"]?.ToString() ?? "";
            if (string.IsNullOrWhiteSpace(ruta) || !File.Exists(ruta))
            {
                MessageBox.Show("No existe el fichero.", "Documentos",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try { Process.Start(new ProcessStartInfo { FileName = ruta, UseShellExecute = true }); }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo abrir:\n" + ex.Message, "Documentos",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnAbrirCarpeta_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_rutaExpediente) || !Directory.Exists(_rutaExpediente))
            {
                MessageBox.Show("No existe la carpeta del expediente.", "Documentos",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try { Process.Start(new ProcessStartInfo { FileName = _rutaExpediente, UseShellExecute = true }); }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo abrir la carpeta:\n" + ex.Message, "Documentos",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnNuevo_Click(object sender, EventArgs e)
        {
            if (_expedienteCerrado) return;

            using (var f = new AltaDocumentoForm(_expedienteId, _rutaExpediente))
            {
                if (f.ShowDialog(this) == DialogResult.OK)
                    Cargar();
            }
        }

        private void btnEliminar_Click(object sender, EventArgs e)
        {
            if (_expedienteCerrado) return;

            var row = GetSeleccionado();
            if (row == null)
            {
                MessageBox.Show("Seleccione un documento.", "Documentos",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int id = Convert.ToInt32(row["ID"]);
            string nombre = row["NOMBRE"]?.ToString() ?? "";
            string ruta = row["RUTA_FICHERO"]?.ToString() ?? "";

            var r = MessageBox.Show(
                "¿Eliminar '" + nombre + "'?\n\nSí = eliminar también el fichero físico.\nNo = solo quitarlo del catálogo.",
                "Eliminar documento",
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Warning);

            if (r == DialogResult.Cancel) return;

            if (r == DialogResult.Yes)
            {
                try { if (!string.IsNullOrWhiteSpace(ruta) && File.Exists(ruta)) File.Delete(ruta); } catch { }
            }

            DbHelper.DeleteDocumento(id); Cargar();
        }

        private void btnDesdePlantilla_Click(object sender, EventArgs e)
        {
            if (_expedienteCerrado) return;

            if (string.IsNullOrWhiteSpace(_rutaExpediente) || !Directory.Exists(_rutaExpediente))
            {
                MessageBox.Show("El expediente no tiene una carpeta válida.", "Plantillas",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (var sel = new SeleccionarPlantillaForm())
            {
                if (sel.ShowDialog(this) != DialogResult.OK || !sel.PlantillaIdSeleccionada.HasValue)
                    return;

                var p = DbHelper.GetPlantillaById(sel.PlantillaIdSeleccionada.Value);
                if (p == null) return;

                string nombrePlantilla = p["NOMBRE"]?.ToString() ?? "";
                string rutaPlantilla = p["RUTA_FICHERO"]?.ToString() ?? "";

                if (!File.Exists(rutaPlantilla))
                {
                    MessageBox.Show("No existe el fichero de plantilla:\n" + rutaPlantilla, "Plantillas",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string baseName = (_codigoExpediente ?? "").Replace("/", "-").Trim();
                if (string.IsNullOrWhiteSpace(baseName)) baseName = "Expediente";

                string safePlantilla = LimpiarNombreFichero(nombrePlantilla);
                string nombreDestinoSinExt = baseName + " - " + safePlantilla;

                string creado = DbHelper.CrearDocumentoDesdePlantilla(rutaPlantilla, _rutaExpediente, nombreDestinoSinExt);

                // Relleno variables (si lo tienes implementado)
                try
                {
                    var map = DbHelper.GetPlaceholdersExpediente(_expedienteId);
                    DbHelper.RellenarDocxPlaceholders(creado, map);
                }
                catch { }

                DbHelper.InsertDocumento(_expedienteId, Path.GetFileName(creado), DetectarTipo(creado), creado, "");

                // Histórico
                HistoricoService.RegistrarDocumento(_expedienteId, Path.GetFileName(creado), DetectarTipo(creado));

                try
                {
                    DbHelper.InsertEventoExpediente(_expedienteId, "DOCUMENTO", "Creado documento '" + Path.GetFileName(creado) + "' desde plantilla '" + nombrePlantilla + "'");
                }
                catch { }

                try { Process.Start(new ProcessStartInfo { FileName = creado, UseShellExecute = true }); } catch { }

                Cargar();
            }
        }

        private string LimpiarNombreFichero(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "Documento";
            foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '-');
            s = s.Trim().TrimEnd('.');
            return string.IsNullOrWhiteSpace(s) ? "Documento" : s;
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

        private void btnCerrar_Click(object sender, EventArgs e) => this.Close();
    }
}
