using System;
using System.Data;
using System.Data.OleDb;

namespace LEGYAS.Contabilidad
{
    public static class AsientoAperturaService
    {
        public static void GenerarAsientoApertura(int empresaId, int anioNuevo, DateTime fechaApertura)
        {
            LEGYAS.ContabilidadService.Ensure(empresaId);

            int anioAnterior = anioNuevo - 1;

            string sqlSaldos = @"
SELECT 
    A.CUENTA_CODIGO,
    MAX(A.CUENTA_NOMBRE) AS CUENTA_NOMBRE,
    SUM(A.DEBE - A.HABER) AS SALDO
FROM CT_APUNTES A
INNER JOIN CT_ASIENTOS S ON S.ID = A.ASIENTO_ID
WHERE S.EMPRESA_ID = ?
  AND Year(S.FECHA) = ?
GROUP BY A.CUENTA_CODIGO
HAVING SUM(A.DEBE - A.HABER) <> 0";

            using (var cn = DbHelper.OpenConnection("SAMOA.MDB"))
            using (var tx = cn.BeginTransaction())
            {
                DataTable dtSaldos;
                using (var cmd = new OleDbCommand(sqlSaldos, cn, tx))
                {
                    cmd.Parameters.Add(new OleDbParameter("@p1", OleDbType.Integer) { Value = empresaId });
                    cmd.Parameters.Add(new OleDbParameter("@p2", OleDbType.Integer) { Value = anioAnterior });

                    using (var da = new OleDbDataAdapter(cmd))
                    {
                        dtSaldos = new DataTable();
                        da.Fill(dtSaldos);
                    }
                }

                if (dtSaldos.Rows.Count == 0)
                    throw new InvalidOperationException("No existen saldos para generar el asiento de apertura.");

                long asientoId = DbHelper.InsertCtAsiento(
                    empresaId,
                    fechaApertura.Date,
                    $"Asiento de apertura ejercicio {anioNuevo}",
                    0,
                    cn,
                    tx
                );

                foreach (DataRow r in dtSaldos.Rows)
                {
                    string cuentaCodigo = Convert.ToString(r["CUENTA_CODIGO"] ?? "") ?? "";
                    string cuentaNombre = Convert.ToString(r["CUENTA_NOMBRE"] ?? "") ?? "";

                    if (string.IsNullOrWhiteSpace(cuentaCodigo))
                        continue;

                    decimal saldo = Convert.ToDecimal(r["SALDO"]);

                    decimal debe = saldo > 0 ? saldo : 0m;
                    decimal haber = saldo < 0 ? Math.Abs(saldo) : 0m;

                    DbHelper.InsertCtApunte(
                        empresaId,
                        asientoId,
                        cuentaCodigo,
                        cuentaNombre,
                        debe,
                        haber,
                        null,
                        0,
                        null,
                        null,
                        null,
                        cn,
                        tx
                    );
                }

                tx.Commit();
            }
        }
    }
}
