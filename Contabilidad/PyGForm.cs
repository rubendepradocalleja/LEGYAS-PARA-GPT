using System;
using System.Data;
using System.IO;
using System.Windows.Forms;
using LEGYAS.Contabilidad;
using LEGYAS.Utils;

namespace LEGYAS
{
    public partial class PyGForm : Form
    {
        private readonly int _empresaId;

        public PyGForm(int empresaId)
        {
            _empresaId = empresaId;
            InitializeComponent();
        }

        private void PyGForm_Load(object sender, EventArgs e)
        {
            int year = DateTime.Today.Year;
            dtpDesde.Value = new DateTime(year, 1, 1);
            dtpHasta.Value = new DateTime(year, 12, 31);
            Cargar();
        }

        private void btnCargar_Click(object sender, EventArgs e)
        {
            Cargar();
        }

        private void Cargar()
        {
            try
            {
                DataTable dt = PyGService.ObtenerPyG(_empresaId, dtpDesde.Value.Date, dtpHasta.Value.Date);
                grid.DataSource = dt;
                ActualizarTotales(dt);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Pérdidas y Ganancias", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ActualizarTotales(DataTable dt)
        {
            decimal total = 0m;

            if (dt != null)
            {
                for (int i = 0; i < dt.Rows.Count; i++)
                {
                    object v = dt.Rows[i]["RESULTADO"];
                    if (v != null && v != DBNull.Value)
                        total += Convert.ToDecimal(v);
                }
            }

            lblTotal.Text = "Resultado (ingresos - gastos): " + total.ToString("N2");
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
                    sfd.FileName = "PyG_" + DateTime.Today.ToString("yyyyMMdd") + ".csv";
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
                    sfd.FileName = "PyG_" + DateTime.Today.ToString("yyyyMMdd") + ".xlsx";
                    if (sfd.ShowDialog(this) != DialogResult.OK) return;

                    ExcelExport.ExportDataTableToXlsx(dt, sfd.FileName, "PyG");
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
                    sfd.FileName = "PyG_" + DateTime.Today.ToString("yyyyMMdd") + ".pdf";
                    if (sfd.ShowDialog(this) != DialogResult.OK) return;

                    string titulo = "Pérdidas y Ganancias (" + dtpDesde.Value.ToString("dd/MM/yyyy") + " - " + dtpHasta.Value.ToString("dd/MM/yyyy") + ")";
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
