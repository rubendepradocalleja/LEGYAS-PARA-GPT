// UI/Vbsir/TallerHubForm.cs  (REEMPLAZAR ENTERO)
using System;
using System.Windows.Forms;
using LEGYAS.Data;
using LEGYAS.Security;
using LEGYAS.Tools;

namespace LEGYAS.UI.Vbsir
{
    public partial class TallerHubForm : VbsirHubBaseForm
    {
        public TallerHubForm()
        {
            Text = "Taller";
            TitleLabel.Text = "TALLER";

            try { LEGYAS.Taller.TallerBootstrap.Ensure(); } catch { }
            try { LEGYAS.Taller.TallerVbsirParityBootstrap.Ensure(); } catch { }

            BuildMenu();
            ApplyPermissions();
        }

        private void BuildMenu()
        {
            AddSectionTitle("Ficheros / Maestros");

            AddMenuButton("Vehículos", "TL.VEHICULOS").Click += (s, e) =>
                RequestOpen(new LEGYAS.UI.Vbsir.TallerVehiculosForm());

            AddMenuButton("Operarios", "TL.OPERARIOS").Click += (s, e) => OpenDyn(new[]
            {
                "LEGYAS.UI.Masters.OperariosForm",
                "Legyas.Taller.TallerOperariosForm",
                "LEGYAS.Taller.TallerOperariosForm"
            });

            AddMenuButton("Baremo de Operaciones", "TL.BAREMO").Click += (s, e) => OpenDyn(new[]
            {
                "Legyas.Taller.TallerBaremoOperacionesForm",
                "LEGYAS.Taller.TallerBaremoOperacionesForm"
            });

            AddMenuButton("Cita previa", "TL.CITAS").Click += (s, e) => OpenDyn(new[]
            {
                "LEGYAS.Taller.TallerCitasForm",
                "Legyas.Taller.TallerCitasForm"
            });

            AddSectionTitle("Órdenes de reparación");

            AddMenuButton("Órdenes (tabla rápida)", "TL.ORDENES").Click += (s, e) =>
                RequestOpen(new LEGYAS.UI.Vbsir.OrdenesReparacionForm());

            AddMenuButton("Editor OT (PRO)", "TL.ORDEN.EDITOR").Click += (s, e) =>
                RequestOpen(new LEGYAS.UI.Ordenes.OrdenLauncherForm(DbSession.CurrentConnectionString, AppState.EmpresaId));

            AddMenuButton("Órdenes (listado)", "TL.ORDEN.LIST").Click += (s, e) =>
                RequestOpen(new LEGYAS.Taller.TallerOrdenesListForm());

            AddMenuButton("Anular OT", "TL.ORDEN.ANULAR").Click += (s, e) => OpenDyn(new[]
            {
                "Legyas.Taller.TallerAnularOrdenForm",
                "LEGYAS.Taller.TallerAnularOrdenForm"
            });

            AddMenuButton("Imputación a OT", "TL.ORDEN.IMPUTAR").Click += (s, e) => OpenDyn(new[]
            {
                "Legyas.Taller.TallerImputacionOrdenForm",
                "LEGYAS.Taller.TallerImputacionOrdenForm"
            });

            AddSectionTitle("Control de operarios");

            AddMenuButton("Control Operario", "TL.OP.CONTROL").Click += (s, e) => OpenDyn(new[]
            {
                "Legyas.Taller.TallerControlOperarioForm",
                "LEGYAS.Taller.TallerControlOperarioForm"
            });

            AddMenuButton("Control fichajes", "TL.FICHAJES").Click += (s, e) => OpenDyn(new[]
            {
                "Legyas.Taller.TallerControlFichajeForm",
                "LEGYAS.Taller.TallerControlFichajeForm"
            });

            AddMenuButton("Fichajes en curso", "TL.FICHAJES.CURSO").Click += (s, e) => OpenDyn(new[]
            {
                "Legyas.Taller.TallerFichajesEnCursoForm",
                "LEGYAS.Taller.TallerFichajesEnCursoForm"
            });

            AddMenuButton("Mano de obra (automático)", "TL.MO.AUTO").Click += (s, e) => OpenDyn(new[]
            {
                "Legyas.Taller.TallerManoObraAutoForm",
                "LEGYAS.Taller.TallerManoObraAutoForm"
            });

            AddMenuButton("Mano de obra (manual)", "TL.MO.MANUAL").Click += (s, e) => OpenDyn(new[]
            {
                "Legyas.Taller.TallerManoObraManualForm",
                "LEGYAS.Taller.TallerManoObraManualForm"
            });

            AddSectionTitle("Facturación Taller");

            AddMenuButton("Facturar órdenes", "TL.ORDEN.FACTURAR.LOTE").Click += (s, e) =>
                RequestOpen(new LEGYAS.Taller.TallerFacturarOrdenesForm());

            AddMenuButton("Factura Taller (abrir)", "TL.ORDEN.FACTURAR").Click += (s, e) =>
                RequestOpen(new LEGYAS.Taller.TallerFacturaForm(0L));

            AddMenuButton("Facturas (listado)", "TL.FACTURAS.LIST").Click += (s, e) =>
                RequestOpen(new LEGYAS.Taller.TallerFacturasListForm());

            AddSectionTitle("Servicios / Seguros / Procesos VBSIR");

            AddMenuButton("Relación Seguros", "TL.SEGUROS").Click += (s, e) => OpenDyn(new[]
            {
                "Legyas.Taller.TallerRelacionSegurosForm",
                "LEGYAS.Taller.TallerRelacionSegurosForm"
            });

            AddMenuButton("Servicio Express", "TL.EXPRESS").Click += (s, e) => OpenDyn(new[]
            {
                "Legyas.Taller.TallerExpressForm",
                "LEGYAS.Taller.TallerExpressForm"
            });

            AddMenuButton("Garantías (gestión)", "TL.GARANTIAS").Click += (s, e) => OpenDyn(new[]
            {
                "Legyas.Taller.TallerGarantiasForm",
                "LEGYAS.Taller.TallerGarantiasForm"
            });

            AddMenuButton("PROCESO GARANTÍAS", "TL.GARANTIAS.PROC").Click += (s, e) =>
                RequestOpen(new LEGYAS.Taller.TallerGarantiasProcesosVbsirForm());

            AddMenuButton("SERVICIO GRÚA (cargos + autofact)", "TL.GRUA.PROC").Click += (s, e) =>
                RequestOpen(new LEGYAS.Taller.TallerServicioGruaVbsirForm());

            AddSectionTitle("Informes / Consultas");

            AddMenuButton("Informe diario valorado", "TL.INF.DIARIO").Click += (s, e) =>
                RequestOpen(new LEGYAS.Taller.TallerInformeDiarioValoradoForm());

            AddMenuButton("Histórico intervenciones", "TL.INF.HIST").Click += (s, e) => OpenDyn(new[]
            {
                "Legyas.Taller.TallerHistoricoIntervencionesForm",
                "LEGYAS.Taller.TallerHistoricoIntervencionesForm"
            });

            AddMenuButton("Consulta situación vehículo", "TL.VEH.CONSULTA").Click += (s, e) => OpenDyn(new[]
            {
                "Legyas.Taller.TallerConsultaVehiculoForm",
                "LEGYAS.Taller.TallerConsultaVehiculoForm"
            });

            AddSectionTitle("Planning / Cierres");

            AddMenuButton("Planning de Taller", "TL.PLANNING").Click += (s, e) => OpenDyn(new[]
            {
                "Legyas.Taller.PlaningTallerForm",
                "LEGYAS.Taller.PlaningTallerForm"
            });

            AddMenuButton("Cierre de día", "TL.CIERRE_DIA").Click += (s, e) =>
                RequestOpen(new LEGYAS.Taller.TallerCierreDiaForm());
        }

        private void OpenDyn(string[] typeNames, params object[] args)
        {
            if (!DynFormOpener.TryCreateForm(typeNames, args, out var frm, out var err))
            {
                MessageBox.Show(this, err, "Taller", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            RequestOpen(frm);
        }
    }
}
