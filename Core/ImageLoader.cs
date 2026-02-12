using System;
using System.Drawing;
using System.IO;

namespace LEGYAS.Core
{
    /// <summary>
    /// Carga imágenes desde /Images (al lado del .exe) con fallback seguro.
    /// </summary>
    public static class ImageLoader
    {
        public static Image TryLoad(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName)) return null;

            try
            {
                AppPaths.EnsureImagesDir();
                var path = Path.Combine(AppPaths.ImagesDir, fileName);

                if (!File.Exists(path))
                    return null;

                // Evita bloquear el fichero en disco
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    return Image.FromStream(fs);
                }
            }
            catch
            {
                return null;
            }
        }
    }
}
