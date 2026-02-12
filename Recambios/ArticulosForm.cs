using System;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Data;

namespace LEGYAS.Recambios
{
    public sealed class ArticulosForm : Form
    {
        private TextBox txtBuscar;
        private Button btnBuscar;
        private Button btnRefrescar;
        private DataGridView grid;

        public ArticulosForm()
        {
            Text = "Recambios - Artículos";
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
        }

        private void Reload()
        {
            var dbPath = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(dbPath)) return;

            using (var db = new AccessDb(dbPath))
            {
                RecambiosBootstrap.Ensure(db);
                var repo = new RecambiosRepository(db);

                var dt = repo.ListArticulos((txtBuscar.Text ?? "").Trim());
                grid.DataSource = dt;
            }
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            // 
            // ArticulosForm
            // 
            this.ClientSize = new System.Drawing.Size(829, 479);
            this.Name = "ArticulosForm";
            this.ResumeLayout(false);

        }
    }
}
