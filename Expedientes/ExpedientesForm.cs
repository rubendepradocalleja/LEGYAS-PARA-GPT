using System;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

namespace LEGYAS
{
    public partial class ExpedientesForm : Form
    {
        private readonly int _empresaId;
        private readonly string _empresaCodigo;

        public ExpedientesForm(int empresaId, string empresaCodigo)
        {
            InitializeComponent();
            _empresaId = empresaId;
            _empresaCodigo = empresaCodigo ?? "";
            this.Load += ExpedientesForm_Load;
        }

        private void ExpedientesForm_Load(object sender, EventArgs e)
        {
            DbHelper.EnsureTablaExpedientes();
            DbHelper.EnsureTablaClientes();

            chkSoloAbiertos.Checked = true;
            txtBuscar.Focus();
            CargarExpedientes(null);
        }

        // Stub por si el diseñador lo tiene enganchado
        private void ExpedientesForm_Load_1(object sender, EventArgs e) { }

        private void CargarExpedientes(int? seleccionarId)
        {
            DataTable dt = DbHelper.GetExpedientes(_empresaId, txtBuscar.Text, chkSoloAbiertos.Checked);
            dgvExpedientes.DataSource = dt;

            if (dgvExpedientes.Columns.Contains("ID"))
                dgvExpedientes.Columns["ID"].Visible = false;

            if (dgvExpedientes.Columns.Contains("FECHA_PROXIMA"))
                dgvExpedientes.Columns["FECHA_PROXIMA"].HeaderText = "Próxima";
            if (dgvExpedientes.Columns.Contains("PROXIMA_ACTUACION"))
                dgvExpedientes.Columns["PROXIMA_ACTUACION"].HeaderText = "Próxima actuación";

            dgvExpedientes.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvExpedientes.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvExpedientes.MultiSelect = false;
            dgvExpedientes.ReadOnly = true;
            dgvExpedientes.AllowUserToAddRows = false;
            dgvExpedientes.AllowUserToDeleteRows = false;

            if (seleccionarId.HasValue)
            {
                foreach (DataGridViewRow r in dgvExpedientes.Rows)
                {
                    if (r.DataBoundItem is DataRowView drv && Convert.ToInt32(drv.Row["ID"]) == seleccionarId.Value)
                    {
                        r.Selected = true;
                        SetCurrentCellSafe(r);
                        break;
                    }
                }
            }

            dgvExpedientes_SelectionChanged(null, EventArgs.Empty);
        }


        private void SetCurrentCellSafe(DataGridViewRow row)
        {
            if (row == null) return;
            try
            {
                // Elegir primera celda visible (evita excepción si la columna 0 está oculta)
                DataGridViewCell firstVisible = null;

                foreach (DataGridViewColumn col in dgvExpedientes.Columns)
                {
                    if (col.Visible)
                    {
                        firstVisible = row.Cells[col.Index];
                        break;
                    }
                }

                if (firstVisible != null && firstVisible.Visible)
                    dgvExpedientes.CurrentCell = firstVisible;
            }
            catch
            {
                // Ignorar: no queremos que reviente por la celda actual
            }
        }

        private DataRow GetSeleccionado()
        {
            if (dgvExpedientes.CurrentRow == null) return null;
            var drv = dgvExpedientes.CurrentRow.DataBoundItem as DataRowView;
            return drv?.Row;
        }

        private bool ExpedienteCerrado(DataRow row)
        {
            if (row == null) return false;
            string estado = row.Table.Columns.Contains("ESTADO") ? (row["ESTADO"]?.ToString() ?? "") : "";
            return !string.Equals(estado.Trim(), "ABIERTO", StringComparison.OrdinalIgnoreCase);
        }

        private void chkSoloAbiertos_CheckedChanged(object sender, EventArgs e) => CargarExpedientes(null);

        private void btnBuscar_Click(object sender, EventArgs e) => CargarExpedientes(null);

