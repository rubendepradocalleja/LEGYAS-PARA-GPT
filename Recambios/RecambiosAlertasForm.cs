// Recambios/RecambiosAlertasForm.cs  (REEMPLAZAR ENTERO)
using Legyas.Core;
using LEGYAS.Data;
using System;
using System.Data;
using System.Linq;
using System.Windows.Forms;

namespace LEGYAS.Recambios
{
    public sealed class RecambiosAlertasForm : LegyasModuleForm
    {
        private TabControl _tabs;
        private DataGridView _gAlertas;
        private DataGridView _gABC;
        private DataGridView _gAntig;

        private NumericUpDown _numDias;
        private Button _btnRefrescar;
        private Label _lbl;

        public RecambiosAlertasForm()
        {
            Text = "Recambios - Alertas / ABC / Antigüedad";
            Width = 1200;
            Height = 760;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();

            Load += (s, e) => RefrescarTodo();
        }

        protected override void OnEmpresaChanged() => RefrescarTodo();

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

            _numDias = new NumericUpDown { Width = 80, Minimum = 1, Maximum = 3650, Value = 90 };
            _btnRefrescar = new Button { Text = "Refrescar", Width = 120 };
            _btnRefrescar.Click += (s, e) => RefrescarTodo();

            _lbl = new Label { AutoSize = true, Padding = new Padding(12, 12, 0, 0) };

            top.Controls.Add(new Label { Text = "Días sin movimiento:", AutoSize = true, Padding = new Padding(0, 12, 6, 0) });
            top.Controls.Add(_numDias);
            top.Controls.Add(_btnRefrescar);
            top.Controls.Add(_lbl);

            _tabs = new TabControl { Dock = DockStyle.Fill };

            _gAlertas = NewGrid(false);
            _gABC = NewGrid(false);
            _gAntig = NewGrid(false);

            var t1 = new TabPage("Alertas") { Padding = new Padding(8) };
            var t2 = new TabPage("ABC (valor)") { Padding = new Padding(8) };
            var t3 = new TabPage("Antigüedad stock") { Padding = new Padding(8) };

            t1.Controls.Add(_gAlertas);
            t2.Controls.Add(_gABC);
            t3.Controls.Add(_gAntig);

