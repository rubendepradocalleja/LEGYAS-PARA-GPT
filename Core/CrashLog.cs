using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace LEGYAS.Core
{
    public static class CrashLog
    {
        private static int _installed;

        public static void Install()
        {
            if (Interlocked.Exchange(ref _installed, 1) == 1) return;

            try
            {
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += (s, e) => Handle(e.Exception, "UI ThreadException");
                AppDomain.CurrentDomain.UnhandledException += (s, e) =>
                    Handle(e.ExceptionObject as Exception ?? new Exception("UnhandledException (non-Exception)"), "AppDomain.UnhandledException");
            }
            catch { }
        }

        private static void Handle(Exception ex, string origin)
        {
            try
            {
                var dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "LEGYAS",
                    "Logs");

                Directory.CreateDirectory(dir);

                var file = Path.Combine(dir, $"crash_{DateTime.Now:yyyyMMdd_HHmmss}.txt");
                File.WriteAllText(file, BuildReport(ex, origin), Encoding.UTF8);

                MessageBox.Show(
                    "Se ha producido un error.\n\n" +
                    "Se ha guardado un informe para QA en:\n" + file + "\n\n" +
                    "Pásame ese fichero y lo cerramos con parche mínimo.",
                    "LEGYAS - Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            catch
            {
                try { MessageBox.Show(ex?.ToString() ?? "Error desconocido", "LEGYAS - Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
                catch { }
            }
        }

        private static string BuildReport(Exception ex, string origin)
        {
            var sb = new StringBuilder();
            sb.AppendLine("LEGYAS - CRASH REPORT");
            sb.AppendLine("Origin: " + origin);
            sb.AppendLine("When  : " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("Machine: " + Environment.MachineName);
            sb.AppendLine("User   : " + Environment.UserName);
            sb.AppendLine("OS     : " + Environment.OSVersion);
            sb.AppendLine("64-bit : " + Environment.Is64BitOperatingSystem);
            sb.AppendLine("CLR    : " + Environment.Version);
            sb.AppendLine("------------------------------------------------------------");
            sb.AppendLine(ex?.ToString() ?? "null exception");
            return sb.ToString();
        }
    }
}
