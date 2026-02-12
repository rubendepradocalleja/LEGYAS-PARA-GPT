using System;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Contabilidad;
using LEGYAS.Utils;

namespace LEGYAS
{
    public partial class MayorForm : Form
    {
        private readonly int _empresaId;

        public MayorForm(int empresaId)
        {
            _empresaId = empresaId;
            InitializeComponent();
        }

        private void MayorForm_Load(object sender, EventArgs e)
        {
            int year = DateTime.Today.Year;
            dtpDesde.Value = new DateTime(year, 1, 1);
            dtpHasta.Value = new DateTime(year, 12, 31);
        }

        private void btnCargar_Click(object sender, EventArgs e)
        {
            string cuenta = txtCuenta.Text?.Trim();
            if (string.IsNullOrEmpty(cuenta)) return;

            DataTable dt = ReportesContablesService.ObtenerMayor(
                _empresaId, cuenta, dtpDesde.Value.Date, dtpHasta.Value.Date
            );
            grid.DataSource = dt;
        }

        private DataTable GetData() => grid.DataSource as DataTable;

        private void btnExportarCsv_Click(object sender, EventArgs e)
        {
            var dt = GetData();
            if (dt == null) return;

            using (var sfd = new SaveFileDialog { Filter = "CSV|*.csv" })
            {
                if (sfd.ShowDialog(this) == DialogResult.OK)
                    CsvExport.ExportDataTableToCsv(dt, sfd.FileName);
            }
        }

        private void btnExportarExcel_Click(object sender, EventArgs e)
        {
            var dt = GetData();
            if (dt == null) return;

            using (var sfd = new SaveFileDialog { Filter = "Excel|*.xlsx" })
            {
                if (sfd.ShowDialog(this) == DialogResult.OK)
                    ExcelExport.ExportDataTableToXlsx(dt, sfd.FileName, "Mayor");
            }
        }

        private void btnExportarPdf_Click(object sender, EventArgs e)
        {
            var dt = GetData();
            if (dt == null) return;

            using (var sfd = new SaveFileDialog { Filter = "PDF|*.pdf" })
            {
                if (sfd.ShowDialog(this) == DialogResult.OK)
                    PdfExport.ExportDataTableToPdf(dt, sfd.FileName, "Mayor");
            }
        }

        private void btnCerrar_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