            _tabs.TabPages.Add(t1);
            _tabs.TabPages.Add(t2);
            _tabs.TabPages.Add(t3);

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
                MultiSelect = false
            };
        }

        private static AccessDb OpenDbSmart() => DbSession.IsReady ? DbSession.OpenDb() : AccessDb.OpenMain();

        private void RefrescarTodo()
        {
            if (EmpresaId <= 0) return;

            try { RecambiosVbsirParityBootstrap.Ensure(); } catch { }

            CargarAlertas();
            CargarABC();
            CargarAntiguedad();

            _lbl.Text = $"OK: {DateTime.Now:HH:mm:ss}";
        }

        private void CargarAlertas()
        {
            using (var db = OpenDbSmart())
            {
                var dt = new DataTable();
                dt.Columns.Add("Tipo", typeof(string));
                dt.Columns.Add("Referencia", typeof(string));
                dt.Columns.Add("Descripcion", typeof(string));
                dt.Columns.Add("Stock", typeof(double));
                dt.Columns.Add("Min", typeof(double));
                dt.Columns.Add("Max", typeof(double));
                dt.Columns.Add("Coste", typeof(decimal));
                dt.Columns.Add("PVP", typeof(decimal));
                dt.Columns.Add("ProvId", typeof(long));

                var art = db.Query(
                    "SELECT TOP 8000 Referencia, Descripcion, Stock, StockMin, StockMax, PrecioCoste, PrecioVenta, ProveedorId " +
                    "FROM R_Articulos WHERE EmpresaId=? ORDER BY Referencia",
                    AccessDb.P("@e", EmpresaId)
                );

                foreach (DataRow r in art.Rows)
                {
                    var stock = ToDbl(r["Stock"]);
                    var min = ToDbl(r["StockMin"]);
                    var max = ToDbl(r["StockMax"]);
                    var coste = ToDec(r["PrecioCoste"]);
                    var pvp = ToDec(r["PrecioVenta"]);
                    var prov = ToLong(r["ProveedorId"]);

                    if (min > 0 && stock < min) Add(dt, "STOCK < MIN", r, stock, min, max, coste, pvp, prov);
                    if (max > 0 && stock > max) Add(dt, "STOCK > MAX", r, stock, min, max, coste, pvp, prov);
                    if (prov <= 0) Add(dt, "SIN PROVEEDOR", r, stock, min, max, coste, pvp, prov);
                    if (coste <= 0) Add(dt, "SIN COSTE", r, stock, min, max, coste, pvp, prov);
                    if (pvp <= 0) Add(dt, "SIN PVP", r, stock, min, max, coste, pvp, prov);
                    if (stock <= 0 && (min > 0 || max > 0)) Add(dt, "STOCK 0", r, stock, min, max, coste, pvp, prov);
                }

                _gAlertas.DataSource = dt;
            }
        }

        private void CargarABC()
        {
            using (var db = OpenDbSmart())
            {
                var dt = db.Query(
                    "SELECT TOP 8000 Referencia, Descripcion, Stock, PrecioCoste " +
                    "FROM R_Articulos WHERE EmpresaId=?",
                    AccessDb.P("@e", EmpresaId)
                );

                if (!dt.Columns.Contains("Valor")) dt.Columns.Add("Valor", typeof(decimal));
                if (!dt.Columns.Contains("AcumPct")) dt.Columns.Add("AcumPct", typeof(decimal));
                if (!dt.Columns.Contains("Clase")) dt.Columns.Add("Clase", typeof(string));

                foreach (DataRow r in dt.Rows)
                {
                    var stock = ToDbl(r["Stock"]);
                    var coste = ToDec(r["PrecioCoste"]);
                    r["Valor"] = Decimal.Round((decimal)stock * coste, 2);
                }

                var rows = dt.Rows.Cast<DataRow>().OrderByDescending(r => ToDec(r["Valor"])).ToList();
                decimal total = rows.Sum(r => ToDec(r["Valor"]));
                decimal acum = 0m;

                foreach (var r in rows)
                {
                    var val = ToDec(r["Valor"]);
                    acum += val;
                    var pct = total > 0 ? Decimal.Round((acum / total) * 100m, 2) : 0m;
                    r["AcumPct"] = pct;
                    r["Clase"] = pct <= 80m ? "A" : (pct <= 95m ? "B" : "C");
                }

                var outDt = dt.Clone();
                foreach (var r in rows) outDt.ImportRow(r);

                _gABC.DataSource = outDt;
            }
        }

        private void CargarAntiguedad()
        {
            int dias = (int)_numDias.Value;

            using (var db = OpenDbSmart())
            {
                var desde = DateTime.Today.AddDays(-dias);

                // Último movimiento por artículo (cualquier tipo)
                var dt = db.Query(
                    "SELECT TOP 8000 a.Referencia, a.Descripcion, a.Stock, " +
                    " (SELECT MAX(m.Fecha) FROM R_Movimientos m WHERE m.EmpresaId=? AND m.ArticuloId=a.Id) AS UltMov " +
                    "FROM R_Articulos a WHERE a.EmpresaId=? ORDER BY a.Referencia",
                    AccessDb.P("@e1", EmpresaId),
                    AccessDb.P("@e2", EmpresaId)
                );

                if (!dt.Columns.Contains("DiasSinMov")) dt.Columns.Add("DiasSinMov", typeof(int));

                foreach (DataRow r in dt.Rows)
                {
                    DateTime? ult = (r["UltMov"] == DBNull.Value) ? (DateTime?)null : Convert.ToDateTime(r["UltMov"]);
                    int d = ult == null ? 999999 : (int)(DateTime.Today - ult.Value.Date).TotalDays;
                    r["DiasSinMov"] = d;
                }

                // Mostrar primero los que superan el umbral
                var rows = dt.Rows.Cast<DataRow>().OrderByDescending(x => Convert.ToInt32(x["DiasSinMov"])).ToList();
                var outDt = dt.Clone();
                foreach (var r in rows) outDt.ImportRow(r);

                _gAntig.DataSource = outDt;
            }
        }

        private static void Add(DataTable dt, string tipo, DataRow art, double stock, double min, double max, decimal coste, decimal pvp, long prov)
        {
            dt.Rows.Add(tipo,
                Convert.ToString(art["Referencia"]) ?? "",
                Convert.ToString(art["Descripcion"]) ?? "",
                stock, min, max, coste, pvp, prov);
        }

        private static double ToDbl(object o) { try { return o == null || o == DBNull.Value ? 0 : Convert.ToDouble(o); } catch { return 0; } }
        private static long ToLong(object o) { try { return o == null || o == DBNull.Value ? 0 : Convert.ToInt64(o); } catch { return 0; } }
        private static decimal ToDec(object o) { try { return o == null || o == DBNull.Value ? 0m : Convert.ToDecimal(o); } catch { return 0m; } }
    }
}
