using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Linq;
using System.Windows.Forms;
using Legyas.Core;
using LEGYAS.Data;

namespace Legyas.Recambios
{
    public partial class RecambiosSalidasATallerForm : LegyasModuleForm
    {
        private ComboBox _cmbOrden;
        private TextBox _txtFiltro;
        private Button _btnAdd;
        private Button _btnQuitar;
        private Button _btnEmitir;

        private DataGridView _dgvArt;
        private DataGridView _dgvLin;

        private DataTable _dtArt;
        private DataTable _dtLin;

        public RecambiosSalidasATallerForm()
        {
            InitializeComponent();

            // No dependemos de btnAccion_Click
            btnAccion.Visible = false;

            // Layout runtime (no tocar designer)
            dgv.Visible = false;

            _cmbOrden = new ComboBox { Width = 420, DropDownStyle = ComboBoxStyle.DropDownList };
            _txtFiltro = new TextBox { Width = 260 };
            _txtFiltro.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) CargarArticulos(); };

            _btnAdd = new Button { Text = "Añadir ->", Width = 100 };
            _btnAdd.Click += (s, e) => AddLineaDesdeSeleccion();

            _btnQuitar = new Button { Text = "<- Quitar", Width = 100 };
            _btnQuitar.Click += (s, e) => QuitarLineaSeleccion();

            _btnEmitir = new Button { Text = "Emitir salida", Width = 120 };
            _btnEmitir.Click += (s, e) => EmitirSalida();

