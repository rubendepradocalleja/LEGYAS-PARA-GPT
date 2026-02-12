// Recambios/RecambiosGranRotacionForm.cs (NUEVO)
using System;
using System.Windows.Forms;
using Legyas.Core;
using LEGYAS.Data;

namespace LEGYAS.Recambios
{
    public partial class RecambiosGranRotacionForm : LegyasModuleForm
    {
        private DataGridView _grid;
        private NumericUpDown _dias;
        private Button _btn;

        public RecambiosGranRotacionForm()
        {
            Text = "Recambios - Referencias Gran Rotación";
            Width = 1100;
            Height = 720;
            StartPosition = FormStartPosition.CenterParent;

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 50, Padding = new Padding(8) };
            _dias = new NumericUpDown { Minimum = 7, Maximum = 3650, Value = 90, Width = 90 };
            _btn = new Button { Text = "Calcular", Width = 120 };
            _btn.Click += (s, e) => LoadData();

            top.Controls.Add(new Label { Text = "Días:", AutoSize = true, Padding = new Padding(0, 10, 6, 0) });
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
                    "SELECT TOP 500 m.ArticuloId, a.Referencia, a.Descripcion, SUM(ABS(m.Cantidad)) AS Unidades, a.Stock, a.StockMin, a.StockMax " +
                    "FROM R_Movimientos m LEFT JOIN R_Articulos a ON a.Id=m.ArticuloId " +
                    "WHERE m.EmpresaId=? AND m.Fecha>=? AND (m.Tipo='SALIDA' OR m.Tipo='VENTA' OR m.Tipo='MOSTRADOR') " +
                    "GROUP BY m.ArticuloId, a.Referencia, a.Descripcion, a.Stock, a.StockMin, a.StockMax " +
                    "ORDER BY SUM(ABS(m.Cantidad)) DESC",
                    AccessDb.P("@e", EmpresaId),
                    AccessDb.P("@d", desde)
                );

                _grid.DataSource = dt;
            }
        }
    }
}
