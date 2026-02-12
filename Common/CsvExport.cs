using System;
using System.Data;
using System.IO;
using System.Text;

namespace LEGYAS.Common
{
    public static class CsvExport
    {
        public static void Save(DataTable dt, string path, char sep)
        {
            using (var sw = new StreamWriter(path, false, Encoding.UTF8))
            {
                // header
                for (int i = 0; i < dt.Columns.Count; i++)
                {
                    if (i > 0) sw.Write(sep);
                    sw.Write(Escape(dt.Columns[i].ColumnName, sep));
                }
                sw.WriteLine();

                // rows
                foreach (DataRow r in dt.Rows)
                {
                    for (int i = 0; i < dt.Columns.Count; i++)
                    {
                        if (i > 0) sw.Write(sep);
                        var v = (r[i] == DBNull.Value) ? "" : Convert.ToString(r[i]);
                        sw.Write(Escape(v, sep));
                    }
                    sw.WriteLine();
                }
            }
        }

        private static string Escape(string s, char sep)
        {
            if (s == null) return "";
            bool need = s.IndexOf(sep) >= 0 || s.IndexOf('"') >= 0 || s.IndexOf('\n') >= 0 || s.IndexOf('\r') >= 0;
            if (!need) return s;
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        }
    }
}
