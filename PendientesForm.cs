using System;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;
using System.Drawing;

using LEGYAS.Services;
namespace LEGYAS
{
    public partial class PendientesForm : Form
    {
        private readonly int _empresaId;
        private readonly string _empresaCodigo;

        public PendientesForm(int empresaId, string empresaCodigo)
        {
            InitializeComponent();
            dgv.RowPrePaint += dgv_RowPrePaint;
            _empresaId = empresaId;
            _empresaCodigo = empresaCodigo ?? "";
            this.Load += PendientesForm_Load;
        }

        private void PendientesForm_Load(object sender, EventArgs e)
        {
            // Defaults
            chkSoloVencidos.Checked = false;

            chkSoloAbiertos.Checked = true;

            dtpDesde.Value = DateTime.Today;
            dtpDesde.Checked = true;
            dtpHasta.Value = DateTime.Today.AddDays(30);
            dtpHasta.Checked = true;

            txtBuscar.Focus();
            Cargar(null);
        }

        private void Cargar(int? seleccionarId)
        {
            DateTime? desde = (dtpDesde.Checked) ? dtpDesde.Value.Date : (DateTime?)null;
            DateTime? hasta = (dtpHasta.Checked) ? dtpHasta.Value.Date : (DateTime?)null;

            DataTable dt = DbHelper.GetExpedientesPendientes(
                _empresaId,
                txtBuscar.Text,
                chkSoloVencidos.Checked,
                chkSoloAbiertos.Checked,
                desde,
                hasta);

            dgv.DataSource = dt;

            if (dgv.Columns.Contains("ID")) dgv.Columns["ID"].Visible = false;

            if (dgv.Columns.Contains("FECHA_PROXIMA"))
                dgv.Columns["FECHA_PROXIMA"].HeaderText = chkSoloVencidos.Checked ? "Vencía" : "Próxima";
            if (dgv.Columns.Contains("PROXIMA_ACTUACION"))
                dgv.Columns["PROXIMA_ACTUACION"].HeaderText = "Actuación";
            if (dgv.Columns.Contains("RUTA_CARPETA"))
                dgv.Columns["RUTA_CARPETA"].Visible = false;

            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgv.MultiSelect = false;
            dgv.ReadOnly = true;
            dgv.AllowUserToAddRows = false;
            dgv.AllowUserToDeleteRows = false;

            if (seleccionarId.HasValue)
            {
                foreach (DataGridViewRow r in dgv.Rows)
                {
                    if (r.DataBoundItem is DataRowView drv && Convert.ToInt32(drv.Row["ID"]) == seleccionarId.Value)
                    {
                        r.Selected = true;
                        if (r.Cells.Count > 1) dgv.CurrentCell = r.Cells[1];
                        break;
                    }
                }
            }

            ActualizarBotones();
        }

        private DataRow GetSel()
        {
            if (dgv.CurrentRow == null) return null;
            var drv = dgv.CurrentRow.DataBoundItem as DataRowView;
            return drv?.Row;
        }

        private void ActualizarBotones()
        {
            var row = GetSel();
            bool has = row != null;

            btnEditar.Enabled = has;
            btnAbrirCarpeta.Enabled = has;
            btnDocumentos.Enabled = has;
        }

        private void dgv_SelectionChanged(object sender, EventArgs e) => ActualizarBotones();

        private void btnBuscar_Click(object sender, EventArgs e) => Cargar(null);

