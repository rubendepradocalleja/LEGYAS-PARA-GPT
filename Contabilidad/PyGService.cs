// Contabilidad/PyGService.cs  (REEMPLAZAR ENTERO)
using System;
using System.Data;
using System.Data.OleDb;

namespace LEGYAS.Contabilidad
{
    public static class PyGService
    {
        public static DataTable ObtenerPyG(int empresaId, DateTime desde, DateTime hasta)
        {
            // ✅ asegura CT_* (evita "no existe CT_APUNTES")
            DbHelper.EnsureTablasContabilidad();

            string sql = @"
SELECT 
    LEFT(A.CUENTA_CODIGO,1) AS GRUPO,
    A.CUENTA_CODIGO,
    MAX(A.CUENTA_NOMBRE) AS CUENTA_NOMBRE,
    SUM(A.HABER - A.DEBE) AS RESULTADO
FROM CT_APUNTES A
INNER JOIN CT_ASIENTOS S ON S.ID = A.ASIENTO_ID
WHERE S.EMPRESA_ID = ?
  AND S.FECHA >= ?
  AND S.FECHA <= ?
  AND LEFT(A.CUENTA_CODIGO,1) IN ('6','7')
GROUP BY LEFT(A.CUENTA_CODIGO,1), A.CUENTA_CODIGO
ORDER BY A.CUENTA_CODIGO";

            return DbHelper.ExecuteQuery("SAMOA.MDB", sql,
                new OleDbParameter { OleDbType = OleDbType.Integer, Value = empresaId },
                new OleDbParameter { OleDbType = OleDbType.Date, Value = desde.Date },
                new OleDbParameter { OleDbType = OleDbType.Date, Value = hasta.Date });
        }
    }
}
