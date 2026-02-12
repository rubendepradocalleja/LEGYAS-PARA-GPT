using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace LEGYAS.Legacy
{
    public static class LegacyCsvPatcher
    {
        public static bool MarkAsImplemented(string csvPath, LegacyFeature feature, string suggestedFormClassName)
        {
            if (string.IsNullOrWhiteSpace(csvPath) || !File.Exists(csvPath)) return false;
            if (feature == null) return false;

            string tmp = csvPath + ".tmp";

            Encoding enc = Encoding.UTF8;
            string probe = File.ReadAllText(csvPath, enc);
            if (probe.IndexOf(' ') >= 0)
                enc = Encoding.GetEncoding(1252);

            using (var sr = new StreamReader(csvPath, enc, true))
            using (var sw = new StreamWriter(tmp, false, new UTF8Encoding(true)))
            {
                string header = sr.ReadLine();
                if (header == null) return false;

                var cols = SplitCsvLine(header, ',');
                sw.WriteLine(header);

                int idxVb6 = IndexOf(cols, "VB6_Form");
                int idxCaption = IndexOf(cols, "Caption");
                int idxSuggested = IndexOf(cols, "SuggestedForm");
                int idxStatus = IndexOf(cols, "Status");

                string line;
                bool changed = false;

                while ((line = sr.ReadLine()) != null)
                {
                    if (line.Length == 0)
                    {
                        sw.WriteLine(line);
                        continue;
                    }

                    var parts = SplitCsvLine(line, ',');
                    while (parts.Count < cols.Count) parts.Add("");

                    bool match = false;

                    if (!match && idxVb6 >= 0 && !string.IsNullOrWhiteSpace(feature.Vb6Form))
                    {
                        var vb6 = Safe(parts, idxVb6);
                        if (string.Equals(vb6, feature.Vb6Form, StringComparison.OrdinalIgnoreCase))
                            match = true;
                    }

                    if (!match && idxCaption >= 0 && !string.IsNullOrWhiteSpace(feature.Caption))
                    {
                        var cap = Safe(parts, idxCaption);
                        if (string.Equals(cap, feature.Caption, StringComparison.OrdinalIgnoreCase))
                            match = true;
                    }

                    if (match)
                    {
                        if (idxStatus >= 0)
                            parts[idxStatus] = "Implementado (Scaffold)";

                        if (idxSuggested >= 0 && !string.IsNullOrWhiteSpace(suggestedFormClassName))
                        {
                            var cur = Safe(parts, idxSuggested);
                            if (string.IsNullOrWhiteSpace(cur))
                                parts[idxSuggested] = suggestedFormClassName;
                        }

                        changed = true;
                    }

                    sw.WriteLine(JoinCsv(parts, ','));
                }

                sw.Flush();

                if (!changed)
                {
                    try { File.Delete(tmp); } catch { }
                    return false;
                }
            }

            try
            {
                File.Copy(tmp, csvPath, true);
                File.Delete(tmp);
                return true;
            }
            catch
            {
                try { File.Delete(tmp); } catch { }
                return false;
            }
        }

        private static int IndexOf(List<string> cols, string name)
        {
            for (int i = 0; i < cols.Count; i++)
            {
                var c = (cols[i] ?? "").Trim();
                if (string.Equals(c, name, StringComparison.OrdinalIgnoreCase))
                    return i;
            }
            return -1;
        }

        private static string Safe(List<string> parts, int idx)
        {
            if (idx < 0 || idx >= parts.Count) return "";
            return parts[idx] ?? "";
        }

        private static List<string> SplitCsvLine(string line, char sep)
        {
            var result = new List<string>();
            var cur = "";
            bool inQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char ch = line[i];

                if (ch == '"')
                {
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        cur += '"';
                        i++;
                    }
                    else
                    {
                        inQuotes = !inQuotes;
                    }
                    continue;
                }

                if (!inQuotes && ch == sep)
                {
                    result.Add(cur);
                    cur = "";
                    continue;
                }

                cur += ch;
            }

            result.Add(cur);
            return result;
        }

        private static string JoinCsv(List<string> parts, char sep)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < parts.Count; i++)
            {
                if (i > 0) sb.Append(sep);
                sb.Append(Escape(parts[i] ?? "", sep));
            }
            return sb.ToString();
        }

        private static string Escape(string s, char sep)
        {
            bool mustQuote = s.IndexOf('"') >= 0 || s.IndexOf('\n') >= 0 || s.IndexOf('\r') >= 0 || s.IndexOf(sep) >= 0;
            if (!mustQuote) return s;

            s = s.Replace("\"", "\"\"");
            return "\"" + s + "\"";
        }
    }
}
