using System;
using System.IO;
using System.Text;

using LEGYAS.Core;

namespace LEGYAS.Updates
{
    public sealed class UpdateRegisterResult
    {
        public string FolderPath { get; set; }
        public string ManifestPath { get; set; }
    }

    public static class UpdateRegistry
    {
        public static UpdateRegisterResult Register(UpdatePackageInfo info)
        {
            if (info == null) throw new ArgumentNullException(nameof(info));

            AppPaths.EnsureUpdatesDir();

            var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            var safeName = MakeSafeFileName(info.DisplayName);
            var folder = Path.Combine(AppPaths.UpdatesDir, stamp + "_" + safeName);

            Directory.CreateDirectory(folder);

            var destFile = Path.Combine(folder, info.DisplayName);
            File.Copy(info.SourcePath, destFile, overwrite: true);

            var manifest = BuildManifestJson(info, destFile, folder);
            var manifestPath = Path.Combine(folder, "manifest.json");
            File.WriteAllText(manifestPath, manifest, Encoding.UTF8);

            return new UpdateRegisterResult { FolderPath = folder, ManifestPath = manifestPath };
        }

        private static string MakeSafeFileName(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "package";
            foreach (var c in Path.GetInvalidFileNameChars())
                s = s.Replace(c, '_');
            return s;
        }

        private static string Escape(string s)
        {
            if (s == null) return "";
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }

        private static string BuildManifestJson(UpdatePackageInfo info, string copiedPath, string folder)
        {
            var sb = new StringBuilder();
            sb.AppendLine("{");
            sb.AppendLine("  \"type\": \"" + info.Type + "\",");
            sb.AppendLine("  \"displayName\": \"" + Escape(info.DisplayName) + "\",");
            sb.AppendLine("  \"sourcePath\": \"" + Escape(info.SourcePath) + "\",");
            sb.AppendLine("  \"copiedPath\": \"" + Escape(copiedPath) + "\",");
            sb.AppendLine("  \"detectedVersion\": \"" + Escape(info.DetectedVersion) + "\",");
            sb.AppendLine("  \"sizeBytes\": " + info.SizeBytes + ",");
            sb.AppendLine("  \"registeredAt\": \"" + DateTime.Now.ToString("o") + "\",");
            sb.AppendLine("  \"entries\": [");
            for (int i = 0; i < info.Entries.Count; i++)
            {
                var comma = (i < info.Entries.Count - 1) ? "," : "";
                sb.AppendLine("    \"" + Escape(info.Entries[i]) + "\"" + comma);
            }
            sb.AppendLine("  ]");
            sb.AppendLine("}");
            return sb.ToString();
        }
    }
}
