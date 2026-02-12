// Archivo: Data/DbSession.cs
// Propósito: mantener (en memoria) la BD seleccionada (V_SIRIO.accdb) para que los módulos la reutilicen.
// UPDATE SALTO GIGANTE: persistimos última BD en %APPDATA%\LEGYAS\settings.json

using System;
using System.IO;
using LEGYAS.Core;

namespace LEGYAS.Data
{
    public static class DbSession
    {
        public static string CurrentFilePath { get; private set; }
        public static string CurrentConnectionString { get; private set; }

        public static bool IsReady => !string.IsNullOrWhiteSpace(CurrentConnectionString);

        public static void Set(string filePath, string connectionString)
        {
            CurrentFilePath = filePath;
            CurrentConnectionString = connectionString;

            // Persistimos para próximo arranque
            try
            {
                var s = LocalSettings.Load();
                s.LastDataFilePath = filePath;
                s.Save();
            }
            catch
            {
                // no rompemos
            }
        }

        /// <summary>
        /// Intenta restaurar la última BD usada. Devuelve true si queda lista.
        /// </summary>
        public static bool TryRestoreLast()
        {
            try
            {
                var s = LocalSettings.Load();
                var path = (s.LastDataFilePath ?? "").Trim();

                if (string.IsNullOrWhiteSpace(path))
                    return false;

                if (!File.Exists(path))
                    return false;

                var cs = AccessConnectionFactory.BuildForFile(path);
                Set(path, cs);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static AccessDb OpenDb()
        {
            if (!IsReady)
                throw new InvalidOperationException("No hay BD seleccionada. Abre primero DB Explorer y selecciona V_SIRIO.accdb.");
            return new AccessDb(CurrentConnectionString);
        }
    }
}
