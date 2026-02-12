using System;
using System.Data;
using System.Data.OleDb;

namespace LEGYAS
{
    /// <summary>
    /// Lógica de cuentas de proveedores (400xxxxxx).
    /// - Calcula la siguiente cuenta libre por empresa.
    /// - No toca ningún dato: solo sugiere.
    /// </summary>
    public static class CuentaProveedoresService
    {
        // Formato objetivo: 400 + 6 dígitos (total 9).
        public const string Prefijo = "400";
        public const int LongitudTotal = 9;

        public static string GetSiguienteCuenta400(int empresaId)
        {
            DbHelper.EnsureTablaProveedores();

            // Buscamos la mayor cuenta numérica 400xxxxxx existente.
            const string sql = @"
SELECT TOP 1 CUENTA_400
FROM PROVEEDORES
WHERE EMPRESA_ID = ?
  AND CUENTA_400 IS NOT NULL
  AND CUENTA_400 LIKE '400%'
ORDER BY VAL(CUENTA_400) DESC";

            DataTable dt = DbHelper.ExecuteQuery(
                "SAMOA.MDB",
                sql,
                new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId }
            );

            int siguiente = 1;
            if (dt != null && dt.Rows.Count > 0)
            {
                string cuenta = (dt.Rows[0]["CUENTA_400"] ?? "").ToString().Trim();
                int n;
                if (int.TryParse(cuenta, out n))
                    siguiente = (n - (int)Math.Pow(10, LongitudTotal - Prefijo.Length)) + 1; // no usado, por claridad
            }

            // Alternativa más robusta: iterar y sacar max manual.
            int max = 0;
            const string sqlAll = @"
SELECT CUENTA_400
FROM PROVEEDORES
WHERE EMPRESA_ID = ?
  AND CUENTA_400 IS NOT NULL
  AND CUENTA_400 LIKE '400%'";
            DataTable dtAll = DbHelper.ExecuteQuery(
                "SAMOA.MDB",
                sqlAll,
                new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId }
            );

            if (dtAll != null)
            {
                foreach (DataRow r in dtAll.Rows)
                {
                    string c = (r["CUENTA_400"] ?? "").ToString().Trim();
                    int n;
                    if (int.TryParse(c, out n))
                        if (n > max) max = n;
                }
            }

            if (max <= 0)
            {
                // Primera cuenta por defecto
                return Prefijo + "000001";
            }

            int next = max + 1;
            return next.ToString().PadLeft(LongitudTotal, '0');
        }

        public static bool ValidarCuenta400(string cuenta, out string error)
        {
            error = null;

            string s = (cuenta ?? "").Trim();
            if (s.Length == 0)
            {
                error = "La cuenta 400 es obligatoria.";
                return false;
            }

            if (!s.StartsWith(Prefijo))
            {
                error = "La cuenta debe empezar por 400 (proveedores).";
                return false;
            }

            if (s.Length != LongitudTotal)
            {
                error = $"La cuenta debe tener {LongitudTotal} dígitos (ej: 400000001).";
                return false;
            }

            foreach (char ch in s)
            {
                if (!char.IsDigit(ch))
                {
                    error = "La cuenta debe ser numérica (solo dígitos).";
                    return false;
                }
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
