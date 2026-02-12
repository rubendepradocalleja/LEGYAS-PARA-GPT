// Archivo: Compat/LegyasNamespaceShim_Core.cs
// SOLUCIÓN: puente SOLO para Core (para no tocar los 70+ forms).
// Importante:
// - NO incluimos ModuleContext porque en el Core real es 'sealed' y no se puede heredar.
// - Este shim permite que todo lo que use "using Legyas.Core;" siga compilando.

using System.Windows.Forms;

namespace Legyas.Core
{
    // Puente de interfaces (heredan de las reales)
    public interface IModuleEmpresaAware : LEGYAS.Core.IModuleEmpresaAware { }
    public interface IRefreshableModule : LEGYAS.Core.IRefreshableModule { }

    // Puente de clase base: los módulos generados heredan de esta
    public class LegyasModuleForm : LEGYAS.Core.LegyasModuleForm
    {
        // hereda todo
    }

    // Puente del host
    public static class ModuleHost
    {
        public static void ShowInHost(Panel hostPanel, Form moduleForm)
            => LEGYAS.Core.ModuleHost.ShowInHost(hostPanel, moduleForm);

        public static void ApplyEmpresa(Form moduleForm, int empresaId, string empresaCodigo, string empresaNombre)
            => LEGYAS.Core.ModuleHost.ApplyEmpresa(moduleForm, empresaId, empresaCodigo, empresaNombre);

        public static void TryRefresh(Form moduleForm)
            => LEGYAS.Core.ModuleHost.TryRefresh(moduleForm);
    }
}
