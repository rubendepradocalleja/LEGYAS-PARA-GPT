using System;
using System.Data;
using System.Windows.Forms;

namespace LEGYAS
{
    public partial class ClientesForm : Form
    {
        private readonly int _empresaId;

        public ClientesForm(int empresaId)
        {
            InitializeComponent();
            _empresaId = empresaId;

            this.Load += ClientesForm_Load;
        }

        private void ClientesForm_Load(object sender, EventArgs e)
        {
            DbHelper.EnsureTablaClientes();
            txtBuscar.Focus();
            CargarClientes(null);
        }

        private void CargarClientes(int? seleccionarId)
        {
            DataTable dt = DbHelper.GetClientes(_empresaId, txtBuscar.Text);
            dgvClientes.DataSource = dt;

            if (dgvClientes.Columns.Contains("ID"))
                dgvClientes.Columns["ID"].Visible = false;

            dgvClientes.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvClientes.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvClientes.MultiSelect = false;
            dgvClientes.ReadOnly = true;
            dgvClientes.AllowUserToAddRows = false;
            dgvClientes.AllowUserToDeleteRows = false;

            lblTitulo.Text = "Clientes (" + dt.Rows.Count + ")";

            if (seleccionarId.HasValue)
            {
                foreach (DataGridViewRow r in dgvClientes.Rows)
                {
                    if (r.DataBoundItem is DataRowView view)
                    {
                        int id = Convert.ToInt32(view.Row["ID"]);
                        if (id == seleccionarId.Value)
                        {
                            r.Selected = true;
                            int colIndex = 0;
                            while (colIndex < dgvClientes.Columns.Count && !dgvClientes.Columns[colIndex].Visible)
                                colIndex++;
                            if (colIndex < dgvClientes.Columns.Count)
                                dgvClientes.CurrentCell = r.Cells[colIndex];
                            break;
                        }
                    }
                }
            }
        }

        private DataRow GetClienteSeleccionado()
        {
            if (dgvClientes.CurrentRow == null) return null;
            var drv = dgvClientes.CurrentRow.DataBoundItem as DataRowView;
            return drv != null ? drv.Row : null;
        }

        private void btnBuscar_Click(object sender, EventArgs e)
        {
            CargarClientes(null);
        }

        private void txtBuscar_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                CargarClientes(null);
            }
        }

        private void btnNuevo_Click(object sender, EventArgs e)
        {
            using (var f = new AltaClienteForm(_empresaId))
            {
                if (f.ShowDialog(this) == DialogResult.OK)
                {
                    CargarClientes(f.ClienteIdCreado);
                }
            }
        }

        private void btnEditar_Click(object sender, EventArgs e)
        {
            DataRow row = GetClienteSeleccionado();
            if (row == null)
            {
                MessageBox.Show("Seleccione un cliente.", "Clientes", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var f = new AltaClienteForm(_empresaId, row))
            {
                if (f.ShowDialog(this) == DialogResult.OK)
                {
                    int id = Convert.ToInt32(row["ID"]);
                    CargarClientes(id);
                }
            }
        }

        private void btnEliminar_Click(object sender, EventArgs e)
        {
            DataRow row = GetClienteSeleccionado();
            if (row == null)
            {
                MessageBox.Show("Seleccione un cliente.", "Clientes", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int id = Convert.ToInt32(row["ID"]);
            string nombre = row["NOMBRE"].ToString();

            var r = MessageBox.Show(
                "¿Eliminar el cliente '" + nombre + "'?",
                "Confirmar eliminación",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (r != DialogResult.Yes) return;

            DbHelper.DeleteCliente(id);
            CargarClientes(null);
        }

        private void btnCerrar_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void dgvClientes_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
                btnEditar_Click(sender, e);
        }

        private void dgvClientes_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F2) { btnEditar_Click(sender, e); e.Handled = true; }
            else if (e.KeyCode == Keys.Insert) { btnNuevo_Click(sender, e); e.Handled = true; }
            else if (e.KeyCode == Keys.Delete) { btnEliminar_Click(sender, e); e.Handled = true; }
            else if (e.KeyCode == Keys.F5) { CargarClientes(null); e.Handled = true; }
        }
    }
}
