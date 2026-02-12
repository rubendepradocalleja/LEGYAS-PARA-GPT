using System;
using System.Data;
using System.Data.OleDb;
using LEGYAS.Services;

namespace LEGYAS.Contabilidad
{
    public static class DeshacerCierreService
    {
        private static readonly DateTime FECHA_DESBLOQUEO = new DateTime(1900, 1, 1);

        public static void DeshacerCierre(int empresaId, int anio, string usuario)
        {
            LEGYAS.ContabilidadService.Ensure(empresaId);

            var ej = EjercicioService.ObtenerEjercicio(empresaId, anio);
            if (ej == null)
                throw new InvalidOperationException("Ejercicio no encontrado.");

            DateTime fin = Convert.ToDateTime(ej["FECHA_FIN"]).Date;

            int anioSig = anio + 1;
            DateTime fechaAperturaSig = new DateTime(anioSig, 1, 1);

            string conceptoReg = "Regularización PyG ejercicio " + anio;
            string conceptoCierreBal = "Cierre de balance ejercicio " + anio;
            string conceptoApertura = "Apertura desde cierre ejercicio " + anio;

            using (var cn = DbHelper.OpenConnection("SAMOA.MDB"))
            using (var tx = cn.BeginTransaction())
            {
                AutoAsientosService.Ensure();

                // 1) Intentar por HUELLA (IDs)
                bool usadoHuella = false;
                DataTable dtAuto = AutoAsientosService.Obtener(empresaId, anio, cn, tx);
                if (dtAuto.Rows.Count > 0)
                {
                    for (int i = 0; i < dtAuto.Rows.Count; i++)
                    {
                        long asientoId = Convert.ToInt64(dtAuto.Rows[i]["ASIENTO_ID"]);
                        DbHelper.DeleteCtAsientoCascade(asientoId, cn, tx);
                    }
                    AutoAsientosService.Limpiar(empresaId, anio, cn, tx);
                    usadoHuella = true;
                }

                DataTable dtAutoSig = AutoAsientosService.Obtener(empresaId, anioSig, cn, tx);
                if (dtAutoSig.Rows.Count > 0)
                {
                    for (int i = 0; i < dtAutoSig.Rows.Count; i++)
                    {
                        long asientoId = Convert.ToInt64(dtAutoSig.Rows[i]["ASIENTO_ID"]);
                        DbHelper.DeleteCtAsientoCascade(asientoId, cn, tx);
                    }
                    AutoAsientosService.Limpiar(empresaId, anioSig, cn, tx);
                    usadoHuella = true;
                }

                // 2) Fallback por concepto (si no hay huella)
                if (!usadoHuella)
                {
                    DeleteAsientosByConcepto(empresaId, fechaAperturaSig, conceptoApertura, cn, tx);
                    DeleteAsientosByConcepto(empresaId, fin, conceptoCierreBal, cn, tx);
                    DeleteAsientosByConcepto(empresaId, fin, conceptoReg, cn, tx);
                }

                // 3) Reabrir ejercicio
                string sqlReabrir = @"UPDATE CT_EJERCICIOS
SET ESTADO='ABIERTO', CERRADO_AT=NULL
WHERE EMPRESA_ID=? AND ANIO=?";
                using (var cmd = new OleDbCommand(sqlReabrir, cn, tx))
                {
                    cmd.Parameters.Add(new OleDbParameter("@p1", OleDbType.Integer) { Value = empresaId });
                    cmd.Parameters.Add(new OleDbParameter("@p2", OleDbType.Integer) { Value = anio });
                    cmd.ExecuteNonQuery();
                }

                // 4) “Quitar” bloqueo (add-only)
                string sqlBloq = @"INSERT INTO CT_BLOQUEOS (EMPRESA_ID, BLOQUEAR_HASTA, MOTIVO, USUARIO, CREATED_AT)
VALUES (?, ?, ?, ?, ?)";
                using (var cmd = new OleDbCommand(sqlBloq, cn, tx))
                {
                    cmd.Parameters.Add(new OleDbParameter("@p1", OleDbType.Integer) { Value = empresaId });
                    cmd.Parameters.Add(new OleDbParameter("@p2", OleDbType.Date) { Value = FECHA_DESBLOQUEO });
                    cmd.Parameters.Add(new OleDbParameter("@p3", OleDbType.VarWChar) { Value = (object)("Deshacer cierre ejercicio " + anio) });
                    cmd.Parameters.Add(new OleDbParameter("@p4", OleDbType.VarWChar) { Value = (object)(usuario ?? "") });
                    cmd.Parameters.Add(new OleDbParameter("@p5", OleDbType.Date) { Value = DateTime.Now });
                    cmd.ExecuteNonQuery();
                }

                // Auditoría (si está instalada)
                try
                {
                    AuditoriaService.Log(empresaId, usuario, "EJERCICIOS", "DESHACER_CIERRE",
                        "Deshacer cierre: eliminados asientos auto y ejercicio reabierto. Año " + anio + (usadoHuella ? " (por huella)" : " (por concepto)"),
                        "EJERCICIO", anio);
                }
                catch { }

                tx.Commit();
            }
        }

        private static void DeleteAsientosByConcepto(int empresaId, DateTime fecha, string conceptoExacto, OleDbConnection cn, OleDbTransaction tx)
        {
            DataTable dt = DbHelper.FindCtAsientosByConcepto(empresaId, fecha, conceptoExacto, cn, tx);
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                long asientoId = Convert.ToInt64(dt.Rows[i]["ID"]);
                DbHelper.DeleteCtAsientoCascade(asientoId, cn, tx);
            }
        }
    }
}
