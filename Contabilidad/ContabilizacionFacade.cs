// Archivo: Contabilidad/ContabilizacionFacade.cs
using System;
using System.Linq;
using System.Reflection;
using LEGYAS.Data;

namespace LEGYAS.Contabilidad
{
    public static class ContabilizacionFacade
    {
        public static bool TryContabilizarPreAsiento(AccessDb db, long preAsientoId, int empresaId, string usuario, out string error)
        {
            error = "";

            try
            {
                var t = FindContabilizacionServiceType();
                if (t == null)
                {
                    error = "No se encontró ContabilizacionService en los ensamblados cargados.";
                    return false;
                }

                var methods = t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance)
                               .Where(m => string.Equals(m.Name, "ContabilizarPreAsiento", StringComparison.OrdinalIgnoreCase))
                               .ToArray();

                if (methods.Length == 0)
                {
                    error = "No se encontró método ContabilizarPreAsiento.";
                    return false;
                }

                // Intentamos invocar el mejor match según parámetros
                foreach (var m in methods.OrderBy(x => x.GetParameters().Length))
                {
                    object instance = null;

                    if (!m.IsStatic)
                        instance = TryCreateInstance(t, db) ?? Activator.CreateInstance(t);

                    var ps = m.GetParameters();
                    var args = new object[ps.Length];

                    var ok = true;
                    for (int i = 0; i < ps.Length; i++)
                    {
                        var p = ps[i];
                        args[i] = BuildArg(p.ParameterType, p.Name, db, preAsientoId, empresaId, usuario, ref ok);
                        if (!ok) break;
                    }

                    if (!ok) continue;

                    var ret = m.Invoke(instance, args);

                    if (m.ReturnType == typeof(bool))
                        return (ret is bool b) && b;

                    // void u otro tipo => si no lanzó excepción, lo damos por OK
                    return true;
                }

                error = "No se pudo invocar ContabilizarPreAsiento (firmas no compatibles).";
                return false;
            }
            catch (TargetInvocationException tie)
            {
                error = tie.InnerException?.Message ?? tie.Message;
                return false;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static object BuildArg(Type t, string name, AccessDb db, long preId, int empId, string usuario, ref bool ok)
        {
            name = name ?? "";

            if (t == typeof(AccessDb)) return db;
            if (t == typeof(long) || t == typeof(long?)) return preId;
            if (t == typeof(int) || t == typeof(int?)) return empId;
            if (t == typeof(string))
            {
                if (name.IndexOf("user", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    name.IndexOf("usuario", StringComparison.OrdinalIgnoreCase) >= 0)
                    return usuario ?? "";
                return "";
            }
            if (t == typeof(DateTime) || t == typeof(DateTime?)) return DateTime.Now;
            if (t == typeof(bool) || t == typeof(bool?)) return true;

            // Si no sabemos, probamos con default
            try
            {
                return t.IsValueType ? Activator.CreateInstance(t) : null;
            }
            catch
            {
                ok = false;
                return null;
            }
        }

        private static object TryCreateInstance(Type t, AccessDb db)
        {
            try
            {
                // Constructor(AccessDb)
                var ctor = t.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                            .FirstOrDefault(c =>
                            {
                                var ps = c.GetParameters();
                                return ps.Length == 1 && ps[0].ParameterType == typeof(AccessDb);
                            });

                if (ctor != null) return ctor.Invoke(new object[] { db });
            }
            catch { }
            return null;
        }

        private static Type FindContabilizacionServiceType()
        {
            try
            {
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    Type[] types;
                    try { types = asm.GetTypes(); }
                    catch { continue; }

                    foreach (var t in types)
                    {
                        if (t == null) continue;
                        if (t.Name.Equals("ContabilizacionService", StringComparison.OrdinalIgnoreCase))
                            return t;
                    }
                }
            }
            catch { }
            return null;
        }
    }
}
