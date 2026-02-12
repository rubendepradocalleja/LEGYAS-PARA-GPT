using System;
using System.IO;
using System.Windows.Forms;
using LEGYAS.Data;

namespace LEGYAS
{
    /// <summary>
    /// Flujo "cliente" para la BD principal:
    /// - Nunca abre DbExplorerForm en el arranque.
    /// - Intenta restaurar la última BD (DbSession.TryRestoreLast).
    /// - Si no, autodetecta en rutas típicas.
    /// - Si no existe, abre un asistente de primera ejecución para crear/seleccionar.
    ///
    /// Deja DbSession listo (connection string configurada).
    /// </summary>
    public static class DatabaseBootstrapper
    {
        public const string DefaultDbFileName = "V_SIRIO.accdb";

        public static string DefaultDataDir =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "LEGYAS", "Datos");

        public static string[] GetCandidateDbPaths()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            return new[]
            {
                Path.Combine(DefaultDataDir, DefaultDbFileName),
                Path.Combine(baseDir, DefaultDbFileName),
                Path.Combine(baseDir, "Datos", DefaultDbFileName),
            };
        }

        public static string EnsureMainDatabase(IWin32Window owner)
        {
            // 0) Ya lista / restaurar última
            if (DbSession.IsReady || DbSession.TryRestoreLast())
                return DbSession.CurrentFilePath;

            // 1) Autodetección
            foreach (var p in GetCandidateDbPaths())
            {
                if (File.Exists(p))
                {
                    UseAsMainDb(p);
                    return p;
                }
            }

            // 2) Asistente primera ejecución
            string selected;
            using (var f = new SetupMainDatabaseForm())
            {
                var dr = (owner == null) ? f.ShowDialog() : f.ShowDialog(owner);
                if (dr != DialogResult.OK)
                    throw new InvalidOperationException("No se seleccionó ni creó una base de datos principal.");

                selected = f.SelectedDatabasePath;
            }

            if (string.IsNullOrWhiteSpace(selected) || !File.Exists(selected))
                throw new FileNotFoundException("La BD principal no existe tras el asistente.", selected);

            UseAsMainDb(selected);
            return selected;
        }

        public static void UseAsMainDb(string accdbOrMdbPath)
        {
            var cs = AccessConnectionFactory.BuildForFile(accdbOrMdbPath);
            DbSession.Set(accdbOrMdbPath, cs);
        }

        public static void CreateFromTemplate(string templateAccdbPath, string targetAccdbPath)
        {
            if (string.IsNullOrWhiteSpace(templateAccdbPath))
                throw new ArgumentException("Plantilla vacía.", nameof(templateAccdbPath));

            if (!File.Exists(templateAccdbPath))
                throw new FileNotFoundException("No existe plantilla accdb.", templateAccdbPath);

            EnsureDirectory(Path.GetDirectoryName(targetAccdbPath));
            File.Copy(templateAccdbPath, targetAccdbPath, overwrite: true);
        }

        private static void EnsureDirectory(string dir)
        {
            if (string.IsNullOrWhiteSpace(dir)) return;
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        }
    }
}
