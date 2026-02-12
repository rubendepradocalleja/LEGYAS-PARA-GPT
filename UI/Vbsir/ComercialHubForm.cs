// Archivo: UI/Vbsir/ComercialHubForm.cs
using System;
using System.Windows.Forms;
using LEGYAS.UI;
using LEGYAS.Data;
using LEGYAS.Comercial;

namespace LEGYAS.UI.Vbsir
{
    public sealed class ComercialHubForm : VbsirHubBaseForm
    {
        public ComercialHubForm()
        {
            Text = "Comercial";
            TitleLabel.Text = "COMERCIAL";

            // Aseguramos tablas (sin bloquear si falla)
            try
            {
                using (var db = DbSession.IsReady ? DbSession.OpenDb() : AccessDb.OpenMain())
                    ComercialBootstrap.Ensure(db);
            }
            catch { }

            var bVeh = AddMenuButton("Vehículos (stock)", "MOD.COMERCIAL");
            bVeh.Click += (s, e) => RequestOpen(new GenericTableModuleForm("V_Vehiculos", "Vehículos"));

            var bOps = AddMenuButton("Operaciones (listado)", "MOD.COMERCIAL");
            bOps.Click += (s, e) => RequestOpen(new ComercialOperacionesForm());

            var bNuevaOp = AddMenuButton("Nueva operación", "MOD.COMERCIAL");
            bNuevaOp.Click += (s, e) => RequestOpen(new ComercialOperacionEditorForm(0));

            var bVentaRapida = AddMenuButton("Venta rápida (genera factura)", "MOD.COMERCIAL");
            bVentaRapida.Click += (s, e) => RequestOpen(new ComercialVentaRapidaForm());

            // Informes
            var bInv = AddMenuButton("Informe: Inventario valorado (stock + antigüedad)", "MOD.COMERCIAL");
            bInv.Click += (s, e) => RequestOpen(new ComercialInventarioValoradoForm());

            var bAct = AddMenuButton("Informe: Actividad diaria valorada", "MOD.COMERCIAL");
            bAct.Click += (s, e) => RequestOpen(new ComercialActividadDiariaForm());

            var bBen = AddMenuButton("Informe: Análisis de beneficio por operación", "MOD.COMERCIAL");
            bBen.Click += (s, e) => RequestOpen(new ComercialAnalisisBeneficioForm());

            var bObj = AddMenuButton("Informe: Objetivos y realizaciones (stock)", "MOD.COMERCIAL");
            bObj.Click += (s, e) => RequestOpen(new ComercialObjetivosStockForm());

            ApplyPermissions();
        }
    }
}
