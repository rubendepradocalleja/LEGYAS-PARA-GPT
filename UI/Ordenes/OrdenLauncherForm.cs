using System;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Config;
using LEGYAS.Repository;

namespace LEGYAS.UI.Ordenes
{
    /// <summary>
    /// Lanzador de Órdenes: listado/búsqueda + abrir + nueva + facturar (abre OrdenForm).
    /// Compatible C# 7.3 (sin top-level statements, sin funciones locales).
    /// </summary>
    public partial class OrdenLauncherForm : Form
    {
        private readonly string _cs;
        private readonly int _empresaId;

        public OrdenLauncherForm(string connectionString, int empresaId)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentException("connectionString vacío", "connectionString");

            _cs = connectionString;
            _empresaId = empresaId;

            InitializeComponent();

            btnNueva.Click += btnNueva_Click;
            btnAbrir.Click += btnAbrir_Click;
            btnFacturar.Click += btnFacturar_Click;
            btnBuscar.Click += btnBuscar_Click;
            txtBuscar.KeyDown += txtBuscar_KeyDown;
            grid.CellDoubleClick += grid_CellDoubleClick;

            LoadData();
        }

        private void btnBuscar_Click(object sender, EventArgs e)
        {
            LoadData();
        }

        private void txtBuscar_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                LoadData();
            }
        }

        private void grid_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0) AbrirSeleccionada();
        }

        private void btnNueva_Click(object sender, EventArgs e)
        {
            Nueva();
        }

        private void btnAbrir_Click(object sender, EventArgs e)
        {
            AbrirSeleccionada();
        }

        private void btnFacturar_Click(object sender, EventArgs e)
        {
            FacturarSeleccionada();
        }

        private void LoadData()
        {
            try
            {
                var repo = new LookupRepository(_cs);
                var q = (txtBuscar.Text ?? "").Trim();

                DataTable dt = string.IsNullOrWhiteSpace(q)
                    ? repo.Top(CatalogTables.OrdenTabla, 200, CatalogTables.OrdenPk)
                    : repo.Search(CatalogTables.OrdenTabla, 200, CatalogTables.OrdenPk, q, CatalogTables.OrdenPk, "IDCLIENTE", "ESTADO");

                grid.DataSource = dt;
                lblEstado.Text = "Registros: " + dt.Rows.Count;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Órdenes", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private int GetSelectedIdOrden()
        {
            if (grid.CurrentRow == null) return 0;

            var drv = grid.CurrentRow.DataBoundItem as DataRowView;
            if (drv == null) return 0;

            if (!drv.Row.Table.Columns.Contains(CatalogTables.OrdenPk)) return 0;

            int id;
            return int.TryParse(drv.Row[CatalogTables.OrdenPk].ToString(), out id) ? id : 0;
        }

        private void Nueva()
        {
            using (var f = new LEGYAS.UI.OrdenForm(_cs, _empresaId))
            {
                if (f.ShowDialog(this) == DialogResult.OK)
                    LoadData();
            }
        }

        private void AbrirSeleccionada()
        {
            var id = GetSelectedIdOrden();
            if (id <= 0)
            {
                MessageBox.Show(this, "Selecciona una orden.", "Órdenes", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var f = new LEGYAS.UI.OrdenForm(_cs, id, true))
            {
                if (f.ShowDialog(this) == DialogResult.OK)
                    LoadData();
            }
        }

        private void FacturarSeleccionada()
        {
            // De momento: abrir y que el usuario pulse Facturar dentro del form.
            AbrirSeleccionada();
        }
    }
}
