using System;
using System.Windows.Forms;
using LEGYAS.Contabilidad;
using LEGYAS.Tools;

namespace LEGYAS.UI.Vbsir
{
    public sealed partial class ContabilidadHubForm : VbsirHubBaseForm
    {
        private readonly int _empresaId;
        private readonly string _empresaCodigo;

        public ContabilidadHubForm(int empresaId, string empresaCodigo)
        {
            _empresaId = empresaId;
            _empresaCodigo = empresaCodigo ?? "";

            Text = "Contabilidad";
            TitleLabel.Text = "CONTABILIDAD";

            // Operativa
            var bDiario = AddMenuButton("Diario", "CONTAB.DIARIO");
            bDiario.Click += (s, e) => RequestOpen(new DiarioForm(_empresaId, _empresaCodigo));

            var bMayor = AddMenuButton("Mayor", "CONTAB.MAYOR");
            bMayor.Click += (s, e) => RequestOpen(new MayorForm(_empresaId));

            var bExtractos = AddMenuButton("Extractos", "CONTAB.EXTRACTOS");
            bExtractos.Click += (s, e) => RequestOpen(new ExtractosForm(_empresaId));

            var bSumas = AddMenuButton("Sumas y Saldos", "CONTAB.SUMAS_SALDOS");
            bSumas.Click += (s, e) => RequestOpen(new SumasSaldosForm(_empresaId));

            var bBalance = AddMenuButton("Balance", "CONTAB.BALANCE");
            bBalance.Click += (s, e) => RequestOpen(new BalanceForm(_empresaId));

            var bPyG = AddMenuButton("Pérdidas y Ganancias", "CONTAB.PYG");
            bPyG.Click += (s, e) => RequestOpen(new PyGForm(_empresaId));

            // Mantenimiento / utilidades
            var bPlan = AddMenuButton("Plan de cuentas", "MOD.CONTABILIDAD");
            bPlan.Click += (s, e) => RequestOpen(new PlanCuentasForm(_empresaId, _empresaCodigo));

            var bAsientos = AddMenuButton("Asientos (listado)", "MOD.CONTABILIDAD");
            bAsientos.Click += (s, e) => RequestOpen(new AsientosForm());

            var bAsientoManual = AddMenuButton("Asiento manual", "MOD.CONTABILIDAD");
            bAsientoManual.Click += (s, e) => RequestOpen(new AsientoManualForm(_empresaId, _empresaCodigo));

            var bPreAsPend = AddMenuButton("Preasientos pendientes", "MOD.CONTABILIDAD");
            bPreAsPend.Click += (s, e) => RequestOpen(new PreAsientosPendientesForm());

            var bEj = AddMenuButton("Ejercicios", "MOD.CONTABILIDAD");
            bEj.Click += (s, e) => RequestOpen(new EjerciciosForm(_empresaId));

            // Integración contable / comprobación
            var bDiarioComp = AddMenuButton("Diario de comprobación (pre-asientos)", "CONTABILIDAD.DIARIO_COMPROBACION");
            bDiarioComp.Click += (s, e) => RequestOpen(new DiarioComprobacionForm());

            var bAutoCfg = AddMenuButton("Auto-contabilización (config)", "CONTABILIDAD.AUTO_CFG");
            bAutoCfg.Click += (s, e) => RequestOpen(new AutoContabilizacionConfigForm());

            // IVA
            var bLibrosIva = AddMenuButton("Libros IVA (emitidas/recibidas)", "CONTABILIDAD.LIBROS_IVA");
            bLibrosIva.Click += (s, e) => RequestOpen(new LibrosIvaForm());

            var bIvaRep = AddMenuButton("Listado IVA repercutido", "MOD.CONTABILIDAD");
            bIvaRep.Click += (s, e) => RequestOpen(new IvaListadoForm(_empresaId, ivaRepercutido: true));

            var bIvaSop = AddMenuButton("Listado IVA soportado", "MOD.CONTABILIDAD");
            bIvaSop.Click += (s, e) => RequestOpen(new IvaListadoForm(_empresaId, ivaRepercutido: false));



// Departamentos (análisis por área)
var bDeps = AddMenuButton("Departamentos", "CONTAB.DEPARTAMENTOS");
bDeps.Click += (s, e) => RequestOpen(new LEGYAS.Contabilidad.DepartamentosForm(_empresaId));

var bPyGDep = AddMenuButton("PyG por departamento", "CONTAB.PYG_DEP");
bPyGDep.Click += (s, e) => RequestOpen(new LEGYAS.Contabilidad.PyGDepartamentoForm(_empresaId));

            // Consulta libre
            var bConsulta = AddMenuButton("Consulta libre (BD)", "CONTAB.CONSULTA_BD");
            bConsulta.Click += (s, e) => RequestOpen(new TableLauncherForm());

            ApplyPermissions();
        }
    }
}
