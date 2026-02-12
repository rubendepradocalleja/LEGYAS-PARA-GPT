using System;
using System.Reflection;

namespace LEGYAS.Core
{
    public static class AppStateCompat
    {
        public static int GetEmpresaIdSafe()
        {
            try
            {
                return global::LEGYAS.AppState.EmpresaId;
            }
            catch { return 0; }
        }

        public static void TrySetEmpresaId(int empresaId)
        {
            try
            {
                var t = typeof(global::LEGYAS.AppState);
                var prop = t.GetProperty("EmpresaId", BindingFlags.Public | BindingFlags.Static);
                if (prop == null) return;

                // Si el setter es no público, lo invocamos con GetSetMethod(true)
                var set = prop.GetSetMethod(true);
                if (set != null)
                {
                    set.Invoke(null, new object[] { empresaId });
                    return;
                }

                // Si existiera un método tipo SetEmpresaId / SetEmpresa, lo usamos
                var m = t.GetMethod("SetEmpresaId", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                if (m != null)
                {
                    m.Invoke(null, new object[] { empresaId });
                    return;
                }
                m = t.GetMethod("SetEmpresa", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                if (m != null)
                {
                    m.Invoke(null, new object[] { empresaId });
                    return;
                }
            }
            catch
            {
                // Nunca romper
            }
        }
    }
}
