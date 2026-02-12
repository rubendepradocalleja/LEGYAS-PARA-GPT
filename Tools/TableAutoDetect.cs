using System.Data;
using System.Data.OleDb;
using LEGYAS.Data;

namespace LEGYAS.Tools
{
    public static class TableAutoDetect
    {
        public static string DetectPiezasTable()
        {
            return Detect("pieza");
        }

        public static string DetectOperariosTable()
        {
            return Detect("oper");
        }

        private static string Detect(string keyword)
        {
            using (var con = new OleDbConnection(DbSession.CurrentConnectionString))
            {
                con.Open();
                var dt = con.GetOleDbSchemaTable(OleDbSchemaGuid.Tables, null);

                foreach (DataRow r in dt.Rows)
                {
                    var name = r["TABLE_NAME"].ToString().ToLower();
                    if (name.Contains(keyword))
                        return r["TABLE_NAME"].ToString();
                }
            }
            return null;
        }
    }
}
