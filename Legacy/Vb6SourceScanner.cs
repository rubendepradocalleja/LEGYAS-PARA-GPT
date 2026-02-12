using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace LEGYAS.Legacy
{
    /// <summary>
    /// Lee fuentes VB6 (.frm) y genera los CSV que usa el "panel legacy":
    /// - suggestions.csv (para menú dinámico + cobertura)
    /// - pendientes_legacy.csv (para listado de pendientes)
    ///
    /// Diseñado para .NET Framework 4.8 / C# 7.3.
    /// </summary>
    public static class Vb6SourceScanner
    {
        public sealed class Vb6FormInfo
        {
            public string FilePath;
            public string VbName;
            public string Caption;
            public string Module;
        }

        // VB6 típicamente: Attribute VB_Name = "FrmClientes"
        private static readonly Regex RxVbName =
            new Regex(@"^\s*Attribute\s+VB_Name\s*=\s*""(?<n>[^""]+)""\s*$",
                RegexOptions.IgnoreCase | RegexOptions.Multiline);

        // VB6 típicamente: Caption         =   "Clientes"
        private static readonly Regex RxCaption =
            new Regex(@"^\s*Caption\s*=\s*(?<v>.+?)\s*$",
                RegexOptions.IgnoreCase | RegexOptions.Multiline);

        /// <summary>
        /// Escanea recursivamente un directorio y devuelve formularios VB6 encontrados.
        /// </summary>
        public static List<Vb6FormInfo> ScanDirectory(string rootDir)
        {
            if (string.IsNullOrWhiteSpace(rootDir))
                throw new ArgumentException("rootDir vacío.");

            if (!Directory.Exists(rootDir))
                throw new DirectoryNotFoundException(rootDir);

            var results = new List<Vb6FormInfo>();

            foreach (var frmPath in Directory.GetFiles(rootDir, "*.frm", SearchOption.AllDirectories))
            {
                var module = InferModule(rootDir, frmPath);
                var txt = ReadTextBestEffort(frmPath);

                var vbName = ExtractVbName(txt) ?? Path.GetFileNameWithoutExtension(frmPath);
                var caption = ExtractCaption(txt);

                results.Add(new Vb6FormInfo
                {
                    FilePath = frmPath,
                    VbName = vbName,
                    Caption = caption ?? "",
                    Module = module ?? ""
                });
            }

            // Unificamos por VB_Name (si hay duplicados, nos quedamos con el primero con caption no vacío)
            return results
                .GroupBy(r => (r.VbName ?? "").Trim(), StringComparer.OrdinalIgnoreCase)
                .Select(g => g.OrderByDescending(x => !string.IsNullOrWhiteSpace(x.Caption)).First())
                .OrderBy(x => x.VbName, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        /// <summary>
        /// Genera suggestions.csv en outputDir.
        /// NOTA: Candidate_CSharpForm queda vacío y Score a 0 para que luego se vaya rellenando.
        /// </summary>
        public static string WriteSuggestionsCsv(IEnumerable<Vb6FormInfo> forms, string outputDir)
        {
            if (forms == null) throw new ArgumentNullException(nameof(forms));
            EnsureDir(outputDir);

            var path = Path.Combine(outputDir, "suggestions.csv");

            // Cabecera esperada por LegacyCsvLoader
            var sb = new StringBuilder();
            sb.AppendLine("VB6_Form,VB6_Caption,Candidate_CSharpForm,CSharp_Text,Score(0-100)");

            foreach (var f in forms)
            {
                sb.Append(EscapeCsv(f.VbName)).Append(",");
                sb.Append(EscapeCsv(f.Caption)).Append(",");
                sb.Append(EscapeCsv("")).Append(",");     // Candidate_CSharpForm
                sb.Append(EscapeCsv("")).Append(",");     // CSharp_Text
                sb.Append("0").AppendLine();              // Score(0-100)
            }

            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
            return path;
        }

        /// <summary>
        /// Genera pendientes_legacy.csv en outputDir.
        /// </summary>
        public static string WritePendientesLegacyCsv(IEnumerable<Vb6FormInfo> forms, string outputDir)
        {
            if (forms == null) throw new ArgumentNullException(nameof(forms));
            EnsureDir(outputDir);

            var path = Path.Combine(outputDir, "pendientes_legacy.csv");

            var sb = new StringBuilder();
            sb.AppendLine("VB6_Form,Caption,Module,SuggestedForm,Status,Score");

            foreach (var f in forms)
            {
                sb.Append(EscapeCsv(f.VbName)).Append(",");
                sb.Append(EscapeCsv(f.Caption)).Append(",");
                sb.Append(EscapeCsv(f.Module)).Append(",");
                sb.Append(EscapeCsv("")).Append(",");           // SuggestedForm
                sb.Append(EscapeCsv("Pendiente")).Append(",");  // Status
                sb.Append("0").AppendLine();                    // Score
            }

            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
            return path;
        }

        /// <summary>
        /// Helper de alto nivel: escanea y escribe ambos CSV.
        /// </summary>
        public static (string suggestionsCsv, string pendientesCsv, int formsCount) GenerateAll(string vb6RootDir, string outputDir)
        {
            var forms = ScanDirectory(vb6RootDir);
            var s1 = WriteSuggestionsCsv(forms, outputDir);
            var s2 = WritePendientesLegacyCsv(forms, outputDir);
            return (s1, s2, forms.Count);
        }

        private static string ExtractVbName(string txt)
        {
            if (string.IsNullOrEmpty(txt)) return null;
            var m = RxVbName.Match(txt);
            return m.Success ? (m.Groups["n"].Value ?? "").Trim() : null;
        }

        private static string ExtractCaption(string txt)
        {
            if (string.IsNullOrEmpty(txt)) return null;

            // La caption puede venir como:
            // Caption         =   "Texto"
            // Caption         =   $"..."
            // Caption         =   Chr$(...) & "..."
            // Aquí nos quedamos con el caso típico con comillas.
            var m = RxCaption.Match(txt);
            if (!m.Success) return null;

            var raw = (m.Groups["v"].Value ?? "").Trim();

            // Caso típico: "Clientes"
            if (raw.StartsWith("\"") && raw.EndsWith("\"") && raw.Length >= 2)
                return raw.Substring(1, raw.Length - 2);

            // Caso con espacios y prefijos: =   "Clientes"
            var firstQuote = raw.IndexOf('\"');
            if (firstQuote >= 0)
            {
                var lastQuote = raw.LastIndexOf('\"');
                if (lastQuote > firstQuote)
                    return raw.Substring(firstQuote + 1, lastQuote - firstQuote - 1);
            }

            return raw;
        }

        private static string InferModule(string rootDir, string frmPath)
        {
            try
            {
                var rel = frmPath.Substring(rootDir.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                var first = rel.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).FirstOrDefault();
                if (string.IsNullOrWhiteSpace(first)) return "";
                // Si el .frm está directamente en raíz, módulo vacío
                if (string.Equals(first, Path.GetFileName(frmPath), StringComparison.OrdinalIgnoreCase))
                    return "";
                return first;
            }
            catch
            {
                return "";
            }
        }

        private static string ReadTextBestEffort(string path)
        {
            // VB6 suele estar en Windows-1252
            byte[] bytes = File.ReadAllBytes(path);

            // Intento 1: 1252
            try
            {
                var enc = Encoding.GetEncoding(1252);
                return enc.GetString(bytes);
            }
            catch { }

            // Intento 2: UTF8
            try
            {
                return Encoding.UTF8.GetString(bytes);
            }
            catch { }

            // Intento 3: default
            try
            {
                return Encoding.Default.GetString(bytes);
            }
            catch { }

            return "";
        }

        private static void EnsureDir(string dir)
        {
            if (string.IsNullOrWhiteSpace(dir))
                throw new ArgumentException("outputDir vacío.");

            if (!Directory.Exists(dir))
                Directory.CreateDirectory(dir);
        }

        private static string EscapeCsv(string value)
        {
            value = value ?? "";
            bool mustQuote = value.IndexOf(',') >= 0 || value.IndexOf(';') >= 0 || value.IndexOf('"') >= 0 || value.IndexOf('\n') >= 0 || value.IndexOf('\r') >= 0;

            if (!mustQuote) return value;

            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
    }
}
