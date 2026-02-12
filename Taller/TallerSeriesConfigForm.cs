// Archivo: Taller/TallerSeriesConfigForm.cs
using System;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Data;

namespace LEGYAS.Taller
{
    public partial class TallerSeriesConfigForm : Form
    {
        private DataGridView _grid;
        private Button _btnGuardar;
        private Button _btnCerrar;

        private int EmpresaIdSafe => (AppState.EmpresaId > 0) ? AppState.EmpresaId : 0;

        public TallerSeriesConfigForm()
        {
            Text = "Taller - Series / Numeración";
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
                AllowUserToAddRows = true,
                AllowUserToDeleteRows = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells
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

            _btnCerrar = new Button { Text = "Cerrar", Width = 120 };
            _btnCerrar.Click += (s, e) => Close();

            bottom.Controls.Add(_btnCerrar);
            bottom.Controls.Add(_btnGuardar);

            Controls.Add(_grid);
            Controls.Add(bottom);
        }

        private void LoadData()
        {
            try
            {
                using (var db = OpenDbSmart())
                {
                    TallerBootstrap.Ensure(db);

                    EnsureDefault(db, "OT", "A");
                    EnsureDefault(db, "FACT", "A");

                    var dt = db.Query("SELECT Id, TipoDoc, Serie, UltimoNumero FROM TL_Series WHERE EmpresaId=? ORDER BY TipoDoc, Serie",
                        AccessDb.P("@p1", EmpresaIdSafe));

                    _grid.DataSource = dt;

                    if (_grid.Columns.Contains("Id"))
                        _grid.Columns["Id"].ReadOnly = true;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Series", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void EnsureDefault(AccessDb db, string tipo, string serie)
        {
            try
            {
                var dt = db.Query(
                    "SELECT Id FROM TL_Series WHERE EmpresaId=? AND TipoDoc=? AND Serie=?",
                    AccessDb.P("@p1", EmpresaIdSafe),
                    AccessDb.P("@p2", tipo),
                    AccessDb.P("@p3", serie)
                );

                if (dt.Rows.Count == 0)
                {
                    db.Execute(
                        "INSERT INTO TL_Series (EmpresaId, TipoDoc, Serie, UltimoNumero) VALUES (?,?,?,?)",
                        AccessDb.P("@i1", EmpresaIdSafe),
                        AccessDb.P("@i2", tipo),
                        AccessDb.P("@i3", serie),
                        AccessDb.P("@i4", 0L)
                    );
                }
            }
            catch { }
        }

        private void Save()
        {
            try
            {
                var dt = _grid.DataSource as DataTable;
                if (dt == null) return;

                using (var db = OpenDbSmart())
                {
                    TallerBootstrap.Ensure(db);

                    foreach (DataRow r in dt.Rows)
                    {
                        if (r.RowState == DataRowState.Deleted) continue;

                        long id = ToLong(r["Id"]);
                        var tipo = Convert.ToString(r["TipoDoc"]) ?? "";
                        var serie = Convert.ToString(r["Serie"]) ?? "A";
                        long ultimo = ToLong(r["UltimoNumero"]);

                        if (id > 0)
                        {
                            db.Execute(
                                "UPDATE TL_Series SET TipoDoc=?, Serie=?, UltimoNumero=? WHERE Id=?",
                                AccessDb.P("@p1", (tipo ?? "").Trim().ToUpperInvariant()),
                                AccessDb.P("@p2", (serie ?? "A").Trim().ToUpperInvariant()),
                                AccessDb.P("@p3", ultimo),
                                AccessDb.P("@p4", id)
                            );
                        }
                        else
                        {
                            db.Execute(
                                "INSERT INTO TL_Series (EmpresaId, TipoDoc, Serie, UltimoNumero) VALUES (?,?,?,?)",
                                AccessDb.P("@p1", EmpresaIdSafe),
                                AccessDb.P("@p2", (tipo ?? "").Trim().ToUpperInvariant()),
                                AccessDb.P("@p3", (serie ?? "A").Trim().ToUpperInvariant()),
                                AccessDb.P("@p4", ultimo)
                            );
                        }
                    }
                }

                MessageBox.Show(this, "Guardado OK.", "Series", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Guardar", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static long ToLong(object v)
        {
            if (v == null || v == DBNull.Value) return 0;
            long n;
            return long.TryParse(Convert.ToString(v), out n) ? n : 0;
        }
    }
}
