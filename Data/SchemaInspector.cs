using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;

namespace LEGYAS.Data
{
    /// <summary>
    /// Inspector de esquema para bases de datos Access (VBSIR / LEGYAS).
    /// Permite descubrir tablas, columnas y claves primarias en runtime.
    /// C# 7.3 compatible.
    /// </summary>
    public sealed class SchemaInspector
    {
        private readonly string _connectionString;

        public SchemaInspector(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentException("ConnectionString vacío", nameof(connectionString));

            _connectionString = connectionString;
        }

        public IList<string> GetUserTables()
        {
            var list = new List<string>();

            using (var cn = new OleDbConnection(_connectionString))
            {
                cn.Open();
                var dt = cn.GetSchema("Tables");

                foreach (DataRow row in dt.Rows)
                {
                    var type = Convert.ToString(row["TABLE_TYPE"]);
                    var name = Convert.ToString(row["TABLE_NAME"]);

                    if (!string.Equals(type, "TABLE", StringComparison.OrdinalIgnoreCase))
                        continue;

                    if (name.StartsWith("MSys", StringComparison.OrdinalIgnoreCase))
                        continue;

                    list.Add(name);
                }
            }

            list.Sort(StringComparer.OrdinalIgnoreCase);
            return list;
        }

        public HashSet<string> GetColumns(string tableName)
        {
            var cols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            using (var cn = new OleDbConnection(_connectionString))
            {
                cn.Open();
                var dt = cn.GetSchema("Columns", new[] { null, null, tableName, null });

                foreach (DataRow row in dt.Rows)
                {
                    var name = Convert.ToString(row["COLUMN_NAME"]);
                    if (!string.IsNullOrWhiteSpace(name))
                        cols.Add(name);
                }
            }

            return cols;
        }

        public string TryGetPrimaryKey(string tableName)
        {
            using (var cn = new OleDbConnection(_connectionString))
            {
                cn.Open();

                try
                {
                    var pk = cn.GetSchema("PrimaryKeys", new[] { null, null, tableName });
                    if (pk.Rows.Count > 0)
                        return Convert.ToString(pk.Rows[0]["COLUMN_NAME"]);
                }
                catch { }

                try
                {
                    var idx = cn.GetSchema("Indexes", new[] { null, null, null, null, tableName });
                    foreach (DataRow row in idx.Rows)
                    {
                        var indexName = Convert.ToString(row["INDEX_NAME"]);
                        bool isPrimary = false;

                        try
                        {
                            if (row.Table.Columns.Contains("PRIMARY"))
                                isPrimary = Convert.ToBoolean(row["PRIMARY"]);
                        }
                        catch { }

                        if (!isPrimary && !string.Equals(indexName, "PrimaryKey", StringComparison.OrdinalIgnoreCase))
                            continue;

                        if (string.IsNullOrWhiteSpace(indexName))
                            continue;

                        var idxCols = cn.GetSchema("IndexColumns", new[] { null, null, indexName, null, tableName });
                        if (idxCols.Rows.Count > 0)
                            return Convert.ToString(idxCols.Rows[0]["COLUMN_NAME"]);
                    }
                }
                catch { }
            }

            return null;
        }

        public bool TableExists(string tableName)
        {
            using (var cn = new OleDbConnection(_connectionString))
            {
                cn.Open();
                var dt = cn.GetSchema("Tables", new[] { null, null, tableName, "TABLE" });
                return dt.Rows.Count > 0;
            }
        }
    }
}
