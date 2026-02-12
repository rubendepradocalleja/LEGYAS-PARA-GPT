using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace LEGYAS.Legacy
{
    /// <summary>
    /// Indexa formularios C# existentes en el ensamblado de LEGYAS para poder sugerir equivalencias.
    /// </summary>
    public static class LegacyFormIndex
    {
        public sealed class FormInfo
        {
            public Type Type;
            public string FullName;
            public string Name;
            public string[] Tokens;
        }

        public static List<FormInfo> GetAllForms()
        {
            var asm = Assembly.GetExecutingAssembly();

            var list = new List<FormInfo>();

            foreach (var t in asm.GetTypes())
            {
                try
                {
                    if (t == null) continue;
                    if (!typeof(Form).IsAssignableFrom(t)) continue;
                    if (t.IsAbstract) continue;
                    if (!t.IsClass) continue;
                    if (!(t.IsPublic || t.IsNestedPublic)) continue;

                    // Excluimos forms legacy/placeholder para no sugerirlos como destino
                    var ns = (t.Namespace ?? "");
                    if (ns.IndexOf(".Legacy", StringComparison.OrdinalIgnoreCase) >= 0) continue;

                    var name = t.Name ?? "";
                    if (name.EndsWith("Designer", StringComparison.OrdinalIgnoreCase)) continue;

                    list.Add(new FormInfo
                    {
                        Type = t,
                        FullName = t.FullName ?? name,
                        Name = name,
                        Tokens = LegacyMatcherUtil.TokenizeIdentifier(name).ToArray()
                    });
                }
                catch
                {
                    // ignorar tipos problemáticos
                }
            }

            // Orden estable por nombre
            return list
                .OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
    }
}
