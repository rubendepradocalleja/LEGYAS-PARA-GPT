using System;
using System.Data;
using System.Data.OleDb;
using LEGYAS.Services;

namespace LEGYAS.Contabilidad
{
    public static class CierreEjercicioService
    {
        public static decimal CerrarEjercicioCompleto(int empresaId, int anio, string usuario)
        {
            var ej = EjercicioService.ObtenerEjercicio(empresaId, anio);
            if (ej == null)
                throw new InvalidOperationException("Ejercicio no encontrado.");

            DateTime ini = Convert.ToDateTime(ej["FECHA_INICIO"]).Date;
            DateTime fin = Convert.ToDateTime(ej["FECHA_FIN"]).Date;

            string conceptoReg = "Regularización PyG ejercicio " + anio;

            using (var cn = DbHelper.OpenConnection("SAMOA.MDB"))
            using (var tx = cn.BeginTransaction())
            {
                AutoAsientosService.Ensure();
                AutoAsientosService.Limpiar(empresaId, anio, cn, tx);

                // 1) Regularización PyG (6/7 -> 129)
                decimal resultado = RegularizacionService.GenerarAsientoRegularizacion(
                    empresaId, ini, fin, fin, conceptoReg, usuario
                );

                long asientoRegId = FindFirstAsientoIdByConcepto(empresaId, fin, conceptoReg, cn, tx);
                if (asientoRegId > 0)
                    AutoAsientosService.Registrar(empresaId, anio, AutoAsientosService.TIPO_REGULARIZACION, asientoRegId, fin, conceptoReg, usuario, cn, tx);

                try
                {
                    AuditoriaService.Log(empresaId, usuario, "EJERCICIOS", "REGULARIZACION_PYG",
                        "Regularización PyG ejercicio " + anio + " (resultado: " + resultado.ToString("N2") + ")",
                        "EJERCICIO", anio);
                }
                catch { }

                // 2) Cerrar y bloquear hasta fin
                string motivo = "Cierre ejercicio " + anio + " (auto)";
                EjercicioService.CerrarEjercicioYBloquearHastaFin(empresaId, anio, motivo, usuario);

                try
                {
                    AuditoriaService.Log(empresaId, usuario, "EJERCICIOS", "CIERRE_COMPLETO",
                        "Cierre completo: cierre + bloqueo hasta fin. Ejercicio " + anio,
                        "EJERCICIO", anio);
                }
                catch { }

                tx.Commit();
                return resultado;
            }
        }

        private static long FindFirstAsientoIdByConcepto(int empresaId, DateTime fecha, string conceptoExacto, OleDbConnection cn, OleDbTransaction tx)
        {
            DataTable dt = DbHelper.FindCtAsientosByConcepto(empresaId, fecha, conceptoExacto, cn, tx);
            if (dt.Rows.Count == 0) return 0L;
            return Convert.ToInt64(dt.Rows[0]["ID"]);
        }
    }
}
