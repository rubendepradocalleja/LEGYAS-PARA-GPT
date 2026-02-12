using LEGYAS.Data;
using LEGYAS.Security;
using Org.BouncyCastle.Asn1.Cmp;
using System;
using System.Data;
using System.Data.OleDb;
using System.Linq;
using System.Windows.Forms;

namespace LEGYAS.Tools
{
    /// <summary>
    /// Selector genérico: tabla + buscador -> devuelve Id.
    /// </summary>
    public partial class LookupGridForm : Form
    {
        private readonly string _table;
        private readonly string[] _columns;
        private readonly string _whereSql;

        private DataTable _dt;

        public int? SelectedId { get; private set; }
        public DataRow SelectedRow { get; private set; }

        public LookupGridForm(string title, string table, string[] columns, string whereSql)
        {
            _table = table;
            _columns = columns ?? new string[0];
            _whereSql = whereSql;

            InitializeComponent();
            Text = title;

            UiPermissionApplier.Apply(this);
        }

        private void LookupGridForm_Load(object sender, EventArgs e) => LoadData();

        private void LoadData()
        {
            var cols = (_columns.Length == 0) ? "*" : string.Join(",", _columns.Select(c => "[" + c + "]"));
            var sql = "SELECT [Id], " + cols + " FROM [" + _table + "]";
            if (!string.IsNullOrWhiteSpace(_whereSql)) sql += " WHERE " + _whereSql;

            using (var con = new OleDbConnection(DbSession.CurrentConnectionString))
            {
                con.Open();
                using (var da = new OleDbDataAdapter(sql, con))
                {
                    _dt = new DataTable();
                    da.Fill(_dt);
                }
            }

            grid.DataSource = _dt;
            lblStatus.Text = "Filas: " + _dt.Rows.Count;
        }

        private void btnOk_Click(object sender, EventArgs e) => PickCurrent();
        private void grid_CellDoubleClick(object sender, DataGridViewCellEventArgs e) => PickCurrent();

        private void PickCurrent()
        {
            if (grid.CurrentRow == null) return;
            var rv = grid.CurrentRow.DataBoundItem as DataRowView;
            if (rv == null) return;

            SelectedRow = rv.Row;
            if (SelectedRow["Id"] == DBNull.Value) return;

            SelectedId = Convert.ToInt32(SelectedRow["Id"]);
            DialogResult = DialogResult.OK;
            Close();
        }

        private void txtBuscar_TextChanged(object sender, EventArgs e)
        {
            try
            {
                if (_dt == null) return;
                var q = (txtBuscar.Text ?? "").Trim().Replace("'", "''");
                if (string.IsNullOrWhiteSpace(q)) { _dt.DefaultView.RowFilter = ""; return; }

                var parts = _dt.Columns.Cast<DataColumn>()
                    .Where(c => !string.Equals(c.ColumnName, "Id", StringComparison.OrdinalIgnoreCase))
                    .Select(c => "[" + c.ColumnName + "] LIKE '%" + q + "%'");
                _dt.DefaultView.RowFilter = string.Join(" OR ", parts);
            }
            catch { }
        }
    }
}
