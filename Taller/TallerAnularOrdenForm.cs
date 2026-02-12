using LEGYAS.UI;

namespace Legyas.Taller
{
    // Anular OT: el usuario puede cambiar Estado a “ANULADA” en TL_Ordenes
    public partial class TallerAnularOrdenForm : EmbeddedTableForm
    {
        public TallerAnularOrdenForm() : base("TL_Ordenes", "Taller - Anular orden (Estado=ANULADA)") { }
    }
}