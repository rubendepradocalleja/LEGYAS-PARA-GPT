using System;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Data;

namespace LEGYAS.Contabilidad
{
    internal partial class AsientosForm : Form
    {
        private TextBox txtBuscar;
        private Button btnBuscar;
        private Button btnRefrescar;
        private DataGridView grid;
        private Button btnVerLineas;

        public AsientosForm()
        {
            Text = "Contabilidad - Asientos";
            Width = 1200;
            Height = 720;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Load += (s, e) => Reload();
        }

        private void BuildUi()
        {
            var top = new Panel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(10, 10, 10, 6) };
            var mid = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10, 0, 10, 10) };

            Controls.Add(mid);
            Controls.Add(top);

            txtBuscar = new TextBox { Dock = DockStyle.Fill };
            btnBuscar = new Button { Text = "Buscar", Width = 100, Dock = DockStyle.Right };
            btnRefrescar = new Button { Text = "Refrescar", Width = 110, Dock = DockStyle.Right };
            btnVerLineas = new Button { Text = "Ver líneas", Width = 110, Dock = DockStyle.Right };

            top.Controls.Add(btnVerLineas);
            top.Controls.Add(btnRefrescar);
            top.Controls.Add(btnBuscar);
            top.Controls.Add(txtBuscar);

            grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
            mid.Controls.Add(grid);

            btnRefrescar.Click += (s, e) => Reload();
            btnBuscar.Click += (s, e) => Reload();
            txtBuscar.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Reload(); } };
            btnVerLineas.Click += (s, e) => OpenLineas();
            grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) OpenLineas(); };
        }

        private void Reload()
        {
            var q = (txtBuscar.Text ?? "").Trim();
            var dbPath = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(dbPath)) return;

            using (var db = new AccessDb(dbPath))
            {
                ContabilidadBootstrap.Ensure(db);

                if (string.IsNullOrWhiteSpace(q))
                {
                    grid.DataSource = db.Query("SELECT Id, Fecha, Numero, Descripcion, Origen, OrigenId FROM C_Asientos ORDER BY Fecha DESC, Numero DESC, Id DESC");
                }
                else
                {
                    q = "%" + q + "%";
                    grid.DataSource = db.Query(
                        "SELECT Id, Fecha, Numero, Descripcion, Origen, OrigenId FROM C_Asientos " +
                        "WHERE (Descripcion LIKE ? OR CStr(Numero) LIKE ? OR Origen LIKE ?) " +
                        "ORDER BY Fecha DESC, Numero DESC, Id DESC",
                        new System.Data.OleDb.OleDbParameter("@p1", q),
                        new System.Data.OleDb.OleDbParameter("@p2", q),
                        new System.Data.OleDb.OleDbParameter("@p3", q));
                }
            }
        }

        private void OpenLineas()
        {
            var row = grid.CurrentRow;
            if (row == null) return;
            var drv = row.DataBoundItem as DataRowView;
            if (drv == null) return;

            long id = 0;
            long.TryParse(Convert.ToString(drv["Id"]), out id);
            if (id <= 0) return;

            using (var f = new AsientoLineasForm(id))
                f.ShowDialog(this);
        }
    }

    public sealed class AsientoLineasForm : Form
    {
        private readonly long _asientoId;
        private DataGridView grid;

        public AsientoLineasForm(long asientoId)
        {
            _asientoId = asientoId;
            Text = "Asiento - Líneas";
            Width = 900;
            Height = 600;
            StartPosition = FormStartPosition.CenterParent;

            grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
            Controls.Add(grid);

            Load += (s, e) => Reload();
        }

        private void Reload()
        {
            var dbPath = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(dbPath)) return;

            using (var db = new AccessDb(dbPath))
            {
                ContabilidadBootstrap.Ensure(db);
                grid.DataSource = db.Query(
                    "SELECT Cuenta, Concepto, Debe, Haber FROM C_AsientoLineas WHERE AsientoId=? ORDER BY Id",
                    AccessDb.P("@p1", _asientoId));
            }
        }
    }
}
