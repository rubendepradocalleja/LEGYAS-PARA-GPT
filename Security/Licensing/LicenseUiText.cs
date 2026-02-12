using System;
using System.Globalization;

namespace LEGYAS.Security.Licensing
{
    public static class LicenseUiText
    {
        public static bool TryGetExpiresUtc(LicensePayload p, out DateTime expiresUtc)
        {
            expiresUtc = DateTime.MinValue;
            if (p == null || string.IsNullOrWhiteSpace(p.ExpiresUtc)) return false;

            return DateTime.TryParseExact(
                p.ExpiresUtc.Trim(),
                "O",
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out expiresUtc);
        }

        public static string BuildStatusText(LicenseCheckResult check)
        {
            if (check == null) return "Licencia: (sin datos)";

            if (!check.IsValid)
                return "Licencia: NO VÁLIDA";

            var p = check.Payload;

            DateTime expUtc;
            if (TryGetExpiresUtc(p, out expUtc))
            {
                var expLocal = expUtc.ToLocalTime();
                return "Licencia: " + check.DaysLeft + " días | Caduca: " + expLocal.ToString("dd/MM/yyyy HH:mm");
            }

            return "Licencia: " + check.DaysLeft + " días";
        }

        public static string BuildMenuInfo(LicenseCheckResult check)
        {
            if (check == null) return "Licencia: (sin datos)";

            if (!check.IsValid)
                return "Licencia: NO VÁLIDA";

            string customer = (check.Payload?.CustomerId ?? "").Trim();
            if (string.IsNullOrWhiteSpace(customer)) customer = "(sin CustomerId)";

            DateTime expUtc;
            if (TryGetExpiresUtc(check.Payload, out expUtc))
            {
                var expLocal = expUtc.ToLocalTime();
                return "Licencia (" + customer + ") - " + check.DaysLeft + " días - Caduca " + expLocal.ToString("dd/MM/yyyy");
            }

            return "Licencia (" + customer + ") - " + check.DaysLeft + " días";
        }
    }
}
