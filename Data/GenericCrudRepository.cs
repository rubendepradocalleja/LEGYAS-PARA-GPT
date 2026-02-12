using System;
using System.Collections.Generic;
using System.Data.OleDb;
using System.Linq;

namespace LEGYAS.Data
{
    /// <summary>
    /// CRUD genérico para tablas Access (OleDb).
    /// Compatible con C# 7.3.
    /// </summary>
    public sealed class GenericCrudRepository
    {
        public string ConnectionString { get; private set; }

        public GenericCrudRepository(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentException("connectionString vacío", "connectionString");

            ConnectionString = connectionString;
        }

        public int Insert(string tableName, IDictionary<string, object> values)
        {
            if (string.IsNullOrWhiteSpace(tableName))
                throw new ArgumentException("tableName vacío", "tableName");
            if (values == null || values.Count == 0)
                throw new ArgumentException("values vacío", "values");

            var cols = values.Keys.ToList();

            var sql =
                "INSERT INTO " + Escape(tableName) +
                " (" + string.Join(", ", cols.Select(Escape)) + ") " +
                "VALUES (" + string.Join(", ", cols.Select(c => "?")) + ")";

            using (var cn = new OleDbConnection(ConnectionString))
            using (var cmd = new OleDbCommand(sql, cn))
            {
                foreach (var c in cols)
                    cmd.Parameters.AddWithValue("?", ToDb(values[c]));

                cn.Open();
                return cmd.ExecuteNonQuery();
            }
        }

        public int Update(string tableName, IDictionary<string, object> values, IDictionary<string, object> keys)
        {
            if (string.IsNullOrWhiteSpace(tableName))
                throw new ArgumentException("tableName vacío", "tableName");
            if (values == null || values.Count == 0)
                throw new ArgumentException("values vacío", "values");
            if (keys == null || keys.Count == 0)
                throw new ArgumentException("keys vacío", "keys");

            var setCols = values.Keys.Where(k => !keys.ContainsKey(k)).ToList();
            if (setCols.Count == 0)
                throw new InvalidOperationException("No hay columnas no-clave para actualizar.");

            var sql =
                "UPDATE " + Escape(tableName) + " SET " +
                string.Join(", ", setCols.Select(c => Escape(c) + " = ?")) +
                " WHERE " +
                string.Join(" AND ", keys.Keys.Select(k => Escape(k) + " = ?"));

            using (var cn = new OleDbConnection(ConnectionString))
            using (var cmd = new OleDbCommand(sql, cn))
            {
                foreach (var c in setCols)
                    cmd.Parameters.AddWithValue("?", ToDb(values[c]));

                foreach (var k in keys.Keys)
                    cmd.Parameters.AddWithValue("?", ToDb(keys[k]));

                cn.Open();
                return cmd.ExecuteNonQuery();
            }
        }

        public int Delete(string tableName, IDictionary<string, object> keys)
        {
            if (string.IsNullOrWhiteSpace(tableName))
                throw new ArgumentException("tableName vacío", "tableName");
            if (keys == null || keys.Count == 0)
                throw new ArgumentException("keys vacío", "keys");

            var sql =
                "DELETE FROM " + Escape(tableName) +
                " WHERE " + string.Join(" AND ", keys.Keys.Select(k => Escape(k) + " = ?"));

            using (var cn = new OleDbConnection(ConnectionString))
            using (var cmd = new OleDbCommand(sql, cn))
            {
                foreach (var k in keys.Keys)
                    cmd.Parameters.AddWithValue("?", ToDb(keys[k]));

                cn.Open();
                return cmd.ExecuteNonQuery();
            }
        }

        private static object ToDb(object value)
        {
            return value ?? DBNull.Value;
        }

        private static string Escape(string identifier)
        {
            return "[" + identifier.Replace("]", "]]") + "]";
        }
    }
}
