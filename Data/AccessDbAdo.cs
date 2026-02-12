using System;
using System.Data;
using System.Data.OleDb;
using System.Reflection;

namespace LEGYAS.Data
{
    /// <summary>
    /// Helper ADO para trabajar con AccessDb sin asumir su API interna.
    /// Busca un OleDbConnection en properties/fields y ejecuta ADO estándar.
    /// </summary>
    public static class AccessDbAdo
    {
        public static OleDbConnection GetConnection(object accessDb)
        {
            if (accessDb == null) throw new ArgumentNullException(nameof(accessDb));

            var t = accessDb.GetType();

            // Properties
            foreach (var p in t.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
            {
                if (typeof(OleDbConnection).IsAssignableFrom(p.PropertyType))
                {
                    var v = p.GetValue(accessDb) as OleDbConnection;
                    if (v != null) return v;
                }
            }

            // Fields
            foreach (var f in t.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
            {
                if (typeof(OleDbConnection).IsAssignableFrom(f.FieldType))
                {
                    var v = f.GetValue(accessDb) as OleDbConnection;
                    if (v != null) return v;
                }
            }

            throw new InvalidOperationException("No se encontró OleDbConnection dentro de AccessDb.");
        }

        public static bool TableExists(object accessDb, string tableName)
        {
            if (string.IsNullOrWhiteSpace(tableName)) return false;

            try
            {
                var conn = GetConnection(accessDb);
                var schema = conn.GetOleDbSchemaTable(
                    OleDbSchemaGuid.Tables,
                    new object[] { null, null, tableName, "TABLE" });

                if (schema != null && schema.Rows.Count > 0) return true;

                // A veces Access reporta como "VIEW" o "SYSTEM TABLE"
                schema = conn.GetOleDbSchemaTable(
                    OleDbSchemaGuid.Tables,
                    new object[] { null, null, tableName, null });

                return schema != null && schema.Rows.Count > 0;
            }
            catch
            {
                return false;
            }
        }

        public static bool ColumnExists(object accessDb, string tableName, string columnName)
        {
            if (string.IsNullOrWhiteSpace(tableName) || string.IsNullOrWhiteSpace(columnName)) return false;

            try
            {
                var conn = GetConnection(accessDb);
                var schema = conn.GetOleDbSchemaTable(
                    OleDbSchemaGuid.Columns,
                    new object[] { null, null, tableName, columnName });

                return schema != null && schema.Rows.Count > 0;
            }
            catch
            {
                return false;
            }
        }

        public static DataTable Query(object accessDb, string sql, params OleDbParameter[] ps)
        {
            var conn = GetConnection(accessDb);
            using (var cmd = new OleDbCommand(sql, conn))
            {
                if (ps != null && ps.Length > 0) cmd.Parameters.AddRange(ps);
                using (var da = new OleDbDataAdapter(cmd))
                {
                    var dt = new DataTable();
                    da.Fill(dt);
                    return dt;
                }
            }
        }

        public static object Scalar(object accessDb, string sql, params OleDbParameter[] ps)
        {
            var conn = GetConnection(accessDb);
            using (var cmd = new OleDbCommand(sql, conn))
            {
                if (ps != null && ps.Length > 0) cmd.Parameters.AddRange(ps);
                return cmd.ExecuteScalar();
            }
        }

        public static int NonQuery(object accessDb, string sql, params OleDbParameter[] ps)
        {
            var conn = GetConnection(accessDb);
            using (var cmd = new OleDbCommand(sql, conn))
            {
                if (ps != null && ps.Length > 0) cmd.Parameters.AddRange(ps);
                return cmd.ExecuteNonQuery();
            }
        }

        public static OleDbParameter P(string name, OleDbType type, object value)
        {
            var p = new OleDbParameter(name, type);
            p.Value = value ?? DBNull.Value;
            return p;
        }
    }
}
