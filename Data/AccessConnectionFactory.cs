// File: Data/AccessConnectionFactory.cs
using System;
using System.Data;
using System.Data.OleDb;
using System.IO;

namespace LEGYAS.Data
{
    /// <summary>
    /// Circuito único para Access (MDB) vía OleDb (ACE/Jet).
    /// IMPORTANTE: este proyecto ya referenciaba AccessConnectionFactory.BuildForFile(...)
    /// así que se mantiene esa API para no romper llamadas existentes.
    /// Compatible con C# 7.3.
    /// </summary>
    internal static class AccessConnectionFactory
    {
        private const string AceProvider = "Microsoft.ACE.OLEDB.12.0";
        private const string JetProvider = "Microsoft.Jet.OLEDB.4.0";

        /// <summary>
        /// Devuelve la cadena de conexión correcta para un archivo MDB.
        /// Mantiene compatibilidad con el código existente (BuildForFile).
        /// </summary>
        public static string BuildForFile(string mdbPath)
        {
            if (string.IsNullOrWhiteSpace(mdbPath))
                throw new ArgumentException("mdbPath vacío", nameof(mdbPath));

            if (!File.Exists(mdbPath))
                throw new FileNotFoundException("No existe el MDB", mdbPath);

            // Preferimos ACE, y si no está disponible, Jet.
            var ace = BuildConnString(AceProvider, mdbPath);
            if (CanOpen(ace)) return ace;

            var jet = BuildConnString(JetProvider, mdbPath);
            if (CanOpen(jet)) return jet;

            // Si no podemos validar abriendo, devolvemos ACE por defecto (más común),
            // pero informamos con excepción para evitar fallos silenciosos.
            throw new InvalidOperationException(
                "No se pudo construir una cadena de conexión válida (ACE/Jet). " +
                "Instala 'Microsoft Access Database Engine' o revisa permisos/bloqueos del archivo.");
        }

        /// <summary>
        /// Abre una conexión OleDb ya abierta al MDB.
        /// </summary>
        public static OleDbConnection Open(string mdbPath)
        {
            var cs = BuildForFile(mdbPath);
            var c = new OleDbConnection(cs);
            c.Open();
            return c;
        }

        private static string BuildConnString(string provider, string mdbPath)
        {
            return string.Format("Provider={0};Data Source={1};Persist Security Info=False;", provider, mdbPath);
        }

        private static bool CanOpen(string connString)
        {
            try
            {
                using (var c = new OleDbConnection(connString))
                {
                    c.Open();
                    using (var cmd = c.CreateCommand())
                    {
                        cmd.CommandType = CommandType.Text;
                        cmd.CommandText = "SELECT 1";
                        cmd.ExecuteScalar();
                    }
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }
    }
}
