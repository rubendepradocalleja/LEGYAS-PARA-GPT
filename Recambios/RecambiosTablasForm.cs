using LEGYAS.UI;
using LEGYAS.Recambios;

namespace Legyas.Recambios
{
    // “Tablas (config)” -> tabla de cfg por artículo (stock min/max, ubicación, coste medio)
    public partial class RecambiosTablasForm : EmbeddedTableForm
    {
        public RecambiosTablasForm() : base("R_ArticulosCfg", "Recambios - Tablas (Config)") { }
    }
}