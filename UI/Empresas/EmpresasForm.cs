using System;
using System.Data;
using System.Data.OleDb;
using System.Drawing;
using System.Windows.Forms;

namespace LEGYAS.UI.Empresas
{
    /// <summary>
    /// Maestro de empresas (SAMOA.MDB): EMPRESAS + CONFIG(EMPRESA_ACTIVA_ID).
    /// No toca MainForm. No duplica circuitos.
    /// </summary>
    public class EmpresasForm : Form
    {
        private const string MASTER_DB = "SAMOA.MDB";

        private DataGridView _grid;
        private Button _btnNuevo;
        private Button _btnEditar;
        private Button _btnActivar;
        private Button _btnRefrescar;
        private Button _btnCerrar;

        public EmpresasForm()
        {
            Text = "Empresas";
            StartPosition = FormStartPosition.CenterParent;
            Width = 820;
            Height = 520;

            BuildUi();

            Shown += (s, e) => Refrescar();
        }

        private void BuildUi()
        {
            var top = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 46,
                Padding = new Padding(10, 10, 10, 0),
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false
            };

            _btnNuevo = new Button { Text = "Nuevo", Width = 110, Height = 26 };
            _btnEditar = new Button { Text = "Editar", Width = 110, Height = 26 };
            _btnActivar = new Button { Text = "Activar", Width = 110, Height = 26 };
            _btnRefrescar = new Button { Text = "Refrescar", Width = 110, Height = 26 };
            _btnCerrar = new Button { Text = "Cerrar", Width = 110, Height = 26 };

            _btnNuevo.Click += (s, e) => Nuevo();
            _btnEditar.Click += (s, e) => Editar();
            _btnActivar.Click += (s, e) => Activar();
            _btnRefrescar.Click += (s, e) => Refrescar();
            _btnCerrar.Click += (s, e) => Close();

            top.Controls.Add(_btnNuevo);
            top.Controls.Add(_btnEditar);
            top.Controls.Add(_btnActivar);
            top.Controls.Add(_btnRefrescar);
            top.Controls.Add(_btnCerrar);

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };

