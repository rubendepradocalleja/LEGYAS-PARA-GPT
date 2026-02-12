using System;
using System.IO;

namespace LEGYAS.Data
{
    /// <summary>
    /// Resolver/asegurar BDPARAM.MDB (parámetros/config) de forma robusta.
    /// - Busca en: env var, ProgramData, junto al exe, exe\Datos y subiendo carpetas (dev).
    /// - Ensure(): copia una fuente encontrada a ProgramData\LEGYAS\Datos.
    /// </summary>
    public static class BdParamDb
    {
        public static string ResolvePath()
        {
            // 0) Variable de entorno (opcional)
            try
            {
                var env = Environment.GetEnvironmentVariable("LEGYAS_BDPARAM_DB");
                if (!string.IsNullOrWhiteSpace(env) && File.Exists(env)) return env;
            }
            catch { }

            // 1) ProgramData\LEGYAS\Datos
            try
            {
                var pd = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                    "LEGYAS", "Datos");

                var p1 = Path.Combine(pd, "BDPARAM.MDB");
                if (File.Exists(p1)) return p1;
                var p2 = Path.Combine(pd, "BDPARAM.mdb");
                if (File.Exists(p2)) return p2;
            }
            catch { }

            // 2) Legacy junto al exe (y Datos\)
            try
            {
                var baseDir = AppDomain.CurrentDomain.BaseDirectory;

                var p1 = Path.Combine(baseDir, "Datos", "BDPARAM.MDB");
                if (File.Exists(p1)) return p1;
                var p2 = Path.Combine(baseDir, "Datos", "BDPARAM.mdb");
                if (File.Exists(p2)) return p2;

                var p3 = Path.Combine(baseDir, "BDPARAM.MDB");
                if (File.Exists(p3)) return p3;
                var p4 = Path.Combine(baseDir, "BDPARAM.mdb");
                if (File.Exists(p4)) return p4;

                // Dev: subir carpetas buscando Datos\BDPARAM.MDB
                var dev = TryFindInParents(baseDir, Path.Combine("Datos", "BDPARAM.MDB"));
                if (!string.IsNullOrWhiteSpace(dev) && File.Exists(dev)) return dev;

                var dev2 = TryFindInParents(baseDir, Path.Combine("Datos", "BDPARAM.mdb"));
                if (!string.IsNullOrWhiteSpace(dev2) && File.Exists(dev2)) return dev2;
            }
            catch { }

            return null;
        }

        public static string Ensure()
        {
            var existing = ResolvePath();
            if (!string.IsNullOrWhiteSpace(existing) && File.Exists(existing)) return existing;

            string source = null;
            try
            {
                var baseDir = AppDomain.CurrentDomain.BaseDirectory;

                var c1 = Path.Combine(baseDir, "Datos", "BDPARAM.MDB");
                var c2 = Path.Combine(baseDir, "Datos", "BDPARAM.mdb");
                var c3 = Path.Combine(baseDir, "BDPARAM.MDB");
                var c4 = Path.Combine(baseDir, "BDPARAM.mdb");

                if (File.Exists(c1)) source = c1;
                else if (File.Exists(c2)) source = c2;
                else if (File.Exists(c3)) source = c3;
                else if (File.Exists(c4)) source = c4;

                if (string.IsNullOrWhiteSpace(source))
                {
                    var dev = TryFindInParents(baseDir, Path.Combine("Datos", "BDPARAM.MDB"));
                    if (!string.IsNullOrWhiteSpace(dev) && File.Exists(dev)) source = dev;
                    else
                    {
                        var dev2 = TryFindInParents(baseDir, Path.Combine("Datos", "BDPARAM.mdb"));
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

                var dest = Path.Combine(destDir, "BDPARAM.MDB");
                File.Copy(source, dest, overwrite: true);
                return dest;
            }
            catch
            {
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
