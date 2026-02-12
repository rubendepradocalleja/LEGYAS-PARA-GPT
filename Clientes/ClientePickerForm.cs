// Archivo: Clientes/ClientePickerForm.cs
using System;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Data;

namespace LEGYAS.Clientes
{
    public partial class ClientePickerForm : Form
    {
        private readonly int _empresaId;

        private TextBox _txtBuscar;
        private Button _btnBuscar;
        private DataGridView _grid;
        private Button _btnOk;
        private Button _btnCancel;

        public long SelectedId { get; private set; }
        public string SelectedNombre { get; private set; }
        public string SelectedCif { get; private set; }
        public string SelectedDireccion { get; private set; }
        public string SelectedTelefono { get; private set; }
        public string SelectedEmail { get; private set; }

        public ClientePickerForm(int empresaId)
        {
            _empresaId = empresaId;

            Text = "Seleccionar cliente";
            Width = 900;
            Height = 560;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Load += (s, e) => Refrescar();
        }

        private static AccessDb OpenDbSmart()
        {
            if (DbSession.IsReady) return DbSession.OpenDb();
            return AccessDb.OpenMain();
        }

        private void BuildUi()
        {
            var top = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 44,
                Padding = new Padding(8),
                AutoScroll = true,
                WrapContents = false
            };

            _txtBuscar = new TextBox { Width = 520 };
            _btnBuscar = new Button { Text = "Buscar", Width = 120 };
            _btnBuscar.Click += (s, e) => Refrescar();

            top.Controls.Add(new Label { Text = "Filtro:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            top.Controls.Add(_txtBuscar);
            top.Controls.Add(_btnBuscar);

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };

            _grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) Aceptar(); };
            _grid.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter) { e.Handled = true; Aceptar(); }
                if (e.KeyCode == Keys.Escape) { e.Handled = true; DialogResult = DialogResult.Cancel; Close(); }
            };

            var bottom = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 44,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(8)
            };

            _btnOk = new Button { Text = "OK", Width = 120 };
            _btnCancel = new Button { Text = "Cancelar", Width = 120 };

            _btnOk.Click += (s, e) => Aceptar();
            _btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            bottom.Controls.Add(_btnCancel);
            bottom.Controls.Add(_btnOk);

            Controls.Add(_grid);
            Controls.Add(top);
            Controls.Add(bottom);
        }

        private void Refrescar()
        {
            if (_empresaId <= 0)
            {
                MessageBox.Show(this, "Selecciona una empresa primero.", "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                DbHelper.EnsureTablaClientes();

                var term = (_txtBuscar.Text ?? "").Trim();
                using (var db = OpenDbSmart())
                {
                    // Nota: usamos DbHelper.GetClientes (parcheado para incluir DIRECCION)
                    var dt = DbHelper.GetClientes(_empresaId, term);
                    _grid.DataSource = dt;

                    if (_grid.Columns.Contains("ID"))
                        _grid.Columns["ID"].Visible = false;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "ClientePicker", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Aceptar()
        {
            if (_grid.CurrentRow == null) return;
            if (!(_grid.CurrentRow.DataBoundItem is DataRowView view)) return;

            var r = view.Row;

            SelectedId = SafeToLong(r, "ID");
            SelectedNombre = SafeToString(r, "NOMBRE");
            SelectedCif = SafeToString(r, "CIF");
            SelectedDireccion = SafeToString(r, "DIRECCION");
            SelectedTelefono = SafeToString(r, "TELEFONO");
            SelectedEmail = SafeToString(r, "EMAIL");

            if (SelectedId <= 0)
            {
                MessageBox.Show(this, "Cliente inválido.", "ClientePicker", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult = DialogResult.OK;
            Close();
        }

        private static long SafeToLong(DataRow r, string col)
        {
            try
            {
                if (!r.Table.Columns.Contains(col)) return 0;
                var v = r[col];
                if (v == DBNull.Value || v == null) return 0;
                long n;
                return long.TryParse(Convert.ToString(v), out n) ? n : 0;
            }
            catch { return 0; }
        }

        private static string SafeToString(DataRow r, string col)
        {
            try
            {
                if (!r.Table.Columns.Contains(col)) return "";
                return Convert.ToString(r[col]) ?? "";
            }
            catch { return ""; }
        }
    }
}
