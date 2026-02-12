// Archivo: UI/Vbsir/RecibosHubForm.cs (REEMPLAZAR ENTERO)
using System;
using System.Windows.Forms;
using LEGYAS.Bancos;
using LEGYAS.Data;
using LEGYAS.Forms;
using LEGYAS.Recibos;
using LEGYAS.UI;

namespace LEGYAS.UI.Vbsir
{
    public sealed class RecibosHubForm : VbsirHubBaseForm
    {
        public RecibosHubForm()
        {
            Text = "Recibos";
            TitleLabel.Text = "RECIBOS";

            // Asegurar esquema (suave)
            try
            {
                using (var db = DbSession.IsReady ? DbSession.OpenDb() : AccessDb.OpenMain())
                {
                    RecibosBootstrap.Ensure(db);
                    RecibosRemesasBootstrapPlus.Ensure(db);

                    // Defaults conceptos por empresa seleccionada
                    if (AppState.EmpresaId > 0)
                    {
                        var cs = new RecibosConceptosService(db);
                        cs.EnsureDefaults(AppState.EmpresaId);
                    }
                }
            }
            catch { }

            var bListado = AddMenuButton("Listado recibos (todos)", "MOD.RECIBOS");
            bListado.Click += (s, e) => RequestOpen(new RecibosListadoForm(RecibosListadoTipo.TODOS));

            var bCartera = AddMenuButton("Cartera (pendientes)", "MOD.RECIBOS");
            bCartera.Click += (s, e) => RequestOpen(new RecibosListadoForm(RecibosListadoTipo.CARTERA_PENDIENTE));

            var bVenc = AddMenuButton("Vencimientos (pendientes)", "MOD.RECIBOS");
            bVenc.Click += (s, e) => RequestOpen(new RecibosListadoForm(RecibosListadoTipo.VENCIMIENTOS_PENDIENTES));

            var bImp = AddMenuButton("Impagados (DEVUELTO)", "MOD.RECIBOS");
            bImp.Click += (s, e) => RequestOpen(new RecibosListadoForm(RecibosListadoTipo.IMPAGADOS));

            var bCarteraAdv = AddMenuButton("Cartera avanzada", "MOD.RECIBOS");
            bCarteraAdv.Click += (s, e) => RequestOpen(new RecibosCarteraAvanzadaForm());

            var bManual = AddMenuButton("Recibo manual", "MOD.RECIBOS");
            bManual.Click += (s, e) => RequestOpen(new ReciboManualForm());


var bProcesos = AddMenuButton("Procesos (VBSIR)", "MOD.RECIBOS");
bProcesos.Click += (s, e) => RequestOpen(new RecibosProcesosVbsirForm());

            // --- VBSIR: Conceptos / Sociedad / Histórico ---
            var bConceptos = AddMenuButton("Conceptos recibo (plantillas)", "MOD.RECIBOS");
            bConceptos.Click += (s, e) => RequestOpen(new EmbeddedTableForm("REC_Conceptos", "Recibos - Conceptos"));

            var bSociedad = AddMenuButton("Sociedad (presentador/ordenante SEPA)", "MOD.RECIBOS");
            bSociedad.Click += (s, e) => RequestOpen(new RecibosSociedadForm());

            var bHistorico = AddMenuButton("Histórico (archivo)", "MOD.RECIBOS");
            bHistorico.Click += (s, e) => RequestOpen(new RecibosHistoricoForm());

            // --- Remesas ---
            var bRemesaWizard = AddMenuButton("Remesas SEPA (pain.008) - Wizard", "MOD.RECIBOS");
            bRemesaWizard.Click += (s, e) => RequestOpen(new RecibosRemesasWizardForm());

            var bRemesaConc = AddMenuButton("Remesas - Conciliación / Estado", "MOD.RECIBOS");
            bRemesaConc.Click += (s, e) => RequestOpen(new RecibosRemesasConciliacionForm());

            var bParams = AddMenuButton("Parámetros (SEPA / Recibos)", "MOD.RECIBOS");
            bParams.Click += (s, e) =>
            {
                if (AppState.EmpresaId <= 0)
                {
                    MessageBox.Show("Selecciona una empresa.", "Parámetros", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                RequestOpen(new ParametrosForm(AppState.EmpresaId));
            };

            // --- Bancos / Mandatos ---
            var bBancos = AddMenuButton("Bancos", "MOD.RECIBOS");
            bBancos.Click += (s, e) =>
            {
                var db = DbSession.IsReady ? DbSession.OpenDb() : AccessDb.OpenMain();
                var f = new BancosForm(db);
                f.FormClosed += (ss, ee) => { try { db.Dispose(); } catch { } };
                RequestOpen(f);
            };

            var bMandatos = AddMenuButton("Mandatos (domiciliación)", "MOD.RECIBOS");
            bMandatos.Click += (s, e) => RequestOpen(new MandatosForm());

            ApplyPermissions();
        }
    }
}
