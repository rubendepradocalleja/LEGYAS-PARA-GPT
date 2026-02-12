using System;
using System.Data;
using System.Data.OleDb;

namespace LEGYAS.Contabilidad
{
    public static class EjercicioService
    {
        public static DataTable ListarEjercicios(long empresaId)
        {
            // Asegura tabla de huella de asientos automáticos (si aún no existe)
            DbHelper.EnsureAutoAsientosTable("SAMOA.MDB");

            string sql = @"
SELECT 
    E.ID, 
    E.EMPRESA_ID, 
    E.ANIO, 
    E.FECHA_INICIO, 
    E.FECHA_FIN, 
    E.ESTADO, 
    E.CREATED_AT, 
    E.CERRADO_AT,
    (SELECT COUNT(*) 
     FROM LEGYAS_AUTO_ASIENTOS A 
     WHERE A.EMPRESA_ID = E.EMPRESA_ID AND A.ANIO = E.ANIO) AS AUTO_ASIENTOS
FROM CT_EJERCICIOS E
WHERE E.EMPRESA_ID = ?
ORDER BY E.ANIO DESC";
            return DbHelper.ExecuteQuery("SAMOA.MDB", sql,
                new OleDbParameter("@p1", empresaId));
        }

        public static DataRow ObtenerEjercicioAbierto(long empresaId)
        {
            string sql = @"
SELECT TOP 1 *
FROM CT_EJERCICIOS
WHERE EMPRESA_ID = ? AND ESTADO = 'ABIERTO'
ORDER BY ANIO DESC";
            var dt = DbHelper.ExecuteQuery("SAMOA.MDB", sql,
                new OleDbParameter("@p1", empresaId));
            return dt.Rows.Count > 0 ? dt.Rows[0] : null;
        }

        public static DataRow ObtenerEjercicio(long empresaId, int anio)
        {
            string sql = @"
SELECT TOP 1 *
FROM CT_EJERCICIOS
WHERE EMPRESA_ID = ? AND ANIO = ?
ORDER BY ID DESC";
            var dt = DbHelper.ExecuteQuery("SAMOA.MDB", sql,
                new OleDbParameter("@p1", empresaId),
                new OleDbParameter("@p2", anio));
            return dt.Rows.Count > 0 ? dt.Rows[0] : null;
        }

        public static void AbrirEjercicio(long empresaId, int anio, DateTime fechaInicio, DateTime fechaFin)
        {
            var abierto = ObtenerEjercicioAbierto(empresaId);
            if (abierto != null)
                throw new InvalidOperationException("Ya existe un ejercicio ABIERTO.");

            string sql = @"
INSERT INTO CT_EJERCICIOS (EMPRESA_ID, ANIO, FECHA_INICIO, FECHA_FIN, ESTADO, CREATED_AT)
VALUES (?, ?, ?, ?, 'ABIERTO', ?)";
            DbHelper.ExecuteNonQuery("SAMOA.MDB", sql,
                new OleDbParameter("@p1", empresaId),
                new OleDbParameter("@p2", anio),
                new OleDbParameter("@p3", fechaInicio),
                new OleDbParameter("@p4", fechaFin),
                new OleDbParameter("@p5", DateTime.Now));
        }

        public static void CerrarEjercicio(long empresaId, int anio)
        {
            string sql = @"
UPDATE CT_EJERCICIOS
SET ESTADO='CERRADO', CERRADO_AT=?
WHERE EMPRESA_ID=? AND ANIO=? AND ESTADO='ABIERTO'";
            DbHelper.ExecuteNonQuery("SAMOA.MDB", sql,
                new OleDbParameter("@p1", DateTime.Now),
                new OleDbParameter("@p2", empresaId),
                new OleDbParameter("@p3", anio));
        }

