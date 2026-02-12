// Archivo: Contabilidad/AutoContabilizacionConfigForm.cs
using System;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Data;

namespace LEGYAS.Contabilidad
{
    public partial class AutoContabilizacionConfigForm : Form
    {
        private DataGridView _grid;
        private Button _btnGuardar;
        private Button _btnReset;
        private Button _btnCerrar;

        private int EmpresaIdSafe => (AppState.EmpresaId > 0) ? AppState.EmpresaId : 0;

        public AutoContabilizacionConfigForm()
        {
            Text = "Contabilidad - Configuración auto-contabilización";
            Width = 720;
            Height = 520;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            LoadData();
        }

        private static AccessDb OpenDbSmart()
        {
            if (DbSession.IsReady) return DbSession.OpenDb();
            return AccessDb.OpenMain();
        }

        private void BuildUi()
        {
            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false
            };

            var bottom = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 44,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(8)
            };

            _btnGuardar = new Button { Text = "Guardar", Width = 120 };
            _btnGuardar.Click += (s, e) => Save();

            _btnReset = new Button { Text = "Reset defaults", Width = 120 };
            _btnReset.Click += (s, e) => ResetDefaults();

            _btnCerrar = new Button { Text = "Cerrar", Width = 120 };
            _btnCerrar.Click += (s, e) => Close();

            bottom.Controls.Add(_btnCerrar);
            bottom.Controls.Add(_btnGuardar);
            bottom.Controls.Add(_btnReset);

            Controls.Add(_grid);
            Controls.Add(bottom);
        }

        private void LoadData()
        {
            try
            {
                using (var db = OpenDbSmart())
                {
                    IntegracionContableBootstrap.EnsureDefaults(db, EmpresaIdSafe);
                    var dt = IntegracionContableBootstrap.GetAutoOrigenTable(db, EmpresaIdSafe);
                    _grid.DataSource = dt;

                    if (_grid.Columns.Contains("Id"))
                        _grid.Columns["Id"].ReadOnly = true;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Config auto-contabilización", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Save()
        {
            try
            {
                var dt = _grid.DataSource as DataTable;
                if (dt == null) return;

                using (var db = OpenDbSmart())
                {
                    IntegracionContableBootstrap.Ensure(db);

                    foreach (DataRow r in dt.Rows)
                    {
                        var id = ToLong(r["Id"]);
                        var origen = Convert.ToString(r["Origen"]) ?? "";
                        var auto = ToBool(r["AutoContabilizar"]);

                        if (id > 0)
                        {
                            db.Execute(
                                "UPDATE C_AUTO_ORIGEN SET Origen=?, AutoContabilizar=? WHERE Id=?",
                                AccessDb.P("@p1", origen),
                                AccessDb.P("@p2", auto),
                                AccessDb.P("@p3", id));
                        }
                    }
                }

                MessageBox.Show(this, "Guardado OK.", "Contabilidad", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Guardar", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ResetDefaults()
        {
            try
            {
                using (var db = OpenDbSmart())
                {
                    IntegracionContableBootstrap.EnsureDefaults(db, EmpresaIdSafe);
                }
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Reset defaults", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static long ToLong(object v)
        {
            if (v == null || v == DBNull.Value) return 0;
            long n;
            return long.TryParse(Convert.ToString(v), out n) ? n : 0;
        }

        private static bool ToBool(object v)
        {
            try
            {
                if (v == null || v == DBNull.Value) return false;
                if (v is bool b) return b;
                var s = (Convert.ToString(v) ?? "").Trim();
                if (s == "1" || s.Equals("true", StringComparison.OrdinalIgnoreCase) || s == "-1") return true;
                return false;
            }
            catch { return false; }
        }
    }
}
