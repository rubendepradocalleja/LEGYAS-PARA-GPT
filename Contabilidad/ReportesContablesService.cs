using System;
using System.Data;
using System.Data.OleDb;

namespace LEGYAS.Contabilidad
{
    public static class ReportesContablesService
    {
        public static DataTable ObtenerSumasYSaldos(int empresaId, DateTime desde, DateTime hasta)
        {
            LEGYAS.ContabilidadService.Ensure(empresaId);

            string sql = @"
SELECT 
    A.CUENTA_CODIGO,
    MAX(A.CUENTA_NOMBRE) AS CUENTA_NOMBRE,
    SUM(A.DEBE) AS TOTAL_DEBE,
    SUM(A.HABER) AS TOTAL_HABER,
    SUM(A.DEBE - A.HABER) AS SALDO
FROM CT_APUNTES A
INNER JOIN CT_ASIENTOS S ON S.ID = A.ASIENTO_ID
WHERE S.EMPRESA_ID = ?
  AND S.FECHA >= ?
  AND S.FECHA <= ?
GROUP BY A.CUENTA_CODIGO
ORDER BY A.CUENTA_CODIGO";

            return DbHelper.ExecuteQuery("SAMOA.MDB", sql,
                new OleDbParameter("@p1", empresaId),
                new OleDbParameter("@p2", desde.Date),
                new OleDbParameter("@p3", hasta.Date));
        }

        public static DataTable ObtenerMayor(int empresaId, string cuentaCodigo, DateTime desde, DateTime hasta)
        {
            LEGYAS.ContabilidadService.Ensure(empresaId);

            string sql = @"
SELECT 
    S.FECHA,
    S.CONCEPTO,
    A.CUENTA_CODIGO,
    A.CUENTA_NOMBRE,
    A.DEBE,
    A.HABER
FROM CT_APUNTES A
INNER JOIN CT_ASIENTOS S ON S.ID = A.ASIENTO_ID
WHERE S.EMPRESA_ID = ?
  AND A.CUENTA_CODIGO = ?
  AND S.FECHA >= ?
  AND S.FECHA <= ?
ORDER BY S.FECHA, S.ID";

            return DbHelper.ExecuteQuery("SAMOA.MDB", sql,
                new OleDbParameter("@p1", empresaId),
                new OleDbParameter("@p2", cuentaCodigo),
                new OleDbParameter("@p3", desde.Date),
                new OleDbParameter("@p4", hasta.Date));
        }
    }
}