            _grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) Editar(); };

            Controls.Add(_grid);
            Controls.Add(top);
        }

        private void Refrescar()
        {
            EnsureMasterSchema();

            using (var cn = DbHelper.OpenConnection(MASTER_DB))
            using (var cmd = cn.CreateCommand())
            {
                cmd.CommandText = "SELECT Id, Codigo, Nombre, Activa FROM EMPRESAS ORDER BY Codigo";

                var dt = new DataTable();
                using (var da = new OleDbDataAdapter(cmd))
                {
                    da.Fill(dt);
                }

                _grid.DataSource = dt;

                // Ajustes visuales
                if (_grid.Columns.Contains("Id")) _grid.Columns["Id"].FillWeight = 15;
                if (_grid.Columns.Contains("Codigo")) _grid.Columns["Codigo"].FillWeight = 20;
                if (_grid.Columns.Contains("Nombre")) _grid.Columns["Nombre"].FillWeight = 50;
                if (_grid.Columns.Contains("Activa")) _grid.Columns["Activa"].FillWeight = 15;
            }
        }

        private void Nuevo()
        {
            EnsureMasterSchema();

            using (var dlg = new EmpresaEditDialog("Nueva empresa", "", ""))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                using (var cn = DbHelper.OpenConnection(MASTER_DB))
                using (var cmd = cn.CreateCommand())
                {
                    cmd.CommandText = "INSERT INTO EMPRESAS (Codigo, Nombre, Activa) VALUES (?,?,False)";
                    cmd.Parameters.Add(new OleDbParameter("@p1", dlg.Codigo));
                    cmd.Parameters.Add(new OleDbParameter("@p2", dlg.Nombre));
                    cmd.ExecuteNonQuery();
                }
            }

            Refrescar();
        }

        private void Editar()
        {
            EnsureMasterSchema();

            long id = GetSelectedId();
            if (id <= 0)
            {
                MessageBox.Show(this, "Selecciona una empresa.", "Empresas", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string codigo, nombre;
            bool activa;

            using (var cn = DbHelper.OpenConnection(MASTER_DB))
            using (var cmd = cn.CreateCommand())
            {
                cmd.CommandText = "SELECT Codigo, Nombre, Activa FROM EMPRESAS WHERE Id=?";
                cmd.Parameters.Add(new OleDbParameter("@p1", id));

                using (var rd = cmd.ExecuteReader())
                {
                    if (!rd.Read())
                    {
                        MessageBox.Show(this, "Empresa no encontrada.", "Empresas", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    codigo = Convert.ToString(rd["Codigo"] ?? "") ?? "";
                    nombre = Convert.ToString(rd["Nombre"] ?? "") ?? "";
                    activa = ToBool(rd["Activa"]);
                }
            }

            using (var dlg = new EmpresaEditDialog("Editar empresa", codigo, nombre))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                using (var cn = DbHelper.OpenConnection(MASTER_DB))
                using (var cmd = cn.CreateCommand())
                {
                    cmd.CommandText = "UPDATE EMPRESAS SET Codigo=?, Nombre=? WHERE Id=?";
                    cmd.Parameters.Add(new OleDbParameter("@p1", dlg.Codigo));
                    cmd.Parameters.Add(new OleDbParameter("@p2", dlg.Nombre));
                    cmd.Parameters.Add(new OleDbParameter("@p3", id));
                    cmd.ExecuteNonQuery();
                }
            }

            Refrescar();
        }

        private void Activar()
        {
            EnsureMasterSchema();

            long id = GetSelectedId();
            if (id <= 0)
            {
                MessageBox.Show(this, "Selecciona una empresa.", "Empresas", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var cn = DbHelper.OpenConnection(MASTER_DB))
            {
                // Marcar activa visualmente
                using (var cmd = cn.CreateCommand())
                {
                    cmd.CommandText = "UPDATE EMPRESAS SET Activa=False";
                    cmd.ExecuteNonQuery();
                }
                using (var cmd = cn.CreateCommand())
                {
                    cmd.CommandText = "UPDATE EMPRESAS SET Activa=True WHERE Id=?";
                    cmd.Parameters.Add(new OleDbParameter("@p1", id));
                    cmd.ExecuteNonQuery();
                }

                // CONFIG EMPRESA_ACTIVA_ID (upsert)
                UpsertConfig(cn, "EMPRESA_ACTIVA_ID", id.ToString());
            }

            // AppState (circuito runtime)
            try {
                LEGYAS.Core.AppStateCompat.TrySetEmpresaId((int)id);
            }
            catch { }

            // (Opcional) reaplicar bootstrap/enforcement tras cambio
            try { LEGYAS.Core.MultiEmpresaBootstrap.Ensure(); } catch { }

            Refrescar();
            MessageBox.Show(this, "Empresa activa actualizada.", "Empresas", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private long GetSelectedId()
        {
            try
            {
                if (_grid.CurrentRow == null) return 0;
                var v = _grid.CurrentRow.Cells["Id"].Value;
                long id;
                if (v == null || v == DBNull.Value) return 0;
                if (long.TryParse(Convert.ToString(v), out id)) return id;
                return 0;
            }
            catch { return 0; }
        }

        private static bool ToBool(object v)
        {
            try
            {
                if (v == null || v == DBNull.Value) return false;
                if (v is bool) return (bool)v;
                var s = Convert.ToString(v);
                return s == "True" || s == "1" || s == "-1";
            }
            catch { return false; }
        }

        private static void EnsureMasterSchema()
        {
            // Asegura tablas base (sin romper si ya existen)
            using (var cn = DbHelper.OpenConnection(MASTER_DB))
            {
                // CONFIG
                using (var cmd = cn.CreateCommand())
                {
                    try
                    {
                        cmd.CommandText = "SELECT COUNT(*) FROM CONFIG";
                        cmd.ExecuteScalar();
                    }
                    catch
                    {
                        cmd.CommandText = "CREATE TABLE CONFIG (Clave TEXT(80) PRIMARY KEY, Valor TEXT(255))";
                        cmd.ExecuteNonQuery();
                    }
                }

                // EMPRESAS
                using (var cmd = cn.CreateCommand())
                {
                    try
                    {
                        cmd.CommandText = "SELECT COUNT(*) FROM EMPRESAS";
                        cmd.ExecuteScalar();
                    }
                    catch
                    {
                        cmd.CommandText = @"
CREATE TABLE EMPRESAS (
    Id AUTOINCREMENT PRIMARY KEY,
    Codigo TEXT(10),
    Nombre TEXT(120),
    Activa YESNO
)";
                        cmd.ExecuteNonQuery();

                        // Inserta una empresa por defecto
                        cmd.CommandText = "INSERT INTO EMPRESAS (Codigo, Nombre, Activa) VALUES ('001','Empresa 1', True)";
                        cmd.ExecuteNonQuery();

                        UpsertConfig(cn, "EMPRESA_ACTIVA_ID", "1");
                    }
                }

                // Si existe tabla pero no hay empresa, crea una
                using (var cmd = cn.CreateCommand())
                {
                    cmd.CommandText = "SELECT COUNT(*) FROM EMPRESAS";
                    int n = Convert.ToInt32(cmd.ExecuteScalar() ?? 0);
                    if (n <= 0)
                    {
                        cmd.CommandText = "INSERT INTO EMPRESAS (Codigo, Nombre, Activa) VALUES ('001','Empresa 1', True)";
                        cmd.ExecuteNonQuery();
                        UpsertConfig(cn, "EMPRESA_ACTIVA_ID", "1");
                    }
                }
            }
        }

        private static void UpsertConfig(OleDbConnection cn, string clave, string valor)
        {
            using (var cmd = cn.CreateCommand())
            {
                cmd.CommandText = "UPDATE CONFIG SET Valor=? WHERE Clave=?";
                cmd.Parameters.Add(new OleDbParameter("@p1", valor));
                cmd.Parameters.Add(new OleDbParameter("@p2", clave));
                int rows = cmd.ExecuteNonQuery();

                if (rows <= 0)
                {
                    cmd.Parameters.Clear();
                    cmd.CommandText = "INSERT INTO CONFIG (Clave, Valor) VALUES (?,?)";
                    cmd.Parameters.Add(new OleDbParameter("@p1", clave));
                    cmd.Parameters.Add(new OleDbParameter("@p2", valor));
                    cmd.ExecuteNonQuery();
                }
            }
        }

        /// <summary>
        /// Dialog sencillo para editar empresa (sin Designer).
        /// </summary>
        private sealed class EmpresaEditDialog : Form
        {
            private TextBox _txtCodigo;
            private TextBox _txtNombre;
            private Button _ok;
            private Button _cancel;

            public string Codigo { get { return (_txtCodigo.Text ?? "").Trim(); } }
            public string Nombre { get { return (_txtNombre.Text ?? "").Trim(); } }

            public EmpresaEditDialog(string title, string codigo, string nombre)
            {
                Text = title;
                StartPosition = FormStartPosition.CenterParent;
                Width = 520;
                Height = 200;
                FormBorderStyle = FormBorderStyle.FixedDialog;
                MaximizeBox = false;
                MinimizeBox = false;

                var lblC = new Label { Text = "Código", Left = 16, Top = 20, Width = 80 };
                var lblN = new Label { Text = "Nombre", Left = 16, Top = 60, Width = 80 };

                _txtCodigo = new TextBox { Left = 110, Top = 16, Width = 360, Text = codigo ?? "" };
                _txtNombre = new TextBox { Left = 110, Top = 56, Width = 360, Text = nombre ?? "" };

                _ok = new Button { Text = "Aceptar", Width = 110, Height = 28, Left = 250, Top = 110, DialogResult = DialogResult.OK };
                _cancel = new Button { Text = "Cancelar", Width = 110, Height = 28, Left = 360, Top = 110, DialogResult = DialogResult.Cancel };

                _ok.Click += (s, e) =>
                {
                    if (string.IsNullOrWhiteSpace(Codigo) || string.IsNullOrWhiteSpace(Nombre))
                    {
                        MessageBox.Show(this, "Código y Nombre son obligatorios.", "Empresa", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        DialogResult = DialogResult.None;
                        return;
                    }
                };

                Controls.Add(lblC);
                Controls.Add(lblN);
                Controls.Add(_txtCodigo);
                Controls.Add(_txtNombre);
                Controls.Add(_ok);
                Controls.Add(_cancel);

                AcceptButton = _ok;
                CancelButton = _cancel;
            }
        }
    }
}

// Shim opcional: si en alguna parte instancias "new EmpresasForm()" con namespace LEGYAS directo
namespace LEGYAS
{
    public class EmpresasForm : LEGYAS.UI.Empresas.EmpresasForm
    {
        public EmpresasForm() : base() { }
    }
}
