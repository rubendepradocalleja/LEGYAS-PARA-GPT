using System;
using System.Data.OleDb;

namespace LEGYAS.Facturacion
{
    /// <summary>
    /// Operaciones fiscales "de usuario": procesar todo, reintentar errores.
    /// No toca UI. Se apoya en los servicios existentes y es tolerante a esquemas antiguos (cola única) o nuevos (tablas por módulo).
    /// </summary>
    public static class FiscalOperacionesService
    {
        private const string MDB = "SAMOA.MDB";

        public static string ProcesarTodo(int maxPorModulo)
        {
            var r1 = FiscalProcesadorService.ProcesarPendientesSii(maxPorModulo);
            var r2 = FiscalProcesadorService.ProcesarPendientesTbai(maxPorModulo);
            return r1 + " | " + r2;
        }

        public static string ReintentarErroresSii(int max = 1000)
        {
            int n = ReintentarErrores("SII", max);
            return $"SII: reintentados={n}";
        }

        public static string ReintentarErroresTbai(int max = 1000)
        {
            int n = ReintentarErrores("TBAI", max);
            return $"TicketBAI: reintentados={n}";
        }

        private static int ReintentarErrores(string modulo, int max)
        {
            // Intentamos primero el esquema nuevo (FC_SII_ENVIO / FC_TBAI_ENVIO) y si falla, caemos al esquema antiguo (FC_ENVIO_COLA).
            try
            {
                if (string.Equals(modulo, "SII", StringComparison.OrdinalIgnoreCase))
                    return ReintentarTabla("FC_SII_ENVIO", max);
                else
                    return ReintentarTabla("FC_TBAI_ENVIO", max);
            }
            catch
            {
                // Esquema antiguo (cola única)
                return ReintentarColaAntigua(modulo, max);
            }
        }

        private static int ReintentarTabla(string table, int max)
        {
            using (var cn = DbHelper.OpenConnection(MDB))
            {

                // Access no soporta TOP en UPDATE de forma estándar: hacemos SELECT IDs y luego UPDATE por ID.
                using (var cmdSel = new OleDbCommand($"SELECT ID FROM {table} WHERE ESTADO='ERROR' ORDER BY ID", cn))
                using (var rd = cmdSel.ExecuteReader())
                {
                    int count = 0;
                    while (rd != null && rd.Read())
                    {
                        long id = Convert.ToInt64(rd["ID"]);
                        using (var cmdUp = new OleDbCommand($"UPDATE {table} SET ESTADO='PENDIENTE' WHERE ID=?", cn))
                        {
                            cmdUp.Parameters.AddWithValue("@p1", id);
                            cmdUp.ExecuteNonQuery();
                        }
                        count++;
                        if (count >= max) break;
                    }
                    return count;
                }
            }
        }

        private static int ReintentarColaAntigua(string modulo, int max)
        {
            using (var cn = DbHelper.OpenConnection(MDB))
            {
                using (var cmdSel = new OleDbCommand("SELECT ID FROM FC_ENVIO_COLA WHERE ESTADO='ERROR' AND TIPO=? ORDER BY ID", cn))
                {
                    cmdSel.Parameters.AddWithValue("@p1", modulo);
                    using (var rd = cmdSel.ExecuteReader())
                    {
                        int count = 0;
                        while (rd != null && rd.Read())
                        {
                            long id = Convert.ToInt64(rd["ID"]);
                            using (var cmdUp = new OleDbCommand("UPDATE FC_ENVIO_COLA SET ESTADO='PENDIENTE' WHERE ID=?", cn))
                            {
                                cmdUp.Parameters.AddWithValue("@p1", id);
                                cmdUp.ExecuteNonQuery();
                            }
                            count++;
                            if (count >= max) break;
                        }
                        return count;
                    }
                }
            }
        }
    }
}
