using System;
using System.Windows.Forms;

namespace LEGYAS.Security.Licensing
{
    public static class LicenseGate
    {
        public static bool EnsureValidOrExit(IWin32Window owner)
        {
            // 1) Intento directo
            var check = LicenseService.CheckCurrentLicense();
            if (check.IsValid) return true;

            // 2) UI para instalar/renovar
            try
            {
                using (var f = new LicenseForm(check))
                {
                    var dr = (owner == null) ? f.ShowDialog() : f.ShowDialog(owner);
                    if (dr != DialogResult.OK)
                        return false;
                }
            }
            catch
            {
                MessageBox.Show("No se pudo abrir el gestor de licencia.\n\n" + check.Reason,
                    "Licencia requerida", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            // 3) Re-check
            check = LicenseService.CheckCurrentLicense();
            if (check.IsValid) return true;

            MessageBox.Show(check.Reason ?? "Licencia inválida.",
                "Licencia requerida", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
    }
}
