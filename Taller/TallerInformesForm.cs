using System;
using System.Data;
using System.Windows.Forms;
using Legyas.Core;
using LEGYAS.Data;

namespace Legyas.Taller
{
    public partial class TallerInformesForm : LegyasModuleForm
    {
        public TallerInformesForm()
        {
            InitializeComponent();

            // Evita doble handler (DesignerEventStubs suele tener btnAccion_Click)
            try { btnAccion.Click -= btnAccion_Click; } catch { }
            btnAccion.Click += BtnAccionProxy_Click;

            btnAccion.Text = "Refrescar";

            dgv.ReadOnly = true;
            dgv.AllowUserToAddRows = false;
            dgv.AllowUserToDeleteRows = false;
            dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgv.MultiSelect = false;
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            Load += (s, e) => Refrescar();
        }

        protected override void OnEmpresaChanged()
        {
            try
            {
                lblEmpresa.Text = $"Empresa: {EmpresaCodigo} - {EmpresaNombre} (ID={EmpresaId})";
            }
            catch { }

            Refrescar();
        }

        private void BtnAccionProxy_Click(object sender, EventArgs e)
        {
            Refrescar();
        }

        public override void Refrescar()
        {
            var path = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(path)) return;

            try
            {
                using (var db = new AccessDb(path))
                {
                    // Asegura esquema taller (tablas)
                    try { LEGYAS.Taller.TallerBootstrap.Ensure(db); } catch { }

                    // Informe base: "Diario actividad" simple (últimos 30 días)
                    var d1 = DateTime.Today.AddDays(-30);
                    var d2 = DateTime.Today.AddDays(1).AddSeconds(-1);

                    DataTable dt = db.Query(
                        "SELECT Id, FechaApertura, FechaCierre, Estado, Serie, Numero, ClienteNombre, VehiculoMatricula, VehiculoModelo, Km, TotalMO, TotalMAT, Total " +
                        "FROM TL_Ordenes " +
                        "WHERE EmpresaId=? AND FechaApertura BETWEEN ? AND ? " +
                        "ORDER BY FechaApertura DESC, Id DESC",
                        AccessDb.P("@p1", EmpresaId),
                        AccessDb.P("@p2", d1),
                        AccessDb.P("@p3", d2)
                    );

                    dgv.DataSource = dt;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Taller Informes", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
