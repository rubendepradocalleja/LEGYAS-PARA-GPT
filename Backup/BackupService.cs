using System;
using System.IO;

namespace LEGYAS
{
    /// <summary>
    /// Copias de seguridad simples (nivel VBSIR): copia los MDB principales a /Backups con marca temporal.
    /// No bloquea el programa: cualquier fallo debe ser capturado por el llamador.
    /// </summary>
    public static class BackupService
    {
        /// <summary>
        /// Crea una copia de seguridad de un archivo, devolviendo la ruta del backup creado.
        /// </summary>
        public static string BackupFile(string sourceFilePath, string backupsRootFolder)
        {
            if (string.IsNullOrWhiteSpace(sourceFilePath))
                throw new ArgumentException("Ruta origen vacía.", nameof(sourceFilePath));

            if (!File.Exists(sourceFilePath))
                throw new FileNotFoundException("No existe el archivo a copiar.", sourceFilePath);

            if (string.IsNullOrWhiteSpace(backupsRootFolder))
                throw new ArgumentException("Ruta de backups vacía.", nameof(backupsRootFolder));

            Directory.CreateDirectory(backupsRootFolder);

            string fileName = Path.GetFileName(sourceFilePath);
            string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string destName = $"{Path.GetFileNameWithoutExtension(fileName)}_{stamp}{Path.GetExtension(fileName)}";
            string destPath = Path.Combine(backupsRootFolder, destName);

            File.Copy(sourceFilePath, destPath, true);
            return destPath;
        }

        /// <summary>
        /// Limpia backups antiguos dejando máximo "maxFiles" copias más recientes por patrón.
        /// </summary>
        public static void PruneOldBackups(string backupsRootFolder, string searchPattern, int maxFiles)
        {
            if (maxFiles <= 0) return;
            if (string.IsNullOrWhiteSpace(backupsRootFolder)) return;
            if (!Directory.Exists(backupsRootFolder)) return;

            var di = new DirectoryInfo(backupsRootFolder);
            var files = di.GetFiles(searchPattern, SearchOption.TopDirectoryOnly);
            Array.Sort(files, (a, b) => b.LastWriteTimeUtc.CompareTo(a.LastWriteTimeUtc)); // desc

            for (int i = maxFiles; i < files.Length; i++)
            {
                try { files[i].Delete(); } catch { /* no bloqueamos */ }
            }
        }
    }
}
