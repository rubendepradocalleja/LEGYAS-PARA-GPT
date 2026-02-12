using System;
using System.Data;
using System.Data.OleDb;
using LEGYAS.Services;

namespace LEGYAS.Contabilidad
{
    public static class CierreBalanceAperturaService
    {
        public const string CUENTA_PUENTE = "999";
        public const string CUENTA_PUENTE_NOMBRE = "Cuenta puente cierre/apertura";

        public static decimal CerrarConCierreBalanceYAperturaSiguiente(int empresaId, int anio, string usuario)
        {
            LEGYAS.ContabilidadService.Ensure(empresaId);

            var ej = EjercicioService.ObtenerEjercicio(empresaId, anio);
            if (ej == null)
                throw new InvalidOperationException("Ejercicio no encontrado.");

            DateTime ini = Convert.ToDateTime(ej["FECHA_INICIO"]).Date;
            DateTime fin = Convert.ToDateTime(ej["FECHA_FIN"]).Date;

            string conceptoReg = "Regularización PyG ejercicio " + anio;
            string conceptoCierre = "Cierre de balance ejercicio " + anio;

            int anioSig = anio + 1;
            DateTime iniSig = new DateTime(anioSig, 1, 1);
            DateTime finSig = new DateTime(anioSig, 12, 31);
            string conceptoApertura = "Apertura desde cierre ejercicio " + anio;

            using (var cn = DbHelper.OpenConnection("SAMOA.MDB"))
            using (var tx = cn.BeginTransaction())
            {
                AutoAsientosService.Ensure();
                AutoAsientosService.Limpiar(empresaId, anio, cn, tx);
                AutoAsientosService.Limpiar(empresaId, anioSig, cn, tx);

                // 1) Regularización PyG (6/7 -> 129)
                decimal resultado = RegularizacionService.GenerarAsientoRegularizacion(empresaId, ini, fin, fin, conceptoReg, usuario);

                // localizar asiento por concepto+fecha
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

                // 2) Asiento de cierre de balance contra 999
                long asientoCierreId = GenerarAsientoCierreBalance(empresaId, fin, conceptoCierre, cn, tx);
                AutoAsientosService.Registrar(empresaId, anio, AutoAsientosService.TIPO_CIERRE_BALANCE, asientoCierreId, fin, conceptoCierre, usuario, cn, tx);

                try
                {
                    AuditoriaService.Log(empresaId, usuario, "EJERCICIOS", "CIERRE_BALANCE",
                        "Cierre de balance ejercicio " + anio + " contra " + CUENTA_PUENTE + " (ID " + asientoCierreId + ")",
                        "EJERCICIO", anio);
                }
                catch { }

                // 3) Cerrar y bloquear hasta fin
                string motivo = "Cierre ejercicio " + anio + " (auto)";
                EjercicioService.CerrarEjercicioYBloquearHastaFin(empresaId, anio, motivo, usuario);

                // 4) Abrir siguiente ejercicio si no existe
                var ejSig = EjercicioService.ObtenerEjercicio(empresaId, anioSig);
                if (ejSig == null)
                {
                    var abierto = EjercicioService.ObtenerEjercicioAbierto(empresaId);
                    if (abierto != null)
                        throw new InvalidOperationException("No se puede abrir el siguiente ejercicio: ya existe un ejercicio ABIERTO.");

                    EjercicioService.AbrirEjercicio(empresaId, anioSig, iniSig, finSig);

                    try
                    {
                        AuditoriaService.Log(empresaId, usuario, "EJERCICIOS", "ABRIR_EJERCICIO",
                            "Apertura automática del ejercicio " + anioSig,
                            "EJERCICIO", anioSig);
                    }
                    catch { }
                }
                else
                {
                    string estado = Convert.ToString(ejSig["ESTADO"] ?? "") ?? "";
                    if (!estado.Equals("ABIERTO", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("El siguiente ejercicio existe pero no está ABIERTO.");
                }

                // 5) Apertura desde saldos (contra 999)
                long asientoAperturaId = GenerarAsientoAperturaDesdeSaldos(empresaId, iniSig, conceptoApertura, ini, fin, cn, tx);
                AutoAsientosService.Registrar(empresaId, anioSig, AutoAsientosService.TIPO_APERTURA, asientoAperturaId, iniSig, conceptoApertura, usuario, cn, tx);

                try
                {
                    AuditoriaService.Log(empresaId, usuario, "EJERCICIOS", "APERTURA_DESDE_CIERRE",
                        "Asiento de apertura del ejercicio " + anioSig + " desde saldos del " + anio +
                        " (contra " + CUENTA_PUENTE + ") ID " + asientoAperturaId,
                        "EJERCICIO", anioSig);
                }
                catch { }

                try
                {
                    AuditoriaService.Log(empresaId, usuario, "EJERCICIOS", "CIERRE_APERTURA",
                        "Cierre + Apertura completado. " + anio + " -> " + anioSig,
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

        private static long GenerarAsientoCierreBalance(int empresaId, DateTime fechaAsiento, string concepto, OleDbConnection cn, OleDbTransaction tx)
        {
            DataTable dt = ObtenerSaldosBalanceParaCierre(empresaId, fechaAsiento, cn, tx);

            long asientoId = DbHelper.InsertCtAsiento(empresaId, fechaAsiento.Date, concepto, 0L, cn, tx);

            decimal totalDebe = 0m;
            decimal totalHaber = 0m;

            for (int i = 0; i < dt.Rows.Count; i++)
            {
                string cuenta = Convert.ToString(dt.Rows[i]["CUENTA_CODIGO"] ?? "") ?? "";
                string nombre = Convert.ToString(dt.Rows[i]["CUENTA_NOMBRE"] ?? "") ?? "";
                decimal saldo = Convert.ToDecimal(dt.Rows[i]["SALDO"]); // debe - haber

                decimal debe = 0m;
                decimal haber = 0m;

                if (saldo > 0m) haber = saldo;
                else debe = Math.Abs(saldo);

                totalDebe += debe;
                totalHaber += haber;

                DbHelper.InsertCtApunte(empresaId, asientoId, cuenta, nombre, debe, haber,
                    null, 0L, null, null, null, cn, tx);
            }

            decimal diff = totalDebe - totalHaber;
            if (diff != 0m)
            {
                decimal debe999 = 0m;
                decimal haber999 = 0m;

                if (diff > 0m) haber999 = diff;
                else debe999 = Math.Abs(diff);

                DbHelper.InsertCtApunte(empresaId, asientoId, CUENTA_PUENTE, CUENTA_PUENTE_NOMBRE, debe999, haber999,
                    null, 0L, null, null, null, cn, tx);
            }

            return asientoId;
        }

        private static long GenerarAsientoAperturaDesdeSaldos(int empresaId, DateTime fechaAsiento, string concepto, DateTime desde, DateTime hasta, OleDbConnection cn, OleDbTransaction tx)
        {
            DataTable dt = ObtenerSaldosBalanceParaApertura(empresaId, desde, hasta, cn, tx);

            long asientoId = DbHelper.InsertCtAsiento(empresaId, fechaAsiento.Date, concepto, 0L, cn, tx);

            decimal totalDebe = 0m;
            decimal totalHaber = 0m;

            for (int i = 0; i < dt.Rows.Count; i++)
            {
                string cuenta = Convert.ToString(dt.Rows[i]["CUENTA_CODIGO"] ?? "") ?? "";
                string nombre = Convert.ToString(dt.Rows[i]["CUENTA_NOMBRE"] ?? "") ?? "";
                decimal saldo = Convert.ToDecimal(dt.Rows[i]["SALDO"]); // debe - haber

                decimal debe = 0m;
                decimal haber = 0m;

                if (saldo > 0m) debe = saldo;
                else haber = Math.Abs(saldo);

                totalDebe += debe;
                totalHaber += haber;

                DbHelper.InsertCtApunte(empresaId, asientoId, cuenta, nombre, debe, haber,
                    null, 0L, null, null, null, cn, tx);
            }

            decimal diff = totalDebe - totalHaber;
            if (diff != 0m)
            {
                decimal debe999 = 0m;
                decimal haber999 = 0m;

                if (diff > 0m) haber999 = diff;
                else debe999 = Math.Abs(diff);

                DbHelper.InsertCtApunte(empresaId, asientoId, CUENTA_PUENTE, CUENTA_PUENTE_NOMBRE, debe999, haber999,
                    null, 0L, null, null, null, cn, tx);
            }

            return asientoId;
        }

        private static DataTable ObtenerSaldosBalanceParaCierre(int empresaId, DateTime hasta, OleDbConnection cn, OleDbTransaction tx)
        {
            string sql = @"
SELECT 
    A.CUENTA_CODIGO,
    MAX(A.CUENTA_NOMBRE) AS CUENTA_NOMBRE,
    SUM(A.DEBE - A.HABER) AS SALDO
FROM CT_APUNTES A
INNER JOIN CT_ASIENTOS S ON S.ID = A.ASIENTO_ID
WHERE S.EMPRESA_ID = ?
  AND S.FECHA <= ?
  AND (
        LEFT(A.CUENTA_CODIGO,1) IN ('1','2','3','4','5')
        OR LEFT(A.CUENTA_CODIGO,3) = '129'
      )
GROUP BY A.CUENTA_CODIGO
HAVING SUM(A.DEBE - A.HABER) <> 0
ORDER BY A.CUENTA_CODIGO";

            using (var cmd = new OleDbCommand(sql, cn, tx))
            {
                cmd.Parameters.Add(new OleDbParameter("@p1", OleDbType.Integer) { Value = empresaId });
                cmd.Parameters.Add(new OleDbParameter("@p2", OleDbType.Date) { Value = hasta.Date });
                using (var da = new OleDbDataAdapter(cmd))
                {
                    var dt = new DataTable();
                    da.Fill(dt);
                    return dt;
                }
            }
        }

        private static DataTable ObtenerSaldosBalanceParaApertura(int empresaId, DateTime desde, DateTime hasta, OleDbConnection cn, OleDbTransaction tx)
        {
            string sql = @"
SELECT 
    A.CUENTA_CODIGO,
    MAX(A.CUENTA_NOMBRE) AS CUENTA_NOMBRE,
    SUM(A.DEBE - A.HABER) AS SALDO
FROM CT_APUNTES A
INNER JOIN CT_ASIENTOS S ON S.ID = A.ASIENTO_ID
WHERE S.EMPRESA_ID = ?
  AND S.FECHA >= ?
  AND S.FECHA <= ?
  AND (
        LEFT(A.CUENTA_CODIGO,1) IN ('1','2','3','4','5')
        OR LEFT(A.CUENTA_CODIGO,3) = '129'
      )
GROUP BY A.CUENTA_CODIGO
HAVING SUM(A.DEBE - A.HABER) <> 0
ORDER BY A.CUENTA_CODIGO";

            using (var cmd = new OleDbCommand(sql, cn, tx))
            {
                cmd.Parameters.Add(new OleDbParameter("@p1", OleDbType.Integer) { Value = empresaId });
                cmd.Parameters.Add(new OleDbParameter("@p2", OleDbType.Date) { Value = desde.Date });
                cmd.Parameters.Add(new OleDbParameter("@p3", OleDbType.Date) { Value = hasta.Date });
                using (var da = new OleDbDataAdapter(cmd))
                {
                    var dt = new DataTable();
                    da.Fill(dt);
                    return dt;
                }
            }
        }
    }
}
