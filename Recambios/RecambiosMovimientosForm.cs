// REEMPLAZAR ENTERO: Recambios/RecambiosMovimientosForm.cs
using System;
using System.Windows.Forms;
using Legyas.Core;
using LEGYAS.Data;

namespace Legyas.Recambios
{
    public partial class RecambiosMovimientosForm : LegyasModuleForm
    {
        public RecambiosMovimientosForm()
        {
            InitializeComponent();
        }

        protected override void OnEmpresaChanged()
        {
            lblEmpresa.Text = $"Empresa: {EmpresaCodigo} - {EmpresaNombre} (ID={EmpresaId})";
            Refrescar();
        }

        public override void Refrescar()
        {
            dgv.Rows.Clear();

            var path = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(path)) return;

            if (EmpresaId <= 0) return;

            using (var db = new AccessDb(path))
            {
                LEGYAS.Recambios.RecambiosBootstrap.Ensure(db);

                var desde = DateTime.Today.AddMonths(-1);
                var hasta = DateTime.Today.AddDays(1);

                var dt = db.Query(
                    "SELECT Id, Fecha, Tipo, Origen, OrigenId, ArticuloId, Cantidad, Precio, Observaciones " +
                    "FROM R_Movimientos WHERE EmpresaId=? AND Fecha>=? AND Fecha<? ORDER BY Fecha DESC, Id DESC",
                    AccessDb.P("@e", EmpresaId),
                    AccessDb.P("@p1", desde),
                    AccessDb.P("@p2", hasta));

                foreach (System.Data.DataRow r in dt.Rows)
                {
                    dgv.Rows.Add(
                        r["Id"],
                        Convert.ToDateTime(r["Fecha"]).ToString("yyyy-MM-dd HH:mm"),
                        Convert.ToString(r["Tipo"]),
                        Convert.ToString(r["Origen"]),
                        Convert.ToString(r["OrigenId"]),
                        Convert.ToString(r["ArticuloId"]),
                        Convert.ToString(r["Cantidad"]),
                        Convert.ToString(r["Precio"]),
                        Convert.ToString(r["Observaciones"])
                    );
                }
            }
        }

        private void btnAccion_Click(object sender, EventArgs e)
        {
            Refrescar();
        }
    }
}
