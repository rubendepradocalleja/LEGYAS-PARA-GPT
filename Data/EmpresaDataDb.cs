using System;
using System.IO;

namespace LEGYAS.Data
{
    public static class EmpresaDataDb
    {
        public static string GetEmpresaDbPath(string empresaCodigo)
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var datosDir = Path.Combine(baseDir, "Datos");
            Directory.CreateDirectory(datosDir);

            var safe = MakeSafeFileToken(empresaCodigo);
            return Path.Combine(datosDir, $"EMP_{safe}.mdb");
        }

        public static void EnsureEmpresaDbExists(string empresaCodigo)
        {
            var target = GetEmpresaDbPath(empresaCodigo);
            if (File.Exists(target)) return;

            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var datosDir = Path.Combine(baseDir, "Datos");

            // Plantilla: priorizamos BDPARAM.MDB (es la que LEGYAS busca primero como “main”).
            var candidates = new[]
            {
                Path.Combine(datosDir, "BDPARAM.MDB"),
                Path.Combine(datosDir, "BDPARAM.mdb"),
                Path.Combine(datosDir, "SAMOA.mdb"),
                Path.Combine(datosDir, "Template.accdb"),
                Path.Combine(datosDir, "Template.mdb"),
            };

            string template = null;
            foreach (var c in candidates)
            {
                if (File.Exists(c)) { template = c; break; }
            }

            if (template == null)
                throw new FileNotFoundException("No se encontró plantilla en Datos (BDPARAM.MDB / SAMOA.mdb / Template.accdb).");

            File.Copy(template, target, overwrite: false);
        }

        public static void SwitchToEmpresa(string empresaCodigo)
        {
            if (string.IsNullOrWhiteSpace(empresaCodigo))
                throw new ArgumentException("empresaCodigo vacío", nameof(empresaCodigo));

            EnsureEmpresaDbExists(empresaCodigo);

            var path = GetEmpresaDbPath(empresaCodigo);
            var cs = AccessConnectionFactory.BuildForFile(path);

            DbSession.Set(path, cs);
        }

        private static string MakeSafeFileToken(string s)
        {
            s = (s ?? "").Trim();
            if (s.Length == 0) return "SIN_CODIGO";

            foreach (var c in Path.GetInvalidFileNameChars())
                s = s.Replace(c, '_');

            s = s.Replace(' ', '_');

            return s;
        }
    }
}
