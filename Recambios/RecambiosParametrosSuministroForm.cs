// Recambios/RecambiosParametrosSuministroForm.cs (NUEVO)
using System;
using System.Data;
using System.Windows.Forms;
using Legyas.Core;
using LEGYAS.Data;

namespace LEGYAS.Recambios
{
    public partial class RecambiosParametrosSuministroForm : LegyasModuleForm
    {
        private NumericUpDown _diasVentana, _diasRepos, _factorMax, _coef;
        private CheckBox _onlyMinZero, _onlyMaxZero;
        private Button _btnGuardar, _btnRecalcular;
        private Label _lbl;

        public RecambiosParametrosSuministroForm(string title)
        {
            Text = title;
            Width = 780;
            Height = 320;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Load += (s, e) => LoadCfg();
        }

        protected override void OnEmpresaChanged() => LoadCfg();

        private static AccessDb OpenDbSmart() => DbSession.IsReady ? DbSession.OpenDb() : AccessDb.OpenMain();

        private void BuildUi()
        {
            var panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(12),
                ColumnCount = 2,
                RowCount = 8
            };
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 260));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            _diasVentana = new NumericUpDown { Minimum = 7, Maximum = 3650, Value = 90, Width = 120 };
            _diasRepos = new NumericUpDown { Minimum = 1, Maximum = 365, Value = 14, Width = 120 };
            _factorMax = new NumericUpDown { Minimum = 1, Maximum = 20, DecimalPlaces = 2, Value = 150, Width = 120 }; // 150 => 1.50
            _coef = new NumericUpDown { Minimum = 10, Maximum = 500, DecimalPlaces = 2, Value = 100, Width = 120 };     // 100 => 1.00

            _onlyMinZero = new CheckBox { Text = "Aplicar solo si StockMin=0", Checked = true, AutoSize = true };
            _onlyMaxZero = new CheckBox { Text = "Aplicar solo si StockMax=0", Checked = true, AutoSize = true };

            _btnGuardar = new Button { Text = "Guardar parámetros", Width = 160 };
            _btnRecalcular = new Button { Text = "Recalcular Min/Max", Width = 160 };
            _lbl = new Label { AutoSize = true };

            _btnGuardar.Click += (s, e) => SaveCfg();
            _btnRecalcular.Click += (s, e) => Recalcular();

            panel.Controls.Add(new Label { Text = "Ventana ventas (días):", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, 0);
            panel.Controls.Add(_diasVentana, 1, 0);

            panel.Controls.Add(new Label { Text = "Días reposición (Min):", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, 1);
            panel.Controls.Add(_diasRepos, 1, 1);

            panel.Controls.Add(new Label { Text = "Factor Max (ej 1.50):", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, 2);
            panel.Controls.Add(_factorMax, 1, 2);

            panel.Controls.Add(new Label { Text = "Coef. alisamiento (ej 1.00):", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, 3);
            panel.Controls.Add(_coef, 1, 3);

            panel.Controls.Add(_onlyMinZero, 1, 4);
            panel.Controls.Add(_onlyMaxZero, 1, 5);

            var btns = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, AutoSize = true };
            btns.Controls.Add(_btnGuardar);
            btns.Controls.Add(_btnRecalcular);

            panel.Controls.Add(btns, 1, 6);
            panel.Controls.Add(_lbl, 1, 7);

            Controls.Add(panel);
        }

        private void LoadCfg()
        {
            if (EmpresaId <= 0) return;
            try { RecambiosVbsirParityBootstrap.Ensure(); } catch { }

            using (var db = OpenDbSmart())
            {
                var dt = db.Query("SELECT TOP 1 DiasVentana, DiasReposicion, FactorMax, CoefAlisamiento, OnlyIfMinZero, OnlyIfMaxZero FROM R_ArticulosCfg WHERE EmpresaId=?",
                    AccessDb.P("@e", EmpresaId));

                if (dt.Rows.Count == 0)
                {
                    db.ExecuteNonQuery(
                        "INSERT INTO R_ArticulosCfg(EmpresaId, DiasVentana, DiasReposicion, FactorMax, CoefAlisamiento, OnlyIfMinZero, OnlyIfMaxZero, UpdatedAt) VALUES(?,?,?,?,?,?,?,?)",
                        AccessDb.P("@e", EmpresaId),
                        AccessDb.P("@v", (long)90),
                        AccessDb.P("@r", (long)14),
                        AccessDb.P("@f", 1.50),
                        AccessDb.P("@c", 1.00),
                        AccessDb.P("@m1", true),
                        AccessDb.P("@m2", true),
                        AccessDb.P("@u", DateTime.Now)
                    );
                    _lbl.Text = "Parámetros inicializados.";
                    return;
                }

                var r0 = dt.Rows[0];
                _diasVentana.Value = ToLong(r0[0], 90);
                _diasRepos.Value = ToLong(r0[1], 14);
                _factorMax.Value = (decimal)(ToDbl(r0[2], 1.5) * 100.0);
                _coef.Value = (decimal)(ToDbl(r0[3], 1.0) * 100.0);
                _onlyMinZero.Checked = ToBool(r0[4], true);
                _onlyMaxZero.Checked = ToBool(r0[5], true);
            }
        }

        private void SaveCfg()
        {
            if (EmpresaId <= 0) return;

            using (var db = OpenDbSmart())
            {
                db.ExecuteNonQuery(
                    "UPDATE R_ArticulosCfg SET DiasVentana=?, DiasReposicion=?, FactorMax=?, CoefAlisamiento=?, OnlyIfMinZero=?, OnlyIfMaxZero=?, UpdatedAt=? WHERE EmpresaId=?",
                    AccessDb.P("@v", (long)_diasVentana.Value),
                    AccessDb.P("@r", (long)_diasRepos.Value),
                    AccessDb.P("@f", (double)_factorMax.Value / 100.0),
                    AccessDb.P("@c", (double)_coef.Value / 100.0),
                    AccessDb.P("@m1", _onlyMinZero.Checked),
                    AccessDb.P("@m2", _onlyMaxZero.Checked),
                    AccessDb.P("@u", DateTime.Now),
                    AccessDb.P("@e", EmpresaId)
                );
            }

            _lbl.Text = "Guardado OK.";
        }

        private void Recalcular()
        {
            if (EmpresaId <= 0) return;

            int ventana = (int)_diasVentana.Value;
            int repos = (int)_diasRepos.Value;
            double factorMax = (double)_factorMax.Value / 100.0;
            double coef = (double)_coef.Value / 100.0;

            bool onlyMinZero = _onlyMinZero.Checked;
            bool onlyMaxZero = _onlyMaxZero.Checked;

            try { RecambiosVbsirParityBootstrap.Ensure(); } catch { }

            using (var db = OpenDbSmart())
            {
                var desde = DateTime.Today.AddDays(-ventana);

                // ventas por artículo ventana
                var ventas = db.Query(
                    "SELECT ArticuloId, SUM(ABS(Cantidad)) AS Unidades " +
                    "FROM R_Movimientos WHERE EmpresaId=? AND Fecha>=? AND (Tipo='SALIDA' OR Tipo='VENTA' OR Tipo='MOSTRADOR') " +
                    "GROUP BY ArticuloId",
                    AccessDb.P("@e", EmpresaId),
                    AccessDb.P("@d", desde)
                );

                // cargar artículos (min/max)
                var arts = db.Query("SELECT Id, StockMin, StockMax FROM R_Articulos WHERE EmpresaId=?", AccessDb.P("@e", EmpresaId));

                // index ventas
                var map = new System.Collections.Generic.Dictionary<long, double>();
                foreach (DataRow r in ventas.Rows)
                {
                    long id = ToLong(r["ArticuloId"], 0);
                    double u = ToDbl(r["Unidades"], 0);
                    if (id > 0) map[id] = u;
                }

                int updated = 0;

                foreach (DataRow a in arts.Rows)
                {
                    long id = ToLong(a["Id"], 0);
                    if (id <= 0) continue;

                    double curMin = ToDbl(a["StockMin"], 0);
                    double curMax = ToDbl(a["StockMax"], 0);

                    if (onlyMinZero && curMin > 0) { /* skip min */ }
                    if (onlyMaxZero && curMax > 0) { /* skip max */ }

                    double unidades = map.TryGetValue(id, out var v) ? v : 0;
                    double avgDia = ventana > 0 ? (unidades / ventana) : 0;

                    double newMin = Math.Round(Math.Max(0, avgDia * repos * coef), 2);
                    double newMax = Math.Round(Math.Max(newMin, newMin * factorMax), 2);

                    // si se obliga a respetar valores existentes
                    if (onlyMinZero && curMin > 0) newMin = curMin;
                    if (onlyMaxZero && curMax > 0) newMax = curMax;

                    db.ExecuteNonQuery(
                        "UPDATE R_Articulos SET StockMin=?, StockMax=? WHERE EmpresaId=? AND Id=?",
                        AccessDb.P("@min", newMin),
                        AccessDb.P("@max", newMax),
                        AccessDb.P("@e", EmpresaId),
                        AccessDb.P("@id", id)
                    );

                    updated++;
                }

                _lbl.Text = "Recalculo OK. Artículos actualizados: " + updated;
            }
        }

        private static long ToLong(object o, long def)
        {
            try { return o == null || o == DBNull.Value ? def : Convert.ToInt64(o); } catch { return def; }
        }
        private static double ToDbl(object o, double def)
        {
            try { return o == null || o == DBNull.Value ? def : Convert.ToDouble(o); } catch { return def; }
        }
        private static bool ToBool(object o, bool def)
        {
            try { return o == null || o == DBNull.Value ? def : Convert.ToBoolean(o); } catch { return def; }
        }
    }
}
