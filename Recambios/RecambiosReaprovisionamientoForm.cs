using Legyas.Core;
using LEGYAS.Data;
using LEGYAS.Recambios;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Linq;
using System.Windows.Forms;

namespace Legyas.Recambios
{
    public partial class RecambiosReaprovisionamientoForm : LegyasModuleForm
    {
        private TabControl _tabs;

        private DataGridView _gPropuesta;
        private Button _btnGenerarProp;
        private Button _btnCrearPedidos;
        private Button _btnGuardarMinMax;

        private DataGridView _gPedidos;
        private DataGridView _gPedidoLineas;
        private Button _btnRefrescarPedidos;
        private Button _btnRecepcionar;
        private CheckBox _chkActualizarCoste;

        private NumericUpDown _numRellenarHastaMax; // 0=usar min, 1=usar max
        private Label _lblInfo;

        private DataTable _dtPropuesta;

        public RecambiosReaprovisionamientoForm()
        {

            // No dependemos de btnAccion_Click ni del layout "plantilla"
            // (no referenciamos btnAccion/dgv/lblEmpresa para no romper si cambia designer)

            Text = "Recambios - Reaprovisionamiento (Propuesta / Pedido / Recepción)";
            Width = 1200;
            Height = 760;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();

            Load += (s, e) =>
            {
                EnsureSchema();
                GenerarPropuesta();
                CargarPedidos();
            };
        }

        protected override void OnEmpresaChanged()
        {
            EnsureSchema();
            GenerarPropuesta();
            CargarPedidos();
        }

        private void BuildUi()
        {
            var top = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 54,
                Padding = new Padding(10),
                WrapContents = false,
                AutoScroll = true
            };

            _btnGenerarProp = new Button { Text = "Generar propuesta", Width = 160 };
            _btnGenerarProp.Click += (s, e) => GenerarPropuesta();

            _btnCrearPedidos = new Button { Text = "Crear pedido(s)", Width = 140 };
            _btnCrearPedidos.Click += (s, e) => CrearPedidosDesdePropuesta();

            _btnGuardarMinMax = new Button { Text = "Guardar Min/Max", Width = 150 };
            _btnGuardarMinMax.Click += (s, e) => GuardarMinMaxProveedorDesdePropuesta();

            _btnRefrescarPedidos = new Button { Text = "Refrescar pedidos", Width = 150 };
            _btnRefrescarPedidos.Click += (s, e) => CargarPedidos();

            _btnRecepcionar = new Button { Text = "Recepcionar pedido", Width = 170 };
            _btnRecepcionar.Click += (s, e) => RecepcionarPedidoSeleccionado();

            _chkActualizarCoste = new CheckBox { Text = "Actualizar coste con recepción", AutoSize = true, Checked = false, Padding = new Padding(8, 10, 0, 0) };

            _numRellenarHastaMax = new NumericUpDown { Width = 60, Minimum = 0, Maximum = 1, Value = 1 };
            var lblMax = new Label { Text = "Rellenar: 0=Min 1=Max", AutoSize = true, Padding = new Padding(8, 12, 0, 0) };

            _lblInfo = new Label { AutoSize = true, Padding = new Padding(12, 12, 0, 0) };

            top.Controls.Add(_btnGenerarProp);
            top.Controls.Add(_btnCrearPedidos);
            top.Controls.Add(_btnGuardarMinMax);
            top.Controls.Add(new Label { Text = " | ", AutoSize = true, Padding = new Padding(6, 12, 6, 0) });
            top.Controls.Add(_btnRefrescarPedidos);
            top.Controls.Add(_btnRecepcionar);
            top.Controls.Add(_chkActualizarCoste);
            top.Controls.Add(lblMax);
            top.Controls.Add(_numRellenarHastaMax);
            top.Controls.Add(_lblInfo);

            _tabs = new TabControl { Dock = DockStyle.Fill };

            // Tab 1: Propuesta
            _gPropuesta = NewGrid(editable: true);
            var tabProp = new TabPage("Propuesta") { Padding = new Padding(8) };
            tabProp.Controls.Add(_gPropuesta);

            // Tab 2: Pedidos
            var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 320 };
            _gPedidos = NewGrid(editable: false);
            _gPedidoLineas = NewGrid(editable: false);

            _gPedidos.SelectionChanged += (s, e) => CargarLineasPedidoSeleccionado();

            split.Panel1.Controls.Add(_gPedidos);
            split.Panel2.Controls.Add(_gPedidoLineas);

            var tabPedidos = new TabPage("Pedidos / Recepción") { Padding = new Padding(8) };
            tabPedidos.Controls.Add(split);

            _tabs.TabPages.Add(tabProp);
            _tabs.TabPages.Add(tabPedidos);

