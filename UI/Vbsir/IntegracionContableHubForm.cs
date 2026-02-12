// Archivo: UI/Vbsir/IntegracionContableHubForm.cs
using System;
using System.Windows.Forms;
using LEGYAS.Contabilidad;
using LEGYAS.Data;

namespace LEGYAS.UI.Vbsir
{
    public partial class IntegracionContableHubForm : VbsirHubBaseForm
    {
        private int EmpresaIdSafe => (AppState.EmpresaId > 0) ? AppState.EmpresaId : 0;

        public IntegracionContableHubForm()
        {
            Text = "Integración Contable";
            TitleLabel.Text = "INTEGRACIÓN CONTABLE";

            // Schema suave (circuito: módulos -> preasientos -> contabilidad)
            try
            {
                using (var db = OpenDbSmart())
                {
                    ContabilidadBootstrap.Ensure(db);
                    IntegracionContableBootstrap.EnsureDefaults(db, EmpresaIdSafe);
                }
            }
            catch { }

            // OJO: AddMenuButton mete arriba (índice 0). Para orden natural, añado de ABAJO a ARRIBA.

            var bIva = AddMenuButton("Libros de IVA", "MOD.CONTABILIDAD");
            bIva.Click += (s, e) => RequestOpen(new LibrosIvaForm());

            var bCfg = AddMenuButton("Configurar auto-contabilización (orígenes)", "MOD.CONTABILIDAD");
            bCfg.Click += (s, e) => RequestOpen(new AutoContabilizacionConfigForm());

            var bPend = AddMenuButton("Pre-asientos pendientes", "MOD.CONTABILIDAD");
            bPend.Click += (s, e) => RequestOpen(new PreAsientosPendientesForm());

            var bDiario = AddMenuButton("Diario de comprobación (Pre-asientos)", "MOD.CONTABILIDAD");
            bDiario.Click += (s, e) => RequestOpen(new DiarioComprobacionForm());

            ApplyPermissions();
        }

        private static AccessDb OpenDbSmart()
        {
            if (DbSession.IsReady) return DbSession.OpenDb();
            return AccessDb.OpenMain();
        }
    }
}
