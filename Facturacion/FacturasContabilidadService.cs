using System;
using LEGYAS.Contabilidad;
using LEGYAS.Data;

namespace LEGYAS.Facturacion
{
    /// <summary>
    /// Wrapper de compatibilidad: contabiliza una factura siguiendo el circuito único:
    /// FACTURACIÓN (FAC_*) -> PRE-ASIENTO (C_*) -> CONTABILIDAD (CT_*).
    ///
    /// IMPORTANTE: no usa ni crea FC_FACTURAS (obsoleto).
    /// </summary>
    public static class FacturasContabilidadService
    {
        public static long ContabilizarFactura(int empresaId, long facturaId, string usuario)
        {
            if (empresaId <= 0) throw new InvalidOperationException("EmpresaId inválida.");
            if (facturaId <= 0) throw new ArgumentException("FacturaId inválida.");

            var dbPath = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(dbPath))
                throw new InvalidOperationException("No se ha podido resolver la BD principal.");

            using (var db = new AccessDb(dbPath))
            {
                // Asegurar circuito
                FacturacionBootstrap.Ensure(db);
                ContabilidadBootstrap.Ensure(db);
                IntegracionContableBootstrap.EnsureDefaults(db, empresaId);
                TrazabilidadContableBootstrap.Ensure(db);
                try { DbHelper.EnsureTablasContabilidad(); } catch { }

                // Ya contabilizada -> devolver
                try
                {
                    var o = db.ExecuteScalar("SELECT AsientoId FROM FAC_Facturas WHERE Id=? AND EmpresaId=?",
                        AccessDb.P("@p1", facturaId),
                        AccessDb.P("@p2", empresaId));

                    var existing = ToLong(o);
                    if (existing > 0) return existing;
                }
                catch { }

                // 1) Generar / asegurar PreAsiento desde la factura (solo EMITIDA)
                var preId = IntegracionContableService.EnsurePreAsientoFactura(db, empresaId, facturaId);
                if (preId <= 0)
                    throw new InvalidOperationException("No se pudo generar pre-asiento (¿la factura está EMITIDA?).");

                // 2) Contabilizar pre-asiento -> CT_ASIENTOS + CT_APUNTES y trazabilidad
                var svc = new ContabilizacionService(db);
                var asientoId = svc.ContabilizarPreAsiento(preId);

                return asientoId;
            }
        }

        private static long ToLong(object o)
        {
            try { return (o == null || o == DBNull.Value) ? 0L : Convert.ToInt64(o); }
            catch { return 0L; }
        }
    }
}
