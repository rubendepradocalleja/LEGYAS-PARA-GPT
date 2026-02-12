// Recambios/RecambiosGradoServicioForm.cs (NUEVO)
using System;
using System.Data;
using System.Windows.Forms;
using Legyas.Core;
using LEGYAS.Data;

namespace LEGYAS.Recambios
{
    public partial class RecambiosGradoServicioForm : LegyasModuleForm
    {
        private DataGridView _grid;
        private NumericUpDown _dias;
        private Button _btn;

        public RecambiosGradoServicioForm()
        {
            Text = "Recambios - Grado de Servicio (Indicador)";
            Width = 1100;
            Height = 720;
            StartPosition = FormStartPosition.CenterParent;

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 50, Padding = new Padding(8) };
            _dias = new NumericUpDown { Minimum = 7, Maximum = 3650, Value = 90, Width = 90 };
            _btn = new Button { Text = "Calcular", Width = 120 };
            _btn.Click += (s, e) => LoadData();

            top.Controls.Add(new Label { Text = "Ventana días:", AutoSize = true, Padding = new Padding(0, 10, 6, 0) });
            top.Controls.Add(_dias);
            top.Controls.Add(_btn);

            _grid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
            Controls.Add(_grid);
            Controls.Add(top);

            Load += (s, e) => LoadData();
        }

        protected override void OnEmpresaChanged() => LoadData();

        private static AccessDb OpenDbSmart() => DbSession.IsReady ? DbSession.OpenDb() : AccessDb.OpenMain();

        private void LoadData()
        {
            if (EmpresaId <= 0) return;
            try { RecambiosVbsirParityBootstrap.Ensure(); } catch { }

            using (var db = OpenDbSmart())
            {
                var desde = DateTime.Today.AddDays(-(int)_dias.Value);

                var dt = db.Query(
                    "SELECT TOP 8000 a.Id, a.Referencia, a.Descripcion, a.Stock, a.StockMin, a.StockMax, " +
                    " (SELECT MAX(m.Fecha) FROM R_Movimientos m WHERE m.EmpresaId=? AND m.ArticuloId=a.Id AND (m.Tipo='SALIDA' OR m.Tipo='VENTA' OR m.Tipo='MOSTRADOR') AND m.Fecha>=?) AS UltimaSalida " +
                    "FROM R_Articulos a WHERE a.EmpresaId=? ORDER BY a.Referencia",
                    AccessDb.P("@e1", EmpresaId),
                    AccessDb.P("@d", desde),
                    AccessDb.P("@e2", EmpresaId)
                );

                if (!dt.Columns.Contains("Indicador")) dt.Columns.Add("Indicador", typeof(string));

                foreach (DataRow r in dt.Rows)
                {
                    double stock = ToDbl(r["Stock"]);
                    double min = ToDbl(r["StockMin"]);
                    var ultima = r["UltimaSalida"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(r["UltimaSalida"]);

                    string ind;
                    if (min > 0 && stock < min) ind = "BAJO_MIN";
                    else if (stock <= 0) ind = "SIN_STOCK";
                    else if (ultima == null) ind = "SIN_VENTAS";
                    else ind = "OK";

                    r["Indicador"] = ind;
                }

                _grid.DataSource = dt;
            }
        }

        private static double ToDbl(object o) { try { return o == null || o == DBNull.Value ? 0 : Convert.ToDouble(o); } catch { return 0; } }
    }
}
