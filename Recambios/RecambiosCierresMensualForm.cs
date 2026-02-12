using LEGYAS.UI;

namespace Legyas.Recambios
{
    public partial class RecambiosCierresMensualForm : EmbeddedTableForm
    {
        // Cierre mensual: dejamos trazabilidad vía movimientos (si luego quieres “cierre real”, lo añadimos encima)
        public RecambiosCierresMensualForm() : base("R_Movimientos", "Recambios - Cierres (Mensual) - Movimientos") { }
    }
}