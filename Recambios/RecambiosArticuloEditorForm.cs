using System;
using System.Data;
using System.Globalization;
using System.Windows.Forms;
using LEGYAS.Data;

namespace Legyas.Recambios
{
    /// <summary>
    /// Editor de artículos (circuito único Recambios).
    /// - Stock único en R_Articulos.Stock (no aquí)
    /// - Guardado de:
    ///   - R_Articulos: Codigo, Descripcion, Marca, Familia, PrecioCoste, PrecioVenta, StockMin/Max, Activo
    ///   - R_ArticulosCfg: Ubicacion, PrecioReposicion
    /// </summary>
    public partial class RecambiosArticuloEditorForm : Form
    {
        private readonly long _articuloId;
        private readonly bool _isNew;

        private TextBox _txtCodigo;
        private TextBox _txtDesc;
        private TextBox _txtMarca;
        private TextBox _txtFamilia;

        private TextBox _txtCoste;
        private TextBox _txtPvp;
        private TextBox _txtStockMin;
        private TextBox _txtStockMax;

        private TextBox _txtUbicacion;
        private TextBox _txtReposicion;

        private CheckBox _chkActivo;

        private Button _btnGuardar;
        private Button _btnCancelar;

        public RecambiosArticuloEditorForm(long articuloId)
        {
            _articuloId = articuloId;
            _isNew = articuloId <= 0;

            Text = _isNew ? "Nuevo artículo" : "Editar artículo";
            Width = 560;
            Height = 520;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            BuildUi();

            Load += (s, e) => LoadData();
            _btnGuardar.Click += (s, e) => Save();
            _btnCancelar.Click += (s, e) => DialogResult = DialogResult.Cancel;
        }

        private void BuildUi()
        {
            var grid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 11,
                Padding = new Padding(12)
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            _txtCodigo = new TextBox { Dock = DockStyle.Fill };
            _txtDesc = new TextBox { Dock = DockStyle.Fill };
            _txtMarca = new TextBox { Dock = DockStyle.Fill };
            _txtFamilia = new TextBox { Dock = DockStyle.Fill };

            _txtCoste = new TextBox { Dock = DockStyle.Fill, TextAlign = HorizontalAlignment.Right };
            _txtPvp = new TextBox { Dock = DockStyle.Fill, TextAlign = HorizontalAlignment.Right };
            _txtStockMin = new TextBox { Dock = DockStyle.Fill, TextAlign = HorizontalAlignment.Right };
            _txtStockMax = new TextBox { Dock = DockStyle.Fill, TextAlign = HorizontalAlignment.Right };

            _txtUbicacion = new TextBox { Dock = DockStyle.Fill };
            _txtReposicion = new TextBox { Dock = DockStyle.Fill, TextAlign = HorizontalAlignment.Right };

            _chkActivo = new CheckBox { Dock = DockStyle.Left, Text = "Activo", Checked = true };

            _btnGuardar = new Button { Text = "Guardar", Width = 120, Height = 30 };
            _btnCancelar = new Button { Text = "Cancelar", Width = 120, Height = 30 };

            AddRow(grid, 0, "Código", _txtCodigo);
            AddRow(grid, 1, "Descripción", _txtDesc);
            AddRow(grid, 2, "Marca", _txtMarca);
            AddRow(grid, 3, "Familia", _txtFamilia);
            AddRow(grid, 4, "Precio coste", _txtCoste);
            AddRow(grid, 5, "Precio venta", _txtPvp);
            AddRow(grid, 6, "Stock mínimo", _txtStockMin);
            AddRow(grid, 7, "Stock máximo", _txtStockMax);
            AddRow(grid, 8, "Ubicación", _txtUbicacion);
            AddRow(grid, 9, "Precio reposición", _txtReposicion);

            grid.Controls.Add(_chkActivo, 1, 10);

            var bottom = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                FlowDirection = FlowDirection.RightToLeft,
                Height = 44,
                Padding = new Padding(12)
            };
            bottom.Controls.AddRange(new Control[] { _btnGuardar, _btnCancelar });

            Controls.Add(grid);
            Controls.Add(bottom);
        }

        private static void AddRow(TableLayoutPanel grid, int row, string label, Control ctrl)
        {
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            grid.Controls.Add(new Label { Text = label, AutoSize = true, Padding = new Padding(0, 8, 0, 0) }, 0, row);
            grid.Controls.Add(ctrl, 1, row);
        }

