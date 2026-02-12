using System;
using System.Security.Cryptography;
using System.Text;

namespace LEGYAS.Security
{
    public static class SecurityHelper
    {
        private const int SaltSize = 16;      // 128 bits
        private const int HashSize = 32;      // 256 bits
        private const int Iterations = 10000; // PBKDF2 iterations

        public static void CreatePasswordHash(string password, out string hashBase64, out string saltBase64)
        {
            if (string.IsNullOrEmpty(password))
                throw new ArgumentException("La contraseña no puede estar vacía");

            byte[] salt;
            byte[] hash;

            using (var rng = new RNGCryptoServiceProvider())
            {
                salt = new byte[SaltSize];
                rng.GetBytes(salt);
            }

            using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, Iterations))
            {
                hash = pbkdf2.GetBytes(HashSize);
            }

            hashBase64 = Convert.ToBase64String(hash);
            saltBase64 = Convert.ToBase64String(salt);
        }

        public static bool VerifyPassword(string password, string hashBase64, string saltBase64)
        {
            if (string.IsNullOrEmpty(password))
                return false;

            byte[] salt;
            byte[] expectedHash;

            try
            {
                salt = Convert.FromBase64String(saltBase64);
                expectedHash = Convert.FromBase64String(hashBase64);
            }
            catch
            {
                return false;
            }

            byte[] actualHash;

            using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, Iterations))
            {
                actualHash = pbkdf2.GetBytes(expectedHash.Length);
            }

            return SlowEquals(actualHash, expectedHash);
        }

        // Comparación en tiempo constante (compatible con .NET Framework)
        private static bool SlowEquals(byte[] a, byte[] b)
        {
            uint diff = (uint)a.Length ^ (uint)b.Length;

            for (int i = 0; i < a.Length && i < b.Length; i++)
            {
                diff |= (uint)(a[i] ^ b[i]);
            }

            return diff == 0;
        }
    }
}
