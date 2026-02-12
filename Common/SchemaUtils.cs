using System;
using LEGYAS.Data;

namespace LEGYAS.Common
{
    public static class SchemaUtils
    {
        public static bool HasColumn(AccessDb db, string table, string column)
        {
            try
            {
                db.Query("SELECT TOP 1 " + column + " FROM " + table);
                return true;
            }
            catch { return false; }
        }

        public static void TryAddColumn(AccessDb db, string table, string column, string typeSql)
        {
            try { db.ExecuteNonQuery("ALTER TABLE " + table + " ADD COLUMN " + column + " " + typeSql); }
            catch { }
        }

        public static void TryCreateIndex(AccessDb db, string indexName, string table, string colsSql)
        {
            try { db.ExecuteNonQuery("CREATE INDEX " + indexName + " ON " + table + " (" + colsSql + ")"); }
            catch { }
        }
    }
}
