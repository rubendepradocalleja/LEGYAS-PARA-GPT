using System;
using System.Data;
using System.Data.OleDb;

namespace LEGYAS.Services
{
    /// <summary>
    /// Contabiliza una compra en CT_ASIENTOS + CT_APUNTES.
    /// Regla:
    ///   Debe  : cuenta gasto (6xx) por Base
    ///   Debe  : 472 por Cuota IVA
    ///   Haber : cuenta proveedor (400) por Total
    /// </summary>
    public static class ComprasContabilidadService
    {
        public static long ContabilizarCompra(int empresaId, long compraId, string usuario = null)
        {
            DbHelper.EnsureTablaCompras();
            DbHelper.EnsureTablasContabilidad();

            DataRow compra = DbHelper.GetCompraById(compraId);
            if (compra == null)
                throw new InvalidOperationException("No existe la compra indicada.");

            // Si ya está contabilizada, devolvemos el asiento
            if (compra["ASIENTO_ID"] != DBNull.Value && Convert.ToInt64(compra["ASIENTO_ID"]) > 0)
                return Convert.ToInt64(compra["ASIENTO_ID"]);

            DateTime fecha = Convert.ToDateTime(compra["FECHA"]);
            long numeroAsiento = GetSiguienteNumeroAsiento(empresaId, fecha.Year);

            string concepto = compra["CONCEPTO"] == DBNull.Value ? "Compra" : Convert.ToString(compra["CONCEPTO"]);
            string cuenta400 = compra["CUENTA_400"] == DBNull.Value ? null : Convert.ToString(compra["CUENTA_400"]);
            string cuentaGasto = compra["CUENTA_GASTO"] == DBNull.Value ? null : Convert.ToString(compra["CUENTA_GASTO"]);

            decimal baseImp = compra["BASE_IMP"] == DBNull.Value ? 0m : Convert.ToDecimal(compra["BASE_IMP"]);
            double tipoIva = compra["TIPO_IVA"] == DBNull.Value ? 0.0 : Convert.ToDouble(compra["TIPO_IVA"]);
            decimal cuotaIva = compra["CUOTA_IVA"] == DBNull.Value ? 0m : Convert.ToDecimal(compra["CUOTA_IVA"]);
            decimal total = compra["TOTAL"] == DBNull.Value ? baseImp + cuotaIva : Convert.ToDecimal(compra["TOTAL"]);

            if (string.IsNullOrWhiteSpace(cuenta400))
                throw new InvalidOperationException("La compra no tiene cuenta 400 asignada (CUENTA_400).");

            if (string.IsNullOrWhiteSpace(cuentaGasto))
                cuentaGasto = "600000"; // por defecto, se puede cambiar en el formulario

            using (var cn = DbHelper.OpenConnection("SAMOA.MDB"))
            using (var tx = cn.BeginTransaction())
            {
                long asientoId;

                // 1) Insert CT_ASIENTOS
                using (var cmd = new OleDbCommand(@"
INSERT INTO CT_ASIENTOS (EMPRESA_ID, FECHA, NUMERO, CONCEPTO, ORIGEN_TIPO, ORIGEN_ID, USUARIO, CREADO_EN)
VALUES (?, ?, ?, ?, ?, ?, ?, ?)
", cn, tx))
                {
                    cmd.Parameters.Add(new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId });
                    cmd.Parameters.Add(new OleDbParameter("@FECHA", OleDbType.Date) { Value = fecha });
                    cmd.Parameters.Add(new OleDbParameter("@NUMERO", OleDbType.Integer) { Value = numeroAsiento });
                    cmd.Parameters.Add(new OleDbParameter("@CONCEPTO", OleDbType.VarWChar) { Value = concepto });
                    cmd.Parameters.Add(new OleDbParameter("@ORIGEN_TIPO", OleDbType.VarWChar) { Value = "COMPRA" });
                    cmd.Parameters.Add(new OleDbParameter("@ORIGEN_ID", OleDbType.Integer) { Value = compraId });
                    cmd.Parameters.Add(new OleDbParameter("@USUARIO", OleDbType.VarWChar) { Value = (object)usuario ?? DBNull.Value });
                    cmd.Parameters.Add(new OleDbParameter("@CREADO_EN", OleDbType.Date) { Value = DateTime.Now });

                    cmd.ExecuteNonQuery();
                }

                using (var cmdId = new OleDbCommand("SELECT @@IDENTITY", cn, tx))
                    asientoId = Convert.ToInt64(cmdId.ExecuteScalar());

                // 2) Apunte gasto (Debe)
                InsertApunte(cn, tx, asientoId, empresaId, cuentaGasto, baseImp, 0m, null, null, baseImp, tipoIva, cuotaIva);

                // 3) Apunte IVA soportado (Debe) si procede
                if (cuotaIva != 0m)
                    InsertApunte(cn, tx, asientoId, empresaId, "472000", cuotaIva, 0m, null, null, baseImp, tipoIva, cuotaIva);

                // 4) Apunte proveedor (Haber)
                InsertApunte(cn, tx, asientoId, empresaId, cuenta400, 0m, total, null, null, baseImp, tipoIva, cuotaIva);

                // 5) Marcar compra como contabilizada
                using (var cmd = new OleDbCommand("UPDATE COMPRAS SET ASIENTO_ID=?, ESTADO=?, MODIF_EN=? WHERE ID=?", cn, tx))
                {
                    cmd.Parameters.Add(new OleDbParameter("@ASIENTO_ID", OleDbType.Integer) { Value = asientoId });
                    cmd.Parameters.Add(new OleDbParameter("@ESTADO", OleDbType.VarWChar) { Value = "CONTABILIZADA" });
                    cmd.Parameters.Add(new OleDbParameter("@MODIF_EN", OleDbType.Date) { Value = DateTime.Now });
                    cmd.Parameters.Add(new OleDbParameter("@ID", OleDbType.Integer) { Value = compraId });
                    cmd.ExecuteNonQuery();
                }

                tx.Commit();
                return asientoId;
            }
        }

        private static void InsertApunte(
            OleDbConnection cn,
            OleDbTransaction tx,
            long asientoId,
            int empresaId,
            string cuentaCodigo,
            decimal debe,
            decimal haber,
            long? clienteId,
            long? facturaId,
            decimal baseImp,
            double tipoIva,
            decimal cuotaIva)
        {
            using (var cmd = new OleDbCommand(@"
INSERT INTO CT_APUNTES
(ASIENTO_ID, EMPRESA_ID, CUENTA_CODIGO, CUENTA_NOMBRE, DEBE, HABER, CLIENTE_ID, FACTURA_ID, BASE_IMP, TIPO_IVA, CUOTA_IVA)
VALUES
(?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)
", cn, tx))
            {
                cmd.Parameters.Add(new OleDbParameter("@ASIENTO_ID", OleDbType.Integer) { Value = asientoId });
                cmd.Parameters.Add(new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId });
                cmd.Parameters.Add(new OleDbParameter("@CUENTA_CODIGO", OleDbType.VarWChar) { Value = cuentaCodigo });
                cmd.Parameters.Add(new OleDbParameter("@CUENTA_NOMBRE", OleDbType.VarWChar) { Value = DBNull.Value });
                cmd.Parameters.Add(new OleDbParameter("@DEBE", OleDbType.Currency) { Value = debe });
                cmd.Parameters.Add(new OleDbParameter("@HABER", OleDbType.Currency) { Value = haber });
                cmd.Parameters.Add(new OleDbParameter("@CLIENTE_ID", OleDbType.Integer) { Value = (object)clienteId ?? DBNull.Value });
                cmd.Parameters.Add(new OleDbParameter("@FACTURA_ID", OleDbType.Integer) { Value = (object)facturaId ?? DBNull.Value });
                cmd.Parameters.Add(new OleDbParameter("@BASE_IMP", OleDbType.Currency) { Value = baseImp });
                cmd.Parameters.Add(new OleDbParameter("@TIPO_IVA", OleDbType.Double) { Value = tipoIva });
                cmd.Parameters.Add(new OleDbParameter("@CUOTA_IVA", OleDbType.Currency) { Value = cuotaIva });
                cmd.ExecuteNonQuery();
            }
        }

        private static long GetSiguienteNumeroAsiento(int empresaId, int anio)
        {
            using (var cn = DbHelper.OpenConnection("SAMOA.MDB"))
            using (var cmd = new OleDbCommand(
                "SELECT IIF(MAX(NUMERO) IS NULL, 1, MAX(NUMERO)+1) FROM CT_ASIENTOS WHERE EMPRESA_ID=? AND Year(FECHA)=?",
                cn))
            {
                cmd.Parameters.Add(new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId });
                cmd.Parameters.Add(new OleDbParameter("@ANIO", OleDbType.Integer) { Value = anio });
                return Convert.ToInt64(cmd.ExecuteScalar());
            }
        }
    }
}
