using System;
using System.Data;
using System.Data.OleDb;

namespace LEGYAS.Contabilidad
{
    public static class PyGDepartamentoService
    {
        private const string MDB = "SAMOA.MDB";

        public static DataTable ObtenerPyGPorDepartamento(int empresaId, DateTime desde, DateTime hasta, long? departamentoId = null)
        {
            DepartamentosService.Ensure();
            DbHelper.EnsureTablasContabilidad();

            string sql = @"
SELECT 
    Nz(A.DEPARTAMENTO_ID,0) AS DEPARTAMENTO_ID,
    Nz(D.CODIGO,'(Sin)') AS DEP_CODIGO,
    Nz(D.NOMBRE,'Sin asignar') AS DEP_NOMBRE,
    A.CUENTA_CODIGO,
    MAX(Nz(A.CUENTA_NOMBRE,'')) AS CUENTA_NOMBRE,
    SUM(A.HABER - A.DEBE) AS RESULTADO
FROM (CT_APUNTES A
      INNER JOIN CT_ASIENTOS S ON S.ID = A.ASIENTO_ID)
      LEFT JOIN CT_DEPARTAMENTOS D ON (D.ID = A.DEPARTAMENTO_ID AND D.EMPRESA_ID = S.EMPRESA_ID)
WHERE S.EMPRESA_ID = ?
  AND S.FECHA >= ?
  AND S.FECHA <= ?
  AND LEFT(A.CUENTA_CODIGO,1) IN ('6','7')
  AND (? = 0 OR Nz(A.DEPARTAMENTO_ID,0) = ?)
GROUP BY Nz(A.DEPARTAMENTO_ID,0), Nz(D.CODIGO,'(Sin)'), Nz(D.NOMBRE,'Sin asignar'), A.CUENTA_CODIGO
ORDER BY Nz(D.CODIGO,'(Sin)'), A.CUENTA_CODIGO";

            long dep = departamentoId ?? 0;

            return DbHelper.ExecuteQuery(MDB, sql,
                new OleDbParameter("@E", OleDbType.Integer) { Value = empresaId },
                new OleDbParameter("@D1", OleDbType.Date) { Value = desde.Date },
                new OleDbParameter("@D2", OleDbType.Date) { Value = hasta.Date },
                new OleDbParameter("@DEPX", OleDbType.Integer) { Value = (int)dep },
                new OleDbParameter("@DEPY", OleDbType.Integer) { Value = (int)dep }
            );
        }
    }
}