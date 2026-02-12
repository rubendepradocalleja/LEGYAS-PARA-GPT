using LEGYAS.Core;
using LEGYAS.Data;
using System;
using System.Data;
using System.Data.OleDb;
using System.Drawing;
using System.Windows.Forms;

namespace LEGYAS.Taller
{
    public partial class TallerRelacionSegurosForm : Form
    {
        private readonly DataGridView _grid = new DataGridView();
        private readonly ToolStrip _ts = new ToolStrip();
        private readonly ToolStripButton _btnNuevo = new ToolStripButton("Nuevo");
        private readonly ToolStripButton _btnEditar = new ToolStripButton("Editar");
        private readonly ToolStripButton _btnBorrar = new ToolStripButton("Borrar");
        private readonly ToolStripButton _btnRefrescar = new ToolStripButton("Refrescar");

        public TallerRelacionSegurosForm()
        {
            Text = "Relación de Seguros";
            Width = 1000;
            Height = 650;
            StartPosition = FormStartPosition.CenterParent;

            _ts.GripStyle = ToolStripGripStyle.Hidden;
            _ts.Items.AddRange(new ToolStripItem[] { _btnNuevo, _btnEditar, _btnBorrar, new ToolStripSeparator(), _btnRefrescar });

            _grid.Dock = DockStyle.Fill;
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.MultiSelect = false;
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            var panel = new Panel { Dock = DockStyle.Fill };
            panel.Controls.Add(_grid);

            Controls.Add(panel);
            Controls.Add(_ts);
            _ts.Dock = DockStyle.Top;

            Load += (s, e) => Reload();

            _btnRefrescar.Click += (s, e) => Reload();
            _btnNuevo.Click += (s, e) => Crear();
            _btnEditar.Click += (s, e) => EditarSeleccionado();
            _btnBorrar.Click += (s, e) => BorrarSeleccionado();

            _grid.DoubleClick += (s, e) => EditarSeleccionado();
        }

        private void Reload()
        {
            var empresaId = EmpresaScope.EmpresaIdSafe;
            if (empresaId <= 0) return;

            using (var db = AccessDb.OpenMain())
            {
                TallerBootstrap.Ensure(db);

                var dt = AccessDbAdo.Query(db,
                    "SELECT Id, Codigo, Nombre, Telefono, Email, CuentaContable, Activo, Observ " +
                    "FROM TL_Seguros WHERE EmpresaId = ? ORDER BY Codigo",
                    AccessDbAdo.P("p1", OleDbType.Integer, empresaId));

                _grid.DataSource = dt;
                if (_grid.Columns.Contains("Id")) _grid.Columns["Id"].Visible = false;
                if (_grid.Columns.Contains("Observ")) _grid.Columns["Observ"].FillWeight = 180;
                if (_grid.Columns.Contains("Nombre")) _grid.Columns["Nombre"].FillWeight = 160;
            }
        }

        private long? GetSelectedId()
        {
            if (!(_grid.DataSource is DataTable dt)) return null;
            if (_grid.CurrentRow == null) return null;
            var drv = _grid.CurrentRow.DataBoundItem as DataRowView;
            if (drv == null) return null;
            return Convert.ToInt64(drv.Row["Id"]);
        }

        private void Crear()
        {
            var empresaId = EmpresaScope.EmpresaIdSafe;
            if (empresaId <= 0) return;

            using (var dlg = new SeguroEditDialog())
            {
                dlg.Text = "Nuevo seguro";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                using (var db = AccessDb.OpenMain())
                {
                    TallerBootstrap.Ensure(db);

                    AccessDbAdo.NonQuery(db,
                        "INSERT INTO TL_Seguros (EmpresaId, Codigo, Nombre, Telefono, Email, CuentaContable, Observ, Activo, CreatedAt) " +
                        "VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?)",
                        AccessDbAdo.P("p1", OleDbType.Integer, empresaId),
                        AccessDbAdo.P("p2", OleDbType.VarWChar, dlg.Codigo),
                        AccessDbAdo.P("p3", OleDbType.VarWChar, dlg.Nombre),
                        AccessDbAdo.P("p4", OleDbType.VarWChar, dlg.Telefono),
                        AccessDbAdo.P("p5", OleDbType.VarWChar, dlg.Email),
                        AccessDbAdo.P("p6", OleDbType.VarWChar, dlg.CuentaContable),
                        AccessDbAdo.P("p7", OleDbType.LongVarWChar, dlg.Observ),
                        AccessDbAdo.P("p8", OleDbType.Boolean, dlg.Activo),
                        AccessDbAdo.P("p9", OleDbType.Date, DateTime.Now)
                    );
                }

                Reload();
            }
        }

