using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace LEGYAS.Security.Licensing
{
    public static class LicenseNotice
    {
        // Ajusta el umbral cuando quieres avisar
        public static int WarnDays = 7;

        // Mostrar como MessageBox 1 vez al día
        public static void TryShowDailyWarning(System.Windows.Forms.IWin32Window owner)
        {
            LicenseStorage.EnsureDir();

            // Si hoy ya se avisó, salir
            if (AlreadyShownToday())
                return;

            // Chequear licencia
            var check = LicenseService.CheckCurrentLicense();

            // Si no es válida, el gate ya bloquea y muestra UI -> no repetimos aquí.
            if (!check.IsValid)
                return;

            // Días restantes (puede ser 0 si ya expiró pero está en gracia)
            int daysLeft = check.DaysLeft;

            // Si queda mucho, no avisamos
            if (daysLeft > WarnDays)
                return;

            // Mensaje
            string msg;
            string title = "Aviso de licencia";

            if (daysLeft <= 0)
            {
                // En gracia o justo caducada
                // Importante: CheckCurrentLicense da válido hasta Expires+Grace
                // así que aquí es "caducada pero aún deja entrar".
                msg =
                    "Tu licencia ha caducado o está a punto de hacerlo.\n\n" +
                    "Ahora mismo estás en periodo de gracia.\n" +
                    "Renueva la licencia para evitar el bloqueo.\n\n" +
                    "Días restantes (aprox.): " + daysLeft;
            }
            else
            {
                msg =
                    "Tu licencia caduca pronto.\n\n" +
                    "Días restantes: " + daysLeft + "\n\n" +
                    "Te recomendamos renovar la licencia cuanto antes para evitar interrupciones.";
            }

            // Guardar “ya avisado hoy” ANTES de mostrar (para evitar bucles si hay errores)
            MarkShownToday();

            try
            {
                System.Windows.Forms.MessageBox.Show(
                    owner,
                    msg,
                    title,
                    System.Windows.Forms.MessageBoxButtons.OK,
                    System.Windows.Forms.MessageBoxIcon.Warning);
            }
            catch { }
        }

        // (Opcional) Marca en el título del MainForm: " - Licencia: X días"
        public static string BuildTitleSuffix()
        {
            try
            {
                var check = LicenseService.CheckCurrentLicense();
                if (!check.IsValid) return "";
                if (check.DaysLeft > WarnDays) return "";
                return "  |  Licencia: " + check.DaysLeft + " días";
            }
            catch { return ""; }
        }

        private static string NoticePath
        {
            get { return Path.Combine(LicenseStorage.RootDir, "last_notice_utc.txt"); }
        }

        private static bool AlreadyShownToday()
        {
            try
            {
                if (!File.Exists(NoticePath)) return false;

                var s = File.ReadAllText(NoticePath, Encoding.UTF8).Trim();
                if (string.IsNullOrWhiteSpace(s)) return false;

                DateTime dt;
                if (!DateTime.TryParseExact(
                        s, "O", CultureInfo.InvariantCulture,
                        DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out dt))
                    return false;

                var now = DateTime.UtcNow.Date;
                return dt.Date == now;
            }
            catch { return false; }
        }

        private static void MarkShownToday()
        {
            try
            {
                var now = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
                File.WriteAllText(NoticePath, now, Encoding.UTF8);
            }
            catch { }
        }
    }
}
