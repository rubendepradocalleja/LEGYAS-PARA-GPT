using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace LEGYAS.Reports
{
    public static class ReportStore
    {
        public static string ReportsDir =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "LEGYAS", "Reports");

        private static string PathFor(string key)
        {
            Directory.CreateDirectory(ReportsDir);
            var safe = (key ?? "report").Replace(":", "_").Replace("/", "_").Replace("\\", "_").Replace(" ", "_");
            return Path.Combine(ReportsDir, safe + ".ini");
        }

        public static void Save(ReportDefinition def)
        {
            if (def == null) throw new ArgumentNullException(nameof(def));
            if (string.IsNullOrWhiteSpace(def.Key)) throw new ArgumentException("Key vacío.");
            if (string.IsNullOrWhiteSpace(def.Title)) throw new ArgumentException("Title vacío.");
            if (string.IsNullOrWhiteSpace(def.Sql)) throw new ArgumentException("Sql vacío.");

            var p = PathFor(def.Key);

            using (var sw = new StreamWriter(p, false, Encoding.UTF8))
            {
                sw.WriteLine("Key=" + (def.Key ?? ""));
                sw.WriteLine("Module=" + (def.Module ?? ""));
                sw.WriteLine("Title=" + (def.Title ?? ""));
                sw.WriteLine("Description=" + (def.Description ?? ""));

                var sql64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(def.Sql ?? ""));
                sw.WriteLine("Sql64=" + sql64);

                // Params: Name|Type|Label|Default|Required
                foreach (var pr in def.Params ?? new List<ReportParamDef>())
                {
                    sw.WriteLine("Param=" +
                                 (pr.Name ?? "") + "|" +
                                 pr.Type.ToString() + "|" +
                                 (pr.Label ?? "") + "|" +
                                 (pr.Default ?? "") + "|" +
                                 (pr.Required ? "1" : "0"));
                }
            }
        }

        public static List<ReportDefinition> LoadAllUser()
        {
            var list = new List<ReportDefinition>();
            if (!Directory.Exists(ReportsDir)) return list;

            foreach (var file in Directory.GetFiles(ReportsDir, "*.ini"))
            {
                try
                {
                    var def = LoadFromFile(file);
                    if (def != null) list.Add(def);
                }
                catch { }
            }

            return list;
        }

        public static ReportDefinition LoadByKey(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) return null;
            var p = PathFor(key);
            if (!File.Exists(p)) return null;
            return LoadFromFile(p);
        }

        private static ReportDefinition LoadFromFile(string path)
        {
            var lines = File.ReadAllLines(path, Encoding.UTF8);
            var def = new ReportDefinition();

            foreach (var ln in lines)
            {
                if (string.IsNullOrWhiteSpace(ln)) continue;

                if (ln.StartsWith("Key=", StringComparison.OrdinalIgnoreCase)) def.Key = ln.Substring(4);
                else if (ln.StartsWith("Module=", StringComparison.OrdinalIgnoreCase)) def.Module = ln.Substring(7);
                else if (ln.StartsWith("Title=", StringComparison.OrdinalIgnoreCase)) def.Title = ln.Substring(6);
                else if (ln.StartsWith("Description=", StringComparison.OrdinalIgnoreCase)) def.Description = ln.Substring(12);
                else if (ln.StartsWith("Sql64=", StringComparison.OrdinalIgnoreCase))
                {
                    var b64 = ln.Substring(5);
                    var sql = Encoding.UTF8.GetString(Convert.FromBase64String(b64));
                    def.Sql = sql;
                }
                else if (ln.StartsWith("Param=", StringComparison.OrdinalIgnoreCase))
                {
                    var rest = ln.Substring(6);
                    var parts = rest.Split('|');
                    if (parts.Length >= 5)
                    {
                        var pr = new ReportParamDef();
                        pr.Name = parts[0];
                        ReportParamType t;
                        if (!Enum.TryParse(parts[1], true, out t)) t = ReportParamType.String;
                        pr.Type = t;
                        pr.Label = parts[2];
                        pr.Default = parts[3];
                        pr.Required = parts[4].Trim() == "1";
                        def.Params.Add(pr);
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(def.Key) || string.IsNullOrWhiteSpace(def.Sql)) return null;
            return def;
        }

        public static List<ReportDefinition> MergeBuiltInWithUser(List<ReportDefinition> builtIn)
        {
            var user = LoadAllUser();

            // Si un usuario guarda un informe con misma Key, sobrescribe el built-in
            var map = new Dictionary<string, ReportDefinition>(StringComparer.OrdinalIgnoreCase);

            foreach (var b in builtIn ?? new List<ReportDefinition>())
                if (!string.IsNullOrWhiteSpace(b.Key)) map[b.Key] = b;

            foreach (var u in user)
                if (!string.IsNullOrWhiteSpace(u.Key)) map[u.Key] = u;

            return map.Values
                .OrderBy(x => x.Module ?? "")
                .ThenBy(x => x.Title ?? "")
                .ToList();
        }
    }
}
