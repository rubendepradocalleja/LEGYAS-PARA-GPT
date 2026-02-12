using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace LEGYAS.Legacy
{
    public sealed class LegacyPendientesRow
    {
        public string Vb6Form { get; set; }
        public string Caption { get; set; }
        public string Module { get; set; }
        public string SuggestedForm { get; set; }
        public string Status { get; set; }
        public int Score { get; set; }
    }

    /// <summary>
    /// Loader/saver de pendientes_legacy.csv.
    /// Cabecera esperada:
    /// VB6_Form,Caption,Module,SuggestedForm,Status,Score
    /// </summary>
    public static class LegacyPendientesCsv
    {
        public static List<LegacyPendientesRow> Load(string csvPath)
        {
            var rows = new List<LegacyPendientesRow>();

            using (var sr = new StreamReader(csvPath, Encoding.UTF8, true))
            {
                var header = sr.ReadLine();
                if (header == null) return rows;

                char sep = (header.IndexOf(';') >= 0 && header.IndexOf(',') < 0) ? ';' : ',';

                var headerCols = SplitCsvLine(header, sep);
                var cols = headerCols
                    .Select((c, i) => new { c = (c ?? "").Trim(), i })
                    .ToDictionary(x => x.c, x => x.i, StringComparer.OrdinalIgnoreCase);

                int Col(string name)
                {
                    int i;
                    return cols.TryGetValue(name, out i) ? i : -1;
                }

                int iVb6 = Col("VB6_Form");
                int iCap = Col("Caption");
                int iMod = Col("Module");
                int iSug = Col("SuggestedForm");
                int iSta = Col("Status");
                int iSco = Col("Score");

                if (iVb6 < 0)
                    throw new InvalidDataException("Cabecera de pendientes_legacy.csv no coincide con lo esperado (VB6_Form).");

                string line;
                while ((line = sr.ReadLine()) != null)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    var parts = SplitCsvLine(line, sep);

                    string Get(int idx) => (idx >= 0 && idx < parts.Count) ? (parts[idx] ?? "") : "";

                    int score = 0;
                    int.TryParse(Get(iSco), NumberStyles.Integer, CultureInfo.InvariantCulture, out score);

                    rows.Add(new LegacyPendientesRow
                    {
                        Vb6Form = Get(iVb6).Trim(),
                        Caption = Get(iCap).Trim(),
                        Module = Get(iMod).Trim(),
                        SuggestedForm = Get(iSug).Trim(),
                        Status = Get(iSta).Trim(),
                        Score = score
                    });
                }
            }

            return rows;
        }

        public static void Save(string csvPath, List<LegacyPendientesRow> rows)
        {
            rows = rows ?? new List<LegacyPendientesRow>();

            var sb = new StringBuilder();
            sb.AppendLine("VB6_Form,Caption,Module,SuggestedForm,Status,Score");

            foreach (var r in rows.OrderBy(x => x.Vb6Form ?? "", StringComparer.OrdinalIgnoreCase))
            {
                sb.Append(E(r.Vb6Form)).Append(",");
                sb.Append(E(r.Caption)).Append(",");
                sb.Append(E(r.Module)).Append(",");
                sb.Append(E(r.SuggestedForm)).Append(",");
                sb.Append(E(r.Status)).Append(",");
                sb.Append((r.Score).ToString(CultureInfo.InvariantCulture)).AppendLine();
            }

            File.WriteAllText(csvPath, sb.ToString(), new UTF8Encoding(false));
        }

        private static string E(string v)
        {
            v = v ?? "";
            bool mustQuote = v.IndexOf(',') >= 0 || v.IndexOf(';') >= 0 || v.IndexOf('"') >= 0 || v.IndexOf('\n') >= 0 || v.IndexOf('\r') >= 0;
            if (!mustQuote) return v;
            return "\"" + v.Replace("\"", "\"\"") + "\"";
        }

        private static List<string> SplitCsvLine(string line, char sep)
        {
            var res = new List<string>();
            if (line == null) return res;

            var sb = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];

                if (c == '"')
                {
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        sb.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = !inQuotes;
                    }
                    continue;
                }

                if (!inQuotes && c == sep)
                {
                    res.Add(sb.ToString());
                    sb.Clear();
                    continue;
                }

                sb.Append(c);
            }

            res.Add(sb.ToString());
            return res;
        }
    }
}
