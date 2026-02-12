// REEMPLAZAR ENTERO: Recibos/RecibosCircuitService.cs
using System;
using LEGYAS.Data;

namespace LEGYAS.Recibos
{
    /// <summary>
    /// Capa fina para cerrar el circuito "Factura -> Recibo" sin duplicar lógica.
    /// La fuente de verdad es RecibosService (y REC_Recibos).
    /// </summary>
    public static class RecibosCircuitService
    {
        public static void Ensure(AccessDb db)
        {
            if (db == null) return;
            RecibosBootstrap.Ensure(db);

            // Por si venimos de prototipos antiguos:
            try { db.ExecuteNonQuery("DROP INDEX UX_REC_Recibos_EmpresaFactura ON REC_Recibos"); } catch { }
        }

        /// <summary>
        /// Intenta crear el/los recibo(s) asociados a una factura emitida.
        /// Best-effort: nunca debe romper el proceso de emisión.
        /// </summary>
        public static void TryCrearReciboDesdeFactura(AccessDb db, int empresaId, long facturaId, string usuario)
        {
            if (db == null) return;
            if (empresaId <= 0 || facturaId <= 0) return;

            try { Ensure(db); } catch { }

            try
            {
                var svc = new RecibosService(db);

                // 1) preferimos plan (plazos) si está disponible
                try { svc.EnsureRecibosPlanDesdeFactura(empresaId, facturaId, emitirRecibos: false); } catch { }

                // 2) si sigue sin existir ninguno, generamos uno simple
                long any = 0;
                try
                {
                    var o = db.ExecuteScalar(
                        "SELECT TOP 1 Id FROM REC_Recibos WHERE EmpresaId=? AND FacturaId=? ORDER BY Id DESC",
                        AccessDb.P("@p1", empresaId),
                        AccessDb.P("@p2", facturaId));
                    if (o != null && o != DBNull.Value) any = Convert.ToInt64(o);
                }
                catch { any = 0; }

                if (any > 0) return;

                try { svc.TryGenerarDesdeFactura(empresaId, facturaId, emitirRecibo: false); } catch { }
            }
            catch
            {
                // no bloqueamos emisión
            }
        }
    }
}