            Controls.Add(_tabs);
            Controls.Add(top);
        }

        private DataGridView NewGrid(bool editable)
        {
            return new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = !editable,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = true
            };
        }

        private void EnsureSchema()
        {
            // NUNCA schema en UI -> siempre en bootstrap (circuito único)
            try
            {
                var path = AppDb.ResolveMainDbPath();
                if (string.IsNullOrWhiteSpace(path)) return;

                using (var db = new AccessDb(path))
                {
                    RecambiosBootstrap.Ensure(db);
                }
            }
            catch { }
        }

        private void GenerarPropuesta()
        {
            if (EmpresaId <= 0) return;

            EnsureSchema();

            var path = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(path)) return;

            using (var db = new AccessDb(path))
            {
                // Propuesta: artículos con Stock < StockMin (y min > 0)
                var dt = db.Query(
                    "SELECT TOP 5000 Id, Referencia, Descripcion, Stock, StockMin, StockMax, ProveedorId, PrecioCoste " +
                    "FROM R_Articulos " +
                    "WHERE EmpresaId=? AND StockMin>0 AND (Stock IS NULL OR Stock < StockMin) " +
                    "ORDER BY Referencia",
                    AccessDb.P("@e", EmpresaId)
                );

                if (!dt.Columns.Contains("Sugerido"))
                    dt.Columns.Add("Sugerido", typeof(double));

                bool rellenarMax = (_numRellenarHastaMax.Value == 1);

                foreach (DataRow r in dt.Rows)
                {
                    var stock = ToDbl(r, "Stock");
                    var min = ToDbl(r, "StockMin");
                    var max = ToDbl(r, "StockMax");

                    double objetivo = rellenarMax && max > 0 ? max : min;
                    var sug = Math.Max(0, objetivo - stock);

                    // redondeo práctico
                    r["Sugerido"] = Math.Round(sug, 2);
                }

                _dtPropuesta = dt;
                _gPropuesta.DataSource = _dtPropuesta;

                // Ajustes columnas
                HideCol(_gPropuesta, "Id");
                SetHeader(_gPropuesta, "PrecioCoste", "Coste");
                SetHeader(_gPropuesta, "StockMin", "Min");
                SetHeader(_gPropuesta, "StockMax", "Max");
                SetHeader(_gPropuesta, "ProveedorId", "ProvId");

                // Editable: Min/Max/ProveedorId/Sugerido
                SetReadOnly(_gPropuesta, "Referencia", true);
                SetReadOnly(_gPropuesta, "Descripcion", true);
                SetReadOnly(_gPropuesta, "Stock", true);
                SetReadOnly(_gPropuesta, "PrecioCoste", true);

                _lblInfo.Text = $"Propuesta: {dt.Rows.Count} artículos";
            }
        }

        private void GuardarMinMaxProveedorDesdePropuesta()
        {
            if (_dtPropuesta == null) return;
            if (EmpresaId <= 0) return;

            var changes = _dtPropuesta.GetChanges();
            if (changes == null || changes.Rows.Count == 0)
            {
                MessageBox.Show(this, "No hay cambios de Min/Max/Proveedor.", "Reaprovisionamiento", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var path = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(path)) return;

            using (var db = new AccessDb(path))
            {
                EnsureSchema();

                foreach (DataRow r in changes.Rows)
                {
                    var id = ToLong(r, "Id");
                    if (id <= 0) continue;

                    db.ExecuteNonQuery(
                        "UPDATE R_Articulos SET StockMin=?, StockMax=?, ProveedorId=? WHERE EmpresaId=? AND Id=?",
                        AccessDb.P("@min", ToDbl(r, "StockMin")),
                        AccessDb.P("@max", ToDbl(r, "StockMax")),
                        AccessDb.P("@p", ToLong(r, "ProveedorId")),
                        AccessDb.P("@e", EmpresaId),
                        AccessDb.P("@id", id)
                    );
                }
            }

            _dtPropuesta.AcceptChanges();
            MessageBox.Show(this, "Min/Max/Proveedor guardados.", "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
            GenerarPropuesta();
        }

        private void CrearPedidosDesdePropuesta()
        {
            if (_dtPropuesta == null || _dtPropuesta.Rows.Count == 0)
            {
                MessageBox.Show(this, "No hay propuesta.", "Reaprovisionamiento", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // coger solo líneas con Sugerido > 0
            var lineas = _dtPropuesta.Rows.Cast<DataRow>()
                .Select(r => new
                {
                    ArticuloId = ToLong(r, "Id"),
                    Referencia = ToStr(r, "Referencia"),
                    Concepto = ToStr(r, "Descripcion"),
                    ProveedorId = ToLong(r, "ProveedorId"),
                    Cantidad = ToDbl(r, "Sugerido"),
                    PrecioCoste = ToDec(r, "PrecioCoste")
                })
                .Where(x => x.ArticuloId > 0 && x.Cantidad > 0)
                .ToList();

            if (lineas.Count == 0)
            {
                MessageBox.Show(this, "No hay cantidades sugeridas > 0.", "Reaprovisionamiento", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var path = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(path)) return;

            using (var db = new AccessDb(path))
            {
                EnsureSchema();

                // Agrupar por proveedor
                var grupos = lineas.GroupBy(x => x.ProveedorId).ToList();
                int creados = 0;

                foreach (var g in grupos)
                {
                    var provId = g.Key;
                    var codigo = "PC-" + DateTime.Now.ToString("yyyyMMddHHmmss") + "-" + provId;

                    db.ExecuteNonQuery(
                        "INSERT INTO R_PedidosCompra (EmpresaId, Fecha, ProveedorId, Codigo, Estado, Total) VALUES (?,?,?,?,?,?)",
                        AccessDb.P("@e", EmpresaId),
                        AccessDb.P("@f", DateTime.Now),
                        AccessDb.P("@p", provId),
                        AccessDb.P("@c", codigo),
                        AccessDb.P("@s", "PENDIENTE"),
                        AccessDb.P("@t", 0m)
                    );

                    var idDt = db.Query("SELECT @@IDENTITY");
                    var pedidoId = Convert.ToInt64(idDt.Rows[0][0]);

                    decimal total = 0m;

                    foreach (var ln in g)
                    {
                        var imp = Decimal.Round(ln.PrecioCoste * (decimal)ln.Cantidad, 2);
                        total += imp;

                        db.ExecuteNonQuery(
                            "INSERT INTO R_PedidoCompraLineas (PedidoId, ArticuloId, Referencia, Concepto, Cantidad, PrecioCoste, Importe) " +
                            "VALUES (?,?,?,?,?,?,?)",
                            AccessDb.P("@pid", pedidoId),
                            AccessDb.P("@aid", ln.ArticuloId),
                            AccessDb.P("@r", ln.Referencia),
                            AccessDb.P("@c", ln.Concepto),
                            AccessDb.P("@q", ln.Cantidad),
                            AccessDb.P("@p", ln.PrecioCoste),
                            AccessDb.P("@i", imp)
                        );
                    }

                    db.ExecuteNonQuery(
                        "UPDATE R_PedidosCompra SET Total=? WHERE Id=?",
                        AccessDb.P("@t", total),
                        AccessDb.P("@id", pedidoId)
                    );

                    creados++;
                }

                MessageBox.Show(this, $"Pedidos creados: {creados}", "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
                CargarPedidos();
                _tabs.SelectedIndex = 1;
            }
        }

        private void CargarPedidos()
        {
            if (EmpresaId <= 0) return;
            EnsureSchema();

            var path = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(path)) return;

            using (var db = new AccessDb(path))
            {
                var dt = db.Query(
                    "SELECT TOP 500 Id, Fecha, ProveedorId, Codigo, Estado, Total " +
                    "FROM R_PedidosCompra WHERE EmpresaId=? ORDER BY Fecha DESC, Id DESC",
                    AccessDb.P("@e", EmpresaId)
                );

                _gPedidos.DataSource = dt;
                SetHeader(_gPedidos, "ProveedorId", "ProvId");
            }

            CargarLineasPedidoSeleccionado();
        }

        private void CargarLineasPedidoSeleccionado()
        {
            if (_gPedidos.CurrentRow == null)
            {
                _gPedidoLineas.DataSource = null;
                return;
            }

            var pedidoId = GetSelectedId(_gPedidos, "Id");
            if (pedidoId <= 0)
            {
                _gPedidoLineas.DataSource = null;
                return;
            }

            var path = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(path)) return;

            using (var db = new AccessDb(path))
            {
                var dt = db.Query(
                    "SELECT Id, ArticuloId, Referencia, Concepto, Cantidad, PrecioCoste, Importe " +
                    "FROM R_PedidoCompraLineas WHERE PedidoId=? ORDER BY Id",
                    AccessDb.P("@p", pedidoId)
                );

                _gPedidoLineas.DataSource = dt;
                HideCol(_gPedidoLineas, "Id");
                HideCol(_gPedidoLineas, "ArticuloId");
                SetHeader(_gPedidoLineas, "PrecioCoste", "Coste");
            }
        }

        private void RecepcionarPedidoSeleccionado()
        {
            var pedidoId = GetSelectedId(_gPedidos, "Id");
            if (pedidoId <= 0) return;

            var estado = Convert.ToString(_gPedidos.CurrentRow.Cells["Estado"].Value ?? "");
            if (estado.Trim().Equals("RECIBIDO", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show(this, "Ese pedido ya está recibido.", "Recepción", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (MessageBox.Show(this, "Esto sumará stock y dejará movimiento. ¿Continuar?", "Recepcionar",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            var path = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(path)) return;

            using (var db = new AccessDb(path))
            {
                EnsureSchema();

                // Leer líneas
                var lin = db.Query(
                    "SELECT ArticuloId, Referencia, Concepto, Cantidad, PrecioCoste, Importe " +
                    "FROM R_PedidoCompraLineas WHERE PedidoId=?",
                    AccessDb.P("@p", pedidoId)
                );

                // Código doc
                var cab = db.Query("SELECT Codigo FROM R_PedidosCompra WHERE Id=?", AccessDb.P("@id", pedidoId));
                var codigo = cab.Rows.Count > 0 ? Convert.ToString(cab.Rows[0][0]) : ("PC-" + pedidoId);

                foreach (DataRow r in lin.Rows)
                {
                    var artId = ToLong(r, "ArticuloId");
                    var qty = ToDbl(r, "Cantidad");
                    var coste = ToDec(r, "PrecioCoste");
                    var refx = ToStr(r, "Referencia");
                    var con = ToStr(r, "Concepto");
                    var imp = ToDec(r, "Importe");

                    // Stock +
                    db.ExecuteNonQuery(
                        "UPDATE R_Articulos SET Stock = Nz(Stock,0) + ? WHERE EmpresaId=? AND Id=?",
                        AccessDb.P("@q", qty),
                        AccessDb.P("@e", EmpresaId),
                        AccessDb.P("@id", artId)
                    );

                    // Actualizar coste si se pide
                    if (_chkActualizarCoste.Checked && coste > 0)
                    {
                        db.ExecuteNonQuery(
                            "UPDATE R_Articulos SET PrecioCoste=? WHERE EmpresaId=? AND Id=?",
                            AccessDb.P("@c", coste),
                            AccessDb.P("@e", EmpresaId),
                            AccessDb.P("@id", artId)
                        );
                    }

                    // Movimiento
                    db.ExecuteNonQuery(
                        "INSERT INTO R_Movimientos (EmpresaId, Fecha, Tipo, DocCodigo, ArticuloId, Referencia, Concepto, Cantidad, PrecioCoste, Importe) " +
                        "VALUES (?,?,?,?,?,?,?,?,?,?)",
                        AccessDb.P("@e", EmpresaId),
                        AccessDb.P("@f", DateTime.Now),
                        AccessDb.P("@t", "ENT_COMPRA"),
                        AccessDb.P("@dc", codigo),
                        AccessDb.P("@aid", artId),
                        AccessDb.P("@r", refx),
                        AccessDb.P("@c", con),
                        AccessDb.P("@q", qty),
                        AccessDb.P("@p", coste),
                        AccessDb.P("@i", imp)
                    );
                }

                // Marcar pedido
                db.ExecuteNonQuery(
                    "UPDATE R_PedidosCompra SET Estado='RECIBIDO' WHERE Id=?",
                    AccessDb.P("@id", pedidoId)
                );
            }

            MessageBox.Show(this, "Pedido recepcionado. Stock actualizado.", "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
            CargarPedidos();
            GenerarPropuesta();
        }

        // Helpers
        private static void Try(AccessDb db, string sql)
        {
            try { db.ExecuteNonQuery(sql); } catch { }
        }

        private static void HideCol(DataGridView g, string col)
        {
            try { if (g.Columns.Contains(col)) g.Columns[col].Visible = false; } catch { }
        }

        private static void SetHeader(DataGridView g, string col, string text)
        {
            try { if (g.Columns.Contains(col)) g.Columns[col].HeaderText = text; } catch { }
        }

        private static void SetReadOnly(DataGridView g, string col, bool ro)
        {
            try { if (g.Columns.Contains(col)) g.Columns[col].ReadOnly = ro; } catch { }
        }

        private static long GetSelectedId(DataGridView g, string col)
        {
            try
            {
                if (g.CurrentRow == null) return 0;
                long id;
                long.TryParse(Convert.ToString(g.CurrentRow.Cells[col].Value), out id);
                return id;
            }
            catch { return 0; }
        }

        private static string ToStr(DataRow r, string col)
            => r.Table.Columns.Contains(col) && r[col] != DBNull.Value ? Convert.ToString(r[col]) ?? "" : "";

        private static long ToLong(DataRow r, string col)
        {
            if (!r.Table.Columns.Contains(col) || r[col] == DBNull.Value) return 0;
            long n; long.TryParse(Convert.ToString(r[col]), out n);
            return n;
        }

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
