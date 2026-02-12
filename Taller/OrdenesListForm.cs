using System;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Data;

namespace LEGYAS.Taller
{
    internal partial class OrdenesListForm : Form
    {
        private TextBox txtBuscar;
        private Button btnBuscar;
        private Button btnNueva;
        private DataGridView grid;

        public OrdenesListForm()
        {
            InitializeComponent();

            Text = "Taller - Órdenes";
            Width = 1100;
            Height = 700;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Load += (s, e) => Reload();
        }

        private void BuildUi()
        {
            var top = new Panel { Dock = DockStyle.Top, Height = 48, Padding = new Padding(10, 10, 10, 6) };
            var mid = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10, 0, 10, 10) };
            Controls.Add(mid);
            Controls.Add(top);

            txtBuscar = new TextBox { Dock = DockStyle.Fill };
            btnBuscar = new Button { Text = "Buscar", Width = 100, Dock = DockStyle.Right };
            btnNueva = new Button { Text = "Nueva", Width = 110, Dock = DockStyle.Right };

            top.Controls.Add(txtBuscar);
            top.Controls.Add(btnBuscar);
            top.Controls.Add(btnNueva);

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

            btnBuscar.Click += (s, e) => Reload();
            txtBuscar.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    Reload();
                }
            };

            btnNueva.Click += (s, e) =>
            {
                OrdenEditorForm.OpenNew(this);
                Reload();
            };

            grid.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex >= 0) OpenCurrent();
            };

            grid.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    OpenCurrent();
                }
            };
        }

        private void Reload()
        {
            var dbPath = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(dbPath)) return;

            using (var db = new AccessDb(dbPath))
            {
                TallerBootstrap.EnsureTables(db);
                var repo = new OrdenRepository(db);
                var dt = repo.ListOrdenes((txtBuscar.Text ?? "").Trim());
                grid.DataSource = dt;
            }
        }

        private void OpenCurrent()
        {
            var row = grid.CurrentRow;
            if (row == null) return;

            var drv = row.DataBoundItem as DataRowView;
            if (drv == null) return;

            long id = 0;
            long.TryParse(Convert.ToString(drv["Id"]), out id);
            if (id <= 0) return;

            OrdenEditorForm.OpenEdit(this, id);
            Reload();
        }
    }
}
