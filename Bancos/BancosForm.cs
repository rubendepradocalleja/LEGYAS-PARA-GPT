using System;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Data;

namespace LEGYAS.Bancos
{
    public sealed class BancosForm : Form
    {
        private readonly AccessDb _db;
        private DataGridView _grid;
        private Button _btnNuevo;
        private Button _btnEditar;
        private Button _btnEliminar;
        private Button _btnCerrar;

        public BancosForm(AccessDb db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));

            Text = "Bancos";
            Width = 900;
            Height = 500;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Load += (s, e) => RefreshGrid();
        }

        private void BuildUi()
        {
            var top = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 50,
                Padding = new Padding(8),
                AutoScroll = true
            };

            _btnNuevo = new Button { Text = "Nuevo", Width = 100 };
            _btnNuevo.Click += (s, e) => Nuevo();

            _btnEditar = new Button { Text = "Editar", Width = 100 };
            _btnEditar.Click += (s, e) => Editar();

            _btnEliminar = new Button { Text = "Eliminar", Width = 100 };
            _btnEliminar.Click += (s, e) => Eliminar();

            _btnCerrar = new Button { Text = "Cerrar", Width = 100 };
            _btnCerrar.Click += (s, e) => Close();

            top.Controls.Add(_btnNuevo);
            top.Controls.Add(_btnEditar);
            top.Controls.Add(_btnEliminar);
            top.Controls.Add(_btnCerrar);

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AutoGenerateColumns = true,
                AllowUserToAddRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false
            };

            Controls.Add(_grid);
            Controls.Add(top);
        }

        private void RefreshGrid()
        {
            var s = new BancosService(_db);
            _grid.DataSource = s.List();
        }

        private DataRowView Current()
        {
            if (_grid.CurrentRow == null) return null;
            return _grid.CurrentRow.DataBoundItem as DataRowView;
        }

        private void Nuevo()
        {
            var dlg = new BancoEditDialog();
            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            var s = new BancosService(_db);
            s.Create(dlg.Codigo, dlg.Nombre, dlg.IBAN, dlg.BIC, dlg.CuentaContable, dlg.Activo);
            RefreshGrid();
        }

        private void Editar()
        {
            var drv = Current();
            if (drv == null) return;

            var dlg = new BancoEditDialog
            {
                Codigo = Convert.ToString(drv["Codigo"]) ?? "",
                Nombre = Convert.ToString(drv["Nombre"]) ?? "",
                IBAN = Convert.ToString(drv["IBAN"]) ?? "",
                BIC = Convert.ToString(drv["BIC"]) ?? "",
                CuentaContable = Convert.ToString(drv["CuentaContable"]) ?? "",
                Activo = (drv["Activo"] != DBNull.Value) && Convert.ToBoolean(drv["Activo"])
            };

            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            var id = Convert.ToInt64(drv["Id"]);
            var s = new BancosService(_db);
            s.Update(id, dlg.Codigo, dlg.Nombre, dlg.IBAN, dlg.BIC, dlg.CuentaContable, dlg.Activo);
            RefreshGrid();
        }

        private void Eliminar()
        {
            var drv = Current();
            if (drv == null) return;

            var id = Convert.ToInt64(drv["Id"]);
            var nombre = Convert.ToString(drv["Nombre"]) ?? "";

            if (MessageBox.Show(this, "Eliminar banco: " + nombre + " ?", "Eliminar",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            var s = new BancosService(_db);
            s.Delete(id);
            RefreshGrid();
        }

        private sealed class BancoEditDialog : Form
        {
            private TextBox _txtCodigo;
            private TextBox _txtNombre;
            private TextBox _txtIban;
            private TextBox _txtBic;
            private TextBox _txtCuenta;
            private CheckBox _chkActivo;
            private Button _btnOk;
            private Button _btnCancel;

            public string Codigo { get => _txtCodigo.Text.Trim(); set => _txtCodigo.Text = value ?? ""; }
            public string Nombre { get => _txtNombre.Text.Trim(); set => _txtNombre.Text = value ?? ""; }
            public string IBAN { get => _txtIban.Text.Trim(); set => _txtIban.Text = value ?? ""; }
            public string BIC { get => _txtBic.Text.Trim(); set => _txtBic.Text = value ?? ""; }
            public string CuentaContable { get => _txtCuenta.Text.Trim(); set => _txtCuenta.Text = value ?? ""; }
            public bool Activo { get => _chkActivo.Checked; set => _chkActivo.Checked = value; }

            public BancoEditDialog()
            {
                Text = "Banco";
                Width = 520;
                Height = 320;
                StartPosition = FormStartPosition.CenterParent;
                FormBorderStyle = FormBorderStyle.FixedDialog;
                MaximizeBox = false;
                MinimizeBox = false;

                Build();
            }

            private void Build()
            {
                var table = new TableLayoutPanel
                {
                    Dock = DockStyle.Fill,
                    Padding = new Padding(10),
                    ColumnCount = 2,
                    RowCount = 7
                };
                table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
                table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

                _txtCodigo = new TextBox { Dock = DockStyle.Fill };
                _txtNombre = new TextBox { Dock = DockStyle.Fill };
                _txtIban = new TextBox { Dock = DockStyle.Fill };
                _txtBic = new TextBox { Dock = DockStyle.Fill };
                _txtCuenta = new TextBox { Dock = DockStyle.Fill };
                _chkActivo = new CheckBox { Text = "Activo", Checked = true, AutoSize = true };

                table.Controls.Add(new Label { Text = "Código", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, 0);
                table.Controls.Add(_txtCodigo, 1, 0);
                table.Controls.Add(new Label { Text = "Nombre", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, 1);
                table.Controls.Add(_txtNombre, 1, 1);
                table.Controls.Add(new Label { Text = "IBAN", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, 2);
                table.Controls.Add(_txtIban, 1, 2);
                table.Controls.Add(new Label { Text = "BIC", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, 3);
                table.Controls.Add(_txtBic, 1, 3);
                table.Controls.Add(new Label { Text = "Cuenta contable", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, 4);
                table.Controls.Add(_txtCuenta, 1, 4);
                table.Controls.Add(_chkActivo, 1, 5);

                var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 50, Padding = new Padding(10), FlowDirection = FlowDirection.RightToLeft };

                _btnOk = new Button { Text = "OK", Width = 100 };
                _btnOk.Click += (s, e) =>
                {
                    if (string.IsNullOrWhiteSpace(_txtNombre.Text))
                    {
                        MessageBox.Show(this, "Nombre obligatorio.", "Banco", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    DialogResult = DialogResult.OK;
                    Close();
                };

                _btnCancel = new Button { Text = "Cancelar", Width = 100 };
                _btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

                bottom.Controls.Add(_btnOk);
                bottom.Controls.Add(_btnCancel);

                Controls.Add(bottom);
                Controls.Add(table);
            }
        }
    }
}
