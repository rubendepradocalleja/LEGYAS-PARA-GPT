using System;
using System.Security.Cryptography;
using System.Text;

namespace LEGYAS.Services
{
    /// <summary>
    /// Servicio de TicketBAI (base hash) compatible C# 7.3 / .NET Framework.
    /// </summary>
    public static class TicketBaiService
    {
        public static string Sha256Hex(string input)
        {
            if (input == null) input = "";
            using (var sha = SHA256.Create())
            {
                var bytes = Encoding.UTF8.GetBytes(input);
                var hash = sha.ComputeHash(bytes);
                var sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++)
                    sb.Append(hash[i].ToString("x2"));
                return sb.ToString();
            }
        }
    }
}
