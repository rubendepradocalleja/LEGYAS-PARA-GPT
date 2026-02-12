using System;

namespace LEGYAS.Recibos
{
    public static class RecibosEstados
    {
        public const string PENDIENTE = "PENDIENTE";
        public const string REMESADO = "REMESADO";   // “ENVIADO”
        public const string COBRADO = "COBRADO";
        public const string IMPAGADO = "IMPAGADO";   // “DEVUELTO”
        public const string ANULADO = "ANULADO";

        public static string Normalize(string estado)
        {
            var s = (estado ?? "").Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(s)) return PENDIENTE;

            if (s.Contains("DEV") || s.Contains("RET") || s.Contains("IMP")) return IMPAGADO;
            if (s.Contains("REM") || s.Contains("ENV")) return REMESADO;
            if (s.Contains("COB") || s.Contains("PAG") || s == "OK") return COBRADO;
            if (s.Contains("ANU")) return ANULADO;

            return s;
        }
    }
}