        private void LoadData()
        {
            try
            {
                var dbPath = AppDb.ResolveMainDbPath();
                if (string.IsNullOrWhiteSpace(dbPath))
                    throw new InvalidOperationException("No hay BD activa.");

                using (var db = new AccessDb(dbPath))
                {
                    LEGYAS.Recambios.RecambiosBootstrap.Ensure(db);

                    if (_isNew)
                    {
                        _chkActivo.Checked = true;
                        return;
                    }

                    var dt = db.Query("SELECT * FROM R_Articulos WHERE Id=?", AccessDb.P("@p1", _articuloId));
                    if (dt.Rows.Count == 0)
                        throw new InvalidOperationException("Artículo no encontrado.");

                    var r = dt.Rows[0];

                    _txtCodigo.Text = Convert.ToString(r["Codigo"]) ?? "";
                    _txtDesc.Text = Convert.ToString(r["Descripcion"]) ?? "";
                    _txtMarca.Text = Convert.ToString(r["Marca"]) ?? "";
                    _txtFamilia.Text = Convert.ToString(r["Familia"]) ?? "";

                    _txtCoste.Text = ToDec(r["PrecioCoste"]).ToString("0.00", CultureInfo.InvariantCulture);
                    _txtPvp.Text = ToDec(r["PrecioVenta"]).ToString("0.00", CultureInfo.InvariantCulture);
                    _txtStockMin.Text = ToDec(r["StockMin"]).ToString("0.##", CultureInfo.InvariantCulture);
                    _txtStockMax.Text = ToDec(r["StockMax"]).ToString("0.##", CultureInfo.InvariantCulture);

                    _chkActivo.Checked = ToBool(r["Activo"], true);

                    // CFG
                    var cfg = db.Query("SELECT * FROM R_ArticulosCfg WHERE ArticuloId=?", AccessDb.P("@p1", _articuloId));
                    if (cfg.Rows.Count > 0)
                    {
                        var c = cfg.Rows[0];
                        _txtUbicacion.Text = Convert.ToString(c["Ubicacion"]) ?? "";
                        _txtReposicion.Text = ToDec(c["PrecioReposicion"]).ToString("0.00", CultureInfo.InvariantCulture);
                    }

                    // Evita duplicados: si usas Upsert por código, no permitimos cambiarlo en edición.
                    _txtCodigo.ReadOnly = true;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Cargar artículo", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Save()
        {
            try
            {
                var codigo = (_txtCodigo.Text ?? "").Trim();
                var desc = (_txtDesc.Text ?? "").Trim();

                if (codigo.Length == 0) throw new ArgumentException("El código es obligatorio.");
                if (desc.Length == 0) throw new ArgumentException("La descripción es obligatoria.");

                var marca = (_txtMarca.Text ?? "").Trim();
                var familia = (_txtFamilia.Text ?? "").Trim();

                var coste = ParseDec(_txtCoste.Text);
                var pvp = ParseDec(_txtPvp.Text);

                var stockMin = ParseDouble(_txtStockMin.Text);
                var stockMax = ParseDouble(_txtStockMax.Text);

                var ubic = (_txtUbicacion.Text ?? "").Trim();
                var repos = ParseDec(_txtReposicion.Text);

                var activo = _chkActivo.Checked;

                var dbPath = AppDb.ResolveMainDbPath();
                if (string.IsNullOrWhiteSpace(dbPath))
                    throw new InvalidOperationException("No hay BD activa.");

                using (var db = new AccessDb(dbPath))
                {
                    LEGYAS.Recambios.RecambiosBootstrap.Ensure(db);
                    var repo = new LEGYAS.Recambios.RecambiosRepository(db);

                    // ivaId: null por defecto (si lo necesitas, lo añadimos)
                    var id = repo.UpsertArticulo(codigo, desc, marca, familia, null, coste, pvp, activo);

                    // StockMin/Max en tabla principal
                    try
                    {
                        db.ExecuteNonQuery("UPDATE R_Articulos SET StockMin=?, StockMax=?, UltAct=? WHERE Id=? AND EmpresaId=?",
                            AccessDb.P("@s1", stockMin),
                            AccessDb.P("@s2", stockMax),
                            AccessDb.P("@ua", DateTime.Now),
                            AccessDb.P("@id", id),
                            AccessDb.P("@e", LEGYAS.AppState.EmpresaId)
                        );
                    }
                    catch { }

                    // CFG (ubicación + reposición)
                    try
                    {
                        var ex = db.Query("SELECT ArticuloId FROM R_ArticulosCfg WHERE ArticuloId=?", AccessDb.P("@p1", id));
                        if (ex.Rows.Count == 0)
                        {
                            db.ExecuteNonQuery("INSERT INTO R_ArticulosCfg (ArticuloId, Ubicacion, PrecioReposicion, UpdatedAt) VALUES (?,?,?,?)",
                                AccessDb.P("@a", id),
                                AccessDb.P("@u", ubic),
                                AccessDb.P("@pr", repos),
                                AccessDb.P("@t", DateTime.Now));
                        }
                        else
                        {
                            db.ExecuteNonQuery("UPDATE R_ArticulosCfg SET Ubicacion=?, PrecioReposicion=?, UpdatedAt=? WHERE ArticuloId=?",
                                AccessDb.P("@u", ubic),
                                AccessDb.P("@pr", repos),
                                AccessDb.P("@t", DateTime.Now),
                                AccessDb.P("@a", id));
                        }
                    }
                    catch { }
                }

                DialogResult = DialogResult.OK;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Guardar artículo", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static decimal ParseDec(string s)
        {
            decimal n;
            if (decimal.TryParse(s, NumberStyles.Any, CultureInfo.CurrentCulture, out n)) return n;
            if (decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out n)) return n;
            return 0m;
        }

        private static double ParseDouble(string s)
        {
            double n;
            if (double.TryParse(s, NumberStyles.Any, CultureInfo.CurrentCulture, out n)) return n;
            if (double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out n)) return n;
            return 0.0;
        }

        private static decimal ToDec(object v)
        {
            if (v == null || v == DBNull.Value) return 0m;
            if (v is decimal d) return d;
            if (v is double db) return (decimal)db;
            if (v is float f) return (decimal)f;

            var s = Convert.ToString(v) ?? "0";
            decimal n;
            if (decimal.TryParse(s, NumberStyles.Any, CultureInfo.CurrentCulture, out n)) return n;
            if (decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out n)) return n;
            return 0m;
        }

        private static bool ToBool(object v, bool def)
        {
            try
            {
                if (v == null || v == DBNull.Value) return def;
                return Convert.ToBoolean(v);
            }
            catch { return def; }
        }
    }
}