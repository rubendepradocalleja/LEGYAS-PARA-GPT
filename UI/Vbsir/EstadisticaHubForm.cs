using System;
using System.Windows.Forms;
using LEGYAS.Recambios;
using LEGYAS.Taller;
using Legyas.Taller;
using LEGYAS.UI.Vbsir;
using LEGYAS.Tools;

namespace LEGYAS.UI.Vbsir
{
    /// <summary>
    /// Hub de ESTADÍSTICA como en VBSIR.
    /// IMPORTANTÍSIMO: NO duplicamos circuitos -> aquí SOLO orquestamos accesos
    /// a Forms/Servicios ya existentes (RecambiosInformesForm, TallerInformesForm, etc.).
    /// </summary>
    public sealed partial class EstadisticaHubForm : VbsirHubBaseForm
    {
        public EstadisticaHubForm()
        {
            Text = "Estadística";
            TitleLabel.Text = "ESTADÍSTICA";

            var bDiag = AddMenuButton("Diagrama orgánico", "ESTADISTICA.DIAGRAMA");
            bDiag.Click += (s, e) => RequestOpen(new DiagramaOrganicoForm());

            // ---- Taller ----
            var bTaller = AddMenuButton("Taller (estadística / informes)", "ESTADISTICA.TALLER");
            bTaller.Click += (s, e) => RequestOpen(new Legyas.Taller.TallerInformesForm());

            var bInfTaller = AddMenuButton("Informe diario Taller (valorado)", "ESTADISTICA.INF_TALLER");
            bInfTaller.Click += (s, e) => RequestOpen(new TallerInformeDiarioValoradoForm());

            // ---- Piezas / Recambios ----
            var bPiezas = AddMenuButton("Piezas (estadística / informes)", "ESTADISTICA.PIEZAS");
            bPiezas.Click += (s, e) => RequestOpen(new RecambiosInformesForm());

            var bConsultaPiezas = AddMenuButton("Consulta piezas (movimientos por referencia)", "ESTADISTICA.CONSULTA_PIEZAS");
            bConsultaPiezas.Click += (s, e) => RequestOpen(new RecambiosMovimientosPorReferenciaForm());

            // ---- Utilidades (no duplicar) ----
            var bUtil = AddMenuButton("Utilidades (Tablas / Explorer)", "ESTADISTICA.UTILIDADES");
            bUtil.Click += (s, e) => RequestOpen(new TableLauncherForm());

            ApplyPermissions();
        }
    }
}
