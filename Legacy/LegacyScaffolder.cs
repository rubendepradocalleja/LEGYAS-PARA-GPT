using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace LEGYAS.Legacy
{
    public static class LegacyScaffolder
    {
        public sealed class Result
        {
            public string OutputRoot;
            public List<string> CreatedFiles = new List<string>();
            public List<string> SkippedFiles = new List<string>();
            public string UpdatedCsvPath;
            public string Message;
        }

        public sealed class Options
        {
            public string OutputRoot;
            public bool GroupByModule = true;
            public bool OpenFolderWhenDone = true;
            public bool UpdateLegacyCsvStatus = true;
        }

        public static Result Generate(LegacyFeature feature, Options options)
        {
            if (feature == null) throw new ArgumentNullException("feature");
            if (options == null) throw new ArgumentNullException("options");
            if (string.IsNullOrWhiteSpace(options.OutputRoot)) throw new ArgumentException("OutputRoot vacío.");

            var res = new Result();
            res.OutputRoot = options.OutputRoot;

            string module = SanitizeFolderName((feature.Module ?? "").Trim());
            if (string.IsNullOrWhiteSpace(module)) module = "SinModulo";

            string root = options.OutputRoot;
            if (options.GroupByModule) root = Path.Combine(root, module);

            Directory.CreateDirectory(root);

            string className = BuildSuggestedFormClassName(feature);
            if (string.IsNullOrWhiteSpace(className))
                className = "Legacy_" + Guid.NewGuid().ToString("N").Substring(0, 8);

            string ns = "LEGYAS.Generated";
            if (options.GroupByModule) ns += "." + SanitizeIdentifier(module);

            string formPath = Path.Combine(root, className + ".cs");
            string servicePath = Path.Combine(root, className + "Service.cs");
            string repoPath = Path.Combine(root, className + "Repository.cs");
            string sqlPath = Path.Combine(root, className + "_EnsureSchema.sql");

            WriteIfNotExists(formPath, BuildFormCode(ns, className, feature), res);
            WriteIfNotExists(servicePath, BuildServiceCode(ns, className, feature), res);
            WriteIfNotExists(repoPath, BuildRepositoryCode(ns, className, feature), res);
            WriteIfNotExists(sqlPath, BuildEnsureSchemaSql(feature), res);

            if (options.UpdateLegacyCsvStatus)
            {
                try
                {
                    string csv = FindLegacyCsv();
                    if (!string.IsNullOrWhiteSpace(csv))
                    {
                        bool ok = LegacyCsvPatcher.MarkAsImplemented(csv, feature, className);
                        res.UpdatedCsvPath = ok ? csv : null;
                    }
                }
                catch { }
            }

            res.Message = "Scaffold generado. Creados: " + res.CreatedFiles.Count + " | Omitidos: " + res.SkippedFiles.Count;

            if (options.OpenFolderWhenDone)
            {
                try { Process.Start(root); } catch { }
            }

            return res;
        }

        private static void WriteIfNotExists(string path, string content, Result res)
        {
            if (File.Exists(path))
            {
                res.SkippedFiles.Add(path);
                return;
            }
            File.WriteAllText(path, content, new UTF8Encoding(true));
            res.CreatedFiles.Add(path);
        }

        private static string BuildSuggestedFormClassName(LegacyFeature feature)
        {
            var s = (feature.SuggestedForm ?? "").Trim();
            if (!string.IsNullOrWhiteSpace(s))
                return SanitizeIdentifier(s);

            string baseName = (feature.Caption ?? feature.Vb6Form ?? "").Trim();
            if (string.IsNullOrWhiteSpace(baseName))
                baseName = "LegacyFeature";

            baseName = RemoveDiacritics(baseName);

            foreach (char c in new[] { '&', '/', '\\', '-', '.', ',', ':', ';', '(', ')', '[', ']', '{', '}', '\'', '"', '¿', '?', '¡', '!' })
                baseName = baseName.Replace(c, ' ');

            var parts = baseName.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "LegacyFeatureForm";

            var sb = new StringBuilder();
            for (int i = 0; i < parts.Length; i++)
            {
                var t = parts[i].Trim();
                if (t.Length == 0) continue;
                sb.Append(char.ToUpperInvariant(t[0]));
                if (t.Length > 1) sb.Append(t.Substring(1));
            }

            string name = sb.ToString();
            if (!name.EndsWith("Form", StringComparison.OrdinalIgnoreCase))
                name += "Form";

            return SanitizeIdentifier(name);
        }

        private static string BuildFormCode(string ns, string className, LegacyFeature f)
        {
            string title = EscapeString((f.Caption ?? f.Vb6Form ?? className).Trim());
            string module = EscapeString((f.Module ?? "").Trim());
            string status = EscapeString((f.Status ?? "Pendiente").Trim());

            return
"// AUTO-GENERADO por LegacyScaffolder (LEGYAS)\r\n" +
"// Fecha: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\r\n" +
"//\r\n" +
"// Siguiente paso:\r\n" +
"// - Implementar lógica en " + className + "Service\r\n" +
"// - Implementar acceso a datos en " + className + "Repository\r\n" +
"// - Aplicar SQL de EnsureSchema si procede\r\n" +
"\r\n" +
"using System;\r\n" +
"using System.Windows.Forms;\r\n" +
"\r\n" +
"namespace " + ns + "\r\n" +
"{\r\n" +
"    public sealed class " + className + " : Form\r\n" +
"    {\r\n" +
"        private readonly Label _lbl;\r\n" +
"        private readonly Button _btnOk;\r\n" +
"\r\n" +
"        public " + className + "()\r\n" +
"        {\r\n" +
"            Text = \"" + title + "\";\r\n" +
"            StartPosition = FormStartPosition.CenterParent;\r\n" +
"            Width = 900;\r\n" +
"            Height = 600;\r\n" +
"\r\n" +
"            _lbl = new Label();\r\n" +
"            _lbl.Dock = DockStyle.Fill;\r\n" +
"            _lbl.Padding = new Padding(16);\r\n" +
"            _lbl.Font = new System.Drawing.Font(\"Segoe UI\", 11F);\r\n" +
"            _lbl.Text =\r\n" +
"                \"✅ Scaffold generado (aún sin lógica real).\" + Environment.NewLine +\r\n" +
"                \"Módulo: " + module + "\" + Environment.NewLine +\r\n" +
"                \"Estado legacy: " + status + "\" + Environment.NewLine +\r\n" +
"                \"Clase: " + className + "\" + Environment.NewLine +\r\n" +
"                Environment.NewLine +\r\n" +
"                \"Implementa ahora: Service + Repository + EnsureSchema.\";\r\n" +
"\r\n" +
"            _btnOk = new Button();\r\n" +
"            _btnOk.Text = \"Cerrar\";\r\n" +
"            _btnOk.Dock = DockStyle.Bottom;\r\n" +
"            _btnOk.Height = 44;\r\n" +
"            _btnOk.Click += (s, e) => Close();\r\n" +
"\r\n" +
"            Controls.Add(_lbl);\r\n" +
"            Controls.Add(_btnOk);\r\n" +
"        }\r\n" +
"    }\r\n" +
"}\r\n";
        }

        private static string BuildServiceCode(string ns, string className, LegacyFeature f)
        {
            string module = EscapeString((f.Module ?? "").Trim());

            return
"// AUTO-GENERADO por LegacyScaffolder (LEGYAS)\r\n\r\n" +
"using System;\r\n\r\n" +
"namespace " + ns + "\r\n" +
"{\r\n" +
"    public sealed class " + className + "Service\r\n" +
"    {\r\n" +
"        // TODO: lógica de negocio\r\n" +
"        public string Module { get { return \"" + module + "\"; } }\r\n\r\n" +
"        public void Demo()\r\n" +
"        {\r\n" +
"            // placeholder\r\n" +
"        }\r\n" +
"    }\r\n" +
"}\r\n";
        }

        private static string BuildRepositoryCode(string ns, string className, LegacyFeature f)
        {
            return
"// AUTO-GENERADO por LegacyScaffolder (LEGYAS)\r\n\r\n" +
"using System;\r\n" +
"using System.Data;\r\n\r\n" +
"namespace " + ns + "\r\n" +
"{\r\n" +
"    public sealed class " + className + "Repository\r\n" +
"    {\r\n" +
"        // TODO: acceso a datos (usar Dbhelper/repos existentes)\r\n\r\n" +
"        public DataTable QueryDemo()\r\n" +
"        {\r\n" +
"            var dt = new DataTable();\r\n" +
"            dt.Columns.Add(\"Info\");\r\n" +
"            dt.Rows.Add(\"Repository scaffold - TODO implementar\");\r\n" +
"            return dt;\r\n" +
"        }\r\n" +
"    }\r\n" +
"}\r\n";
        }

        private static string BuildEnsureSchemaSql(LegacyFeature f)
        {
            string caption = (f.Caption ?? f.Vb6Form ?? "LegacyFeature").Trim();
            caption = caption.Replace("\r", " ").Replace("\n", " ");

            return
"-- AUTO-GENERADO por LegacyScaffolder (LEGYAS)\r\n" +
"-- Feature: " + caption + "\r\n" +
"-- Módulo: " + (f.Module ?? "") + "\r\n" +
"--\r\n" +
"-- Define aquí el esquema mínimo para esta feature.\r\n" +
"-- Si usas Access, adapta a DDL Access.\r\n\r\n" +
"-- EJEMPLO (SQL genérico):\r\n" +
"-- CREATE TABLE IF NOT EXISTS ...;\r\n" +
"-- CREATE INDEX ...;\r\n";
        }

        private static string FindLegacyCsv()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory ?? "";
            string[] candidates = new[]
            {
                Path.Combine(baseDir, "pendientes_legacy.csv"),
                Path.Combine(baseDir, "Legacy", "pendientes_legacy.csv"),
                Path.Combine(baseDir, "legacy", "pendientes_legacy.csv"),
                Path.Combine(baseDir, "Data", "pendientes_legacy.csv")
            };

            for (int i = 0; i < candidates.Length; i++)
                if (File.Exists(candidates[i])) return candidates[i];

            return null;
        }

        private static string SanitizeFolderName(string s)
        {
            if (s == null) return "";
            foreach (var ch in Path.GetInvalidFileNameChars())
                s = s.Replace(ch, '_');
            return s.Trim();
        }

        public static string SanitizeIdentifier(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "LegacyFeature";

            s = RemoveDiacritics(s);

            var sb = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                char ch = s[i];
                if (char.IsLetterOrDigit(ch) || ch == '_') sb.Append(ch);
                else sb.Append('_');
            }

            string outS = sb.ToString();
            if (outS.Length == 0) outS = "LegacyFeature";
            if (char.IsDigit(outS[0])) outS = "_" + outS;

            return outS;
        }

        private static string RemoveDiacritics(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;

            string normalized = text.Normalize(System.Text.NormalizationForm.FormD);
            var sb = new StringBuilder(normalized.Length);

            for (int i = 0; i < normalized.Length; i++)
            {
                char c = normalized[i];
                var uc = System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c);
                if (uc != System.Globalization.UnicodeCategory.NonSpacingMark)
                    sb.Append(c);
            }

            return sb.ToString().Normalize(System.Text.NormalizationForm.FormC);
        }

        private static string EscapeString(string s)
        {
            if (s == null) return "";
            return s.Replace("\\", "\\\\").Replace("\"", "\"\"");
        }
    }
}