        private void EditarSeleccionado()
        {
            var id = GetSelectedId();
            if (id == null) return;

            var empresaId = EmpresaScope.EmpresaIdSafe;
            if (empresaId <= 0) return;

            DataRow row;
            using (var db = AccessDb.OpenMain())
            {
                TallerBootstrap.Ensure(db);
                var dt = AccessDbAdo.Query(db,
                    "SELECT * FROM TL_Seguros WHERE Id = ? AND EmpresaId = ?",
                    AccessDbAdo.P("p1", OleDbType.Integer, (int)id.Value),
                    AccessDbAdo.P("p2", OleDbType.Integer, empresaId));
                if (dt.Rows.Count == 0) return;
                row = dt.Rows[0];
            }

            using (var dlg = new SeguroEditDialog())
            {
                dlg.Text = "Editar seguro";
                dlg.Codigo = Convert.ToString(row["Codigo"]);
                dlg.Nombre = Convert.ToString(row["Nombre"]);
                dlg.Telefono = Convert.ToString(row["Telefono"]);
                dlg.Email = Convert.ToString(row["Email"]);
                dlg.CuentaContable = Convert.ToString(row["CuentaContable"]);
                dlg.Observ = Convert.ToString(row["Observ"]);
                dlg.Activo = row.Table.Columns.Contains("Activo") && row["Activo"] != DBNull.Value && Convert.ToBoolean(row["Activo"]);

                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                using (var db = AccessDb.OpenMain())
                {
                    TallerBootstrap.Ensure(db);

                    AccessDbAdo.NonQuery(db,
                        "UPDATE TL_Seguros SET Codigo=?, Nombre=?, Telefono=?, Email=?, CuentaContable=?, Observ=?, Activo=? " +
                        "WHERE Id=? AND EmpresaId=?",
                        AccessDbAdo.P("p1", OleDbType.VarWChar, dlg.Codigo),
                        AccessDbAdo.P("p2", OleDbType.VarWChar, dlg.Nombre),
                        AccessDbAdo.P("p3", OleDbType.VarWChar, dlg.Telefono),
                        AccessDbAdo.P("p4", OleDbType.VarWChar, dlg.Email),
                        AccessDbAdo.P("p5", OleDbType.VarWChar, dlg.CuentaContable),
                        AccessDbAdo.P("p6", OleDbType.LongVarWChar, dlg.Observ),
                        AccessDbAdo.P("p7", OleDbType.Boolean, dlg.Activo),
                        AccessDbAdo.P("p8", OleDbType.Integer, (int)id.Value),
                        AccessDbAdo.P("p9", OleDbType.Integer, empresaId)
                    );
                }

                Reload();
            }
        }

        private void BorrarSeleccionado()
        {
            var id = GetSelectedId();
            if (id == null) return;

            var empresaId = EmpresaScope.EmpresaIdSafe;
            if (empresaId <= 0) return;

            if (MessageBox.Show(this, "¿Eliminar el seguro seleccionado?", "Confirmar", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            using (var db = AccessDb.OpenMain())
            {
                TallerBootstrap.Ensure(db);

                AccessDbAdo.NonQuery(db,
                    "DELETE FROM TL_Seguros WHERE Id = ? AND EmpresaId = ?",
                    AccessDbAdo.P("p1", OleDbType.Integer, (int)id.Value),
                    AccessDbAdo.P("p2", OleDbType.Integer, empresaId));
            }

            Reload();
        }

        // ---- Dialog interno (sin Designer) ----
        private sealed class SeguroEditDialog : Form
        {
            private readonly TextBox _txtCodigo = new TextBox();
            private readonly TextBox _txtNombre = new TextBox();
            private readonly TextBox _txtTelefono = new TextBox();
            private readonly TextBox _txtEmail = new TextBox();
            private readonly TextBox _txtCuenta = new TextBox();
            private readonly TextBox _txtObs = new TextBox();
            private readonly CheckBox _chkActivo = new CheckBox { Text = "Activo" };
            private readonly Button _ok = new Button { Text = "Guardar", DialogResult = DialogResult.OK };
            private readonly Button _cancel = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel };

            public string Codigo { get => _txtCodigo.Text.Trim(); set => _txtCodigo.Text = value ?? ""; }
            public string Nombre { get => _txtNombre.Text.Trim(); set => _txtNombre.Text = value ?? ""; }
            public string Telefono { get => _txtTelefono.Text.Trim(); set => _txtTelefono.Text = value ?? ""; }
            public string Email { get => _txtEmail.Text.Trim(); set => _txtEmail.Text = value ?? ""; }
            public string CuentaContable { get => _txtCuenta.Text.Trim(); set => _txtCuenta.Text = value ?? ""; }
            public string Observ { get => _txtObs.Text; set => _txtObs.Text = value ?? ""; }
            public bool Activo { get => _chkActivo.Checked; set => _chkActivo.Checked = value; }

            public SeguroEditDialog()
            {
                Width = 620;
                Height = 420;
                StartPosition = FormStartPosition.CenterParent;
                FormBorderStyle = FormBorderStyle.FixedDialog;
                MaximizeBox = false;
                MinimizeBox = false;

                _txtObs.Multiline = true;
                _txtObs.Height = 80;

                var grid = new TableLayoutPanel
                {
                    Dock = DockStyle.Fill,
                    ColumnCount = 2,
                    RowCount = 8,
                    Padding = new Padding(10),
                };
                grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
                grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

                AddRow(grid, 0, "Código", _txtCodigo);
                AddRow(grid, 1, "Nombre", _txtNombre);
                AddRow(grid, 2, "Teléfono", _txtTelefono);
                AddRow(grid, 3, "Email", _txtEmail);
                AddRow(grid, 4, "Cuenta contable", _txtCuenta);
                AddRow(grid, 5, "Observaciones", _txtObs);

                grid.Controls.Add(_chkActivo, 1, 6);

                var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
                buttons.Controls.Add(_ok);
                buttons.Controls.Add(_cancel);
                grid.Controls.Add(buttons, 1, 7);

                Controls.Add(grid);

                AcceptButton = _ok;
                CancelButton = _cancel;

                _ok.Click += (s, e) =>
                {
                    if (string.IsNullOrWhiteSpace(Nombre))
                    {
                        MessageBox.Show(this, "El nombre es obligatorio.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        DialogResult = DialogResult.None;
                    }
                };
            }

            private static void AddRow(TableLayoutPanel p, int row, string label, Control input)
            {
                p.RowStyles.Add(new RowStyle(SizeType.Absolute, row == 5 ? 110 : 34));
                var l = new Label { Text = label, TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Fill };
                input.Dock = DockStyle.Fill;
                p.Controls.Add(l, 0, row);
                p.Controls.Add(input, 1, row);
            }
        }
    }
}
