using System;
using System.IO;

namespace LEGYAS
{
    /// <summary>
    /// Configuración mínima para backups (rutas y última ejecución automática).
    /// Se guarda en %APPDATA%\LEGYAS\backup.cfg
    /// Formato: key=value por línea.
    /// </summary>
    public static class BackupConfig
    {
        private static string ConfigFolder
        {
            get
            {
                string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                return Path.Combine(appData, "LEGYAS");
            }
        }

        private static string ConfigPath => Path.Combine(ConfigFolder, "backup.cfg");
        private static string LastAutoPath => Path.Combine(ConfigFolder, "last_auto_backup.txt");

        public static void EnsureFolder()
        {
            Directory.CreateDirectory(ConfigFolder);
        }

        public static void SavePaths(string samoaMdb, string bdparamMdb, string destinoBackups)
        {
            EnsureFolder();

            using (var sw = new StreamWriter(ConfigPath, false))
            {
                sw.WriteLine("samoa=" + (samoaMdb ?? "").Trim());
                sw.WriteLine("bdparam=" + (bdparamMdb ?? "").Trim());
                sw.WriteLine("destino=" + (destinoBackups ?? "").Trim());
            }
        }

        public static void LoadPaths(out string samoaMdb, out string bdparamMdb, out string destinoBackups)
        {
            samoaMdb = "";
            bdparamMdb = "";
            destinoBackups = "";

            try
            {
                if (!File.Exists(ConfigPath)) return;

                foreach (var line in File.ReadAllLines(ConfigPath))
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    int idx = line.IndexOf('=');
                    if (idx <= 0) continue;

                    string key = line.Substring(0, idx).Trim().ToLowerInvariant();
                    string val = line.Substring(idx + 1).Trim();

                    if (key == "samoa") samoaMdb = val;
                    else if (key == "bdparam") bdparamMdb = val;
                    else if (key == "destino") destinoBackups = val;
                }
            }
            catch
            {
                // Nunca rompemos por config
            }
        }

        public static bool WasAutoBackupDoneToday()
        {
            try
            {
                if (!File.Exists(LastAutoPath)) return false;
                string s = (File.ReadAllText(LastAutoPath) ?? "").Trim();
                return string.Equals(s, DateTime.Today.ToString("yyyy-MM-dd"), StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        public static void MarkAutoBackupDoneToday()
        {
            try
            {
                EnsureFolder();
                File.WriteAllText(LastAutoPath, DateTime.Today.ToString("yyyy-MM-dd"));
            }
            catch
            {
                // Silencioso
            }
        }
    }
}
