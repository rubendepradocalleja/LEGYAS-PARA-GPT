using System;
using System.Globalization;
using System.Linq;
using System.Reflection;

namespace LEGYAS.Core
{
    public static class ReflectionUtil
    {
        public static Type FindType(string fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName)) return null;

            try
            {
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    try
                    {
                        var t = asm.GetType(fullName, throwOnError: false, ignoreCase: true);
                        if (t != null) return t;
                    }
                    catch { }
                }
            }
            catch { }
            return null;
        }

        public static object TryCreateInstance(Type t, params object[] args)
        {
            if (t == null) return null;
            args = args ?? Array.Empty<object>();

            try
            {
                // Intento directo (match exacto)
                try { return Activator.CreateInstance(t, args); } catch { }

                // Intento por búsqueda de constructor compatible + conversiones
                var ctors = t.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                             .OrderBy(c => c.GetParameters().Length)
                             .ToArray();

                foreach (var c in ctors)
                {
                    var ps = c.GetParameters();
                    if (ps.Length != args.Length) continue;

                    if (TryConvertArgs(ps, args, out var converted))
                    {
                        try { return c.Invoke(converted); } catch { }
                    }
                }

                // Fallback sin args
                try { return Activator.CreateInstance(t); } catch { }
            }
            catch { }

            return null;
        }

        public static object InvokeIfExists(object target, string methodName, params object[] args)
        {
            if (target == null || string.IsNullOrWhiteSpace(methodName)) return null;
            args = args ?? Array.Empty<object>();

            try
            {
                var t = target.GetType();

                // intentamos por firma exacta (con tipos)
                var argTypes = args.Select(a => a?.GetType() ?? typeof(object)).ToArray();
                var mi = t.GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, argTypes, null);

                if (mi == null)
                {
                    // fallback: nombre + nº parámetros
                    mi = t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                          .FirstOrDefault(m => string.Equals(m.Name, methodName, StringComparison.OrdinalIgnoreCase)
                                            && m.GetParameters().Length == args.Length);
                }

                if (mi == null) return null;

                // convertimos args si hace falta
                var ps = mi.GetParameters();
                if (!TryConvertArgs(ps, args, out var converted)) converted = args;

                return mi.Invoke(target, converted);
            }
            catch
            {
                return null;
            }
        }

        private static bool TryConvertArgs(ParameterInfo[] ps, object[] args, out object[] converted)
        {
            converted = new object[args.Length];

            try
            {
                for (int i = 0; i < ps.Length; i++)
                {
                    var pt = ps[i].ParameterType;
                    var a = args[i];

                    if (a == null)
                    {
                        if (pt.IsValueType && Nullable.GetUnderlyingType(pt) == null) return false;
                        converted[i] = null;
                        continue;
                    }

                    var at = a.GetType();

                    if (pt.IsAssignableFrom(at))
                    {
                        converted[i] = a;
                        continue;
                    }

                    // numeric conversion
                    try
                    {
                        var tgt = Nullable.GetUnderlyingType(pt) ?? pt;
                        converted[i] = Convert.ChangeType(a, tgt, CultureInfo.InvariantCulture);
                        continue;
                    }
                    catch
                    {
                        return false;
                    }
                }

                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
