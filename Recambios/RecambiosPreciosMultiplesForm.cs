// Archivo: Recambios/RecambiosPreciosMultiplesForm.cs (NUEVO)
using System;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Data;

namespace LEGYAS.Recambios
{
    /// <summary>
    /// Precios múltiples (Tarifas) - paridad funcional VBSIR.
    /// Mantiene circuito: no duplica artículos, guarda solo overrides por tarifa.
    /// Tablas:
    /// - R_Tarifas (cabecera)
    /// - R_TarifaPrecios (override precio por artículo)
    /// </summary>
    public sealed class RecambiosPreciosMultiplesForm : Form
    {
        private ComboBox _cboTarifa;
        private Button _btnTarifaNueva;
        private Button _btnTarifaRenombrar;
        private Button _btnCargar;
        private TextBox _txtFiltro;
        private DataGridView _grid;
        private Label _lblInfo;

        private long _tarifaId;

        public RecambiosPreciosMultiplesForm()
        {
            Text = "Recambios - Precios múltiples (Tarifas)";
            Width = 1200;
            Height = 740;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Load += (s, e) =>
            {
                EnsureSchema();
                LoadTarifas();
                LoadArticulos();
            };
        }

        private static AccessDb OpenDbSmart()
        {
            if (DbSession.IsReady) return DbSession.OpenDb();
            return AccessDb.OpenMain();
        }

        private int EmpresaIdSafe => AppState.EmpresaId > 0 ? AppState.EmpresaId : 0;

        private void EnsureSchema()
        {
            // Garantiza que RecambiosBootstrap haya creado tablas
            try { RecambiosBootstrap.Ensure(); } catch { }
        }

        private void BuildUi()
        {
            var top = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 52,
                Padding = new Padding(10),
                AutoScroll = true,
                WrapContents = false
            };

            top.Controls.Add(new Label { Text = "Tarifa:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            _cboTarifa = new ComboBox { Width = 220, DropDownStyle = ComboBoxStyle.DropDownList };
            _cboTarifa.SelectedIndexChanged += (s, e) =>
            {
                if (_cboTarifa.SelectedValue == null) return;
                _tarifaId = Convert.ToInt64(_cboTarifa.SelectedValue);
                LoadArticulos();
            };
            top.Controls.Add(_cboTarifa);

            _btnTarifaNueva = new Button { Text = "Nueva", Width = 80 };
            _btnTarifaNueva.Click += (s, e) => NuevaTarifa();
            top.Controls.Add(_btnTarifaNueva);

            _btnTarifaRenombrar = new Button { Text = "Renombrar", Width = 90 };
            _btnTarifaRenombrar.Click += (s, e) => RenombrarTarifa();
            top.Controls.Add(_btnTarifaRenombrar);

            top.Controls.Add(new Label { Text = "Filtro:", AutoSize = true, Padding = new Padding(18, 8, 0, 0) });
            _txtFiltro = new TextBox { Width = 240 };
            top.Controls.Add(_txtFiltro);

            _btnCargar = new Button { Text = "Cargar", Width = 90 };
            _btnCargar.Click += (s, e) => LoadArticulos();
            top.Controls.Add(_btnCargar);

            Controls.Add(top);

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.CellSelect
            };
            _grid.CellEndEdit += (s, e) => PersistCell(e.RowIndex, e.ColumnIndex);
            Controls.Add(_grid);

            _lblInfo = new Label { Dock = DockStyle.Bottom, Height = 24, Padding = new Padding(10, 4, 10, 0) };
            Controls.Add(_lblInfo);
        }

