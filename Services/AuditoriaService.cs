using System;
using System.Data;
using System.Data.OleDb;

namespace LEGYAS.Services
{
    public static class AuditoriaService
    {
        public static void Log(int empresaId, string usuario, string modulo, string accion, string detalle, string entidad, long entidadId)
        {
            using (var cn = DbHelper.OpenConnection("SAMOA.MDB"))
            using (var tx = cn.BeginTransaction())
            {
                DbHelper.InsertAuditoria(empresaId, usuario, modulo, accion, entidad, entidadId, detalle, cn, tx);
                tx.Commit();
            }
        }

        public static DataTable Buscar(int empresaId, DateTime desde, DateTime hasta, string usuario, string modulo, string accion, string textoLibre)
        {
            DbHelper.EnsureAuditoriaTable("SAMOA.MDB");

            string sql = @"
SELECT
    ID,
    FECHA,
    EMPRESA_ID,
    USUARIO,
    MODULO,
    ACCION,
    ENTIDAD,
    ENTIDAD_ID,
    DETALLE
FROM LEGYAS_AUDIT
WHERE EMPRESA_ID = ?
  AND FECHA >= ?
  AND FECHA <= ?
  AND (? = '' OR UCASE(USUARIO) LIKE '%' & UCASE(?) & '%')
  AND (? = '' OR UCASE(MODULO) LIKE '%' & UCASE(?) & '%')
  AND (? = '' OR UCASE(ACCION) LIKE '%' & UCASE(?) & '%')
  AND (? = '' OR UCASE(DETALLE) LIKE '%' & UCASE(?) & '%')
ORDER BY FECHA DESC";

            return DbHelper.ExecuteQuery("SAMOA.MDB", sql,
                new OleDbParameter("@p1", empresaId),
                new OleDbParameter("@p2", desde),
                new OleDbParameter("@p3", hasta),
                new OleDbParameter("@p4", (object)(usuario ?? "")),
                new OleDbParameter("@p5", (object)(usuario ?? "")),
                new OleDbParameter("@p6", (object)(modulo ?? "")),
                new OleDbParameter("@p7", (object)(modulo ?? "")),
                new OleDbParameter("@p8", (object)(accion ?? "")),
                new OleDbParameter("@p9", (object)(accion ?? "")),
                new OleDbParameter("@p10", (object)(textoLibre ?? "")),
                new OleDbParameter("@p11", (object)(textoLibre ?? "")));
        }
    }
}
