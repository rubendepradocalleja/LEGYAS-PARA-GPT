using System;
using System.Data;
using System.Data.OleDb;
using System.Text;

namespace LEGYAS.Repository
{
    /// <summary>
    /// Consultas genéricas (TOP + búsqueda LIKE) para formularios de selección.
    /// Compatible C# 7.3.
    /// </summary>
    public sealed class LookupRepository
    {
        private readonly string _cs;

        public LookupRepository(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentException("connectionString vacío", "connectionString");

            _cs = connectionString;
        }

        public DataTable Top(string table, int top, string orderBy)
        {
            if (string.IsNullOrWhiteSpace(table))
                throw new ArgumentException("table vacío", "table");

            if (top <= 0) top = 200;

            var sql = new StringBuilder();
            sql.Append("SELECT TOP ").Append(top).Append(" * FROM [").Append(table).Append("]");

            if (!string.IsNullOrWhiteSpace(orderBy))
                sql.Append(" ORDER BY [").Append(orderBy).Append("] DESC");

            return Fill(sql.ToString(), null);
        }

        public DataTable Search(string table, int top, string orderBy, string searchText, params string[] columns)
        {
            if (string.IsNullOrWhiteSpace(table))
                throw new ArgumentException("table vacío", "table");

            if (top <= 0) top = 200;

            if (columns == null || columns.Length == 0)
                throw new ArgumentException("columns vacío", "columns");

            var q = (searchText ?? "").Trim();
            if (q.Length == 0)
                return Top(table, top, orderBy);

            var sql = new StringBuilder();
            sql.Append("SELECT TOP ").Append(top).Append(" * FROM [").Append(table).Append("] WHERE ");

            for (int i = 0; i < columns.Length; i++)
            {
                if (i > 0) sql.Append(" OR ");
                sql.Append("([").Append(columns[i]).Append("] LIKE ?)");
            }

            if (!string.IsNullOrWhiteSpace(orderBy))
                sql.Append(" ORDER BY [").Append(orderBy).Append("] DESC");

            using (var cn = new OleDbConnection(_cs))
            using (var cmd = new OleDbCommand(sql.ToString(), cn))
            {
                var like = "%" + q + "%";
                for (int i = 0; i < columns.Length; i++)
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
