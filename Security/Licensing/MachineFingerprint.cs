using System;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;

namespace LEGYAS.Security.Licensing
{
    public static class MachineFingerprint
    {
        // Offline y relativamente estable:
        // HKLM\SOFTWARE\Microsoft\Cryptography\MachineGuid (si existe)
        public static string GetMachineId()
        {
            string seed = null;

            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Cryptography"))
                {
                    seed = k?.GetValue("MachineGuid") as string;
                }
            }
            catch { }

            if (string.IsNullOrWhiteSpace(seed))
                seed = Environment.MachineName + "|" + Environment.UserDomainName;

            return "LEG-" + Sha256Hex(seed).Substring(0, 24).ToUpperInvariant();
        }

        private static string Sha256Hex(string input)
        {
            using (var sha = SHA256.Create())
            {
                var bytes = Encoding.UTF8.GetBytes(input ?? "");
                var hash = sha.ComputeHash(bytes);
                var sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++)
                    sb.Append(hash[i].ToString("x2"));
                return sb.ToString();
            }
        }
    }
}
