using System;
using System.Data;
using System.Linq;
using System.Windows.Forms;

namespace LEGYAS.UI
{
    internal partial class LookupForm : Form
    {
        private readonly DataTable _dt;
        private readonly string _idColumn;
        private readonly string _displayColumn;

        private TextBox txtBuscar;
        private DataGridView grid;
        private Button btnOk;
        private Button btnCancel;

        public object SelectedId { get; private set; }
        public string SelectedText { get; private set; }

        public LookupForm(string title, DataTable dt, string idColumn, string displayColumn)
        {
            InitializeComponent();

            _dt = dt ?? throw new ArgumentNullException(nameof(dt));
            _idColumn = idColumn ?? throw new ArgumentNullException(nameof(idColumn));
            _displayColumn = displayColumn ?? throw new ArgumentNullException(nameof(displayColumn));

            Text = title ?? "Seleccionar";
            Width = 900;
            Height = 600;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Bind();
        }

        private void BuildUi()
        {
            var top = new Panel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(10, 10, 10, 6) };
            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 46, Padding = new Padding(10, 6, 10, 10) };
            var mid = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10, 0, 10, 0) };

            Controls.Add(mid);
            Controls.Add(bottom);
            Controls.Add(top);

            txtBuscar = new TextBox { Dock = DockStyle.Fill };
            var lbl = new Label { Text = "Buscar:", Dock = DockStyle.Left, Width = 60, TextAlign = System.Drawing.ContentAlignment.MiddleLeft };

            top.Controls.Add(txtBuscar);
            top.Controls.Add(lbl);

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

            btnOk = new Button { Text = "Aceptar", Width = 110, Height = 28, Anchor = AnchorStyles.Right | AnchorStyles.Bottom };
            btnCancel = new Button { Text = "Cancelar", Width = 110, Height = 28, Anchor = AnchorStyles.Right | AnchorStyles.Bottom };

            btnOk.Top = 8;
            btnCancel.Top = 8;

            bottom.Controls.Add(btnCancel);
            bottom.Controls.Add(btnOk);

            btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
            btnOk.Click += (s, e) => AcceptCurrent();

            grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) AcceptCurrent(); };
            grid.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    AcceptCurrent();
                }
            };

            txtBuscar.TextChanged += (s, e) => ApplyFilter();
        }

        private void Bind()
        {
            grid.DataSource = _dt;
            try { grid.Sort(grid.Columns[_displayColumn], System.ComponentModel.ListSortDirection.Ascending); } catch { }
        }

        private void ApplyFilter()
        {
            try
            {
                var q = (txtBuscar.Text ?? "").Trim().Replace("'", "''");
                var dv = _dt.DefaultView;

                if (string.IsNullOrWhiteSpace(q))
                {
                    dv.RowFilter = "";
                    return;
                }

                var cols = _dt.Columns.Cast<DataColumn>()
                    .Where(c => c.DataType == typeof(string))
                    .Select(c => $"[{c.ColumnName}] LIKE '%{q}%'")
                    .ToArray();

                dv.RowFilter = cols.Length == 0 ? "" : string.Join(" OR ", cols);
            }
            catch { }
        }

        private void AcceptCurrent()
        {
            var row = grid.CurrentRow;
            if (row == null) return;

            var drv = row.DataBoundItem as DataRowView;
            if (drv == null) return;

            SelectedId = drv[_idColumn];
            SelectedText = Convert.ToString(drv[_displayColumn]);
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