            var top = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 52,
                Padding = new Padding(8),
                WrapContents = false,
                AutoScroll = true
            };
            top.Controls.Add(new Label { Text = "OT:", AutoSize = true, Padding = new Padding(0, 9, 6, 0) });
            top.Controls.Add(_cmbOrden);
            top.Controls.Add(new Label { Text = "Buscar:", AutoSize = true, Padding = new Padding(12, 9, 6, 0) });
            top.Controls.Add(_txtFiltro);
            top.Controls.Add(_btnEmitir);

            Controls.Add(top);
            top.BringToFront();

            var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical, SplitterDistance = 520 };

            _dgvArt = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
            _dgvArt.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _dgvArt.MultiSelect = false;
            _dgvArt.AllowUserToAddRows = false;
            _dgvArt.AllowUserToDeleteRows = false;

            _dgvLin = new DataGridView { Dock = DockStyle.Fill, ReadOnly = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
            _dgvLin.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _dgvLin.MultiSelect = false;
            _dgvLin.AllowUserToAddRows = false;
            _dgvLin.AllowUserToDeleteRows = false;

            var mid = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 120, Padding = new Padding(8), FlowDirection = FlowDirection.TopDown };
            mid.Controls.Add(_btnAdd);
            mid.Controls.Add(_btnQuitar);

            var leftPanel = new Panel { Dock = DockStyle.Fill };
            leftPanel.Controls.Add(_dgvArt);
            leftPanel.Controls.Add(mid);

            split.Panel1.Controls.Add(leftPanel);
            split.Panel2.Controls.Add(_dgvLin);

            Controls.Add(split);

            BuildLineasTable();

            Load += (s, e) =>
            {
                Refrescar();
                CargarOrdenes();
                CargarArticulos();
            };
        }

        protected override void OnEmpresaChanged()
        {
            try { lblEmpresa.Text = $"Empresa: {EmpresaCodigo} - {EmpresaNombre} (ID={EmpresaId})"; } catch { }
            Refrescar();
            CargarOrdenes();
            CargarArticulos();
        }

        public override void Refrescar()
        {
            if (EmpresaId <= 0) return;

            var path = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(path)) return;

            try
            {
                using (var db = new AccessDb(path))
                {
                    EnsureSchema(db);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Salidas a taller", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void CargarOrdenes()
        {
            if (EmpresaId <= 0) return;

            var path = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(path)) return;

            try
            {
                using (var db = new AccessDb(path))
                {
                    EnsureSchema(db);

                    var dt = db.Query(
                        "SELECT TOP 200 Id, Serie, Numero, Estado, ClienteNombre, VehiculoMatricula, VehiculoModelo " +
                        "FROM TL_Ordenes WHERE EmpresaId=? " +
                        "ORDER BY FechaApertura DESC, Id DESC",
                        AccessDb.P("@e", EmpresaId)
                    );

                    _cmbOrden.Items.Clear();
                    foreach (DataRow r in dt.Rows)
                    {
                        var id = ToLong(r, "Id");
                        var serie = ToStr(r, "Serie");
                        var num = ToLong(r, "Numero");
                        var cli = ToStr(r, "ClienteNombre");
                        var mat = ToStr(r, "VehiculoMatricula");
                        var mod = ToStr(r, "VehiculoModelo");
                        var estado = ToStr(r, "Estado");

                        var text = $"{serie}-{num} | {cli} | {mat} {mod} | {estado}";
                        _cmbOrden.Items.Add(new OrdenItem { Id = id, Text = text });
                    }

                    if (_cmbOrden.Items.Count > 0)
                        _cmbOrden.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Cargar OT", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void CargarArticulos()
        {
            if (EmpresaId <= 0) return;

            var path = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(path)) return;

            try
            {
                using (var db = new AccessDb(path))
                {
                    EnsureSchema(db);

                    var filtro = (_txtFiltro?.Text ?? "").Trim();
                    var like = "%" + filtro + "%";

                    _dtArt = db.Query(
                        "SELECT TOP 800 Id, Referencia, Descripcion, Stock, PrecioCoste " +
                        "FROM R_Articulos " +
                        "WHERE EmpresaId=? AND (Referencia LIKE ? OR Descripcion LIKE ?) " +
                        "ORDER BY Referencia",
                        AccessDb.P("@e", EmpresaId),
                        AccessDb.P("@l1", like),
                        AccessDb.P("@l2", like)
                    );

                    _dgvArt.DataSource = _dtArt;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Cargar artículos", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BuildLineasTable()
        {
            _dtLin = new DataTable();
            _dtLin.Columns.Add("ArticuloId", typeof(long));
            _dtLin.Columns.Add("Referencia", typeof(string));
            _dtLin.Columns.Add("Concepto", typeof(string));
            _dtLin.Columns.Add("Cantidad", typeof(double));
            _dtLin.Columns.Add("PrecioCoste", typeof(decimal));
            _dtLin.Columns.Add("Importe", typeof(decimal));

            _dtLin.RowChanged += (s, e) => RecalcRow(e.Row);

            _dgvLin.DataSource = _dtLin;

            try { _dgvLin.Columns["ArticuloId"].Visible = false; } catch { }
            try { _dgvLin.Columns["PrecioCoste"].HeaderText = "Coste"; } catch { }
        }

        private void AddLineaDesdeSeleccion()
        {
            if (_dtArt == null || _dtArt.Rows.Count == 0) return;
            if (_dgvArt.CurrentRow == null) return;

            var r = ((_dgvArt.CurrentRow.DataBoundItem as DataRowView)?.Row);
            if (r == null) return;

            var artId = ToLong(r, "Id");
            var refx = ToStr(r, "Referencia");
            var desc = ToStr(r, "Descripcion");
            var coste = ToDec(r, "PrecioCoste");

            // Si ya está, sumar 1
            var existing = _dtLin.Rows.Cast<DataRow>().FirstOrDefault(x => ToLong(x, "ArticuloId") == artId);
            if (existing != null)
            {
                existing["Cantidad"] = ToDbl(existing, "Cantidad") + 1d;
                RecalcRow(existing);
                return;
            }

            var nr = _dtLin.NewRow();
            nr["ArticuloId"] = artId;
            nr["Referencia"] = refx;
            nr["Concepto"] = desc;
            nr["Cantidad"] = 1d;
            nr["PrecioCoste"] = coste;
            nr["Importe"] = Decimal.Round(coste * 1m, 2);

            _dtLin.Rows.Add(nr);
        }

        private void QuitarLineaSeleccion()
        {
            if (_dgvLin.CurrentRow == null) return;
            var rv = _dgvLin.CurrentRow.DataBoundItem as DataRowView;
            if (rv == null) return;
            rv.Row.Delete();
            _dtLin.AcceptChanges();
        }

        private void RecalcRow(DataRow row)
        {
            try
            {
                if (row == null || row.RowState == DataRowState.Deleted) return;

                var qty = (decimal)Math.Max(0d, ToDbl(row, "Cantidad"));
                var coste = ToDec(row, "PrecioCoste");
                row["Importe"] = Decimal.Round(coste * qty, 2);
            }
            catch { }
        }

        private void EmitirSalida()
        {
            if (EmpresaId <= 0)
            {
                MessageBox.Show(this, "Selecciona empresa.", "Salidas a taller", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var orden = _cmbOrden.SelectedItem as OrdenItem;
            if (orden == null || orden.Id <= 0)
            {
                MessageBox.Show(this, "Selecciona una OT válida.", "Salidas a taller", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (_dtLin == null || _dtLin.Rows.Count == 0)
            {
                MessageBox.Show(this, "Añade al menos una línea.", "Salidas a taller", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var path = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(path)) return;

            try
            {
                using (var db = new AccessDb(path))
                {
                    EnsureSchema(db);

                    // Validar stock (no negativo)
                    foreach (DataRow lr in _dtLin.Rows)
                    {
                        var artId = ToLong(lr, "ArticuloId");
                        var qty = ToDbl(lr, "Cantidad");
                        if (qty <= 0) throw new InvalidOperationException("Cantidad inválida.");

                        var dt = db.Query(
                            "SELECT Stock FROM R_Articulos WHERE EmpresaId=? AND Id=?",
                            AccessDb.P("@e", EmpresaId),
                            AccessDb.P("@id", artId)
                        );

                        var stock = 0d;
                        if (dt.Rows.Count > 0)
                        {
                            var v = dt.Rows[0][0];
                            if (v != DBNull.Value) stock = Convert.ToDouble(v);
                        }

                        if (stock < qty)
                            throw new InvalidOperationException($"Stock insuficiente para artículo ID={artId}. Stock={stock} Cant={qty}");
                    }

                    // Crear documento salida
                    var codigo = "ST-" + DateTime.Now.ToString("yyyyMMddHHmmss");

                    db.ExecuteNonQuery(
                        "INSERT INTO R_SalidasTaller (EmpresaId, Fecha, OrdenId, Codigo, Estado) VALUES (?,?,?,?,?)",
                        AccessDb.P("@e", EmpresaId),
                        AccessDb.P("@f", DateTime.Now),
                        AccessDb.P("@o", orden.Id),
                        AccessDb.P("@c", codigo),
                        AccessDb.P("@s", "EMITIDA")
                    );

                    var idDt = db.Query("SELECT @@IDENTITY");
                    var salidaId = Convert.ToInt64(idDt.Rows[0][0]);

                    decimal total = 0m;

                    foreach (DataRow lr in _dtLin.Rows)
                    {
                        var artId = ToLong(lr, "ArticuloId");
                        var refx = ToStr(lr, "Referencia");
                        var con = ToStr(lr, "Concepto");
                        var qty = ToDbl(lr, "Cantidad");
                        var coste = ToDec(lr, "PrecioCoste");
                        var imp = ToDec(lr, "Importe");

                        total += imp;

                        // Línea documento salida
                        db.ExecuteNonQuery(
                            "INSERT INTO R_SalidasTallerLineas (SalidaId, ArticuloId, Referencia, Concepto, Cantidad, PrecioCoste, Importe) " +
                            "VALUES (?,?,?,?,?,?,?)",
                            AccessDb.P("@sid", salidaId),
                            AccessDb.P("@aid", artId),
                            AccessDb.P("@r", refx),
                            AccessDb.P("@c", con),
                            AccessDb.P("@q", qty),
                            AccessDb.P("@p", coste),
                            AccessDb.P("@i", imp)
                        );

                        // Movimiento recambios (log)
                        db.ExecuteNonQuery(
                            "INSERT INTO R_Movimientos (EmpresaId, Fecha, Tipo, OrdenId, DocCodigo, ArticuloId, Referencia, Concepto, Cantidad, PrecioCoste, Importe) " +
                            "VALUES (?,?,?,?,?,?,?,?,?,?,?)",
                            AccessDb.P("@e", EmpresaId),
                            AccessDb.P("@f", DateTime.Now),
                            AccessDb.P("@t", "SAL_TALLER"),
                            AccessDb.P("@o", orden.Id),
                            AccessDb.P("@dc", codigo),
                            AccessDb.P("@aid", artId),
                            AccessDb.P("@r", refx),
                            AccessDb.P("@c", con),
                            AccessDb.P("@q", qty),
                            AccessDb.P("@p", coste),
                            AccessDb.P("@i", imp)
                        );

                        // Bajar stock
                        db.ExecuteNonQuery(
                            "UPDATE R_Articulos SET Stock=Stock-? WHERE EmpresaId=? AND Id=?",
                            AccessDb.P("@q", qty),
                            AccessDb.P("@e", EmpresaId),
                            AccessDb.P("@id", artId)
                        );

                        // Imputación a OT (materiales)
                        db.ExecuteNonQuery(
                            "INSERT INTO TL_Lineas (EmpresaId, OrdenId, TipoLinea, Referencia, Concepto, Cantidad, Precio, Importe) " +
                            "VALUES (?,?,?,?,?,?,?,?)",
                            AccessDb.P("@e", EmpresaId),
                            AccessDb.P("@o", orden.Id),
                            AccessDb.P("@t", "MAT"),
                            AccessDb.P("@r", refx),
                            AccessDb.P("@c", con),
                            AccessDb.P("@q", qty),
                            AccessDb.P("@p", coste),
                            AccessDb.P("@i", imp)
                        );
                    }

                    db.ExecuteNonQuery(
                        "UPDATE R_SalidasTaller SET Total=? WHERE Id=?",
                        AccessDb.P("@t", total),
                        AccessDb.P("@id", salidaId)
                    );
                }

                MessageBox.Show(this, "Salida emitida y stock actualizado.", "Salidas a taller",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);

                _dtLin.Rows.Clear();
                _dtLin.AcceptChanges();
                CargarArticulos();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Emitir salida", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void EnsureSchema(AccessDb db)
        {
            // R_Articulos
            try { db.ExecuteNonQuery("ALTER TABLE R_Articulos ADD COLUMN Stock DOUBLE"); } catch { }
            try { db.ExecuteNonQuery("ALTER TABLE R_Articulos ADD COLUMN PrecioCoste CURRENCY"); } catch { }

            // R_Movimientos: columnas mínimas del log (si ya existen, no pasa nada)
            try { db.ExecuteNonQuery("ALTER TABLE R_Movimientos ADD COLUMN Tipo TEXT(20)"); } catch { }
            try { db.ExecuteNonQuery("ALTER TABLE R_Movimientos ADD COLUMN OrdenId LONG"); } catch { }
            try { db.ExecuteNonQuery("ALTER TABLE R_Movimientos ADD COLUMN DocCodigo TEXT(30)"); } catch { }
            try { db.ExecuteNonQuery("ALTER TABLE R_Movimientos ADD COLUMN ArticuloId LONG"); } catch { }
            try { db.ExecuteNonQuery("ALTER TABLE R_Movimientos ADD COLUMN Referencia TEXT(30)"); } catch { }
            try { db.ExecuteNonQuery("ALTER TABLE R_Movimientos ADD COLUMN Concepto TEXT(255)"); } catch { }
            try { db.ExecuteNonQuery("ALTER TABLE R_Movimientos ADD COLUMN Cantidad DOUBLE"); } catch { }
            try { db.ExecuteNonQuery("ALTER TABLE R_Movimientos ADD COLUMN PrecioCoste CURRENCY"); } catch { }
            try { db.ExecuteNonQuery("ALTER TABLE R_Movimientos ADD COLUMN Importe CURRENCY"); } catch { }
            try { db.ExecuteNonQuery("ALTER TABLE R_Movimientos ADD COLUMN Fecha DATETIME"); } catch { }
            try { db.ExecuteNonQuery("ALTER TABLE R_Movimientos ADD COLUMN EmpresaId LONG"); } catch { }

            // Documento salida
            try
            {
                db.ExecuteNonQuery(
                    @"CREATE TABLE R_SalidasTaller (
                        Id AUTOINCREMENT PRIMARY KEY,
                        EmpresaId LONG NOT NULL,
                        Fecha DATETIME,
                        OrdenId LONG,
                        Codigo TEXT(30),
                        Estado TEXT(20),
                        Total CURRENCY
                    )");
            }
            catch { }

            try
            {
                db.ExecuteNonQuery(
                    @"CREATE TABLE R_SalidasTallerLineas (
                        Id AUTOINCREMENT PRIMARY KEY,
                        SalidaId LONG NOT NULL,
                        ArticuloId LONG NOT NULL,
                        Referencia TEXT(30),
                        Concepto TEXT(255),
                        Cantidad DOUBLE,
                        PrecioCoste CURRENCY,
                        Importe CURRENCY
                    )");
            }
            catch { }

            try { db.ExecuteNonQuery("CREATE INDEX IX_R_SalidasTaller_Empresa ON R_SalidasTaller (EmpresaId)"); } catch { }
            try { db.ExecuteNonQuery("CREATE INDEX IX_R_SalidasTaller_Orden ON R_SalidasTaller (OrdenId)"); } catch { }
            try { db.ExecuteNonQuery("CREATE INDEX IX_R_SalidasTallerLineas_Salida ON R_SalidasTallerLineas (SalidaId)"); } catch { }

            // TL_Lineas (por si no estuviese aún en alguna BD)
            try
            {
                db.ExecuteNonQuery(
                    @"CREATE TABLE TL_Lineas (
                        Id AUTOINCREMENT PRIMARY KEY,
                        EmpresaId LONG NOT NULL,
                        OrdenId LONG NOT NULL,
                        TipoLinea TEXT(10) NOT NULL,
                        Referencia TEXT(30),
                        Concepto TEXT(255),
                        Cantidad DOUBLE,
                        Precio CURRENCY,
                        Importe CURRENCY
                    )");
            }
            catch { }

            try { db.ExecuteNonQuery("CREATE INDEX IX_TL_Lineas_OrdenId ON TL_Lineas (OrdenId)"); } catch { }
        }

        private sealed class OrdenItem
        {
            public long Id { get; set; }
            public string Text { get; set; }
            public override string ToString() => Text;
        }

        private static string ToStr(DataRow r, string col)
            => r.Table.Columns.Contains(col) && r[col] != DBNull.Value ? Convert.ToString(r[col]) ?? "" : "";

        private static long ToLong(DataRow r, string col)
        {
            if (!r.Table.Columns.Contains(col) || r[col] == DBNull.Value) return 0;
            long n; long.TryParse(Convert.ToString(r[col]), out n);
            return n;
        }

        private static long ToLong(DataRow r, int idx)
        {
            if (r == null || idx < 0 || idx >= r.ItemArray.Length) return 0;
            if (r[idx] == DBNull.Value) return 0;
            long n; long.TryParse(Convert.ToString(r[idx]), out n);
            return n;
        }

        private static long ToLong(DataRow r, string col, long def)
        {
            var n = ToLong(r, col);
            return n == 0 ? def : n;
        }

        private static long ToLong(DataRow row, object colOrName)
        {
            try
            {
                if (colOrName is string s) return ToLong(row, s);
            }
            catch { }
            return 0;
        }

        private static long ToLong(DataRowView rv, string col) => rv?.Row == null ? 0 : ToLong(rv.Row, col);

        private static long ToLong(DataRow row, string col, bool ignore) => ToLong(row, col);

        private static long ToLong(DataRow row, string col, int ignore) => ToLong(row, col);

        private static long ToLong(DataRow row, string col, double ignore) => ToLong(row, col);

        private static long ToLong(DataRow row, string col, decimal ignore) => ToLong(row, col);

        private static long ToLong(DataRow row, string col, string ignore) => ToLong(row, col);

        private static long ToLong(DataRow row, string col, object ignore) => ToLong(row, col);

        private static long ToLong(DataRow row, string col, DateTime ignore) => ToLong(row, col);

        private static long ToLong(DataRow row, string col, float ignore) => ToLong(row, col);

        private static long ToLong(DataRow row, string col, short ignore) => ToLong(row, col);

        private static long ToLong(DataRow row, string col, byte ignore) => ToLong(row, col);

        private static long ToLong(DataRow row, string col, char ignore) => ToLong(row, col);

        private static double ToDbl(DataRow r, string col)
        {
            if (!r.Table.Columns.Contains(col) || r[col] == DBNull.Value) return 0d;
            double n; double.TryParse(Convert.ToString(r[col]), out n);
            return n;
        }

        private static decimal ToDec(DataRow r, string col)
        {
            if (!r.Table.Columns.Contains(col) || r[col] == DBNull.Value) return 0m;
            decimal n; decimal.TryParse(Convert.ToString(r[col]), out n);
            return n;
        }
    }
}
