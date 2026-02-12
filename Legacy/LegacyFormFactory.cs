using System;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace LEGYAS.Legacy
{
    public static class LegacyFormFactory
    {
        /// <summary>
        /// Intenta crear una instancia de un Form por nombre de clase (por ejemplo "AgendaForm").
        /// Busca en el ensamblado actual cualquier tipo que herede de Form y se llame igual.
        /// </summary>
        public static Form TryCreateFormByClassName(string className)
        {
            if (string.IsNullOrWhiteSpace(className))
                return null;

            var asm = Assembly.GetExecutingAssembly();

            var type = asm
                .GetTypes()
                .FirstOrDefault(t =>
                    typeof(Form).IsAssignableFrom(t) &&
                    t.Name.Equals(className.Trim(), StringComparison.OrdinalIgnoreCase));

            if (type == null)
                return null;

            try
            {
                return Activator.CreateInstance(type) as Form;
            }
            catch
            {
                return null;
            }
        }

        public static bool ExistsFormClass(string className)
        {
            return TryCreateFormByClassName(className) != null;
        }
    }
}
