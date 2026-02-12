// Archivo: UI/GenericTableModuleForm.cs
// FIX GRANDE:
// - Namespace coherente (LEGYAS.*)
// - Base correcta: LEGYAS.Core.LegyasModuleForm (hereda Form)
// - CRUD completo (Nuevo/Editar/Borrar) sin romper el buscador
// - PK real desde PrimaryKeyDetector (AccessDb wrapper)
// - Usa DbSession.CurrentConnectionString (no DbSession.ConnectionString)

using System;
using System.Collections.Generic;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Data;

namespace LEGYAS.UI
{
    public partial class GenericTableModuleForm : LEGYAS.Core.LegyasModuleForm
    {
        private readonly string _table;
        private readonly string _title;
        private string _key;
        private GenericTableRepository _repo;

        private List<string> _pkColumns = new List<string>();

        public GenericTableModuleForm(string tableOrView, string title)
        {
            _table = (tableOrView ?? string.Empty).Trim();
            _title = string.IsNullOrWhiteSpace(title) ? _table : title;

            InitializeComponent();
            lblTitulo.Text = _title;

            // Eventos existentes
            btnBuscar.Click += btnBuscar_Click;
            txtBuscar.KeyDown += txtBuscar_KeyDown;
            grid.CellDoubleClick += grid_CellDoubleClick;

            // NUEVO: CRUD
            btnNuevo.Click += btnNuevo_Click;
            btnEditar.Click += btnEditar_Click;
            btnBorrar.Click += btnBorrar_Click;
        }

        protected override void OnEmpresaChanged()
        {
            lblEmpresa.Text = $"Empresa: {EmpresaCodigo} - {EmpresaNombre} (ID={EmpresaId})";
        }

        public override void Refrescar()
        {
            LoadData();
        }

        private void GenericTableModuleForm_Load(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_table))
            {
                lblEstado.Text = "Tabla/vista no indicada.";
                return;
            }

            if (!DbSession.IsReady)
            {
                lblEstado.Text = "BD no seleccionada. Abre 'DB Explorer' y selecciona V_SIRIO.accdb.";
                return;
            }

            using (var db = DbSession.OpenDb())
            {
                _repo = new GenericTableRepository(db);

                // PK real
                _pkColumns = PrimaryKeyDetector.GetPrimaryKeyColumns(db, _table);

                // ORDER BY (mantener el comportamiento anterior)
                _key = _repo.DetectKeyColumn(_table);

                if (string.IsNullOrWhiteSpace(_key) && _pkColumns != null && _pkColumns.Count > 0)
                    _key = _pkColumns[0];
            }

            lblMeta.Text = $"Tabla/Vista: {_table} | PK: {(_pkColumns.Count == 0 ? "(no detectada)" : string.Join("+", _pkColumns))} | ORDER BY: {_key}";
            LoadData();
        }

        private void LoadData()
        {
            if (!DbSession.IsReady)
            {
                lblEstado.Text = "BD no seleccionada.";
                return;
            }

            using (var db = DbSession.OpenDb())
            {
                _repo = new GenericTableRepository(db);

                var q = (txtBuscar.Text ?? string.Empty).Trim();
                DataTable dt;

                // Multiempresa: si la tabla tiene EmpresaId, filtramos por la empresa actual.
                var cols = _repo.GetColumns(_table);
                bool hasEmpresa = cols.Exists(c => string.Equals(c.Name, "EmpresaId", StringComparison.OrdinalIgnoreCase));
                int emp = EmpresaId;

                if (hasEmpresa && emp > 0)
                {
                    dt = string.IsNullOrWhiteSpace(q)
                        ? _repo.TopByEmpresa(_table, emp, top: 300, orderBy: _key, desc: true)
                        : _repo.SearchByEmpresa(_table, emp, q, top: 300, orderBy: _key, desc: true);
                }
                else
                {
                    dt = string.IsNullOrWhiteSpace(q)
                        ? _repo.Top(_table, top: 300, orderBy: _key, desc: true)
                        : _repo.Search(_table, q, top: 300, orderBy: _key, desc: true);
                }

                grid.DataSource = dt;
                lblEstado.Text = $"Registros: {dt.Rows.Count} (TOP 300)";
            }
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

        private DataRow GetSelectedRowOrNull()
        {
            if (grid.CurrentRow == null || grid.DataSource == null) return null;
            var drv = grid.CurrentRow.DataBoundItem as DataRowView;
            return drv != null ? drv.Row : null;
        }

        private DataRow GetSchemaRowOrNull()
        {
            var r = GetSelectedRowOrNull();
            if (r != null) return r;

            var dt = grid.DataSource as DataTable;
            if (dt != null && dt.Rows.Count > 0) return dt.Rows[0];

            return null;
        }

        // ---- CRUD ----

        private void btnNuevo_Click(object sender, EventArgs e)
        {
            var schema = GetSchemaRowOrNull();
            if (schema == null)
            {
                MessageBox.Show(this,
                    "No hay datos cargados para obtener el esquema.\nCarga la tabla (TOP filas) y vuelve a intentar.",
                    "Nuevo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var cs = DbSession.CurrentConnectionString;
            using (var f = GenericRowEditForm.CreateNew(_table, schema, _pkColumns, cs))
            {
                if (f.ShowDialog(this) == DialogResult.OK && f.Saved)
                    LoadData();
            }
        }

        private void btnEditar_Click(object sender, EventArgs e)
        {
            var row = GetSelectedRowOrNull();
            if (row == null)
            {
                MessageBox.Show(this, "Selecciona una fila primero.", "Editar", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var cs = DbSession.CurrentConnectionString;
            using (var f = GenericRowEditForm.CreateEdit(_table, row, _pkColumns, cs))
            {
                if (f.ShowDialog(this) == DialogResult.OK && f.Saved)
                    LoadData();
            }
        }

        private void btnBorrar_Click(object sender, EventArgs e)
        {
            var row = GetSelectedRowOrNull();
            if (row == null)
            {
                MessageBox.Show(this, "Selecciona una fila primero.", "Borrar", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (MessageBox.Show(this, "¿Borrar el registro seleccionado?", "Borrar",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            try
            {
                var keysToUse = (_pkColumns != null && _pkColumns.Count > 0)
                    ? _pkColumns
                    : new List<string> { row.Table.Columns[0].ColumnName };

                var keyVals = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                foreach (var k in keysToUse)
                {
                    if (!row.Table.Columns.Contains(k)) continue;
                    var v = row[k];
                    keyVals[k] = v == DBNull.Value ? null : v;
                }

                var crud = new GenericCrudRepository(DbSession.CurrentConnectionString);
                crud.Delete(_table, keyVals);

                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Borrar", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Doble click: EDITAR (y mantenemos detalle desde el botón derecho si quieres)
        private void grid_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            btnEditar_Click(sender, EventArgs.Empty);
        }
    }
}
