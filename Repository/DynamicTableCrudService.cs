using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Linq;
using System.Text;
using LEGYAS.Data;

namespace LEGYAS.Repository
{
    /// <summary> o resumen
    /// CRUD dinámico para cualquier tabla Access (OleDb) detectando PK y Autonumber.
    /// - LoadTop / SearchTop (LIKE en columnas)
    /// - GetById
    /// - Insert (omitiendo PK si es autonum)
    /// - Update
    /// - Delete
    /// Compatible C# 7.3.
    /// </summary>
    public sealed class DynamicTableCrudService
    {
        private readonly string _cs;
        private readonly SchemaInspector _schema;

        public DynamicTableCrudService(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentException("connectionString vacío", nameof(connectionString));

            _cs = connectionString;
            _schema = new SchemaInspector(_cs);
        }

        public DataTable LoadTop(string table, int top, string orderBy)
        {
            if (top <= 0) top = 300;
            var sql = new StringBuilder();
            sql.Append("SELECT TOP ").Append(top).Append(" * FROM [").Append(table).Append("]");

            if (!string.IsNullOrWhiteSpace(orderBy))
                sql.Append(" ORDER BY [").Append(orderBy).Append("] DESC");

            return Fill(sql.ToString(), null);
        }

        public DataTable SearchTop(string table, int top, string orderBy, string searchText, params string[] likeColumns)
        {
            if (top <= 0) top = 300;
            var q = (searchText ?? "").Trim();
            if (q.Length == 0) return LoadTop(table, top, orderBy);

            if (likeColumns == null || likeColumns.Length == 0)
                likeColumns = new[] { _schema.TryGetPrimaryKey(table) ?? "ID" };

            var sql = new StringBuilder();
            sql.Append("SELECT TOP ").Append(top).Append(" * FROM [").Append(table).Append("] WHERE ");

            for (int i = 0; i < likeColumns.Length; i++)
            {
                if (i > 0) sql.Append(" OR ");
                sql.Append("([").Append(likeColumns[i]).Append("] LIKE ?)");
            }

            if (!string.IsNullOrWhiteSpace(orderBy))
                sql.Append(" ORDER BY [").Append(orderBy).Append("] DESC");

            using (var cn = new OleDbConnection(_cs))
            using (var cmd = new OleDbCommand(sql.ToString(), cn))
            {
                var like = "%" + q + "%";
                for (int i = 0; i < likeColumns.Length; i++)
                    cmd.Parameters.AddWithValue("?", like);

                cn.Open();
                using (var da = new OleDbDataAdapter(cmd))
                {
                    var dt = new DataTable();
                    da.Fill(dt);
                    return dt;
                }
            }
        }

        public DataRow GetById(string table, string pkColumn, object id)
        {
            if (string.IsNullOrWhiteSpace(pkColumn))
                throw new ArgumentException("pkColumn vacío", nameof(pkColumn));

            using (var cn = new OleDbConnection(_cs))
            using (var cmd = new OleDbCommand("SELECT * FROM [" + table + "] WHERE [" + pkColumn + "]=?", cn))
            {
                cmd.Parameters.AddWithValue("?", id ?? DBNull.Value);
                cn.Open();
                using (var da = new OleDbDataAdapter(cmd))
                {
                    var dt = new DataTable();
                    da.Fill(dt);
                    return dt.Rows.Count > 0 ? dt.Rows[0] : null;
                }
            }
        }

        public int Insert(string table, string pkColumn, Dictionary<string, object> values)
        {
            if (values == null) values = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

            bool pkAuto = IsAutoNumber(table, pkColumn);

            var cols = values.Keys
                .Where(k => !string.IsNullOrWhiteSpace(k))
                .Where(k => !(pkAuto && string.Equals(k, pkColumn, StringComparison.OrdinalIgnoreCase)))
                .ToList();

            if (cols.Count == 0)
                throw new InvalidOperationException("No hay columnas para insertar.");

            var sql = new StringBuilder();
            sql.Append("INSERT INTO [").Append(table).Append("] (");
            for (int i = 0; i < cols.Count; i++)
            {
                if (i > 0) sql.Append(",");
                sql.Append("[").Append(cols[i]).Append("]");
            }
            sql.Append(") VALUES (");
            for (int i = 0; i < cols.Count; i++)
            {
                if (i > 0) sql.Append(",");
                sql.Append("?");
            }
            sql.Append(")");

            using (var cn = new OleDbConnection(_cs))
            using (var cmd = new OleDbCommand(sql.ToString(), cn))
            {
                foreach (var c in cols)
                    cmd.Parameters.AddWithValue("?", values.ContainsKey(c) ? (values[c] ?? DBNull.Value) : DBNull.Value);

                cn.Open();
                return cmd.ExecuteNonQuery();
            }
        }

