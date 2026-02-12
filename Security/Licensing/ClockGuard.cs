using System;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace LEGYAS.Security.Licensing
{
    public static class ClockGuard
    {
        // Tolerancia para evitar falsos positivos por reloj mal puesto
        private static readonly TimeSpan RollbackTolerance = TimeSpan.FromHours(6);

        // Gracia extra (por si el cliente renueva y no lo mete al segundo)
        public static readonly TimeSpan GracePeriod = TimeSpan.FromDays(3);

        public static DateTime? LoadLastSeenUtc()
        {
            try
            {
                if (!File.Exists(LicenseStorage.ClockPath)) return null;

                var b64 = File.ReadAllText(LicenseStorage.ClockPath, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(b64)) return null;

                var protectedBytes = Convert.FromBase64String(b64.Trim());
                var bytes = ProtectedData.Unprotect(protectedBytes, null, DataProtectionScope.LocalMachine);
                var s = Encoding.UTF8.GetString(bytes);

                DateTime dt;
                if (DateTime.TryParseExact(s, "O", CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out dt))
                    return dt;

                return null;
            }
            catch { return null; }
        }

        public static void SaveLastSeenUtc(DateTime utc)
        {
            try
            {
                LicenseStorage.EnsureDir();
                var s = utc.ToString("O", CultureInfo.InvariantCulture);
                var bytes = Encoding.UTF8.GetBytes(s);
                var protectedBytes = ProtectedData.Protect(bytes, null, DataProtectionScope.LocalMachine);
                File.WriteAllText(LicenseStorage.ClockPath, Convert.ToBase64String(protectedBytes), Encoding.UTF8);
            }
            catch { }
        }

        public static bool IsClockRollbackSuspicious(DateTime nowUtc, DateTime? lastSeenUtc)
        {
            if (!lastSeenUtc.HasValue) return false;
            // Si el reloj "vuelve atrás" más de la tolerancia, es sospechoso
            return nowUtc < (lastSeenUtc.Value - RollbackTolerance);
        }
    }
}
