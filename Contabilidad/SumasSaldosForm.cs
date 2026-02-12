using System;
using System.Data;
using System.IO;
using System.Windows.Forms;
using LEGYAS.Contabilidad;
using LEGYAS.Utils;

namespace LEGYAS
{
    public partial class SumasSaldosForm : Form
    {
        private readonly int _empresaId;

        public SumasSaldosForm(int empresaId)
        {
            _empresaId = empresaId;
            InitializeComponent();
        }

        private void SumasSaldosForm_Load(object sender, EventArgs e)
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
            DataTable dt = ReportesContablesService.ObtenerSumasYSaldos(
                _empresaId,
                dtpDesde.Value.Date,
                dtpHasta.Value.Date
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
                    ExcelExport.ExportDataTableToXlsx(dt, sfd.FileName, "SumasYSaldos");
            }
        }

        private void btnExportarPdf_Click(object sender, EventArgs e)
        {
            var dt = GetData();
            if (dt == null) return;

            using (var sfd = new SaveFileDialog { Filter = "PDF|*.pdf" })
            {
                if (sfd.ShowDialog(this) == DialogResult.OK)
                    PdfExport.ExportDataTableToPdf(dt, sfd.FileName, "Sumas y Saldos");
            }
        }

        private void btnCerrar_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
