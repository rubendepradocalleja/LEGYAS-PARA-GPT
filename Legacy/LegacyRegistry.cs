using System;
using System.Collections.Generic;
using System.Data;
using System.IO;

namespace LEGYAS.Legacy
{
    public static class LegacyRegistry
    {
        private static readonly object _lock = new object();
        private static List<LegacyFeature> _cache;

        public static IReadOnlyList<LegacyFeature> GetAll()
        {
            EnsureLoaded();
            return _cache;
        }

        public static void Reload()
        {
            lock (_lock) { _cache = null; }
        }

        private static void EnsureLoaded()
        {
            lock (_lock)
            {
                if (_cache != null) return;

                string baseDir = AppDomain.CurrentDomain.BaseDirectory ?? "";
                string[] candidates = new[]
                {
                    Path.Combine(baseDir, "pendientes_legacy.csv"),
                    Path.Combine(baseDir, "Legacy", "pendientes_legacy.csv"),
                    Path.Combine(baseDir, "legacy", "pendientes_legacy.csv"),
                    Path.Combine(baseDir, "Data", "pendientes_legacy.csv")
                };

                string path = null;
                foreach (var c in candidates)
                {
                    if (File.Exists(c)) { path = c; break; }
                }

                var list = new List<LegacyFeature>();
                if (path == null)
                {
                    _cache = list;
                    return;
                }

                var dt = LoadCsv(path, ',');

                foreach (DataRow r in dt.Rows)
                {
                    var f = new LegacyFeature
                    {
                        Vb6Form = Safe(r, "VB6_Form"),
                        Caption = Safe(r, "Caption"),
                        Module = Safe(r, "Module"),
                        SuggestedForm = Safe(r, "SuggestedForm"),
                        Status = Safe(r, "Status"),
                        Score = SafeInt(r, "Score")
                    };

                    if (string.IsNullOrWhiteSpace(f.Status))
                        f.Status = "Pendiente";

                    list.Add(f);
                }

                list.Sort((a, b) =>
                {
                    int ap = IsImplemented(a.Status) ? 1 : 0;
                    int bp = IsImplemented(b.Status) ? 1 : 0;
                    if (ap != bp) return ap.CompareTo(bp);
                    int sc = b.Score.CompareTo(a.Score);
                    if (sc != 0) return sc;
                    return string.Compare(a.Caption ?? "", b.Caption ?? "", StringComparison.OrdinalIgnoreCase);
                });

                _cache = list;
            }
        }

        private static bool IsImplemented(string status)
        {
            if (string.IsNullOrWhiteSpace(status)) return false;
            return status.IndexOf("implement", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string Safe(DataRow r, string col)
        {
            try
            {
                if (r.Table.Columns.Contains(col) && r[col] != DBNull.Value)
                    return Convert.ToString(r[col]) ?? "";
            }
            catch { }
            return "";
        }

        private static int SafeInt(DataRow r, string col)
        {
            try
            {
                if (r.Table.Columns.Contains(col) && r[col] != DBNull.Value)
                {
                    int v;
                    if (int.TryParse(Convert.ToString(r[col]), out v)) return v;
                }
            }
            catch { }
            return 0;
        }

        private static DataTable LoadCsv(string path, char sep)
        {
            var dt = TryLoadCsv(path, sep, System.Text.Encoding.UTF8);
            if (LooksBad(dt))
                dt = TryLoadCsv(path, sep, System.Text.Encoding.GetEncoding(1252));
            return dt;
        }

        private static bool LooksBad(DataTable dt)
        {
            if (dt == null || dt.Rows.Count == 0) return false;
            if (!dt.Columns.Contains("Caption")) return false;

            int sample = Math.Min(20, dt.Rows.Count);
            int bad = 0;
            for (int i = 0; i < sample; i++)
            {
                var s = Convert.ToString(dt.Rows[i]["Caption"]) ?? "";
                if (s.IndexOf(' ') >= 0) bad++;
            }
            return bad >= 3;
        }

        private static DataTable TryLoadCsv(string path, char sep, System.Text.Encoding enc)
        {
            var dt = new DataTable();
            using (var sr = new StreamReader(path, enc, true))
            {
                string header = sr.ReadLine();
                if (header == null) return dt;

                var cols = SplitCsvLine(header, sep);
                foreach (var c in cols) dt.Columns.Add((c ?? "").Trim());

                string line;
                while ((line = sr.ReadLine()) != null)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    var parts = SplitCsvLine(line, sep);
                    var row = dt.NewRow();

                    for (int i = 0; i < dt.Columns.Count; i++)
                        row[i] = (i < parts.Count ? (parts[i] ?? "") : "");

                    dt.Rows.Add(row);
                }
            }

            EnsureColumn(dt, "VB6_Form");
            EnsureColumn(dt, "Caption");
            EnsureColumn(dt, "Module");
            EnsureColumn(dt, "SuggestedForm");
            EnsureColumn(dt, "Score");
            EnsureColumn(dt, "Status");

            return dt;
        }

        private static void EnsureColumn(DataTable dt, string name)
        {
            if (!dt.Columns.Contains(name))
                dt.Columns.Add(name);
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
    }

    public sealed class LegacyFeature
    {
        public string Vb6Form { get; set; }
        public string Caption { get; set; }
        public string Module { get; set; }
        public string SuggestedForm { get; set; }
        public string Status { get; set; }
        public int Score { get; set; }

        public override string ToString()
        {
            return (Caption ?? Vb6Form ?? "") + " (" + (Module ?? "") + ")";
        }
    }
}
