using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace LEGYAS.Tools
{
    public sealed class CsvTable
    {
        public string[] Headers { get; }
        public List<string[]> Rows { get; }

        public CsvTable(string[] headers, List<string[]> rows)
        {
            Headers = headers;
            Rows = rows;
        }
    }

    public static class CsvSimple
    {
        public static CsvTable Read(string path)
        {
            var lines = File.ReadAllLines(path, Encoding.UTF8);
            if (lines.Length == 0) throw new InvalidOperationException("CSV vacío.");

            var delim = DetectDelimiter(lines[0]);
            var header = ParseLine(lines[0], delim);
            var rows = new List<string[]>();

            for (int i = 1; i < lines.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i])) continue;
                var r = ParseLine(lines[i], delim);
                rows.Add(NormalizeRow(r, header.Length));
            }

            return new CsvTable(header, rows);
        }

        private static char DetectDelimiter(string line)
        {
            int sc = Count(line, ';');
            int cc = Count(line, ',');
            int tc = Count(line, '\t');

            if (tc >= sc && tc >= cc && tc > 0) return '\t';
            if (sc >= cc && sc > 0) return ';';
            return ',';
        }

        private static int Count(string s, char c)
        {
            int n = 0;
            foreach (var ch in s) if (ch == c) n++;
            return n;
        }

        private static string[] NormalizeRow(string[] r, int len)
        {
            if (r.Length == len) return r;
            var x = new string[len];
            for (int i = 0; i < len; i++) x[i] = i < r.Length ? r[i] : "";
            return x;
        }

        // Parser simple con comillas dobles.
        private static string[] ParseLine(string line, char delim)
        {
            var res = new List<string>();
            var sb = new StringBuilder();
            bool inQ = false;

            for (int i = 0; i < line.Length; i++)
            {
                char ch = line[i];

                if (ch == '"')
                {
                    if (inQ && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        sb.Append('"'); // "" -> "
                        i++;
                    }
                    else
                    {
                        inQ = !inQ;
                    }
                    continue;
                }

                if (!inQ && ch == delim)
                {
                    res.Add(sb.ToString().Trim());
                    sb.Clear();
                    continue;
                }

                sb.Append(ch);
            }

            res.Add(sb.ToString().Trim());
            return res.ToArray();
        }
    }
}
