using System;
using System.Windows.Forms;

namespace LEGYAS.Security
{
    /// <summary>
    /// Aplica permisos a controles (por Tag = string permissionCode).
    /// Si el Tag está vacío, no restringe.
    /// </summary>
    public static class UiPermissionApplier
    {
        public static void Apply(Control root)
        {
            if (root == null) return;
            ApplyRecursive(root);
        }

        private static void ApplyRecursive(Control c)
        {
            if (c == null) return;

            var code = c.Tag as string;
            if (!string.IsNullOrWhiteSpace(code))
            {
                c.Enabled = PermissionManager.IsAllowed(code);
                c.Visible = true; // por ahora solo deshabilitamos, no ocultamos
            }

            foreach (Control child in c.Controls)
                ApplyRecursive(child);
        }
    }
}
