// Archivo: Reports/BuiltInReports.cs  (REEMPLAZAR ENTERO)
using System.Collections.Generic;

namespace LEGYAS.Reports
{
    public static class BuiltInReports
    {
        public static List<ReportDefinition> All()
        {
            var list = new List<ReportDefinition>();

            // =========================
            // CONTABILIDAD
            // =========================
            list.Add(new ReportDefinition
            {
                Key = "CONT.DIARIO",
                Title = "Diario oficial (por fecha)",
                Description = "Asientos + apuntes en rango de fechas.",
                Sql =
                    "SELECT a.ID AS AsientoId, a.FECHA AS Fecha, a.NUMERO AS Numero, " +
                    "ap.CUENTA_CODIGO AS Cuenta, ap.CUENTA_NOMBRE AS Concepto, ap.DEBE AS Debe, ap.HABER AS Haber " +
                    "FROM CT_ASIENTOS a INNER JOIN CT_APUNTES ap ON ap.ASIENTO_ID=a.ID " +
                    "WHERE a.EMPRESA_ID=? AND a.FECHA BETWEEN ? AND ? " +
                    "ORDER BY a.FECHA, a.ID, ap.ID",
                Params = new List<ReportParamDef>
                {
                    ReportParamDef.Empresa(),
                    ReportParamDef.Desde("TODAY-30"),
                    ReportParamDef.Hasta("TODAY")
                }
            });

            // =========================
            // FACTURACIÓN
            // =========================
            list.Add(new ReportDefinition
            {
                Key = "FACT.FACTURAS",
                Title = "Facturas (por fecha)",
                Description = "Listado de facturas filtrable por rango.",
                Sql =
                    "SELECT Id, Fecha, Serie, Numero, Cliente, Estado, Tipo, FormaPago, Base, Iva, Total " +
                    "FROM FAC_Facturas " +
                    "WHERE EmpresaId=? AND Fecha BETWEEN ? AND ? " +
                    "ORDER BY Fecha DESC, Id DESC",
                Params = new List<ReportParamDef>
                {
                    ReportParamDef.Empresa(),
                    ReportParamDef.Desde("TODAY-30"),
                    ReportParamDef.Hasta("TODAY")
                }
            });

            // =========================
            // TALLER
            // =========================
            list.Add(new ReportDefinition
            {
                Key = "TALLER.ORDENES_CURSO",
                Title = "Órdenes en curso",
                Description = "OT no cerradas/facturadas.",
                Sql =
                    "SELECT Id, Serie, Numero, FechaApertura, Estado, ClienteNombre, VehiculoMatricula, Total " +
                    "FROM TL_Ordenes " +
                    "WHERE EmpresaId=? AND (Estado IS NULL OR Estado='' OR Estado NOT IN ('CERRADA','FACTURADA','ANULADA')) " +
                    "ORDER BY FechaApertura DESC, Id DESC",
                Params = new List<ReportParamDef> { ReportParamDef.Empresa() }
            });

            list.Add(new ReportDefinition
            {
                Key = "TALLER.DIARIO_CIERRES",
                Title = "Cierres de taller (diario)",
                Description = "Órdenes cerradas en rango.",
                Sql =
                    "SELECT Id, Serie, Numero, FechaApertura, FechaCierre, Estado, ClienteNombre, VehiculoMatricula, Total " +
                    "FROM TL_Ordenes " +
                    "WHERE EmpresaId=? AND FechaCierre BETWEEN ? AND ? " +
                    "ORDER BY FechaCierre, Id",
                Params = new List<ReportParamDef>
                {
                    ReportParamDef.Empresa(),
                    ReportParamDef.Desde("TODAY"),
                    ReportParamDef.Hasta("TODAY")
                }
            });

            list.Add(new ReportDefinition
            {
                Key = "TALLER.PRODUCTIVIDAD_OPERARIO",
                Title = "Productividad por operario",
                Description = "Minutos e importe por operario (imputaciones).",
                Sql =
                    "SELECT t.OperarioId, o.Nombre, SUM(NZ(t.Minutos,0)) AS Minutos, SUM(NZ(t.Importe,0)) AS Importe " +
                    "FROM (TL_OrdenTrabajos t LEFT JOIN TL_Operarios o ON o.Id=t.OperarioId) " +
                    "WHERE t.EmpresaId=? AND t.Fecha BETWEEN ? AND ? " +
                    "GROUP BY t.OperarioId, o.Nombre " +
                    "ORDER BY SUM(NZ(t.Minutos,0)) DESC",
                Params = new List<ReportParamDef>
                {
                    ReportParamDef.Empresa(),
                    ReportParamDef.Desde("TODAY-7"),
                    ReportParamDef.Hasta("TODAY")
                }
            });

            // =========================
            // RECAMBIOS
            // =========================
            list.Add(new ReportDefinition
            {
                Key = "RECAMBIOS.MOVIMIENTOS",
                Title = "Movimientos de almacén (diario)",
                Description = "R_Movimientos en rango.",
                Sql =
                    "SELECT Fecha, Tipo, Origen, OrigenId, DocSerie, DocNumero, ArticuloId, Concepto, Cantidad, PrecioCoste, Importe, Usuario " +
                    "FROM R_Movimientos " +
                    "WHERE EmpresaId=? AND Fecha BETWEEN ? AND ? " +
                    "ORDER BY Fecha DESC, Id DESC",
                Params = new List<ReportParamDef>
                {
                    ReportParamDef.Empresa(),
                    ReportParamDef.Desde("TODAY-7"),
                    ReportParamDef.Hasta("TODAY")
                }
            });

            return list;
        }
    }
}
