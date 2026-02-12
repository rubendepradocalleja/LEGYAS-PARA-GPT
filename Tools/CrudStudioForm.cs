using System;
using System.Data;
using System.Data.OleDb;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using LEGYAS.Data;
using LEGYAS.Security;

namespace LEGYAS.Tools
{
    /// <summary>
    /// Gestor genérico de tablas (CRUD) para Access (compatible C# 7.3).
    /// Ahora permite abrir una tabla directamente (atajos Piezas/Operarios).
    /// </summary>
    public sealed partial class CrudStudioForm : Form
    {
        private SplitContainer _split;
        private TextBox _txtSearchTable;
        private ListBox _lstTables;

        private Panel _top;
        private ComboBox _cmbTop;
        private TextBox _txtWhere;
        private Button _btnLoad;
        private Button _btnSave;
        private Button _btnReload;
        private Button _btnExportCsv;

        private DataGridView _grid;
        private Label _lblStatus;

        private DataTable _data;
        private OleDbDataAdapter _adapter;
        private string _currentTable;

        private readonly string _initialTable;
        private readonly string _initialWhere;

        public CrudStudioForm() : this(null, null) { }

        public CrudStudioForm(string initialTable, string initialWhere)
        {
            _initialTable = initialTable;
            _initialWhere = initialWhere;

            Text = "Gestor de Tablas (CRUD)";
            Width = 1200;
            Height = 720;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            LoadTables();

            if (!string.IsNullOrWhiteSpace(_initialWhere))
                _txtWhere.Text = _initialWhere;
        }

        private void BuildUi()
        {
            _split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterDistance = 280
            };

            // Left
            var left = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
            var lbl = new Label { Text = "Tablas (doble click para cargar)", Dock = DockStyle.Top, Height = 18 };

            _txtSearchTable = new TextBox { Dock = DockStyle.Top, Height = 26 };
            _lstTables = new ListBox { Dock = DockStyle.Fill };

            left.Controls.Add(_lstTables);
            left.Controls.Add(_txtSearchTable);
            left.Controls.Add(lbl);

            _split.Panel1.Controls.Add(left);

            // Right
            var right = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };

            _top = new Panel { Dock = DockStyle.Top, Height = 64 };

            _cmbTop = new ComboBox { Width = 120, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbTop.Items.AddRange(new object[] { "50", "100", "200", "500", "1000" });
            _cmbTop.SelectedIndex = 1;

            _txtWhere = new TextBox { Width = 520 };

            _btnLoad = new Button { Text = "Cargar", Width = 110, Tag = "TOOLS.CRUD.LOAD" };
            _btnSave = new Button { Text = "Guardar cambios", Width = 140, Tag = "TOOLS.CRUD.SAVE", Enabled = false };
            _btnReload = new Button { Text = "Recargar", Width = 110, Tag = "TOOLS.CRUD.RELOAD", Enabled = false };
            _btnExportCsv = new Button { Text = "Exportar CSV", Width = 130, Tag = "TOOLS.CRUD.EXPORT", Enabled = false };

            var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };
            flow.Controls.Add(new Label { Text = "TOP:", AutoSize = true, Padding = new Padding(0, 6, 0, 0) });
            flow.Controls.Add(_cmbTop);
            flow.Controls.Add(new Label { Text = "WHERE:", AutoSize = true, Padding = new Padding(12, 6, 0, 0) });
            flow.Controls.Add(_txtWhere);
            flow.Controls.Add(_btnLoad);
            flow.Controls.Add(_btnReload);
            flow.Controls.Add(_btnSave);
            flow.Controls.Add(_btnExportCsv);

