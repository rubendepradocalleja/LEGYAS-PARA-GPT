using System.Windows.Forms;
using LEGYAS.Security;

namespace LEGYAS
{
    public partial class MainForm
    {
        /// <summary>
        /// Aplica permisos a la navegación lateral (pnlNav) y al host actual.
        /// </summary>
        private void ApplyPermissionsToUi()
        {
            if (pnlNav != null)
                UiPermissionApplier.Apply(pnlNav);

            if (pnlHost != null)
                UiPermissionApplier.Apply(pnlHost);
        }
    }
}
