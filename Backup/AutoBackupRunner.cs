using System;
using System.IO;

namespace LEGYAS
{
    /// <summary>
    /// Ejecuta un backup automático 1 vez al día (silencioso).
    /// Usa rutas guardadas por BackupForm (BackupConfig).
    /// </summary>
    public static class AutoBackupRunner
    {
        /// <summary>
        /// Intenta ejecutar el backup automático diario.
        /// - Silencioso (sin MessageBox)
        /// - Nunca lanza excepciones al llamador
        /// </summary>
        public static void TryRunDailyAutoBackup()
        {
            try
            {
                if (BackupConfig.WasAutoBackupDoneToday())
                    return;

                BackupConfig.LoadPaths(out string samoa, out string bdparam, out string destino);

                if (string.IsNullOrWhiteSpace(destino))
                {
                    // Por defecto: /Backups junto al EXE
                    destino = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Backups");
                }

                int ok = 0;

                if (!string.IsNullOrWhiteSpace(samoa) && File.Exists(samoa))
                {
                    BackupService.BackupFile(samoa, destino);
                    BackupService.PruneOldBackups(destino, "SAMOA_*.MDB", 30);
                    ok++;
                }

                if (!string.IsNullOrWhiteSpace(bdparam) && File.Exists(bdparam))
                {
                    BackupService.BackupFile(bdparam, destino);
                    BackupService.PruneOldBackups(destino, "BDPARAM_*.MDB", 30);
                    ok++;
                }

                // Solo marcamos si al menos una copia se hizo realmente
                if (ok > 0)
                {
                    BackupConfig.MarkAutoBackupDoneToday();
                }
            }
            catch
            {
                // Nunca impedimos que arranque LEGYAS
            }
        }
    }
}
