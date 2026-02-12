
using System.Windows.Forms;

namespace LEGYAS.Contabilidad
{
    /// <summary>
    /// Equivalente VBSIR: Extractos de cuentas.
    /// En LEGYAS se apoya en MayorForm (mismo dataset) pero con título propio.
    /// </summary>
    public sealed class ExtractosForm : MayorForm
    {
        public ExtractosForm(int empresaId) : base(empresaId)
        {
            Text = "Extractos de cuentas";
        }
    }
}
