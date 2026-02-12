using System;
using System.IO;
using System.Text;

namespace LEGYAS.Core
{
    /// <summary>
    /// Persistencia ligera en %APPDATA%\LEGYAS\settings.json
    /// (sin Settings.Designer, sin dependencias externas).
    /// </summary>
    public sealed class LocalSettings
    {
        public string LastDataFilePath { get; set; }

        private static string FolderPath =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LEGYAS");

        private static string FilePath => Path.Combine(FolderPath, "settings.json");

        public static LocalSettings Load()
        {
            try
            {
                if (!File.Exists(FilePath))
                    return new LocalSettings();

                var json = File.ReadAllText(FilePath, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(json))
                    return new LocalSettings();

                return SimpleJson.Deserialize(json) ?? new LocalSettings();
            }
            catch
            {
                return new LocalSettings();
            }
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(FolderPath);
                var json = SimpleJson.Serialize(this);
                File.WriteAllText(FilePath, json, Encoding.UTF8);
            }
            catch
            {
                // no reventamos la app por settings
            }
        }

        /// <summary>
        /// Serializador mínimo (evita meter Newtonsoft).
        /// JSON que guardamos: { "LastDataFilePath": "..." }
        /// </summary>
        private static class SimpleJson
        {
            public static string Serialize(LocalSettings s)
            {
                if (s == null) s = new LocalSettings();
                return "{\n  \"LastDataFilePath\": " + Quote(s.LastDataFilePath) + "\n}";
            }

            public static LocalSettings Deserialize(string json)
            {
                if (string.IsNullOrWhiteSpace(json))
                    return new LocalSettings();

                const string key = "\"LastDataFilePath\"";
                var i = json.IndexOf(key, StringComparison.OrdinalIgnoreCase);
                if (i < 0) return new LocalSettings();

                i = json.IndexOf(':', i);
                if (i < 0) return new LocalSettings();

                var v = json.Substring(i + 1).Trim();

                // puede venir con coma o cierre }
                var end = v.IndexOfAny(new[] { ',', '}' });
                if (end >= 0)
                    v = v.Substring(0, end).Trim();

                var path = Unquote(v);
                return new LocalSettings { LastDataFilePath = path };
            }

            private static string Quote(string s)
            {
                if (s == null) return "null";

                // Escapes mínimos para JSON
                s = s.Replace("\\", "\\\\").Replace("\"", "\\\"");
                return "\"" + s + "\"";
            }

            private static string Unquote(string s)
            {
                if (string.IsNullOrWhiteSpace(s)) return null;
                s = s.Trim();

                if (string.Equals(s, "null", StringComparison.OrdinalIgnoreCase))
                    return null;

                if (s.Length >= 2 && s[0] == '"' && s[s.Length - 1] == '"')
                    s = s.Substring(1, s.Length - 2);

                // des-escape mínimo (inverso de Quote)
                s = s.Replace("\\\"", "\"").Replace("\\\\", "\\");
                return s;
            }
        }
    }
}