            _top.Controls.Add(flow);

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = true,
                AllowUserToDeleteRows = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = true
            };

            _lblStatus = new Label { Dock = DockStyle.Bottom, Height = 22, TextAlign = System.Drawing.ContentAlignment.MiddleLeft };

            right.Controls.Add(_grid);
            right.Controls.Add(_lblStatus);
            right.Controls.Add(_top);

            _split.Panel2.Controls.Add(right);
            Controls.Add(_split);

            _txtSearchTable.TextChanged += (s, e) => FilterTables();
            _lstTables.DoubleClick += (s, e) => LoadSelectedTable();
            _btnLoad.Click += (s, e) => LoadSelectedTable();
            _btnReload.Click += (s, e) => Reload();
            _btnSave.Click += (s, e) => Save();
            _btnExportCsv.Click += (s, e) => ExportCsv();

            UiPermissionApplier.Apply(this);
        }

        private void LoadTables()
        {
            try
            {
                var tables = SchemaHelper.GetUserTables();
                _lstTables.DataSource = tables;

                // Autoabrir tabla si viene desde un atajo
                if (!string.IsNullOrWhiteSpace(_initialTable))
                {
                    var list = tables.ToList();
                    var idx = list.FindIndex(t => string.Equals(t, _initialTable, StringComparison.OrdinalIgnoreCase));
                    if (idx >= 0)
                    {
                        _lstTables.SelectedIndex = idx;
                        LoadSelectedTable();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void FilterTables()
        {
            try
            {
                var q = (_txtSearchTable.Text ?? "").Trim().ToLowerInvariant();
                var all = SchemaHelper.GetUserTables();

                if (!string.IsNullOrWhiteSpace(q))
                    all = all.Where(t => t.ToLowerInvariant().Contains(q)).ToList();

                _lstTables.DataSource = all;
            }
            catch { }
        }

        private void LoadSelectedTable()
        {
            var t = _lstTables.SelectedItem as string;
            if (string.IsNullOrWhiteSpace(t))
            {
                MessageBox.Show(this, "Selecciona una tabla.", "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            _currentTable = t;
            Reload();
        }

        private void Reload()
        {
            if (string.IsNullOrWhiteSpace(_currentTable)) return;

            try
            {
                _grid.DataSource = null;
                _data = null;
                _adapter = null;

                var top = int.Parse(_cmbTop.SelectedItem != null ? _cmbTop.SelectedItem.ToString() : "100");
                var where = (_txtWhere.Text ?? "").Trim();

                var sql = "SELECT TOP " + top + " * FROM [" + _currentTable + "]";
                if (!string.IsNullOrWhiteSpace(where))
                    sql += " WHERE " + where;

                using (var con = new OleDbConnection(DbSession.CurrentConnectionString))
                {
                    con.Open();
                    _adapter = new OleDbDataAdapter(sql, con);
                    var cb = new OleDbCommandBuilder(_adapter);

                    _data = new DataTable();
                    _adapter.Fill(_data);
                }

                _grid.DataSource = _data;

                _btnSave.Enabled = true;
                _btnReload.Enabled = true;
                _btnExportCsv.Enabled = true;

                _lblStatus.Text = "Tabla: " + _currentTable + " | Filas cargadas: " + _data.Rows.Count;
            }
            catch (Exception ex)
            {
                _btnSave.Enabled = false;
                _btnReload.Enabled = false;
                _btnExportCsv.Enabled = false;

                MessageBox.Show(this, ex.Message, "No se pudo cargar", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Save()
        {
            if (_adapter == null || _data == null) return;

            try
            {
                _grid.EndEdit();

                var changes = _data.GetChanges();
                if (changes == null)
                {
                    MessageBox.Show(this, "No hay cambios para guardar.", "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                using (var con = new OleDbConnection(DbSession.CurrentConnectionString))
                {
                    con.Open();

                    if (_adapter.SelectCommand != null) _adapter.SelectCommand.Connection = con;
                    if (_adapter.UpdateCommand != null) _adapter.UpdateCommand.Connection = con;
                    if (_adapter.InsertCommand != null) _adapter.InsertCommand.Connection = con;
                    if (_adapter.DeleteCommand != null) _adapter.DeleteCommand.Connection = con;

                    var affected = _adapter.Update(_data);
                    _data.AcceptChanges();

                    MessageBox.Show(this, "Guardado OK. Filas afectadas: " + affected, "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }

                _lblStatus.Text = "Tabla: " + _currentTable + " | Guardado OK";
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Error guardando", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportCsv()
        {
            if (_data == null || _data.Columns.Count == 0) return;

            using (var sfd = new SaveFileDialog
            {
                Filter = "CSV (*.csv)|*.csv",
                FileName = _currentTable + ".csv",
                Title = "Exportar CSV"
            })
            {
                if (sfd.ShowDialog(this) != DialogResult.OK) return;

                try
                {
                    using (var sw = new StreamWriter(sfd.FileName, false, Encoding.UTF8))
                    {
                        var cols = _data.Columns.Cast<DataColumn>().Select(c => EscapeCsv(c.ColumnName));
                        sw.WriteLine(string.Join(";", cols));

                        foreach (DataRow r in _data.Rows)
                        {
                            var vals = _data.Columns.Cast<DataColumn>().Select(c => EscapeCsv(r[c]));
                            sw.WriteLine(string.Join(";", vals));
                        }
                    }

                    MessageBox.Show(this, "CSV exportado OK.", "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, "Error exportando", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private string EscapeCsv(object v)
        {
            if (v == null || v == DBNull.Value) return "";
            var s = Convert.ToString(v) ?? "";
            s = s.Replace("\"", "\"\"");

            if (s.Contains(";") || s.Contains("\""))
                return "\"" + s + "\"";

            return s;
        }
    }
}
