using System;
using System.Data;
using System.Windows.Forms;

namespace LEGYAS
{
    public partial class ProveedoresForm : Form
    {
        private readonly int _empresaId;

        public ProveedoresForm(int empresaId)
        {
            InitializeComponent();
            _empresaId = empresaId;

            // Asegura tabla (compat: el método existe con ambos nombres)
            DbHelper.EnsureTablaProveedores();
        }

        private void ProveedoresForm_Load(object sender, EventArgs e)
        {
            Cargar();
        }

        private void txtBuscar_TextChanged(object sender, EventArgs e)
        {
            Cargar();
        }

        private void btnNuevo_Click(object sender, EventArgs e)
        {
            // Si ya tienes AltaProveedorForm, úsalo. Si no existe aún, comenta este bloque temporalmente.
            using (var f = new AltaProveedorForm(_empresaId))
            {
                if (f.ShowDialog(this) == DialogResult.OK)
                    Cargar();
            }
        }

        private void Cargar()
        {
            try
            {
                DataTable dt = DbHelper.GetProveedores(_empresaId, txtBuscar.Text);
                dgvProveedores.AutoGenerateColumns = true;
                dgvProveedores.DataSource = dt;

                // Ajustes suaves
                if (dgvProveedores.Columns.Contains("ID"))
                    dgvProveedores.Columns["ID"].Visible = false;
                if (dgvProveedores.Columns.Contains("EMPRESA_ID"))
                    dgvProveedores.Columns["EMPRESA_ID"].Visible = false;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error cargando proveedores: " + ex.Message, "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private int? GetIdSeleccionado()
        {
            if (dgvProveedores.CurrentRow == null) return null;
            if (dgvProveedores.CurrentRow.DataBoundItem is DataRowView drv)
            {
                if (drv.Row.Table.Columns.Contains("ID"))
                    return Convert.ToInt32(drv.Row["ID"]);
            }
            return null;
        }

        private void EditarSeleccionado()
        {
            int? id = GetIdSeleccionado();
            if (id == null) return;

            // Si ya tienes un constructor de edición, ajusta aquí.
            DataRow row = DbHelper.GetProveedorById(id.Value);
            if (row == null)
            {
                MessageBox.Show("No se encontró el proveedor seleccionado.", "Proveedores", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (var f = new AltaProveedorForm(_empresaId, row))
            {
                if (f.ShowDialog(this) == DialogResult.OK)
                    Cargar();
            }
        }

        private void dgvProveedores_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
                EditarSeleccionado();
        }

        private void dgvProveedores_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                EditarSeleccionado();
            }
        }
    }
}
