using System;
using System.Windows.Forms;
using LEGYAS.Core;
using LEGYAS.Core.Onboarding;
using LEGYAS.Data;
using LEGYAS.Contabilidad;
using LEGYAS.Security.Licensing;

namespace LEGYAS
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            CrashLog.Install();

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // 1) BD principal
            DatabaseBootstrapper.EnsureMainDatabase(null);

            // 2) Multiempresa + enforcement schema
            MultiEmpresaBootstrap.Ensure();

            // 2.1) Asegurar SAMOA.MDB (no bloquea arranque si falla)
            try { SamoaDb.Ensure(); } catch { }

            // 3) Trazabilidad contable (migración suave)
            try
            {
                var dbPath = AppDb.ResolveMainDbPath();
                if (!string.IsNullOrWhiteSpace(dbPath))
                {
                    using (var db = new AccessDb(dbPath))
                        TrazabilidadContableBootstrap.Ensure(db);
                }
            }
            catch { }

            // 4) Onboarding
            FirstRunService.ShowFirstRunInfoOnce(null);

            try { Data.EmpresaDbBinder.Install(); } catch { }

            // 4.5) LICENCIA OFFLINE (antes de login y antes de entrar a MainForm)
            if (!LicenseGate.EnsureValidOrExit(null))
                return;

            using (var login = new LoginForm())
            {
                if (login.ShowDialog() != DialogResult.OK) return;
            }

            // Map sesión -> AppState
            try
            {
                AppState.SetUsuario(
                    LEGYAS.Security.Session.UserId,
                    LEGYAS.Security.Session.UserLogin,
                    LEGYAS.Security.Session.UserName,
                    LEGYAS.Security.Session.Role);
            }
            catch { }

            var mainForm = new MainForm();
            FinalFinalHooks.Attach(mainForm);
            Application.Run(mainForm);
        }
    }
}
