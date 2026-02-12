// Archivo: Recambios/RecambiosIntrospection.cs
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using LEGYAS.Data;

namespace LEGYAS.Recambios
{
    // Helpers para descubrir tablas/columnas sin depender de nombres exactos
    public static class RecambiosIntrospection
    {
        public static HashSet<string> GetTableNames(AccessDb db)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                var schema = db.GetSchema("Tables");
                if (schema == null || !schema.Columns.Contains("TABLE_NAME")) return set;

                foreach (DataRow r in schema.Rows)
                {
                    var n = Convert.ToString(r["TABLE_NAME"]) ?? "";
                    if (!string.IsNullOrWhiteSpace(n)) set.Add(n.Trim());
                }
            }
            catch { }
            return set;
        }

        public static bool TableExists(AccessDb db, string table)
        {
            if (string.IsNullOrWhiteSpace(table)) return false;
            try { db.Query($"SELECT * FROM [{table}] WHERE 1=0"); return true; }
            catch { return false; }
        }

        public static string FindFirstExistingTable(AccessDb db, params string[] candidates)
        {
            foreach (var c in candidates ?? new string[0])
                if (!string.IsNullOrWhiteSpace(c) && TableExists(db, c)) return c;
            return null;
        }

        public static string FindColumn(DataTable dt, params string[] candidates)
        {
            if (dt == null) return null;
            if (candidates == null || candidates.Length == 0) return null;

            foreach (var c in candidates)
                if (!string.IsNullOrWhiteSpace(c) && dt.Columns.Contains(c)) return c;

            foreach (DataColumn col in dt.Columns)
                foreach (var c in candidates)
                    if (!string.IsNullOrWhiteSpace(c) && string.Equals(col.ColumnName, c, StringComparison.OrdinalIgnoreCase))
                        return col.ColumnName;

            return null;
        }

        public static string Bracket(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return name ?? "";
            if (name.StartsWith("[") && name.EndsWith("]")) return name;
            return "[" + name.Replace("]", "") + "]";
        }
    }
}
