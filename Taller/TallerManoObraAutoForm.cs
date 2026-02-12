// REEMPLAZAR ENTERO
// BUGFIX: antes apuntaba a TL_Baremo. En VBSIR "Mano de obra (auto) = fichaje reloj" => TL_Fichajes.
using LEGYAS.UI;

namespace Legyas.Taller
{
    public partial class TallerManoObraAutoForm : EmbeddedTableForm
    {
        public TallerManoObraAutoForm() : base("TL_Fichajes", "Taller - Fichaje mano de obra (reloj)")
        {
        }
    }
}
