using System;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Repository;

namespace LEGYAS.UI.Common
{
    /// <summary>
    /// Selector genérico de registros de una tabla. Devuelve el ID seleccionado.
    /// - Usa LookupRepository (TOP + búsqueda LIKE).
    /// Compatible C# 7.3.
    /// </summary>
    public partial class LookupTableForm : Form
    {
        private readonly LookupRepository _repo;
        private readonly string _table;
        private readonly string _pkColumn;
        private readonly string _orderBy;
        private readonly string[] _searchColumns;

        public int SelectedId { get; private set; }

        public LookupTableForm(
            string connectionString,
            string table,
            string pkColumn,
            string title,
            string orderBy,
            params string[] searchColumns)
        {
            if (string.IsNullOrWhiteSpace(connectionString)) throw new ArgumentException("connectionString vacío", "connectionString");
            if (string.IsNullOrWhiteSpace(table)) throw new ArgumentException("table vacío", "table");
            if (string.IsNullOrWhiteSpace(pkColumn)) throw new ArgumentException("pkColumn vacío", "pkColumn");

            InitializeComponent();

            _repo = new LookupRepository(connectionString);
            _table = table;
            _pkColumn = pkColumn;
            _orderBy = string.IsNullOrWhiteSpace(orderBy) ? pkColumn : orderBy;
            _searchColumns = (searchColumns != null && searchColumns.Length > 0) ? searchColumns : new[] { pkColumn };

            Text = string.IsNullOrWhiteSpace(title) ? table : title;

            btnBuscar.Click += btnBuscar_Click;
            txtBuscar.KeyDown += txtBuscar_KeyDown;

            btnAceptar.Click += btnAceptar_Click;
            btnCancelar.Click += btnCancelar_Click;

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

        private void btnAceptar_Click(object sender, EventArgs e)
        {
            AcceptSelection();
        }

        private void btnCancelar_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        private void grid_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0) AcceptSelection();
        }

        private void LoadData()
        {
            try
            {
                var q = (txtBuscar.Text ?? "").Trim();

                DataTable dt = string.IsNullOrWhiteSpace(q)
                    ? _repo.Top(_table, 200, _orderBy)
                    : _repo.Search(_table, 200, _orderBy, q, _searchColumns);

                grid.DataSource = dt;
                lblEstado.Text = "Registros: " + dt.Rows.Count;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Buscar", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void AcceptSelection()
        {
            if (grid.CurrentRow == null) return;

            var drv = grid.CurrentRow.DataBoundItem as DataRowView;
            if (drv == null) return;

            if (!drv.Row.Table.Columns.Contains(_pkColumn))
            {
                MessageBox.Show(this, "La columna PK no existe: " + _pkColumn, "Selector", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var v = drv.Row[_pkColumn];
            int id;
            if (v == DBNull.Value || v == null || !int.TryParse(v.ToString(), out id))
            {
                MessageBox.Show(this, "No se pudo leer el ID seleccionado.", "Selector", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            SelectedId = id;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
