using System;
using System.Data;
using System.Data.OleDb;

namespace LEGYAS.Clientes
{
    /// <summary>
    /// Lógica de cuentas de clientes (430xxxxxx).
    /// Esto es un servicio auxiliar.
    /// - Calcula la siguiente cuenta libre por empresa.
    /// - No toca ningún dato: solo sugiere.
    /// </summary>
    public static class CuentaClientesService
    {
        // Formato objetivo: 430 + 6 dígitos (total 9).
        public const string Prefijo = "430";
        public const int LongitudTotal = 9;

        public static string GetSiguienteCuenta430(int empresaId)
        {
            // Asegura que exista CUENTA_430 (migración suave)
            DbHelper.EnsureTablaClientes();

            DataTable dt = DbHelper.ExecuteQuery(
                "SAMOA.MDB",
                "SELECT CUENTA_430 FROM CLIENTES WHERE EMPRESA_ID = ?",
                new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId }
            );

            int max = 0;
            foreach (DataRow r in dt.Rows)
            {
                if (r[0] == DBNull.Value) continue;
                string s = (r[0] ?? "").ToString().Trim();
                if (string.IsNullOrWhiteSpace(s)) continue;

                // Solo 430...
                if (!s.StartsWith(Prefijo, StringComparison.Ordinal)) continue;

                // Solo numérico
                int n;
                if (!int.TryParse(s, out n)) continue;

                if (n > max) max = n;
            }

            // Base por defecto: 430000001
            int baseNum = int.Parse(Prefijo + new string('0', LongitudTotal - Prefijo.Length - 1) + "1"); // 430000001

            int next = (max <= 0) ? baseNum : (max + 1);
            if (next < baseNum) next = baseNum;

            return next.ToString().PadLeft(LongitudTotal, '0');
        }

        public static bool ValidarCuenta430(string cuenta, out string error)
        {
            error = "";
            string s = (cuenta ?? "").Trim();

            if (string.IsNullOrWhiteSpace(s))
            {
                error = "La cuenta 430 es obligatoria.";
                return false;
            }

            if (s.Length != LongitudTotal)
            {
                error = $"La cuenta debe tener {LongitudTotal} dígitos (ej: 430000001).";
                return false;
            }

            if (!s.StartsWith(Prefijo, StringComparison.Ordinal))
            {
                error = "La cuenta debe empezar por 430.";
                return false;
            }

            int n;
            if (!int.TryParse(s, out n))
            {
                error = "La cuenta debe ser numérica (solo dígitos).";
                return false;
            }

            return true;
        }
    }
}
