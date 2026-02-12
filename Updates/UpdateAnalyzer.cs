using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace LEGYAS.Updates
{
    public sealed class UpdatePackageInfo
    {
        public UpdatePackageType Type { get; set; }
        public string SourcePath { get; set; }
        public string DisplayName { get; set; }
        public string DetectedVersion { get; set; }
        public List<string> Entries { get; set; } = new List<string>();
        public long SizeBytes { get; set; }
    }

    public static class UpdateAnalyzer
    {
        public static UpdatePackageInfo Analyze(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentNullException(nameof(path));
            if (!File.Exists(path)) throw new FileNotFoundException(path);

            var info = new UpdatePackageInfo
            {
                SourcePath = path,
                DisplayName = Path.GetFileName(path),
                SizeBytes = new FileInfo(path).Length,
                Type = UpdatePackageType.Unknown
            };

            var ext = Path.GetExtension(path).ToLowerInvariant();

            if (ext == ".dat")
            {
                info.Type = UpdatePackageType.TarifaDat;
                info.DetectedVersion = TryDetectTarifaDatVersion(path);
                return info;
            }

            if (ext == ".zip")
            {
                using (var z = ZipFile.OpenRead(path))
                {
                    info.Entries = z.Entries
                        .Where(e => !string.IsNullOrWhiteSpace(e.FullName) && !e.FullName.EndsWith("/"))
                        .Select(e => e.FullName)
                        .ToList();
                }

                // Baremo ACES típico: 5 ficheros exactos (sin extensión)
                var baremoSet = new HashSet<string>(new[] { "BARMO", "BAROPB", "LIBES", "OPBLIBES", "MODELOS" },
                    StringComparer.OrdinalIgnoreCase);

                if (info.Entries.Count >= 5 && baremoSet.IsSubsetOf(new HashSet<string>(info.Entries, StringComparer.OrdinalIgnoreCase)))
                {
                    info.Type = UpdatePackageType.BaremoAces;
                    info.DetectedVersion = TryDetectBaremoVersionFromZip(path);
                    return info;
                }

                // Tarifa PR completa: zip con 1 entrada grande sin extensión o nombre "Tarifa_PR_Completa_..."
                if (info.Entries.Count == 1)
                {
                    var only = info.Entries[0];
                    if (only.IndexOf("tarifa", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        info.Type = UpdatePackageType.TarifaPrCompleta;
                        info.DetectedVersion = TryDetectTarifaPrVersionFromZip(path, only);
                        return info;
                    }
                }

                info.Type = UpdatePackageType.Unknown;
                return info;
            }

            info.Type = UpdatePackageType.Unknown;
            return info;
        }

        private static string TryDetectBaremoVersionFromZip(string zipPath)
        {
            // No siempre viene, pero intentamos sacar algo del nombre del zip.
            var name = Path.GetFileNameWithoutExtension(zipPath) ?? "";
            return name.Trim();
        }

        private static string TryDetectTarifaPrVersionFromZip(string zipPath, string entry)
        {
            var name = Path.GetFileNameWithoutExtension(zipPath) ?? "";
            return name.Trim();
        }

        private static string TryDetectTarifaDatVersion(string datPath)
        {
            // Intento rápido: leer los primeros ~60 chars.
            try
            {
                using (var fs = new FileStream(datPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var sr = new StreamReader(fs, System.Text.Encoding.GetEncoding("ISO-8859-1"), true, 1024, leaveOpen: false))
                {
                    var line = sr.ReadLine();
                    if (string.IsNullOrWhiteSpace(line)) return null;
                    line = line.Trim();
                    if (line.Length > 60) line = line.Substring(0, 60);
                    return line;
                }
            }
            catch
            {
                return null;
            }
        }
    }
}
