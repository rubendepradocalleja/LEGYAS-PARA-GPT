using System;
using System.Windows.Forms;

namespace LEGYAS.Core
{
    public static class ModuleHost
    {
        public static void ShowInHost(Panel hostPanel, Form moduleForm)
        {
            if (hostPanel == null) throw new ArgumentNullException(nameof(hostPanel));
            if (moduleForm == null) throw new ArgumentNullException(nameof(moduleForm));

            hostPanel.SuspendLayout();
            try
            {
                foreach (Control c in hostPanel.Controls)
                    c.Dispose();

                hostPanel.Controls.Clear();

                moduleForm.TopLevel = false;
                moduleForm.FormBorderStyle = FormBorderStyle.None;
                moduleForm.Dock = DockStyle.Fill;

                hostPanel.Controls.Add(moduleForm);
                moduleForm.Show();
                moduleForm.BringToFront();
            }
            finally
            {
                hostPanel.ResumeLayout(true);
            }
        }

        public static void ApplyEmpresa(Form moduleForm, int empresaId, string empresaCodigo, string empresaNombre)
        {
            if (moduleForm == null) return;

            if (moduleForm is IModuleEmpresaAware aware)
            {
                aware.SetEmpresa(empresaId, empresaCodigo, empresaNombre);
                return;
            }

            ReflectionUtil.InvokeIfExists(moduleForm, "SetEmpresa", empresaId, empresaCodigo, empresaNombre);
        }

        public static void TryRefresh(Form moduleForm)
        {
            if (moduleForm == null) return;

            if (moduleForm is IRefreshableModule r)
            {
                r.Refrescar();
                return;
            }

            ReflectionUtil.InvokeIfExists(moduleForm, "Refrescar");
        }
    }
}