        public static void CerrarEjercicioYBloquearHastaFin(long empresaId, int anio, string motivo, string usuario)
        {
            var ej = ObtenerEjercicio(empresaId, anio);
            if (ej == null)
                throw new InvalidOperationException("Ejercicio no encontrado.");

            object finObj = ej["FECHA_FIN"];
            if (finObj == null || finObj == DBNull.Value)
                throw new InvalidOperationException("El ejercicio no tiene FECHA_FIN.");

            DateTime fechaFin = Convert.ToDateTime(finObj).Date;

            using (var cn = DbHelper.OpenConnection("SAMOA.MDB"))
            using (var tx = cn.BeginTransaction())
            {
                // 1) Cerrar ejercicio (solo si estaba ABIERTO)
                string sql = @"
UPDATE CT_EJERCICIOS
SET ESTADO='CERRADO', CERRADO_AT=?
WHERE EMPRESA_ID=? AND ANIO=? AND ESTADO='ABIERTO'";

                using (var cmd = new OleDbCommand(sql, cn, tx))
                {
                    cmd.Parameters.Add(new OleDbParameter("@p1", OleDbType.Date) { Value = DateTime.Now });
                    cmd.Parameters.Add(new OleDbParameter("@p2", OleDbType.Integer) { Value = (int)empresaId });
                    cmd.Parameters.Add(new OleDbParameter("@p3", OleDbType.Integer) { Value = anio });
                    cmd.ExecuteNonQuery();
                }

                // 2) Bloquear automáticamente hasta fecha fin
                string sqlBloq = @"
INSERT INTO CT_BLOQUEOS (EMPRESA_ID, BLOQUEAR_HASTA, MOTIVO, USUARIO, CREATED_AT)
VALUES (?, ?, ?, ?, ?)";

                using (var cmd = new OleDbCommand(sqlBloq, cn, tx))
                {
                    cmd.Parameters.Add(new OleDbParameter("@p1", OleDbType.Integer) { Value = (int)empresaId });
                    cmd.Parameters.Add(new OleDbParameter("@p2", OleDbType.Date) { Value = fechaFin });
                    cmd.Parameters.Add(new OleDbParameter("@p3", OleDbType.VarWChar) { Value = (object)motivo ?? DBNull.Value });
                    cmd.Parameters.Add(new OleDbParameter("@p4", OleDbType.VarWChar) { Value = (object)usuario ?? DBNull.Value });
                    cmd.Parameters.Add(new OleDbParameter("@p5", OleDbType.Date) { Value = DateTime.Now });
                    cmd.ExecuteNonQuery();
                }

                tx.Commit();
            }
        }

        public static DateTime? ObtenerBloqueoHasta(long empresaId)
        {
            string sql = @"
SELECT TOP 1 BLOQUEAR_HASTA
FROM CT_BLOQUEOS
WHERE EMPRESA_ID=?
ORDER BY CREATED_AT DESC";
            var dt = DbHelper.ExecuteQuery("SAMOA.MDB", sql,
                new OleDbParameter("@p1", empresaId));

            if (dt.Rows.Count == 0) return null;

            object v = dt.Rows[0]["BLOQUEAR_HASTA"];
            if (v == null || v == DBNull.Value) return null;

            return Convert.ToDateTime(v);
        }

        public static void EstablecerBloqueo(long empresaId, DateTime bloquearHasta, string motivo, string usuario)
        {
            string sql = @"
INSERT INTO CT_BLOQUEOS (EMPRESA_ID, BLOQUEAR_HASTA, MOTIVO, USUARIO, CREATED_AT)
VALUES (?, ?, ?, ?, ?)";
            DbHelper.ExecuteNonQuery("SAMOA.MDB", sql,
                new OleDbParameter("@p1", empresaId),
                new OleDbParameter("@p2", bloquearHasta),
                new OleDbParameter("@p3", (object)motivo ?? DBNull.Value),
                new OleDbParameter("@p4", (object)usuario ?? DBNull.Value),
                new OleDbParameter("@p5", DateTime.Now));
        }

        public static void ValidarFechaNoBloqueada(long empresaId, DateTime fecha)
        {
            var bloqueo = ObtenerBloqueoHasta(empresaId);
            if (bloqueo.HasValue && fecha.Date <= bloqueo.Value.Date)
                throw new InvalidOperationException($"Periodo bloqueado hasta {bloqueo.Value:dd/MM/yyyy}");
        }
    }
}
