using System;
using System.Data;
using System.IO;
using System.Windows.Forms;
using LEGYAS.Services;
using LEGYAS.Utils;

namespace LEGYAS
{
    public partial class AuditoriaForm : Form
    {
        private readonly int _empresaId;

        public AuditoriaForm(int empresaId)
        {
            _empresaId = empresaId;
            InitializeComponent();
        }

        private void AuditoriaForm_Load(object sender, EventArgs e)
        {
            DateTime hoy = DateTime.Today;
            dtpDesde.Value = new DateTime(hoy.Year, hoy.Month, 1);
            dtpHasta.Value = hoy;
            Cargar();
        }

        private void btnBuscar_Click(object sender, EventArgs e)
        {
            Cargar();
        }

        private void Cargar()
        {
            try
            {
                DateTime desde = dtpDesde.Value.Date;
                DateTime hasta = dtpHasta.Value.Date.AddDays(1).AddSeconds(-1);

                DataTable dt = AuditoriaService.Buscar(
                    _empresaId,
                    desde,
                    hasta,
                    (txtUsuario.Text ?? "").Trim(),
                    (txtModulo.Text ?? "").Trim(),
                    (txtAccion.Text ?? "").Trim(),
                    (txtTexto.Text ?? "").Trim()
                );

                grid.DataSource = dt;
                lblInfo.Text = "Registros: " + (dt == null ? "0" : dt.Rows.Count.ToString());
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Auditoría", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private DataTable GetData()
        {
            return grid.DataSource as DataTable;
        }

        private void btnExportarCsv_Click(object sender, EventArgs e)
        {
            try
            {
                DataTable dt = GetData();
                if (dt == null || dt.Rows.Count == 0)
                {
                    MessageBox.Show("No hay datos para exportar.", "Exportar", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                using (SaveFileDialog sfd = new SaveFileDialog())
                {
                    sfd.Filter = "CSV (*.csv)|*.csv";
                    sfd.FileName = "Auditoria_" + DateTime.Today.ToString("yyyyMMdd") + ".csv";
                    if (sfd.ShowDialog(this) != DialogResult.OK) return;

                    CsvExport.ExportDataTableToCsv(dt, sfd.FileName);
                    MessageBox.Show("Exportado: " + Path.GetFileName(sfd.FileName), "CSV", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Exportar CSV", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnExportarExcel_Click(object sender, EventArgs e)
        {
            try
            {
                DataTable dt = GetData();
                if (dt == null || dt.Rows.Count == 0)
                {
                    MessageBox.Show("No hay datos para exportar.", "Exportar", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                using (SaveFileDialog sfd = new SaveFileDialog())
                {
                    sfd.Filter = "Excel (*.xlsx)|*.xlsx";
                    sfd.FileName = "Auditoria_" + DateTime.Today.ToString("yyyyMMdd") + ".xlsx";
                    if (sfd.ShowDialog(this) != DialogResult.OK) return;

                    ExcelExport.ExportDataTableToXlsx(dt, sfd.FileName, "Auditoria");
                    MessageBox.Show("Exportado: " + Path.GetFileName(sfd.FileName), "Excel", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Exportar Excel", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnExportarPdf_Click(object sender, EventArgs e)
        {
            try
            {
                DataTable dt = GetData();
                if (dt == null || dt.Rows.Count == 0)
                {
                    MessageBox.Show("No hay datos para exportar.", "Exportar", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                using (SaveFileDialog sfd = new SaveFileDialog())
                {
                    sfd.Filter = "PDF (*.pdf)|*.pdf";
                    sfd.FileName = "Auditoria_" + DateTime.Today.ToString("yyyyMMdd") + ".pdf";
                    if (sfd.ShowDialog(this) != DialogResult.OK) return;

                    string titulo = "Auditoría (" + dtpDesde.Value.ToString("dd/MM/yyyy") + " - " + dtpHasta.Value.ToString("dd/MM/yyyy") + ")";
                    PdfExport.ExportDataTableToPdf(dt, sfd.FileName, titulo);
                    MessageBox.Show("Exportado: " + Path.GetFileName(sfd.FileName), "PDF", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Exportar PDF", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCerrar_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
