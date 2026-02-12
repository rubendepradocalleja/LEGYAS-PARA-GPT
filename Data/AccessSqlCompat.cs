// File: Data/AccessSqlCompat.cs
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Linq;
using System.Text.RegularExpressions;

namespace LEGYAS.Data
{
    /// <summary>
    /// Compatibilidad SQL Access (Jet/ACE).
    /// Normaliza funciones típicas legacy para evitar fallos (UCASE/NZ) y resuelve nombres de tablas
    /// cuando el esquema difiere (ej. FAC_Facturas).
    /// Compatible con C# 7.3.
    /// </summary>
    internal static class AccessSqlCompat
    {
        private static readonly Regex RxUCase = new Regex(@"\bUCASE\s*\(", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex RxNz = new Regex(@"\bNZ\s*\(", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex RxFacFacturas = new Regex(@"\bFAC_Facturas\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        /// <summary>
        /// Normaliza SQL legacy para Access.
        /// schemaConn puede ser null; si es null no se hará resolución de tablas.
        /// </summary>
        public static string Normalize(string sql, OleDbConnection schemaConn)
        {
            if (string.IsNullOrWhiteSpace(sql)) return sql;

            var s = sql;

            // UCASE() -> UCase()
            s = RxUCase.Replace(s, "UCase(");

            // Nz(expr, def) -> IIf(IsNull(expr), def, expr)
            s = RewriteNz(s);

            // Resolver FAC_Facturas si no existe
            if (schemaConn != null && RxFacFacturas.IsMatch(s))
            {
                var replacement = ResolveFacturaTableName(schemaConn) ?? "FAC_Facturas";
                if (!replacement.Equals("FAC_Facturas", StringComparison.OrdinalIgnoreCase))
                    s = RxFacFacturas.Replace(s, replacement);
            }

            return s;
        }

        private static string RewriteNz(string sql)
        {
            while (true)
            {
                var idx = IndexOfNz(sql);
                if (idx < 0) break;

                var parsed = ParseNzCall(sql, idx);
                var replacement = string.Format("IIf(IsNull({0}), {1}, {0})", parsed.expr, parsed.def);

                sql = sql.Substring(0, parsed.callStart) + replacement + sql.Substring(parsed.callEnd + 1);
            }
            return sql;
        }

        private static int IndexOfNz(string s)
        {
            var m = RxNz.Match(s);
            return m.Success ? m.Index : -1;
        }

        private struct NzParse
        {
            public int callStart;
            public int callEnd;
            public string expr;
            public string def;
        }

        private static NzParse ParseNzCall(string sql, int nzIndex)
        {
            var callStart = nzIndex;
            var openParen = sql.IndexOf('(', nzIndex);
            if (openParen < 0) throw new FormatException("Nz sin '('");

            int depth = 0;
            int i = openParen;
            int commaAt = -1;

            for (; i < sql.Length; i++)
            {
                var ch = sql[i];
                if (ch == '(') depth++;
                else if (ch == ')')
                {
                    depth--;
                    if (depth == 0) break;
                }
                else if (ch == ',' && depth == 1 && commaAt < 0)
                {
                    commaAt = i;
                }
            }

            if (i >= sql.Length) throw new FormatException("Nz sin ')' de cierre");
            if (commaAt < 0) throw new FormatException("Nz sin ',' (se esperaba Nz(expr, default))");

            var expr = sql.Substring(openParen + 1, commaAt - (openParen + 1)).Trim();
            var def = sql.Substring(commaAt + 1, i - (commaAt + 1)).Trim();

            return new NzParse
            {
                callStart = callStart,
                callEnd = i,
                expr = expr,
                def = def
            };
        }

        private static string ResolveFacturaTableName(OleDbConnection conn)
        {
            try
            {
                var schema = conn.GetSchema("Tables");
                var names = new List<string>();

                foreach (DataRow row in schema.Rows)
                {
                    var type = row["TABLE_TYPE"] == null ? null : row["TABLE_TYPE"].ToString();
                    if (!string.Equals(type, "TABLE", StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(type, "VIEW", StringComparison.OrdinalIgnoreCase))
                        continue;

                    var name = row["TABLE_NAME"] == null ? null : row["TABLE_NAME"].ToString();
                    if (string.IsNullOrWhiteSpace(name)) continue;
                    names.Add(name);
                }

                if (names.Any(n => n.Equals("FAC_Facturas", StringComparison.OrdinalIgnoreCase)))
                    return "FAC_Facturas";

                var fac = names
                    .Where(n => n.StartsWith("FAC_", StringComparison.OrdinalIgnoreCase) &&
                                n.IndexOf("factur", StringComparison.OrdinalIgnoreCase) >= 0)
                    .OrderBy(n => n.Length)
                    .FirstOrDefault();

                if (!string.IsNullOrWhiteSpace(fac)) return fac;

                var any = names
                    .Where(n => n.IndexOf("factur", StringComparison.OrdinalIgnoreCase) >= 0)
                    .OrderBy(n => n.Length)
                    .FirstOrDefault();

                return string.IsNullOrWhiteSpace(any) ? null : any;
            }
            catch
            {
                return null;
            }
        }
    }
}