        private void txtBuscar_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                CargarExpedientes(null);
                e.Handled = true;
            }
        }

        private void dgvExpedientes_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0) btnEditar_Click(sender, e);
        }

        private void dgvExpedientes_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F2) { btnEditar_Click(sender, e); e.Handled = true; }
            else if (e.KeyCode == Keys.Insert) { btnNuevo_Click(sender, e); e.Handled = true; }
            else if (e.KeyCode == Keys.Delete) { btnEliminar_Click(sender, e); e.Handled = true; }
            else if (e.KeyCode == Keys.F5) { CargarExpedientes(null); e.Handled = true; }
        }

        private void dgvExpedientes_SelectionChanged(object sender, EventArgs e)
        {
            var row = GetSeleccionado();
            bool cerrado = ExpedienteCerrado(row);

            btnEditar.Enabled = (row != null) && !cerrado;
            btnEliminar.Enabled = (row != null) && !cerrado;
            btnDocumentos.Enabled = (row != null);
            btnAbrirCarpeta.Enabled = (row != null);
        }

        private void btnCerrar_Click(object sender, EventArgs e) => this.Close();

        private void btnAbrirCarpeta_Click(object sender, EventArgs e)
        {
            var row = GetSeleccionado();
            if (row == null) return;

            string ruta = row.Table.Columns.Contains("RUTA_CARPETA") ? (row["RUTA_CARPETA"]?.ToString() ?? "") : "";
            if (string.IsNullOrWhiteSpace(ruta) || !Directory.Exists(ruta))
            {
                MessageBox.Show("El expediente no tiene una carpeta válida.", "Expedientes",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try { Process.Start(new ProcessStartInfo { FileName = ruta, UseShellExecute = true }); }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo abrir la carpeta:\n" + ex.Message, "Expedientes",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnNuevo_Click(object sender, EventArgs e)
        {
            using (var f = new AltaExpedienteForm(_empresaId, _empresaCodigo))
            {
                if (f.ShowDialog(this) == DialogResult.OK)
                    CargarExpedientes(f.ExpedienteIdCreado);
            }
        }

        private void btnEditar_Click(object sender, EventArgs e)
        {
            var row = GetSeleccionado();
            if (row == null) return;

            if (ExpedienteCerrado(row))
            {
                MessageBox.Show("El expediente está CERRADO. No se puede editar.", "Expedientes",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int id = Convert.ToInt32(row["ID"]);
            using (var f = new AltaExpedienteForm(_empresaId, _empresaCodigo, id))
            {
                if (f.ShowDialog(this) == DialogResult.OK)
                    CargarExpedientes(id);
            }
        }

        private void btnEliminar_Click(object sender, EventArgs e)
        {
            var row = GetSeleccionado();
            if (row == null) return;

            if (ExpedienteCerrado(row))
            {
                MessageBox.Show("El expediente está CERRADO. No se puede eliminar.", "Expedientes",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int id = Convert.ToInt32(row["ID"]);
            string codigo = row.Table.Columns.Contains("CODIGO") ? (row["CODIGO"]?.ToString() ?? "") : "";

            var r = MessageBox.Show("¿Eliminar el expediente '" + codigo + "'?", "Eliminar expediente",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

            if (r != DialogResult.Yes) return;

            DbHelper.DeleteExpediente(id);
            CargarExpedientes(null);
        }

        private void btnDocumentos_Click(object sender, EventArgs e)
        {
            var row = GetSeleccionado();
            if (row == null)
            {
                MessageBox.Show("Seleccione un expediente.", "Documentos",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int expedienteId = Convert.ToInt32(row["ID"]);
            string codigo = row.Table.Columns.Contains("CODIGO") ? (row["CODIGO"]?.ToString() ?? "") : "";
            string ruta = row.Table.Columns.Contains("RUTA_CARPETA") ? (row["RUTA_CARPETA"]?.ToString() ?? "") : "";
            bool cerrado = ExpedienteCerrado(row);

            using (var f = new DocumentosForm(expedienteId, codigo, ruta, cerrado))
                f.ShowDialog(this);
        }
    }
}
