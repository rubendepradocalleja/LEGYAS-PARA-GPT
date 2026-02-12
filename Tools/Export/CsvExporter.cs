using System;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace LEGYAS.Tools.Export
{
    public sealed class CsvOptions
    {
        public char Delimiter { get; set; } = ';';
        public bool IncludeHeader { get; set; } = true;
        public Encoding Encoding { get; set; } = Encoding.UTF8;
        public CultureInfo Culture { get; set; } = CultureInfo.GetCultureInfo("es-ES");
    }

    public static class CsvExporter
    {
        public static void Export(DataTable dt, string filePath, CsvOptions opt = null)
        {
            if (dt == null) throw new ArgumentNullException(nameof(dt));
            if (string.IsNullOrWhiteSpace(filePath)) throw new ArgumentException("filePath vacío.");

            opt = opt ?? new CsvOptions();

            using (var sw = new StreamWriter(filePath, false, opt.Encoding))
            {
                if (opt.IncludeHeader)
                {
                    var headers = dt.Columns.Cast<DataColumn>().Select(c => Quote(c.ColumnName, opt.Delimiter));
                    sw.WriteLine(string.Join(opt.Delimiter.ToString(), headers));
                }

                foreach (DataRow r in dt.Rows)
                {
                    var vals = dt.Columns.Cast<DataColumn>().Select(c =>
                    {
                        var v = r[c];
                        var s = FormatValue(v, opt.Culture);
                        return Quote(s, opt.Delimiter);
                    });
                    sw.WriteLine(string.Join(opt.Delimiter.ToString(), vals));
                }
            }
        }

        private static string FormatValue(object v, CultureInfo ci)
        {
            if (v == null || v == DBNull.Value) return "";
            if (v is DateTime d) return d.ToString("dd/MM/yyyy", ci);
            if (v is bool b) return b ? "Sí" : "No";
            if (v is decimal dec) return dec.ToString(ci);
            if (v is double dbl) return dbl.ToString(ci);
            if (v is float flt) return flt.ToString(ci);
            return Convert.ToString(v, ci) ?? "";
        }

        private static string Quote(string s, char delim)
        {
            s = s ?? "";
            var must = s.Contains(delim.ToString()) || s.Contains("\"") || s.Contains("\n") || s.Contains("\r");
            if (!must) return s;
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        }
    }
}