        public int Update(string table, string pkColumn, object pkValue, Dictionary<string, object> values)
        {
            if (string.IsNullOrWhiteSpace(pkColumn))
                throw new ArgumentException("pkColumn vacío", nameof(pkColumn));

            if (values == null) values = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

            var cols = values.Keys
                .Where(k => !string.IsNullOrWhiteSpace(k))
                .Where(k => !string.Equals(k, pkColumn, StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (cols.Count == 0)
                throw new InvalidOperationException("No hay columnas para actualizar.");

            var sql = new StringBuilder();
            sql.Append("UPDATE [").Append(table).Append("] SET ");
            for (int i = 0; i < cols.Count; i++)
            {
                if (i > 0) sql.Append(",");
                sql.Append("[").Append(cols[i]).Append("]=?");
            }
            sql.Append(" WHERE [").Append(pkColumn).Append("]=?");

            using (var cn = new OleDbConnection(_cs))
            using (var cmd = new OleDbCommand(sql.ToString(), cn))
            {
                foreach (var c in cols)
                    cmd.Parameters.AddWithValue("?", values.ContainsKey(c) ? (values[c] ?? DBNull.Value) : DBNull.Value);

                cmd.Parameters.AddWithValue("?", pkValue ?? DBNull.Value);

                cn.Open();
                return cmd.ExecuteNonQuery();
            }
        }

        public int Delete(string table, string pkColumn, object pkValue)
        {
            if (string.IsNullOrWhiteSpace(pkColumn))
                throw new ArgumentException("pkColumn vacío", nameof(pkColumn));

            using (var cn = new OleDbConnection(_cs))
            using (var cmd = new OleDbCommand("DELETE FROM [" + table + "] WHERE [" + pkColumn + "]=?", cn))
            {
                cmd.Parameters.AddWithValue("?", pkValue ?? DBNull.Value);
                cn.Open();
                return cmd.ExecuteNonQuery();
            }
        }

        public bool IsAutoNumber(string table, string pkColumn)
        {
            if (string.IsNullOrWhiteSpace(table) || string.IsNullOrWhiteSpace(pkColumn))
                return false;

            using (var cn = new OleDbConnection(_cs))
            {
                cn.Open();
                DataTable dt = cn.GetSchema("Columns", new[] { null, null, table, pkColumn });

                if (dt.Rows.Count == 0) return false;

                var row = dt.Rows[0];

                // Access/OleDb suele exponer AUTOINCREMENT o IS_AUTOINCREMENT
                foreach (var key in new[] { "AUTOINCREMENT", "IS_AUTOINCREMENT" })
                {
                    if (dt.Columns.Contains(key))
                    {
                        try
                        {
                            var v = row[key];
                            if (v != null && v != DBNull.Value)
                                return Convert.ToBoolean(v);
                        }
                        catch { }
                    }
                }

                // Fallback: si es COUNTER/INTEGER y el Default indica autoincrement
                if (dt.Columns.Contains("COLUMN_FLAGS"))
                {
                    try
                    {
                        // No fiable en todos los drivers, pero no pasa nada
                        var flags = Convert.ToInt32(row["COLUMN_FLAGS"]);
                        // Bit 0x90?? depende del driver, no lo usamos
                    }
                    catch { }
                }
            }

            return false;
        }

        private DataTable Fill(string sql, Action<OleDbCommand> bind)
        {
            using (var cn = new OleDbConnection(_cs))
            using (var cmd = new OleDbCommand(sql, cn))
            {
                if (bind != null) bind(cmd);

                cn.Open();
                using (var da = new OleDbDataAdapter(cmd))
                {
                    var dt = new DataTable();
                    da.Fill(dt);
                    return dt;
                }
            }
        }
    }
}
