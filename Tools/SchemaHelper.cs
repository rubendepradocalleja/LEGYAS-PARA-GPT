using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Linq;

using LEGYAS.Data;

namespace LEGYAS.Tools
{
    public static class SchemaHelper
    {
        public static List<string> GetUserTables()
        {
            using (var con = new OleDbConnection(DbSession.CurrentConnectionString))
            {
                con.Open();

                // Access schema: TABLE, VIEW, SYSTEM TABLE
                var dt = con.GetOleDbSchemaTable(OleDbSchemaGuid.Tables, null);
                var list = new List<string>();

                foreach (DataRow row in dt.Rows)
                {
                    var type = Convert.ToString(row["TABLE_TYPE"]);
                    var name = Convert.ToString(row["TABLE_NAME"]);

                    if (string.IsNullOrWhiteSpace(name)) continue;

                    // Excluir MSys (sistema)
                    if (name.StartsWith("MSys", StringComparison.OrdinalIgnoreCase)) continue;

                    // Nos quedamos con TABLE y VIEW
                    if (string.Equals(type, "TABLE", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(type, "VIEW", StringComparison.OrdinalIgnoreCase))
                    {
                        list.Add(name);
                    }
                }

                list.Sort(StringComparer.OrdinalIgnoreCase);
                return list;
            }
        }
    }
}
