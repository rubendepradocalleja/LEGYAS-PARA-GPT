using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Linq;

namespace LEGYAS.Data
{
    /// <summary>
    /// Detecta las columnas de Clave Primaria (PK) reales en una tabla Access.
    /// Estrategia:
    /// 1) OleDbSchemaGuid.Primary_Keys (lo ideal)
    /// 2) Fallback por índices vía GetSchema("Indexes") + GetSchema("IndexColumns") cuando el proveedor no expone Primary_Keys
    /// Devuelve lista vacía si no hay PK.
    /// Compatible con C# 7.3.
    /// </summary>
    public static class PrimaryKeyDetector
    {
        public static List<string> GetPrimaryKeyColumns(AccessDb db, string tableName)
        {
            if (db == null) throw new ArgumentNullException("db");
            using (var cn = db.Open())
            {
                cn.Open();
                return GetPrimaryKeyColumns(cn, tableName);
            }
        }

        public static List<string> GetPrimaryKeyColumns(OleDbConnection openConnection, string tableName)
        {
            if (openConnection == null) throw new ArgumentNullException("openConnection");
            if (openConnection.State != ConnectionState.Open)
                throw new ArgumentException("La conexión debe estar ABIERTA.", "openConnection");
            if (string.IsNullOrWhiteSpace(tableName))
                throw new ArgumentException("tableName vacío", "tableName");

            // 1) Primary_Keys (preferido)
            var cols = TryGetPkFromPrimaryKeys(openConnection, tableName);
            if (cols.Count > 0)
                return cols;

            // 2) Fallback por índices (cuando Primary_Keys no está disponible)
            cols = TryGetPkFromIndexes(openConnection, tableName);
            return cols;
        }

        private static List<string> TryGetPkFromPrimaryKeys(OleDbConnection cn, string tableName)
        {
            DataTable pk = null;
            try
            {
                pk = cn.GetOleDbSchemaTable(
                    OleDbSchemaGuid.Primary_Keys,
                    new object[] { null, null, tableName }
                );
            }
            catch
            {
                return new List<string>();
            }

            if (pk == null || pk.Rows.Count == 0)
                return new List<string>();

            var rows = pk.Rows.Cast<DataRow>();

            if (pk.Columns.Contains("KEY_SEQ"))
                rows = rows.OrderBy(r => Convert.ToInt32(r["KEY_SEQ"]));

            var cols = new List<string>();
            foreach (var r in rows)
            {
                var c = Convert.ToString(r["COLUMN_NAME"]);
                if (!string.IsNullOrWhiteSpace(c) && !cols.Contains(c, StringComparer.OrdinalIgnoreCase))
                    cols.Add(c);
            }

            return cols;
        }

        private static List<string> TryGetPkFromIndexes(OleDbConnection cn, string tableName)
        {
            DataTable idx = null;
            try
            {
                // GetSchema es más portable que OleDbSchemaGuid para algunos rowsets
                // Restrictions típicas: {catalog, schema, table, index}
                idx = cn.GetSchema("Indexes", new string[] { null, null, tableName, null });
            }
            catch
            {
                return new List<string>();
            }

            if (idx == null || idx.Rows.Count == 0)
                return new List<string>();

            // Detectar índice marcado como PK.
            var pkIndexNames = idx.Rows.Cast<DataRow>()
                .Where(r =>
                {
                    // Columnas booleanas típicas: PRIMARY_KEY / PRIMARY
                    if (idx.Columns.Contains("PRIMARY_KEY") && ToBool(r["PRIMARY_KEY"])) return true;
                    if (idx.Columns.Contains("PRIMARY") && ToBool(r["PRIMARY"])) return true;

                    // Heurística: nombre de índice "Primary"
                    if (idx.Columns.Contains("INDEX_NAME"))
                    {
                        var n = Convert.ToString(r["INDEX_NAME"]) ?? "";
                        if (n.IndexOf("primary", StringComparison.OrdinalIgnoreCase) >= 0)
                            return true;
                    }

                    return false;
                })
                .Select(r => Convert.ToString(r["INDEX_NAME"]))
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (pkIndexNames.Count == 0)
                return new List<string>();

            var indexName = pkIndexNames[0];

            DataTable idxCols = null;
            try
            {
                // Restrictions típicas: {catalog, schema, table, index, column}
                idxCols = cn.GetSchema("IndexColumns", new string[] { null, null, tableName, indexName, null });
            }
            catch
            {
                return new List<string>();
            }

            if (idxCols == null || idxCols.Rows.Count == 0)
                return new List<string>();

            var rows = idxCols.Rows.Cast<DataRow>();

            // Orden preferido por ordinal/posición si existe
            if (idxCols.Columns.Contains("ORDINAL_POSITION"))
                rows = rows.OrderBy(r => Convert.ToInt32(r["ORDINAL_POSITION"]));
            else if (idxCols.Columns.Contains("COLUMN_NAME"))
                rows = rows.OrderBy(r => Convert.ToString(r["COLUMN_NAME"]));

            var cols = new List<string>();
            foreach (var r in rows)
            {
                var c = Convert.ToString(r["COLUMN_NAME"]);
                if (!string.IsNullOrWhiteSpace(c) && !cols.Contains(c, StringComparer.OrdinalIgnoreCase))
                    cols.Add(c);
            }

            return cols;
        }

        private static bool ToBool(object v)
        {
            if (v == null || v == DBNull.Value) return false;
            try
            {
                if (v is bool) return (bool)v;
                if (v is int) return (int)v != 0;
                if (v is short) return (short)v != 0;

                var s = Convert.ToString(v);
                if (string.IsNullOrWhiteSpace(s)) return false;

                if (string.Equals(s, "true", StringComparison.OrdinalIgnoreCase)) return true;
                if (string.Equals(s, "yes", StringComparison.OrdinalIgnoreCase)) return true;
                if (string.Equals(s, "1", StringComparison.OrdinalIgnoreCase)) return true;

                return false;
            }
            catch
            {
                return false;
            }
        }
    }
}
