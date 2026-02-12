using System;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Services;

namespace LEGYAS
{
    public partial class ComprasForm : Form
    {
        private readonly int _empresaId;

        public ComprasForm(int empresaId)
        {
            InitializeComponent();
            _empresaId = empresaId;

            this.Load += ComprasForm_Load;
        }

        private void ComprasForm_Load(object sender, EventArgs e)
        {
            try
            {
                DbHelper.EnsureTablaCompras();
            }
            catch { /* si ya existe, OK */ }

            // Por defecto: últimos 30 días
            dtpDesde.Value = DateTime.Today.AddDays(-30);
            dtpDesde.Checked = true;

            dtpHasta.Value = DateTime.Today;
            dtpHasta.Checked = true;

            Cargar();
        }

        private void btnNuevo_Click(object sender, EventArgs e)
        {
            using (var f = new AltaCompraForm(_empresaId))
            {
                if (f.ShowDialog(this) == DialogResult.OK)
                    Cargar();
            }
        }

        private void btnActualizar_Click(object sender, EventArgs e)
        {
            Cargar();
        }

        private void txtBuscar_TextChanged(object sender, EventArgs e)
        {
            // refresco “suave”
            Cargar();
        }

        private void dtpDesde_ValueChanged(object sender, EventArgs e)
        {
            Cargar();
        }

        private void dtpHasta_ValueChanged(object sender, EventArgs e)
        {
            Cargar();
        }

        private void Cargar()
        {
            try
            {
                DateTime? desde = dtpDesde.Checked ? dtpDesde.Value.Date : (DateTime?)null;
                DateTime? hasta = dtpHasta.Checked ? dtpHasta.Value.Date : (DateTime?)null;
                string texto = (txtBuscar.Text ?? "").Trim();

                DataTable dt = DbHelper.GetCompras(_empresaId, desde, hasta, texto);

                dgvCompras.AutoGenerateColumns = true;
                dgvCompras.DataSource = dt;

                if (dgvCompras.Columns.Contains("ID"))
                    dgvCompras.Columns["ID"].Visible = false;
                if (dgvCompras.Columns.Contains("EMPRESA_ID"))
                    dgvCompras.Columns["EMPRESA_ID"].Visible = false;
                if (dgvCompras.Columns.Contains("ASIENTO_ID"))
                    dgvCompras.Columns["ASIENTO_ID"].Visible = false;

                // Ajuste ancho concepto si existe
                if (dgvCompras.Columns.Contains("CONCEPTO"))
                    dgvCompras.Columns["CONCEPTO"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error cargando compras: " + ex.Message, "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private long? GetIdSeleccionado()
        {
            if (dgvCompras.CurrentRow == null) return null;

            if (dgvCompras.CurrentRow.DataBoundItem is DataRowView drv)
            {
                if (drv.Row.Table.Columns.Contains("ID"))
                    return Convert.ToInt64(drv.Row["ID"]);
            }

            return null;
        }

        private void EditarSeleccionado()
        {
            long? id = GetIdSeleccionado();
            if (!id.HasValue) return;

            using (var f = new AltaCompraForm(_empresaId, id.Value))
            {
                if (f.ShowDialog(this) == DialogResult.OK)
                    Cargar();
            }
        }

        private void dgvCompras_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
                EditarSeleccionado();
        }

        private void dgvCompras_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                EditarSeleccionado();
            }
        }

        private void btnContabilizar_Click(object sender, EventArgs e)
        {
            long? id = GetIdSeleccionado();
            if (!id.HasValue) return;

            // Usuario actual (para auditoría/registro)
            string usuario = Environment.UserName;

            // Contabiliza creando el asiento y devolviendo el asientoId
            long asientoId = ComprasContabilidadService.ContabilizarCompra(_empresaId, id.Value, usuario);

            if (asientoId > 0)
            {
                MessageBox.Show("Compra contabilizada. Asiento ID: " + asientoId, "Compras", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Cargar();
            }
            else
            {
                MessageBox.Show("No se ha podido contabilizar la compra (revise datos o implementación).", "Compras", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
