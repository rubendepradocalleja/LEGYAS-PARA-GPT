// Recambios/RecambiosStockContractualForm.cs (NUEVO)
using System.Windows.Forms;
using Legyas.Core;
using LEGYAS.Data;

namespace LEGYAS.Recambios
{
    public partial class RecambiosStockContractualForm : LegyasModuleForm
    {
        private DataGridView _grid;
        private Button _btn;

        public RecambiosStockContractualForm()
        {
            Text = "Recambios - Stock Contractual";
            Width = 1100;
            Height = 720;
            StartPosition = FormStartPosition.CenterParent;

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 50, Padding = new Padding(8) };
            _btn = new Button { Text = "Refrescar", Width = 120 };
            _btn.Click += (s, e) => LoadData();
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
                var dt = db.Query(
                    "SELECT TOP 8000 Id, Referencia, Descripcion, Stock, StockContractual, (StockContractual-Stock) AS Diferencia, StockMin, StockMax, ProveedorId " +
                    "FROM R_Articulos WHERE EmpresaId=? AND StockContractual>0 " +
                    "ORDER BY (StockContractual-Stock) DESC, Referencia",
                    AccessDb.P("@e", EmpresaId)
                );

                _grid.DataSource = dt;
            }
        }
    }
}
