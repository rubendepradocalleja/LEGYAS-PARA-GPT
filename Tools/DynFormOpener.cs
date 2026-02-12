// Tools/DynFormOpener.cs (NUEVO)
using System;
using System.Reflection;
using System.Windows.Forms;

namespace LEGYAS.Tools
{
    public static class DynFormOpener
    {
        public static bool TryCreateForm(string[] fullTypeNames, object[] args, out Form form, out string error)
        {
            form = null;
            error = null;

            try
            {
                var t = ResolveType(fullTypeNames);
                if (t == null)
                {
                    error = "No se encontró el formulario:\n" + string.Join("\n", fullTypeNames ?? Array.Empty<string>());
                    return false;
                }

                object obj = (args == null || args.Length == 0)
                    ? Activator.CreateInstance(t)
                    : Activator.CreateInstance(t, args);

                form = obj as Form;
                if (form == null)
                {
                    error = "El tipo no es un Form: " + t.FullName;
                    return false;
                }

                return true;
            }
            catch (MissingMethodException)
            {
                error = "Constructor no compatible para el formulario.";
                return false;
            }
            catch (TargetInvocationException tie)
            {
                error = (tie.InnerException?.Message ?? tie.Message);
                return false;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public static Type ResolveType(string[] fullTypeNames)
        {
            foreach (var n in fullTypeNames ?? Array.Empty<string>())
            {
                if (string.IsNullOrWhiteSpace(n)) continue;

                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    var t = asm.GetType(n, throwOnError: false, ignoreCase: false);
                    if (t != null) return t;
                }
            }
            return null;
        }
    }
}
