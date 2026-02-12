// NUEVO: Facturacion/FiscalRetryPolicy.cs
using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace LEGYAS.Facturacion
{
    /// <summary>
    /// Política única de reintentos (NO duplicar).
    /// - Exponencial: baseSeconds * 2^(intentos-1), con tope.
    /// - Clasifica errores HTTP típicos como reintentables.
    /// </summary>
    public static class FiscalRetryPolicy
    {
        // Ajustables si quisieras (sin romper circuito)
        public const int DefaultMaxIntentos = 5;
        public const int DefaultBaseSeconds = 120;
        public const int MaxBackoffSeconds = 6 * 60 * 60; // 6h

        public static DateTime ComputeNextAt(int intentosTrasFallo, int baseSeconds = DefaultBaseSeconds)
        {
            if (intentosTrasFallo < 1) intentosTrasFallo = 1;
            if (baseSeconds < 10) baseSeconds = 10;

            // base * 2^(n-1)
            double factor = Math.Pow(2, Math.Max(0, intentosTrasFallo - 1));
            int seconds = (int)Math.Min(MaxBackoffSeconds, baseSeconds * factor);

            // Pequeño jitter determinista (evita estampidas)
            seconds += (int)(DateTime.Now.Ticks % 17);

            return DateTime.Now.AddSeconds(seconds);
        }

        public static bool IsRetryable(Exception ex, out int httpCode)
        {
            httpCode = 0;
            if (ex == null) return false;

            string msg = ex.Message ?? "";

            // FiscalHttp lanza InvalidOperationException("HTTP ERROR {code}. {body}")
            var m = Regex.Match(msg, @"HTTP\s+ERROR\s+(\d+)", RegexOptions.IgnoreCase);
            if (m.Success)
            {
                int.TryParse(m.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out httpCode);

                // No reintentar errores definitivos
                if (httpCode == 400 || httpCode == 401 || httpCode == 403 || httpCode == 404)
                    return false;

                // Sí reintentar: rate-limit y 5xx
                if (httpCode == 408 || httpCode == 409 || httpCode == 425 || httpCode == 429)
                    return true;

                if (httpCode >= 500 && httpCode <= 599)
                    return true;

                // Otros 4xx -> normalmente NO
                if (httpCode >= 400 && httpCode <= 499)
                    return false;
            }

            // Timeouts típicos
            if (msg.IndexOf("timeout", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;

            // Problemas de TLS / conexión
            if (msg.IndexOf("connection", StringComparison.OrdinalIgnoreCase) >= 0 ||
                msg.IndexOf("ssl", StringComparison.OrdinalIgnoreCase) >= 0 ||
                msg.IndexOf("tls", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;

            return false;
        }
    }
}
