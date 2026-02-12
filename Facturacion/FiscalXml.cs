using System;
using System.Globalization;
using System.Security;

namespace LEGYAS.Facturacion
{
    /// <summary>
    /// Helpers XML mínimos para builders fiscales (SII / TicketBAI).
    /// </summary>
    public static class FiscalXml
    {
        public static string E(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return SecurityElement.Escape(s) ?? "";
        }

        public static string Dec(decimal v)
        {
            // Formato estable (invariant). Ajusta si algún esquema exige más decimales.
            return v.ToString("0.00", CultureInfo.InvariantCulture);
        }

        public static string DecN(decimal v)
        {
            // Sin forzar 2 decimales, pero invariant.
            return v.ToString(CultureInfo.InvariantCulture);
        }
    }
}
