// Data/DbSchemaReader.cs
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace LEGYAS.Data
{
    public sealed class DbSchemaReader
    {
        private readonly AccessDb _db;

        public DbSchemaReader(AccessDb db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
        }

        // =============================
        // INSTANCIAS
        // =============================
        public List<TableInfo> GetTables()
        {
            using (var cn = _db.Open())
            {
                var dt = cn.GetSchema("Tables");
                return dt.Rows.Cast<DataRow>()
                    .Select(r => new TableInfo
                    {
                        Name = r["TABLE_NAME"]?.ToString() ?? "",
                        Type = r["TABLE_TYPE"]?.ToString() ?? ""
                    })
                    .Where(t => !string.IsNullOrWhiteSpace(t.Name))
                    .OrderBy(t => t.Type)
                    .ThenBy(t => t.Name)
                    .ToList();
            }
        }

        public List<global::ColumnInfo> GetColumns(string tableOrViewName)
        {
            if (string.IsNullOrWhiteSpace(tableOrViewName))
                throw new ArgumentException("Nombre de tabla/vista vacío", nameof(tableOrViewName));

            using (var cn = _db.Open())
            {
                // OJO: restrictions de GetSchema("Columns") son string[]
                var restrictions = new string[] { null, null, tableOrViewName, null };
                var dt = cn.GetSchema("Columns", restrictions);

                return dt.Rows.Cast<DataRow>()
                    .Select(r => new global::ColumnInfo
                    {
                        Name = r["COLUMN_NAME"]?.ToString() ?? "",
                        DataType = r["DATA_TYPE"]?.ToString() ?? "",
                        OrdinalPosition = ToInt(r["ORDINAL_POSITION"]),
                        IsNullable = (r["IS_NULLABLE"]?.ToString() ?? "").Equals("YES", StringComparison.OrdinalIgnoreCase)
                    })
                    .Where(c => !string.IsNullOrWhiteSpace(c.Name))
                    .OrderBy(c => c.OrdinalPosition)
                    .ThenBy(c => c.Name)
                    .ToList();
            }
        }

        public DataTable Preview(string tableOrViewName, int top = 50)
        {
            if (top < 1) top = 1;
            if (top > 500) top = 500;
            return _db.Query($"SELECT TOP {top} * FROM [{tableOrViewName}]");
        }

        // =============================
        // COMPATIBILIDAD (estático)
        // =============================

        // Firma que te está pidiendo TableLauncher (GetTables toma 1 argumento)
        public static List<TableInfo> GetTables(AccessDb db)
            => new DbSchemaReader(db).GetTables();

        // Algunas pantallas antiguas pasan filtro en el propio GetTables
        public static List<TableInfo> GetTables(AccessDb db, string filter)
        {
            filter = (filter ?? "").Trim().ToLowerInvariant();
            var all = new DbSchemaReader(db).GetTables();
            if (string.IsNullOrWhiteSpace(filter)) return all;
            return all.Where(t => (t.Name ?? "").ToLowerInvariant().Contains(filter)
                               || (t.Type ?? "").ToLowerInvariant().Contains(filter))
                      .ToList();
        }

        // Firma que te está pidiendo (Preview toma 3 argumentos)
        public static DataTable Preview(AccessDb db, string tableOrViewName, int top)
            => new DbSchemaReader(db).Preview(tableOrViewName, top);

        private static int ToInt(object o)
        {
            if (o == null || o == DBNull.Value) return 0;
            int.TryParse(Convert.ToString(o), out var v);
            return v;
        }
    }

    public sealed class TableInfo
    {
        public string Name { get; set; } = "";
        public string Type { get; set; } = "";
        public override string ToString() => $"{Type}: {Name}";
    }
}
