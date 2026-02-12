using System;

namespace LEGYAS.Modules
{
    /// <summary>
    /// Convención para abrir el panel de Taller desde cualquier menú.
    /// Esto evita duplicar lógica de conexión/empresa en 20 sitios.
    /// </summary>
    public static class TallerModuleEntry
    {
        /// <summary>
        /// Abre el panel principal de Taller (modal).
        /// </summary>
        public static void Open(string connectionString, int empresaId, System.Windows.Forms.IWin32Window owner)
        {
            using (var f = new LEGYAS.UI.Taller.TallerHomeForm(connectionString, empresaId))
            {
                if (owner == null) f.ShowDialog();
                else f.ShowDialog(owner);
            }
        }
    }
}
