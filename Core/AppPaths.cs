using System;
using System.IO;

namespace LEGYAS.Core
{
    /// <summary>
    /// Rutas estándar de la app (para assets/imagenes/updates).
    /// </summary>
    public static class AppPaths
    {
        public static string BaseDir => AppDomain.CurrentDomain.BaseDirectory;

        public static string ImagesDir => Path.Combine(BaseDir, "Images");

        public static string UpdatesDir =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LEGYAS", "Updates");

        public static void EnsureImagesDir()
        {
            try { Directory.CreateDirectory(ImagesDir); } catch { }
        }

        public static void EnsureUpdatesDir()
        {
            try { Directory.CreateDirectory(UpdatesDir); } catch { }
        }
    }
}
