using System;
using System.Data;
using System.IO;
using System.Windows.Forms;
using LEGYAS.Services;
using LEGYAS.Utils;

namespace LEGYAS
{
    public partial class AutoAsientosForm : Form
    {
        private readonly int _empresaId;
        private readonly int _anio;

        public AutoAsientosForm(int empresaId, int anio)
        {
            _empresaId = empresaId;
            _anio = anio;
            InitializeComponent();
            // Este formulario es un listado técnico de configuración. Evitar edición directa sin persistencia.
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;

            // Botón rápido: crear asiento manual (abre AsientoManualForm)
            var btnAsientoManual = new Button();
            btnAsientoManual.Text = "Asiento manual";
            btnAsientoManual.AutoSize = true;
            btnAsientoManual.Top = btnRefrescar.Top;
            btnAsientoManual.Left = btnRefrescar.Right + 8;
            btnAsientoManual.Anchor = btnRefrescar.Anchor;
            btnAsientoManual.Click += (s, e) =>
            {
                using (var f = new AsientoManualForm(_empresaId, ""))
                {
                    f.ShowDialog(this);
                }
            };
            Controls.Add(btnAsientoManual);

        }

        private void AutoAsientosForm_Load(object sender, EventArgs e)
        {
            lblTitulo.Text = "Huella de asientos automáticos - Ejercicio " + _anio;
            Cargar();
        }

        private void Cargar()
        {
            try
            {
                using (var cn = DbHelper.OpenConnection("SAMOA.MDB"))
                using (var tx = cn.BeginTransaction())
                {
                    DataTable dt = AutoAsientosService.Obtener(_empresaId, _anio, cn, tx);
                    tx.Commit();

                    grid.DataSource = dt;
                    lblInfo.Text = "Registros: " + (dt == null ? "0" : dt.Rows.Count.ToString());
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Huella", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private DataTable GetData()
        {
            return grid.DataSource as DataTable;
        }

        private void btnRefrescar_Click(object sender, EventArgs e)
        {
            Cargar();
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
                    sfd.FileName = "HuellaAutoAsientos_" + _anio + "_" + DateTime.Today.ToString("yyyyMMdd") + ".csv";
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
                    sfd.FileName = "HuellaAutoAsientos_" + _anio + "_" + DateTime.Today.ToString("yyyyMMdd") + ".xlsx";
                    if (sfd.ShowDialog(this) != DialogResult.OK) return;

                    ExcelExport.ExportDataTableToXlsx(dt, sfd.FileName, "Huella");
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
                    sfd.FileName = "HuellaAutoAsientos_" + _anio + "_" + DateTime.Today.ToString("yyyyMMdd") + ".pdf";
                    if (sfd.ShowDialog(this) != DialogResult.OK) return;

                    string titulo = "Huella de asientos automáticos - Ejercicio " + _anio;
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
