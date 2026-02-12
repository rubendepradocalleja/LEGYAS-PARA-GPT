//REEMPLAZA el archivo: Recambios/RecambiosPedidosAcuseForm.cs

using System;
using System.Data;
using System.Windows.Forms;
using Legyas.Core;
using LEGYAS.Data;

namespace Legyas.Recambios
{
    public partial class RecambiosPedidosAcuseForm : LegyasModuleForm
    {
        public RecambiosPedidosAcuseForm()
        {
            InitializeComponent();

            dgv.ReadOnly = true;
            dgv.AllowUserToAddRows = false;
            dgv.AllowUserToDeleteRows = false;
            dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgv.MultiSelect = false;
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells;

            btnAccion.Text = "Refrescar";
            btnAccion.Click += (s, e) => Refrescar();

            if (lblTitulo != null) lblTitulo.Text = "Recambios - Suministro (Propuesta de Pedido)";
        }

        protected override void OnEmpresaChanged()
        {
            if (lblEmpresa != null)
                lblEmpresa.Text = $"Empresa: {EmpresaCodigo} - {EmpresaNombre} (ID={EmpresaId})";

            Refrescar();
        }

        public override void Refrescar()
        {
            try
            {
                var dbPath = AppDb.ResolveMainDbPath();
                if (string.IsNullOrWhiteSpace(dbPath))
                {
                    dgv.DataSource = null;
                    return;
                }

                using (var db = new AccessDb(dbPath))
                {
                    LEGYAS.Recambios.RecambiosBootstrap.Ensure(db);

                    // Propuesta: artículos por debajo de StockMin -> sugerimos comprar hasta StockMax (si existe) o hasta StockMin.
                    var dt = db.Query(
                        "SELECT TOP 2000 " +
                        "A.Id, A.Codigo, A.Descripcion, " +
                        "Nz(A.Stock,0) AS Stock, " +
                        "Nz(A.StockMin,0) AS StockMin, " +
                        "Nz(A.StockMax,0) AS StockMax " +
                        "FROM R_Articulos AS A " +
                        "WHERE A.EmpresaId=? AND A.Activo=True AND (Nz(A.StockMin,0)>0 AND Nz(A.Stock,0)<A.StockMin) " +
                        "ORDER BY A.Codigo",
                        AccessDb.P("@e", EmpresaId)
                    );

                    // Añadimos columna sugerida
                    if (!dt.Columns.Contains("SugeridoComprar"))
                        dt.Columns.Add("SugeridoComprar", typeof(double));

                    foreach (DataRow r in dt.Rows)
                    {
                        var stock = ToDouble(r["Stock"]);
                        var min = ToDouble(r["StockMin"]);
                        var max = ToDouble(r["StockMax"]);

                        double objetivo = (max > 0) ? max : min;
                        var sug = objetivo - stock;
                        if (sug < 0) sug = 0;
                        r["SugeridoComprar"] = sug;
                    }

                    dgv.DataSource = dt;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Suministro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static double ToDouble(object v)
        {
            if (v == null || v == DBNull.Value) return 0.0;
            double d; return double.TryParse(Convert.ToString(v), out d) ? d : 0.0;
        }
    }
}