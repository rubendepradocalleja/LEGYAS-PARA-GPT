using System;
using System.IO;

namespace LEGYAS.Data
{
    /// <summary>
    /// Resolver/asegurar SAMOA.MDB (contabilidad) de forma robusta.
    /// - Busca en: env var, carpeta de BD principal, ProgramData, junto al exe, exe\Datos
    /// - En entorno de desarrollo, si no está copiado al bin, busca subiendo carpetas hasta encontrar Datos\SAMOA.mdb
    /// - Ensure(): copia una fuente encontrada a ProgramData\LEGYAS\Datos para estabilizar
    /// </summary>
    public static class SamoaDb
    {
        public static string ResolvePath()
        {
            // 0) Variable de entorno (opcional)
            try
            {
                var env = Environment.GetEnvironmentVariable("LEGYAS_SAMOA_DB");
                if (!string.IsNullOrWhiteSpace(env) && File.Exists(env)) return env;
            }
            catch { }

            // 1) Misma carpeta que la BD principal
            try
            {
                var main = AppDb.ResolveMainDbPath();
                if (!string.IsNullOrWhiteSpace(main))
                {
                    var dir = Path.GetDirectoryName(main);
                    if (!string.IsNullOrWhiteSpace(dir))
                    {
                        var p1 = Path.Combine(dir, "SAMOA.MDB");
                        if (File.Exists(p1)) return p1;
                        var p2 = Path.Combine(dir, "SAMOA.mdb");
                        if (File.Exists(p2)) return p2;
                    }
                }
            }
            catch { }

            // 2) ProgramData\LEGYAS\Datos
            try
            {
                var pd = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                    "LEGYAS", "Datos");

                var p1 = Path.Combine(pd, "SAMOA.MDB");
                if (File.Exists(p1)) return p1;
                var p2 = Path.Combine(pd, "SAMOA.mdb");
                if (File.Exists(p2)) return p2;
            }
            catch { }

            // 3) Legacy junto al exe (y Datos\)
            try
            {
                var baseDir = AppDomain.CurrentDomain.BaseDirectory;

                var p1 = Path.Combine(baseDir, "Datos", "SAMOA.MDB");
                if (File.Exists(p1)) return p1;
                var p2 = Path.Combine(baseDir, "Datos", "SAMOA.mdb");
                if (File.Exists(p2)) return p2;

                var p3 = Path.Combine(baseDir, "SAMOA.MDB");
                if (File.Exists(p3)) return p3;
                var p4 = Path.Combine(baseDir, "SAMOA.mdb");
                if (File.Exists(p4)) return p4;

                // 4) Dev: subir carpetas buscando Datos\SAMOA.mdb
                var dev = TryFindInParents(baseDir, Path.Combine("Datos", "SAMOA.mdb"));
                if (!string.IsNullOrWhiteSpace(dev) && File.Exists(dev)) return dev;

                var dev2 = TryFindInParents(baseDir, Path.Combine("Datos", "SAMOA.MDB"));
                if (!string.IsNullOrWhiteSpace(dev2) && File.Exists(dev2)) return dev2;
            }
            catch { }

            return null;
        }

        /// <summary>
        /// Intenta asegurar que haya un SAMOA en ProgramData (estable).
        /// Si no existe en ningún sitio y no se encuentra fuente, devuelve null.
        /// </summary>
        public static string Ensure()
        {
            var existing = ResolvePath();
            if (!string.IsNullOrWhiteSpace(existing) && File.Exists(existing)) return existing;

            // Buscar fuente legacy para copiar
            string source = null;
            try
            {
                var baseDir = AppDomain.CurrentDomain.BaseDirectory;
                var c1 = Path.Combine(baseDir, "Datos", "SAMOA.MDB");
                var c2 = Path.Combine(baseDir, "Datos", "SAMOA.mdb");
                var c3 = Path.Combine(baseDir, "SAMOA.MDB");
                var c4 = Path.Combine(baseDir, "SAMOA.mdb");

                if (File.Exists(c1)) source = c1;
                else if (File.Exists(c2)) source = c2;
                else if (File.Exists(c3)) source = c3;
                else if (File.Exists(c4)) source = c4;

                if (string.IsNullOrWhiteSpace(source))
                {
                    // Dev: subir carpetas buscando Datos\SAMOA.mdb
                    var dev = TryFindInParents(baseDir, Path.Combine("Datos", "SAMOA.mdb"));
                    if (!string.IsNullOrWhiteSpace(dev) && File.Exists(dev)) source = dev;
                    else
                    {
                        var dev2 = TryFindInParents(baseDir, Path.Combine("Datos", "SAMOA.MDB"));
                        if (!string.IsNullOrWhiteSpace(dev2) && File.Exists(dev2)) source = dev2;
                    }
                }
            }
            catch { }

            if (string.IsNullOrWhiteSpace(source) || !File.Exists(source))
                return null;

            try
            {
                var destDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                    "LEGYAS", "Datos");
                Directory.CreateDirectory(destDir);

                var dest = Path.Combine(destDir, "SAMOA.MDB");
                File.Copy(source, dest, overwrite: true);
                return dest;
            }
            catch
            {
                // Si no se puede copiar, devolvemos la fuente para abrir al menos en lectura.
                return source;
            }
        }

        private static string TryFindInParents(string startDir, string relativePath, int maxHops = 8)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(startDir) || string.IsNullOrWhiteSpace(relativePath))
                    return null;

                var d = startDir;
                for (int i = 0; i < maxHops; i++)
                {
                    try
                    {
                        var candidate = Path.Combine(d, relativePath);
                        if (File.Exists(candidate)) return candidate;
                    }
                    catch { }

                    var parent = Directory.GetParent(d);
                    if (parent == null) break;
                    d = parent.FullName;
                }
            }
            catch { }
            return null;
        }
    }
}