        private void LoadTarifas()
        {
            if (EmpresaIdSafe <= 0)
            {
                MessageBox.Show(this, "Selecciona una empresa.", "Tarifas", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var db = OpenDbSmart())
            {
                var dt = db.Query("SELECT Id, Codigo, Nombre FROM R_Tarifas WHERE EmpresaId=? AND Activo=TRUE ORDER BY Codigo",
                    AccessDb.P("@e", EmpresaIdSafe));

                if (dt.Rows.Count == 0)
                {
                    // Crear una tarifa por defecto (VBSIR: precio múltiple)
                    db.ExecuteNonQuery(
                        "INSERT INTO R_Tarifas (EmpresaId, Codigo, Nombre, Activo, CreatedAt, UpdatedAt) VALUES (?,?,?,?,?,?)",
                        AccessDb.P("@e", EmpresaIdSafe),
                        AccessDb.P("@c", "PVP2"),
                        AccessDb.P("@n", "Tarifa PVP2"),
                        AccessDb.P("@a", true),
                        AccessDb.P("@ca", DateTime.Now),
                        AccessDb.P("@ua", DateTime.Now));

                    dt = db.Query("SELECT Id, Codigo, Nombre FROM R_Tarifas WHERE EmpresaId=? AND Activo=TRUE ORDER BY Codigo",
                        AccessDb.P("@e", EmpresaIdSafe));
                }

                _cboTarifa.DisplayMember = "Codigo";
                _cboTarifa.ValueMember = "Id";
                _cboTarifa.DataSource = dt;

                if (_cboTarifa.SelectedValue != null)
                    _tarifaId = Convert.ToInt64(_cboTarifa.SelectedValue);
            }
        }

        private void NuevaTarifa()
        {
            if (EmpresaIdSafe <= 0) return;

            var codigo = Prompt("Código tarifa (ej: PVP3):", "Nueva tarifa");
            if (string.IsNullOrWhiteSpace(codigo)) return;

            var nombre = Prompt("Nombre tarifa:", "Nueva tarifa");
            if (string.IsNullOrWhiteSpace(nombre)) nombre = codigo.Trim();

            using (var db = OpenDbSmart())
            {
                // Evitar duplicado por empresa+codigo
                var exists = db.ExecuteScalar("SELECT COUNT(*) FROM R_Tarifas WHERE EmpresaId=? AND Codigo=?",
                    AccessDb.P("@e", EmpresaIdSafe),
                    AccessDb.P("@c", codigo.Trim().ToUpperInvariant()));
                try
                {
                    if (Convert.ToInt32(exists) > 0)
                    {
                        MessageBox.Show(this, "Ya existe una tarifa con ese código.", "Tarifas", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                }
                catch { }

                db.ExecuteNonQuery(
                    "INSERT INTO R_Tarifas (EmpresaId, Codigo, Nombre, Activo, CreatedAt, UpdatedAt) VALUES (?,?,?,?,?,?)",
                    AccessDb.P("@e", EmpresaIdSafe),
                    AccessDb.P("@c", codigo.Trim().ToUpperInvariant()),
                    AccessDb.P("@n", nombre.Trim()),
                    AccessDb.P("@a", true),
                    AccessDb.P("@ca", DateTime.Now),
                    AccessDb.P("@ua", DateTime.Now));
            }

            LoadTarifas();
        }

        private void RenombrarTarifa()
        {
            if (_cboTarifa.SelectedValue == null) return;
            var tarifaId = Convert.ToInt64(_cboTarifa.SelectedValue);

            var nombre = Prompt("Nuevo nombre tarifa:", "Renombrar tarifa");
            if (string.IsNullOrWhiteSpace(nombre)) return;

            using (var db = OpenDbSmart())
            {
                db.ExecuteNonQuery("UPDATE R_Tarifas SET Nombre=?, UpdatedAt=? WHERE EmpresaId=? AND Id=?",
                    AccessDb.P("@n", nombre.Trim()),
                    AccessDb.P("@u", DateTime.Now),
                    AccessDb.P("@e", EmpresaIdSafe),
                    AccessDb.P("@id", tarifaId));
            }

            LoadTarifas();
        }

        private void LoadArticulos()
        {
            if (EmpresaIdSafe <= 0) return;
            if (_tarifaId <= 0 && _cboTarifa.SelectedValue != null)
                _tarifaId = Convert.ToInt64(_cboTarifa.SelectedValue);

            var f = (_txtFiltro.Text ?? "").Trim();
            var like = "%" + f.Replace("'", "''") + "%";

            using (var db = OpenDbSmart())
            {
                var sql = @"
SELECT 
    a.Id AS ArticuloId,
    a.Codigo,
    a.Descripcion,
    a.PrecioVenta AS PvpBase,
    tp.Precio AS PvpTarifa
FROM R_Articulos a
LEFT JOIN R_TarifaPrecios tp ON tp.ArticuloId=a.Id AND tp.TarifaId=?
WHERE a.EmpresaId=?
";

                if (!string.IsNullOrWhiteSpace(f))
                    sql += " AND (a.Codigo LIKE ? OR a.Descripcion LIKE ?) ";

                sql += " ORDER BY a.Codigo";

                DataTable dt = string.IsNullOrWhiteSpace(f)
                    ? db.Query(sql, AccessDb.P("@t", _tarifaId), AccessDb.P("@e", EmpresaIdSafe))
                    : db.Query(sql, AccessDb.P("@t", _tarifaId), AccessDb.P("@e", EmpresaIdSafe),
                        AccessDb.P("@p1", like), AccessDb.P("@p2", like));

                _grid.DataSource = dt;

                // Columnas editables
                if (_grid.Columns.Contains("ArticuloId"))
                    _grid.Columns["ArticuloId"].Visible = false;
                if (_grid.Columns.Contains("PvpBase"))
                    _grid.Columns["PvpBase"].ReadOnly = true;
                if (_grid.Columns.Contains("Codigo"))
                    _grid.Columns["Codigo"].ReadOnly = true;
                if (_grid.Columns.Contains("Descripcion"))
                    _grid.Columns["Descripcion"].ReadOnly = true;

                if (_grid.Columns.Contains("PvpTarifa"))
                    _grid.Columns["PvpTarifa"].HeaderText = "PVP Tarifa (editable)";

                _lblInfo.Text = $"Artículos: {dt.Rows.Count}";
            }
        }

        private void PersistCell(int rowIndex, int colIndex)
        {
            try
            {
                if (rowIndex < 0 || colIndex < 0) return;
                if (_grid.DataSource == null) return;

                var col = _grid.Columns[colIndex];
                if (col == null || col.Name != "PvpTarifa") return;

                var rv = _grid.Rows[rowIndex].DataBoundItem as DataRowView;
                if (rv == null) return;

                long articuloId = 0;
                try { articuloId = Convert.ToInt64(rv["ArticuloId"]); } catch { }
                if (articuloId <= 0 || _tarifaId <= 0) return;

                decimal precio = 0m;
                bool hasValue = true;
                try
                {
                    if (rv["PvpTarifa"] == DBNull.Value)
                        hasValue = false;
                    else
                        precio = Convert.ToDecimal(rv["PvpTarifa"]);
                }
                catch { hasValue = false; }

                using (var db = OpenDbSmart())
                {
                    var existing = db.ExecuteScalar("SELECT Id FROM R_TarifaPrecios WHERE TarifaId=? AND ArticuloId=?",
                        AccessDb.P("@t", _tarifaId),
                        AccessDb.P("@a", articuloId));

                    long rowId = 0;
                    try { rowId = Convert.ToInt64(existing); } catch { rowId = 0; }

                    if (!hasValue || precio <= 0m)
                    {
                        // Si se deja vacío o 0, elimina override (vuelve a PVP base)
                        db.ExecuteNonQuery("DELETE FROM R_TarifaPrecios WHERE TarifaId=? AND ArticuloId=?",
                            AccessDb.P("@t", _tarifaId),
                            AccessDb.P("@a", articuloId));
                        return;
                    }

                    if (rowId > 0)
                    {
                        db.ExecuteNonQuery("UPDATE R_TarifaPrecios SET Precio=?, UpdatedAt=? WHERE Id=?",
                            AccessDb.P("@p", precio),
                            AccessDb.P("@u", DateTime.Now),
                            AccessDb.P("@id", rowId));
                    }
                    else
                    {
                        db.ExecuteNonQuery("INSERT INTO R_TarifaPrecios (TarifaId, ArticuloId, Precio, UpdatedAt) VALUES (?,?,?,?)",
                            AccessDb.P("@t", _tarifaId),
                            AccessDb.P("@a", articuloId),
                            AccessDb.P("@p", precio),
                            AccessDb.P("@u", DateTime.Now));
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Guardar precio tarifa", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static string Prompt(string text, string caption)
        {
            using (var f = new Form { Width = 420, Height = 150, Text = caption, StartPosition = FormStartPosition.CenterParent })
            {
                var lbl = new Label { Left = 10, Top = 10, Text = text, AutoSize = true };
                var tb = new TextBox { Left = 10, Top = 40, Width = 380 };
                var ok = new Button { Text = "OK", Left = 220, Width = 80, Top = 72, DialogResult = DialogResult.OK };
                var cancel = new Button { Text = "Cancelar", Left = 310, Width = 80, Top = 72, DialogResult = DialogResult.Cancel };
                f.Controls.Add(lbl);
                f.Controls.Add(tb);
                f.Controls.Add(ok);
                f.Controls.Add(cancel);
                f.AcceptButton = ok;
                f.CancelButton = cancel;

                return f.ShowDialog() == DialogResult.OK ? tb.Text : null;
            }
        }
    }
}