        private void txtBuscar_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                Cargar(null);
                e.Handled = true;
            }
        }

        private void chkSoloVencidos_CheckedChanged(object sender, EventArgs e) => Cargar(null);
        private void chkSoloAbiertos_CheckedChanged(object sender, EventArgs e) => Cargar(null);
        private void dtpDesde_ValueChanged(object sender, EventArgs e) { if (!chkSoloVencidos.Checked) Cargar(null); }
        private void dtpHasta_ValueChanged(object sender, EventArgs e) { if (!chkSoloVencidos.Checked) Cargar(null); }

        private void dgv_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0) btnEditar_Click(sender, e);
        }

        private void btnEditar_Click(object sender, EventArgs e)
        {
            var row = GetSel();
            if (row == null) return;

            int id = Convert.ToInt32(row["ID"]);

            using (var f = new AltaExpedienteForm(_empresaId, _empresaCodigo, id))
            {
                if (f.ShowDialog(this) == DialogResult.OK)
                    Cargar(id);
            }
        }

        private void btnAbrirCarpeta_Click(object sender, EventArgs e)
        {
            var row = GetSel();
            if (row == null) return;

            string ruta = row.Table.Columns.Contains("RUTA_CARPETA") ? (row["RUTA_CARPETA"]?.ToString() ?? "") : "";
            if (string.IsNullOrWhiteSpace(ruta) || !Directory.Exists(ruta))
            {
                MessageBox.Show("El expediente no tiene una carpeta válida.", "Pendientes/Vencidos",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try { Process.Start(new ProcessStartInfo { FileName = ruta, UseShellExecute = true }); }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo abrir la carpeta:\n" + ex.Message, "Pendientes/Vencidos",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnDocumentos_Click(object sender, EventArgs e)
        {
            var row = GetSel();
            if (row == null) return;

            int id = Convert.ToInt32(row["ID"]);
            string codigo = row["CODIGO"]?.ToString() ?? "";
            string ruta = row.Table.Columns.Contains("RUTA_CARPETA") ? (row["RUTA_CARPETA"]?.ToString() ?? "") : "";

            // Estado (si no está, asumimos abierto)
            bool cerrado = false;
            if (row.Table.Columns.Contains("ESTADO"))
            {
                string est = row["ESTADO"]?.ToString() ?? "";
                cerrado = !string.Equals(est.Trim(), "ABIERTO", StringComparison.OrdinalIgnoreCase);
            }

            using (var f = new DocumentosForm(id, codigo, ruta, cerrado))
            {
                f.ShowDialog(this);
            }
        }

        private void btnHecho_Click(object sender, EventArgs e)
        {
            var row = GetSel();
            if (row == null) return;

            int id = Convert.ToInt32(row["ID"]);
            var r = MessageBox.Show("¿Marcar como hecho? Se eliminará la próxima fecha y actuación del expediente.",
                "Pendientes / Vencidos", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (r != DialogResult.Yes) return;

            DbHelper.MarcarPendienteHecho(id);
            // Histórico
            HistoricoService.RegistrarPendienteHecho(id);
            Cargar(null);
        }

        private void btnCerrar_Click(object sender, EventArgs e) => this.Close();
        private void dgv_RowPrePaint(object sender, DataGridViewRowPrePaintEventArgs e)
        {
            var row = dgv.Rows[e.RowIndex];
            if (row.DataBoundItem == null) return;

            if (!row.DataGridView.Columns.Contains("FECHA_PROXIMA"))
                return;

            var value = row.Cells["FECHA_PROXIMA"].Value;
            if (value == null || value == DBNull.Value) return;

            DateTime fecha = Convert.ToDateTime(value).Date;
            DateTime hoy = DateTime.Today;

            if (fecha < hoy)
            {
                // Vencido
                row.DefaultCellStyle.BackColor = Color.MistyRose;
                row.DefaultCellStyle.ForeColor = Color.DarkRed;
            }
            else if (fecha == hoy)
            {
                // Hoy
                row.DefaultCellStyle.BackColor = Color.LemonChiffon;
                row.DefaultCellStyle.ForeColor = Color.DarkOrange;
            }
            else
            {
                // Futuro
                row.DefaultCellStyle.BackColor = dgv.DefaultCellStyle.BackColor;
                row.DefaultCellStyle.ForeColor = dgv.DefaultCellStyle.ForeColor;
            }
        }
    }
}

