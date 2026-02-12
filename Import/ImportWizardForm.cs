using System;
using System.Windows.Forms;

namespace LEGYAS.Import
{
    public partial class ImportWizardForm : Form
    {
        public ImportWizardForm()
        {
            InitializeComponent();
            this.Load += ImportWizardForm_Load;
        }

        private void ImportWizardForm_Load(object sender, EventArgs e)
        {
            txtRutaMdb.Text = "";
            txtLog.Text = "";
        }

        private void btnExaminar_Click(object sender, EventArgs e)
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Filter = "Bases de datos Access (*.mdb)|*.mdb|Todos (*.*)|*.*";
                ofd.Title = "Selecciona la base de datos del VBSIR (MDB)";

                if (ofd.ShowDialog(this) == DialogResult.OK)
                    txtRutaMdb.Text = ofd.FileName;
            }
        }

        private void btnImportar_Click(object sender, EventArgs e)
        {
            string path = (txtRutaMdb.Text ?? "").Trim();
            if (string.IsNullOrWhiteSpace(path))
            {
                MessageBox.Show("Selecciona primero el MDB del VBSIR.", "Importación",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                btnImportar.Enabled = false;
                Cursor = Cursors.WaitCursor;
                txtLog.Clear();

                int empresaId = DbHelper.GetEmpresaActivaIdOrThrow();

                var res = VbsirImportService.ImportAll(path, empresaId);
                int docsImportados = VbsirImportServiceDocumentos.ImportarDocumentos(
    path,
    empresaId,
    res.Log
);
                txtLog.AppendText("IMPORTACIÓN COMPLETADA" + Environment.NewLine);
                txtLog.AppendText("--------------------------------" + Environment.NewLine);
                txtLog.AppendText("Clientes: " + res.Clientes + Environment.NewLine);
                txtLog.AppendText("Expedientes: " + res.Expedientes + Environment.NewLine);
                txtLog.AppendText(Environment.NewLine);
                txtLog.AppendText("Documentos: " + docsImportados + Environment.NewLine);
                foreach (var line in res.Log)
                    txtLog.AppendText("• " + line + Environment.NewLine);

                MessageBox.Show("Importación terminada.", "Importación",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error importando: " + ex.Message, "Importación",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
                btnImportar.Enabled = true;
            }
        }

        private void btnCerrar_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
