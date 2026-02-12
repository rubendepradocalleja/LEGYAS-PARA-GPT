using System;
using System.IO;

namespace LEGYAS.Data
{
    /// <summary>
    /// Binder seguro: NO borra DbSession y NO deja código inalcanzable.
    /// Si quieres por-empresa (V_SIRIO_EMP_{id}.accdb) activas UsePerEmpresaDbFiles=true.
    /// </summary>
    public static class EmpresaDbBinder
    {
        private static bool _installed;

        public static bool UsePerEmpresaDbFiles { get; set; } = false;
        public static string PerEmpresaPattern { get; set; } = "V_SIRIO_EMP_{0}.accdb";

        public static void Install()
        {
            if (_installed) return;
            _installed = true;

            try { global::LEGYAS.AppState.EmpresaChanged += Apply; } catch { }
            Apply();
        }

        private static void Apply()
        {
            // NUNCA vaciar DbSession: eso rompe TODO el circuito.
            if (!DbSession.IsReady)
            {
                DbSession.TryRestoreLast();
            }

            if (!DbSession.IsReady) return;
            if (!UsePerEmpresaDbFiles) return;
            if (!global::LEGYAS.AppState.HasEmpresa) return;

            try
            {
                var current = DbSession.CurrentFilePath ?? "";
                var baseDir = "";

                if (!string.IsNullOrWhiteSpace(current))
                    baseDir = Path.GetDirectoryName(current) ?? "";

                if (string.IsNullOrWhiteSpace(baseDir))
                    baseDir = AppDomain.CurrentDomain.BaseDirectory;

                var candidate = Path.Combine(baseDir, string.Format(PerEmpresaPattern, global::LEGYAS.AppState.EmpresaId));
                if (!File.Exists(candidate)) return;

                if (!string.IsNullOrWhiteSpace(current) &&
                    string.Equals(Path.GetFullPath(candidate), Path.GetFullPath(current), StringComparison.OrdinalIgnoreCase))
                    return;

                var cs = AccessConnectionFactory.BuildForFile(candidate);
                DbSession.Set(candidate, cs);
            }
            catch
            {
                // Silencioso para no bloquear arranque
            }
        }
    }
}
