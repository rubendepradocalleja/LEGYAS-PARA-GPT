using System;
using System.Data;
using System.Data.OleDb;
using LEGYAS.Services;

namespace LEGYAS.Contabilidad
{
    public static class ReversoCierreService
    {
        public static void GenerarReversoCierre(int empresaId, int anio, string usuario)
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

                bool usadoHuella = false;

                // 1) Si hay huella: reversar por IDs
                DataTable dtAuto = AutoAsientosService.Obtener(empresaId, anio, cn, tx);
                for (int i = 0; i < dtAuto.Rows.Count; i++)
                {
                    long asientoId = Convert.ToInt64(dtAuto.Rows[i]["ASIENTO_ID"]);
                    GenerarReversoAsiento(empresaId, asientoId, usuario, cn, tx);
                    usadoHuella = true;
                }

                DataTable dtAutoSig = AutoAsientosService.Obtener(empresaId, anioSig, cn, tx);
                for (int i = 0; i < dtAutoSig.Rows.Count; i++)
                {
                    long asientoId = Convert.ToInt64(dtAutoSig.Rows[i]["ASIENTO_ID"]);
                    GenerarReversoAsiento(empresaId, asientoId, usuario, cn, tx);
                    usadoHuella = true;
                }

                // 2) Fallback por concepto si no hay huella
                if (!usadoHuella)
                {
                    ReversarAsientosPorConceptoExacto(empresaId, fechaAperturaSig, conceptoApertura, usuario, cn, tx);
                    ReversarAsientosPorConceptoExacto(empresaId, fin, conceptoCierreBal, usuario, cn, tx);
                    ReversarAsientosPorConceptoExacto(empresaId, fin, conceptoReg, usuario, cn, tx);
                }

                try
                {
                    AuditoriaService.Log(empresaId, usuario, "EJERCICIOS", "REVERSO_CIERRE",
                        "Reverso cierre: generados asientos inversos. Año " + anio + (usadoHuella ? " (por huella)" : " (por concepto)"),
                        "EJERCICIO", anio);
                }
                catch { }

                tx.Commit();
            }
        }

        private static void ReversarAsientosPorConceptoExacto(int empresaId, DateTime fecha, string conceptoExacto, string usuario, OleDbConnection cn, OleDbTransaction tx)
        {
            DataTable dt = DbHelper.FindCtAsientosByConcepto(empresaId, fecha, conceptoExacto, cn, tx);
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                long asientoId = Convert.ToInt64(dt.Rows[i]["ID"]);
                GenerarReversoAsiento(empresaId, asientoId, usuario, cn, tx);
            }
        }

        private static void GenerarReversoAsiento(int empresaId, long asientoIdOriginal, string usuario, OleDbConnection cn, OleDbTransaction tx)
        {
            string sqlAsiento = @"SELECT ID, FECHA, CONCEPTO
FROM CT_ASIENTOS
WHERE ID = ? AND EMPRESA_ID = ?";

            DateTime fecha;
            string concepto;

            using (var cmd = new OleDbCommand(sqlAsiento, cn, tx))
            {
                cmd.Parameters.Add(new OleDbParameter("@p1", OleDbType.BigInt) { Value = asientoIdOriginal });
                cmd.Parameters.Add(new OleDbParameter("@p2", OleDbType.Integer) { Value = empresaId });
                using (var r = cmd.ExecuteReader())
                {
                    if (r == null || !r.Read())
                        return;

                    fecha = Convert.ToDateTime(r["FECHA"]).Date;
                    concepto = Convert.ToString(r["CONCEPTO"] ?? "") ?? "";
                }
            }

            string sqlApuntes = @"SELECT CUENTA_CODIGO, CUENTA_NOMBRE, DEBE, HABER, CLIENTE_ID, FACTURA_ID, BASE_IMP, TIPO_IVA, CUOTA_IVA
FROM CT_APUNTES
WHERE ASIENTO_ID = ?
ORDER BY ID";

            DataTable dtApuntes;
            using (var cmd = new OleDbCommand(sqlApuntes, cn, tx))
            {
                cmd.Parameters.Add(new OleDbParameter("@p1", OleDbType.BigInt) { Value = asientoIdOriginal });
                using (var da = new OleDbDataAdapter(cmd))
                {
                    dtApuntes = new DataTable();
                    da.Fill(dtApuntes);
                }
            }

            if (dtApuntes.Rows.Count == 0)
                return;

            string conceptoRev = "REVERSO " + concepto + " [ID " + asientoIdOriginal + "]";
            long asientoRevId = DbHelper.InsertCtAsiento(empresaId, fecha, conceptoRev, 0L, cn, tx);

            for (int i = 0; i < dtApuntes.Rows.Count; i++)
            {
                DataRow row = dtApuntes.Rows[i];

                string cuenta = Convert.ToString(row["CUENTA_CODIGO"] ?? "") ?? "";
                string nombre = Convert.ToString(row["CUENTA_NOMBRE"] ?? "") ?? "";

                decimal debe = row["DEBE"] == DBNull.Value ? 0m : Convert.ToDecimal(row["DEBE"]);
                decimal haber = row["HABER"] == DBNull.Value ? 0m : Convert.ToDecimal(row["HABER"]);

                long? clienteId = null;
                if (dtApuntes.Columns.Contains("CLIENTE_ID") && row["CLIENTE_ID"] != DBNull.Value)
                    clienteId = Convert.ToInt64(row["CLIENTE_ID"]);

                long facturaId = 0L;
                if (dtApuntes.Columns.Contains("FACTURA_ID") && row["FACTURA_ID"] != DBNull.Value)
                    facturaId = Convert.ToInt64(row["FACTURA_ID"]);

                decimal? baseImp = null;
                if (dtApuntes.Columns.Contains("BASE_IMP") && row["BASE_IMP"] != DBNull.Value)
                    baseImp = Convert.ToDecimal(row["BASE_IMP"]);

                double? tipoIva = null;
                if (dtApuntes.Columns.Contains("TIPO_IVA") && row["TIPO_IVA"] != DBNull.Value)
                    tipoIva = Convert.ToDouble(row["TIPO_IVA"]);

                decimal? cuotaIva = null;
                if (dtApuntes.Columns.Contains("CUOTA_IVA") && row["CUOTA_IVA"] != DBNull.Value)
                    cuotaIva = Convert.ToDecimal(row["CUOTA_IVA"]);

                DbHelper.InsertCtApunte(
                    empresaId,
                    asientoRevId,
                    cuenta,
                    nombre,
                    haber,
                    debe,
                    clienteId,
                    facturaId,
                    baseImp,
                    tipoIva,
                    cuotaIva,
                    cn,
                    tx
                );
            }

            try
            {
                AuditoriaService.Log(empresaId, usuario, "ASIENTOS", "REVERSO_ASIENTO",
                    "Reverso generado. Original=" + asientoIdOriginal + " Reverso=" + asientoRevId,
                    "CT_ASIENTOS", asientoRevId);
            }
            catch { }
        }
    }
}
