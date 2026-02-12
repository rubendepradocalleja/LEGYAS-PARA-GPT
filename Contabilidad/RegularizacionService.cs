using System;
using System.Data;
using System.Data.OleDb;

namespace LEGYAS.Contabilidad
{
    public static class RegularizacionService
    {
        public const string CUENTA_RESULTADO = "129";
        public const string CUENTA_RESULTADO_NOMBRE = "Resultado del ejercicio";

        public static decimal GenerarAsientoRegularizacion(int empresaId, DateTime desde, DateTime hasta, DateTime fechaAsiento, string concepto, string usuario)
        {
            LEGYAS.ContabilidadService.Ensure(empresaId);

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
  AND LEFT(A.CUENTA_CODIGO,1) IN ('6','7')
GROUP BY A.CUENTA_CODIGO
HAVING SUM(A.DEBE - A.HABER) <> 0
ORDER BY A.CUENTA_CODIGO";

            using (var cn = DbHelper.OpenConnection("SAMOA.MDB"))
            using (var tx = cn.BeginTransaction())
            {
                DataTable dt;
                using (var cmd = new OleDbCommand(sql, cn, tx))
                {
                    cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Integer, Value = empresaId });
                    cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Date, Value = desde.Date });
                    cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Date, Value = hasta.Date });

                    using (var da = new OleDbDataAdapter(cmd))
                    {
                        dt = new DataTable();
                        da.Fill(dt);
                    }
                }

                if (dt.Rows.Count == 0)
                    throw new InvalidOperationException("No hay movimientos 6/7 para regularizar en el periodo.");

                if (string.IsNullOrWhiteSpace(concepto))
                    concepto = "Asiento de regularización (PyG)";

                long asientoId = DbHelper.InsertCtAsiento(
                    empresaId,
                    fechaAsiento.Date,
                    concepto,
                    0L,
                    cn,
                    tx
                );

                decimal totalDebe = 0m;
                decimal totalHaber = 0m;

                for (int i = 0; i < dt.Rows.Count; i++)
                {
                    string cuenta = Convert.ToString(dt.Rows[i]["CUENTA_CODIGO"] ?? "") ?? "";
                    string nombre = Convert.ToString(dt.Rows[i]["CUENTA_NOMBRE"] ?? "") ?? "";
                    decimal saldo = Convert.ToDecimal(dt.Rows[i]["SALDO"]);

                    decimal debe = 0m;
                    decimal haber = 0m;

                    // saldo = debe - haber
                    // Para dejar a cero la cuenta:
                    //  - saldo > 0 (deudor) => poner HABER por saldo
                    //  - saldo < 0 (acreedor) => poner DEBE por abs(saldo)
                    if (saldo > 0m)
                        haber = saldo;
                    else
                        debe = Math.Abs(saldo);

                    totalDebe += debe;
                    totalHaber += haber;

                    DbHelper.InsertCtApunte(
                        empresaId,
                        asientoId,
                        cuenta,
                        nombre,
                        debe,
                        haber,
                        null,   // clienteId
                        0L,     // facturaId (no nullable)
                        null,   // baseImp
                        null,   // tipoIva
                        null,   // cuotaIva
                        cn,
                        tx
                    );
                }

                decimal resultado = totalDebe - totalHaber; // ingresos - gastos (si >0 beneficio)
                if (resultado != 0m)
                {
                    decimal debe129 = 0m;
                    decimal haber129 = 0m;

                    // Para cuadrar el asiento, 129 irá al contrario del resultado:
                    // Si resultado > 0 => Debe > Haber => 129 en HABER
                    // Si resultado < 0 => 129 en DEBE
                    if (resultado > 0m)
                        haber129 = resultado;
                    else
                        debe129 = Math.Abs(resultado);

                    DbHelper.InsertCtApunte(
                        empresaId,
                        asientoId,
                        CUENTA_RESULTADO,
                        CUENTA_RESULTADO_NOMBRE,
                        debe129,
                        haber129,
                        null,   // clienteId
                        0L,     // facturaId
                        null,   // baseImp
                        null,   // tipoIva
                        null,   // cuotaIva
                        cn,
                        tx
                    );
                }

                tx.Commit();
                return resultado;
            }
        }
    }
}
