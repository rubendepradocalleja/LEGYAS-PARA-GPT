using System;
using System.Windows.Forms;

namespace LEGYAS.UI.Theming
{
    /// <summary>
    /// Form base PÚBLICO para heredar en toda la app (Taller, etc.).
    /// Soluciona:
    /// - CS0060 (incoherencia de accesibilidad): ThemedForm debe ser public si el form derivado es public.
    /// - CS0115 en Designer (Dispose override): garantizamos herencia correcta de Form.
    /// </summary>
    public class ThemedForm : Form
    {
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            AppUi.Apply(this);
        }
    }
}
