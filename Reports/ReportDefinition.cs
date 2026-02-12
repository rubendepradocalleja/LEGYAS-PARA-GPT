using System;
using System.Collections.Generic;
using System.Data;
using LEGYAS.Data;

namespace LEGYAS.Reports
{
    public delegate DataTable ReportDataProvider(AccessDb db, object[] parameters);

    public sealed class ReportDefinition
    {
        public string Key { get; set; }           // único (ej: CONT.DIARIO)
        public string Module { get; set; }        // Taller/Recibos/Contabilidad/Recambios/Integracion...
        public string Title { get; set; }
        public string Description { get; set; }

        // SQL con parámetros "?" en orden.
        // Ej: WHERE EmpresaId=? AND Fecha BETWEEN ? AND ?
        public string Sql { get; set; }

        // Si se define, se usa en lugar del SQL (para informes con introspección / tablas variables).
        public ReportDataProvider DataProvider { get; set; }

        // Parametros en orden de aparición (los "?" del SQL) o del DataProvider.
        public List<ReportParamDef> Params { get; set; } = new List<ReportParamDef>();

        public bool IsDynamic => DataProvider != null;

        public override string ToString() => $"{Module} · {Title}";
    }
}
