using System.Collections.Generic;

namespace LEGYAS.UI.Vbsir
{
    public sealed class ModuleInfo
    {
        public string Key { get; set; }
        public string Title { get; set; }
        public string ImageFile { get; set; }

        public List<string> Resultados { get; set; } = new List<string>();
        public List<string> Caracteristicas { get; set; } = new List<string>();

        // opcional: para abrir módulo/reporte por reflexión
        public string OpenTypeName { get; set; }
        public string ReportTypeName { get; set; }
    }
}
