using System;
using System.Data;
using System.Globalization;
using System.IO;
using System.Text;

namespace LEGYAS.Utils
{
    public static class CsvExport
    {
        public static void ExportDataTableToCsv(DataTable dt, string filePath, char separator = ';')
        {
            if (dt == null) throw new ArgumentNullException(nameof(dt));

            using (var sw = new StreamWriter(filePath, false, new UTF8Encoding(true)))
            {
                // Header
                for (int i = 0; i < dt.Columns.Count; i++)
                {
                    if (i > 0) sw.Write(separator);
                    sw.Write(Escape(dt.Columns[i].ColumnName, separator));
                }
                sw.WriteLine();

                // Rows
                foreach (DataRow row in dt.Rows)
                {
                    for (int i = 0; i < dt.Columns.Count; i++)
                    {
                        if (i > 0) sw.Write(separator);
                        sw.Write(Escape(Convert.ToString(row[i], CultureInfo.CurrentCulture), separator));
                    }
                    sw.WriteLine();
                }
            }
        }

        private static string Escape(string s, char separator)
        {
            if (s == null) return "";
            bool mustQuote = s.Contains("\"") || s.Contains("\r") || s.Contains("\n") || s.Contains(separator.ToString());
            s = s.Replace("\"", "\"\"");
            return mustQuote ? $"\"{s}\"" : s;
        }
    }
}
