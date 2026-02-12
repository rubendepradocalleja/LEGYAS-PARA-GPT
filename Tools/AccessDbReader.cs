using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.IO;

namespace LEGYAS.Tools
{
    /// <summary>
    /// Utilidades para leer bases de datos Access (MDB/ACCDB) mediante OleDb.
    /// Pensado para inspeccionar datos legacy (VBSIR) y exportar a CSV.
    /// Compatible .NET Framework 4.8.
    /// </summary>
    public static class AccessDbReader
    {
        public static string BuildConnectionString(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("filePath vacío.");

            if (!File.Exists(filePath))
                throw new FileNotFoundException("No existe el fichero Access.", filePath);

            // Provider: ACE para .accdb y .mdb (si ACE instalado).
            // Si no tienes ACE, el usuario debe instalar "Microsoft Access Database Engine".
            return "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + filePath + ";Persist Security Info=False;";
        }

        public static List<string> GetUserTables(string filePath)
        {
            var tables = new List<string>();
            using (var cn = new OleDbConnection(BuildConnectionString(filePath)))
            {
                cn.Open();
                // TABLE: incluye también MSys; filtramos.
                DataTable dt = cn.GetOleDbSchemaTable(OleDbSchemaGuid.Tables, new object[] { null, null, null, "TABLE" });
                if (dt == null) return tables;

                foreach (DataRow r in dt.Rows)
                {
                    var name = Convert.ToString(r["TABLE_NAME"]) ?? "";
                    if (name.Length == 0) continue;

                    // Filtrar tablas internas
                    if (name.StartsWith("MSys", StringComparison.OrdinalIgnoreCase)) continue;

                    tables.Add(name);
                }
            }
            tables.Sort(StringComparer.OrdinalIgnoreCase);
            return tables;
        }

        public static DataTable LoadTable(string filePath, string tableName, int maxRows)
        {
            if (string.IsNullOrWhiteSpace(tableName))
                throw new ArgumentException("tableName vacío.");

            if (maxRows <= 0) maxRows = 200;

            using (var cn = new OleDbConnection(BuildConnectionString(filePath)))
            {
                cn.Open();
                // TOP no acepta parámetros en OleDb de la misma forma; montamos literal seguro.
                string sql = "SELECT TOP " + maxRows + " * FROM [" + tableName.Replace("]", "]]") + "]";
                using (var da = new OleDbDataAdapter(sql, cn))
                {
                    var dt = new DataTable(tableName);
                    da.Fill(dt);
                    return dt;
                }
            }
        }

        public static int CountRows(string filePath, string tableName)
        {
            using (var cn = new OleDbConnection(BuildConnectionString(filePath)))
            {
                cn.Open();
                string sql = "SELECT COUNT(*) FROM [" + tableName.Replace("]", "]]") + "]";
                using (var cmd = new OleDbCommand(sql, cn))
                {
                    object o = cmd.ExecuteScalar();
                    int n;
                    if (o != null && int.TryParse(Convert.ToString(o), out n)) return n;
                    return 0;
                }
            }
        }

        public static void ExportTableToCsv(string filePath, string tableName, string outputCsvPath, string delimiter)
        {
            if (string.IsNullOrWhiteSpace(outputCsvPath))
                throw new ArgumentException("outputCsvPath vacío.");

            if (string.IsNullOrEmpty(delimiter)) delimiter = ";";

            using (var cn = new OleDbConnection(BuildConnectionString(filePath)))
            {
                cn.Open();
                string sql = "SELECT * FROM [" + tableName.Replace("]", "]]") + "]";
                using (var cmd = new OleDbCommand(sql, cn))
                using (var rd = cmd.ExecuteReader())
                {
                    if (rd == null) throw new InvalidOperationException("No se pudo abrir el reader.");

                    Directory.CreateDirectory(Path.GetDirectoryName(outputCsvPath) ?? ".");

                    using (var sw = new StreamWriter(outputCsvPath, false, System.Text.Encoding.UTF8))
                    {
                        // Header
                        for (int i = 0; i < rd.FieldCount; i++)
                        {
                            if (i > 0) sw.Write(delimiter);
                            sw.Write(EscapeCsv(Convert.ToString(rd.GetName(i)) ?? "", delimiter));
                        }
                        sw.WriteLine();

                        // Rows
                        while (rd.Read())
                        {
                            for (int i = 0; i < rd.FieldCount; i++)
                            {
                                if (i > 0) sw.Write(delimiter);
                                string val = "";
                                if (!rd.IsDBNull(i))
                                    val = Convert.ToString(rd.GetValue(i)) ?? "";

                                sw.Write(EscapeCsv(val, delimiter));
                            }
                            sw.WriteLine();
                        }
                    }
                }
            }
        }

        private static string EscapeCsv(string s, string delimiter)
        {
            if (s == null) s = "";

            bool mustQuote = s.Contains("\"") || s.Contains("\r") || s.Contains("\n") || s.Contains(delimiter);
            if (!mustQuote) return s;

            s = s.Replace("\"", "\"\"");
            return "\"" + s + "\"";
        }
    }
}
