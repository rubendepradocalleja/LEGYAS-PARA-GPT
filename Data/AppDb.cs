using System;
using System.IO;
using System.Windows.Forms;

namespace LEGYAS.Data
{
    public static class AppDb
    {
        public static string ResolveMainDbPath()
        {
            // 0) Si ya hay una BD principal seleccionada por DbSession, ESA es la verdad.
            try
            {
                if (DbSession.IsReady &&
                    !string.IsNullOrWhiteSpace(DbSession.CurrentFilePath) &&
                    File.Exists(DbSession.CurrentFilePath))
                {
                    return DbSession.CurrentFilePath;
                }
            }
            catch { }

            // 1) Variable de entorno (fallback)
            var env = Environment.GetEnvironmentVariable("LEGYAS_DB");
            if (!string.IsNullOrWhiteSpace(env) && File.Exists(env)) return env;

            // 2) Legacy (fallback)
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;

            var c1 = Path.Combine(baseDir, "Datos", "BDPARAM.MDB");
            if (File.Exists(c1)) return c1;

            var c2 = Path.Combine(baseDir, "BDPARAM.MDB");
            if (File.Exists(c2)) return c2;

            var c3 = Path.Combine(baseDir, "Datos", "SAMOA.mdb");
            if (File.Exists(c3)) return c3;

            var c4 = Path.Combine(baseDir, "SAMOA.mdb");
            if (File.Exists(c4)) return c4;

            MessageBox.Show(
                "No se encontró la base de datos.\n\n" +
                "Solución:\n" +
                "- Ejecuta el asistente de BD (se abre al arrancar), o\n" +
                "- Coloca Template.accdb en Datos\\Template.accdb\n\n" +
                "o define la variable LEGYAS_DB apuntando a tu .accdb/.mdb.",
                "LEGYAS",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);

            return null;
        }
    }
}
