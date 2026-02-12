using System;
using System.Data;
using System.Data.OleDb;
using System.Windows.Forms;
using LEGYAS.Crud;
using LEGYAS.Data;

namespace LEGYAS.UI
{
    /// <summary>
    /// CRUD real (listar/editar/guardar/borrar) para tablas Access.
    /// IMPORTANTE: esta clase es PARTIAL para que sea compatible con un .Designer.cs existente.
    /// Si existe Designer, se llama InitializeComponent() y luego se reconstruye la UI.
    /// </summary>
    public sealed partial class GenericCrudForm : Form
    {
        private readonly CrudDefinition _def;

        private DataGridView _grid;
        private BindingSource _bs;
        private ToolStrip _tool;
        private ToolStripButton _btnReload, _btnNew, _btnDelete, _btnSave, _btnClose;

        private DataTable _dt;
        private OleDbDataAdapter _da;

        public GenericCrudForm(CrudDefinition def)
        {
            _def = def ?? throw new ArgumentNullException(nameof(def));

            InitializeComponent();
            Controls.Clear();

            Text = string.IsNullOrWhiteSpace(_def.Title) ? _def.Key : _def.Title;
            StartPosition = FormStartPosition.CenterParent;
            Width = 1100;
            Height = 700;

            BuildUi();
            Load += (s, e) => Reload();
        }

        private void BuildUi()
        {
            _tool = new ToolStrip();

            _btnReload = new ToolStripButton("Recargar");
            _btnReload.Click += (s, e) => Reload();

            _btnNew = new ToolStripButton("Nuevo");
            _btnNew.Click += (s, e) => AddNew();

            _btnDelete = new ToolStripButton("Eliminar");
            _btnDelete.Click += (s, e) => DeleteCurrent();

            _btnSave = new ToolStripButton("Guardar");
            _btnSave.Click += (s, e) => Save();

            _btnClose = new ToolStripButton("Cerrar");
            _btnClose.Alignment = ToolStripItemAlignment.Right;
            _btnClose.Click += (s, e) => Close();

            _tool.Items.AddRange(new ToolStripItem[]
            {
                _btnReload,
                new ToolStripSeparator(),
                _btnNew,
                _btnDelete,
                new ToolStripSeparator(),
                _btnSave,
                _btnClose
            });

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = true,
                AllowUserToAddRows = true,
                AllowUserToDeleteRows = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect
            };

            _bs = new BindingSource();
            _grid.DataSource = _bs;

            Controls.Add(_grid);
            Controls.Add(_tool);
            _tool.Dock = DockStyle.Top;
        }

        private string BuildSelectSql()
        {
            var sql = "SELECT * FROM [" + _def.TableName + "]";
            if (!string.IsNullOrWhiteSpace(_def.DefaultFilter))
                sql += " WHERE " + _def.DefaultFilter;
            return sql;
        }

        private void Reload()
        {
            try
            {
                using (var cn = OleDbContext.Open())
                {
                    var sql = BuildSelectSql();

                    _da = new OleDbDataAdapter(sql, cn);
                    var cb = new OleDbCommandBuilder(_da);

                    _dt = new DataTable();
                    _da.Fill(_dt);

                    _bs.DataSource = _dt;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Error cargando datos:\n\n" + ex.Message, "LEGYAS",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void AddNew()
        {
            try { _bs.AddNew(); } catch { }
        }

        private void DeleteCurrent()
        {
            try
            {
                if (_bs.Current == null) return;

                if (MessageBox.Show(this, "¿Eliminar el registro seleccionado?", "LEGYAS",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                    return;

                _bs.RemoveCurrent();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "No se pudo eliminar:\n\n" + ex.Message, "LEGYAS",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Save()
        {
            try
            {
                if (_dt == null || _da == null) return;

                Validate();
                _bs.EndEdit();

                using (var cn = OleDbContext.Open())
                {
                    _da.SelectCommand.Connection = cn;

                    var cb = new OleDbCommandBuilder(_da);
                    _da.InsertCommand = cb.GetInsertCommand(true);
                    _da.UpdateCommand = cb.GetUpdateCommand(true);
                    _da.DeleteCommand = cb.GetDeleteCommand(true);

                    _da.Update(_dt);
                }

                MessageBox.Show(this, "Guardado OK.", "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Reload();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Error guardando:\n\n" + ex.Message, "LEGYAS",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
