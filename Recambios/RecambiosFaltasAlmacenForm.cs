// Recambios/RecambiosFaltasAlmacenForm.cs (NUEVO)
using System;
using System.Windows.Forms;
using Legyas.Core;
using LEGYAS.Data;

namespace LEGYAS.Recambios
{
    public partial class RecambiosFaltasAlmacenForm : LegyasModuleForm
    {
        private DataGridView _grid;
        private Button _btn;
        private NumericUpDown _numTop;

        public RecambiosFaltasAlmacenForm()
        {
            Text = "Recambios - Faltas de Almacén";
            Width = 1100;
            Height = 720;
            StartPosition = FormStartPosition.CenterParent;

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 50, Padding = new Padding(8) };
            _numTop = new NumericUpDown { Minimum = 50, Maximum = 50000, Value = 2000, Width = 90 };
            _btn = new Button { Text = "Refrescar", Width = 120 };
            _btn.Click += (s, e) => LoadData();

            top.Controls.Add(new Label { Text = "Top:", AutoSize = true, Padding = new Padding(0, 10, 6, 0) });
            top.Controls.Add(_numTop);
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
                int top = (int)_numTop.Value;

                var dt = db.Query(
                    "SELECT TOP " + top + " Id, Referencia, Descripcion, Stock, StockMin, StockMax, ProveedorId, PrecioCoste " +
                    "FROM R_Articulos " +
                    "WHERE EmpresaId=? AND ((Stock IS NULL) OR (Stock<=0) OR (StockMin>0 AND Stock<StockMin)) " +
                    "ORDER BY Referencia",
                    AccessDb.P("@e", EmpresaId)
                );

                _grid.DataSource = dt;
            }
        }
    }
}
