using System;
using System.Data;
using System.Windows.Forms;

namespace LEGYAS.Contabilidad
{
    public sealed class DepartamentosForm : Form
    {
        private readonly int _empresaId;

        private DataGridView _grid;
        private Button _btnNuevo, _btnEditar, _btnEliminar, _btnRefrescar;

        public DepartamentosForm(int empresaId)
        {
            _empresaId = empresaId;

            Text = "Contabilidad - Departamentos";
            Width = 900;
            Height = 650;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Load += (s, e) => Refrescar();
        }

        private void BuildUi()
        {
            _btnNuevo = new Button { Text = "Nuevo", Width = 120 };
            _btnEditar = new Button { Text = "Editar", Width = 120 };
            _btnEliminar = new Button { Text = "Eliminar", Width = 120 };
            _btnRefrescar = new Button { Text = "Refrescar", Width = 120 };

            _btnNuevo.Click += (s, e) => Editar(0);
            _btnEditar.Click += (s, e) => Editar(SelectedId());
            _btnEliminar.Click += (s, e) => Eliminar(SelectedId());
            _btnRefrescar.Click += (s, e) => Refrescar();

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(8) };
            top.Controls.AddRange(new Control[] { _btnNuevo, _btnEditar, _btnEliminar, _btnRefrescar });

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

            Controls.Add(_grid);
            Controls.Add(top);
        }

        private void Refrescar()
        {
            try
            {
                DepartamentosService.Ensure();
                _grid.DataSource = DepartamentosService.GetDepartamentos(_empresaId);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Departamentos", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private long SelectedId()
        {
            if (_grid.CurrentRow == null) return 0;
            long id; long.TryParse(Convert.ToString(_grid.CurrentRow.Cells["ID"]?.Value), out id);
            return id;
        }

        private void Editar(long id)
        {
            try
            {
                var dt = _grid.DataSource as DataTable;
                string codigo = "";
                string nombre = "";
                bool activo = true;

                if (id > 0 && dt != null)
                {
                    foreach (DataRow r in dt.Rows)
                    {
                        if (Convert.ToInt64(r["ID"]) == id)
                        {
                            codigo = Convert.ToString(r["CODIGO"]) ?? "";
                            nombre = Convert.ToString(r["NOMBRE"]) ?? "";
                            try { activo = Convert.ToBoolean(r["ACTIVO"]); } catch { activo = true; }
                            break;
                        }
                    }
                }

                using (var dlg = new DepartamentoEditDialog(codigo, nombre, activo))
                {
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    DepartamentosService.UpsertDepartamento(_empresaId, id, dlg.Codigo, dlg.Nombre, dlg.Activo);
                }

                Refrescar();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Departamentos", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Eliminar(long id)
        {
            if (id <= 0) return;
            if (MessageBox.Show(this, "¿Eliminar el departamento seleccionado?", "Confirmar", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                DepartamentosService.DeleteDepartamento(_empresaId, id);
                Refrescar();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Departamentos", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private sealed class DepartamentoEditDialog : Form
        {
            private TextBox _txtCodigo, _txtNombre;
            private CheckBox _chkActivo;
            private Button _ok, _cancel;

            public string Codigo => (_txtCodigo.Text ?? "").Trim();
            public string Nombre => (_txtNombre.Text ?? "").Trim();
            public bool Activo => _chkActivo.Checked;

            public DepartamentoEditDialog(string codigo, string nombre, bool activo)
            {
                Text = "Departamento";
                Width = 420;
                Height = 210;
                StartPosition = FormStartPosition.CenterParent;
                FormBorderStyle = FormBorderStyle.FixedDialog;
                MaximizeBox = false;
                MinimizeBox = false;

                var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4, Padding = new Padding(12) };
                grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
                grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
                grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
                grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
                grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
                grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

                _txtCodigo = new TextBox { Dock = DockStyle.Fill, Text = codigo ?? "" };
                _txtNombre = new TextBox { Dock = DockStyle.Fill, Text = nombre ?? "" };
                _chkActivo = new CheckBox { Dock = DockStyle.Left, Text = "Activo", Checked = activo };

                _ok = new Button { Text = "Guardar", Width = 110, Height = 30, DialogResult = DialogResult.OK };
                _cancel = new Button { Text = "Cancelar", Width = 110, Height = 30, DialogResult = DialogResult.Cancel };

                var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 40, FlowDirection = FlowDirection.RightToLeft };
                bottom.Controls.AddRange(new Control[] { _ok, _cancel });

                grid.Controls.Add(new Label { Text = "Código", AutoSize = true, Padding = new Padding(0, 8, 0, 0) }, 0, 0);
                grid.Controls.Add(_txtCodigo, 1, 0);
                grid.Controls.Add(new Label { Text = "Nombre", AutoSize = true, Padding = new Padding(0, 8, 0, 0) }, 0, 1);
                grid.Controls.Add(_txtNombre, 1, 1);
                grid.Controls.Add(_chkActivo, 1, 2);

                Controls.Add(grid);
                Controls.Add(bottom);

                AcceptButton = _ok;
                CancelButton = _cancel;

                _ok.Click += (s, e) =>
                {
                    if (Codigo.Length == 0 || Nombre.Length == 0)
                    {
                        MessageBox.Show(this, "Código y nombre son obligatorios.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        DialogResult = DialogResult.None;
                    }
                };
            }
        }
    }
}