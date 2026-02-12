using System;
using System.Data;
using System.Globalization;
using System.IO;
using System.Text;

namespace Legyas.Core
{
    public static class TabularExport
    {
        public static void ExportCsv(DataTable dt, string filePath, char delimiter)
        {
            if (dt == null) throw new ArgumentNullException(nameof(dt));
            if (string.IsNullOrWhiteSpace(filePath)) throw new ArgumentNullException(nameof(filePath));

            // UTF8 con BOM para que Excel lo detecte bien
            using (var sw = new StreamWriter(filePath, false, new UTF8Encoding(true)))
            {
                // Header
                for (int i = 0; i < dt.Columns.Count; i++)
                {
                    if (i > 0) sw.Write(delimiter);
                    sw.Write(EscapeCsv(dt.Columns[i].ColumnName, delimiter));
                }
                sw.WriteLine();

                // Rows
                foreach (DataRow r in dt.Rows)
                {
                    for (int i = 0; i < dt.Columns.Count; i++)
                    {
                        if (i > 0) sw.Write(delimiter);

                        var v = r[i];
                        var s = FormatValue(v);
                        sw.Write(EscapeCsv(s, delimiter));
                    }
                    sw.WriteLine();
                }
            }
        }

        public static void ExportPdfMonospace(string title, string subtitle, DataTable dt, string filePath)
        {
            if (dt == null) throw new ArgumentNullException(nameof(dt));

            // Construye líneas monoespaciadas (Courier) y vuelca a PDF simple.
            var lines = MonospaceTableBuilder.Build(title ?? "", subtitle ?? "", dt);
            SimplePdfWriter.WriteMonospacePdf(filePath, lines);
        }

        private static string FormatValue(object v)
        {
            if (v == null || v == DBNull.Value) return "";
            try
            {
                // Respeta cultura actual (coma decimal en ES)
                if (v is IFormattable f) return f.ToString(null, CultureInfo.CurrentCulture);
                return Convert.ToString(v) ?? "";
            }
            catch { return Convert.ToString(v) ?? ""; }
        }

        private static string EscapeCsv(string s, char delimiter)
        {
            s = s ?? "";
            s = s.Replace("\r", " ").Replace("\n", " ");

            var mustQuote = s.IndexOf(delimiter) >= 0 || s.IndexOf('"') >= 0;
            if (!mustQuote) return s;

            s = s.Replace("\"", "\"\"");
            return "\"" + s + "\"";
        }
    }

    internal static class MonospaceTableBuilder
    {
        public static string[] Build(string title, string subtitle, DataTable dt)
        {
            // Column widths best-effort
            var cols = dt.Columns;
            var widths = new int[cols.Count];

            for (int i = 0; i < cols.Count; i++)
            {
                var nameLen = (cols[i].ColumnName ?? "").Length;
                widths[i] = Clamp(nameLen, 6, IsNumeric(cols[i].DataType) ? 18 : 40);
            }

            // mirar primeras filas para ajustar
            int sample = Math.Min(dt.Rows.Count, 200);
            for (int r = 0; r < sample; r++)
            {
                for (int i = 0; i < cols.Count; i++)
                {
                    var s = Convert.ToString(dt.Rows[r][i]) ?? "";
                    var cap = IsNumeric(cols[i].DataType) ? 18 : 40;
                    widths[i] = Clamp(Math.Max(widths[i], s.Length), 6, cap);
                }
            }

            var sb = new System.Collections.Generic.List<string>(dt.Rows.Count + 10);

            if (!string.IsNullOrWhiteSpace(title)) sb.Add(title);
            if (!string.IsNullOrWhiteSpace(subtitle)) sb.Add(subtitle);
            sb.Add("");

            // header
            sb.Add(BuildRow(cols, widths, null, header: true));
            sb.Add(new string('-', Math.Min(200, BuildRow(cols, widths, null, header: true).Length)));

            foreach (DataRow row in dt.Rows)
                sb.Add(BuildRow(cols, widths, row, header: false));

            return sb.ToArray();
        }

        private static string BuildRow(DataColumnCollection cols, int[] widths, DataRow row, bool header)
        {
            var parts = new System.Text.StringBuilder();

            for (int i = 0; i < cols.Count; i++)
            {
                if (i > 0) parts.Append("  ");

                string s = header ? (cols[i].ColumnName ?? "") : (Convert.ToString(row[i]) ?? "");
                s = (s ?? "").Replace("\r", " ").Replace("\n", " ");

                bool num = IsNumeric(cols[i].DataType);

                if (s.Length > widths[i])
                    s = s.Substring(0, widths[i]);

                if (num && !header)
                    parts.Append(s.PadLeft(widths[i]));
                else
                    parts.Append(s.PadRight(widths[i]));
            }

            var line = parts.ToString();
            // Evitar líneas absurdamente largas
            if (line.Length > 200) line = line.Substring(0, 200);
            return line;
        }

        private static bool IsNumeric(Type t)
        {
            return t == typeof(int) || t == typeof(long) || t == typeof(short) ||
                   t == typeof(double) || t == typeof(float) || t == typeof(decimal);
        }

        private static int Clamp(int v, int min, int max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }
    }
}
