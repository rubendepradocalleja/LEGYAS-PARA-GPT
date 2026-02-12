using System;
using System.Data;
using System.Data.OleDb;
using LEGYAS.Data;

namespace LEGYAS.Tools
{
    public sealed class SimpleTableEditor : IDisposable
    {
        private readonly string _tableName;
        private OleDbDataAdapter _adapter;

        public SimpleTableEditor(string tableName)
        {
            _tableName = tableName;
        }

        public DataTable Load(int top, string whereSql)
        {
            var sql = "SELECT TOP " + top + " * FROM [" + _tableName + "]";
            if (!string.IsNullOrWhiteSpace(whereSql))
                sql += " WHERE " + whereSql;

            using (var con = new OleDbConnection(DbSession.CurrentConnectionString))
            {
                con.Open();
                _adapter = new OleDbDataAdapter(sql, con);
                var cb = new OleDbCommandBuilder(_adapter);

                var table = new DataTable();
                _adapter.Fill(table);
                return table;
            }
        }

        public int Save(DataTable table)
        {
            using (var con = new OleDbConnection(DbSession.CurrentConnectionString))
            {
                con.Open();
                _adapter.SelectCommand.Connection = con;
                _adapter.InsertCommand.Connection = con;
                _adapter.UpdateCommand.Connection = con;
                _adapter.DeleteCommand.Connection = con;
                return _adapter.Update(table);
            }
        }

        public void Dispose()
        {
            if (_adapter != null)
                _adapter.Dispose();
        }
    }
}
