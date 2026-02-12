// Core/CircuitBootstrapper.cs
using System;
using LEGYAS.Data;
using LEGYAS.Facturacion;
using LEGYAS.Contabilidad;

namespace LEGYAS.Core
{
    /// <summary>
    /// Asegura el circuito completo (sin duplicar):
    /// - Facturación operativa: FAC_*
    /// - PreAsientos: C_*
    /// - Contabilidad definitiva: CT_*
    /// - Trazabilidad: columnas AsientoId/PreAsientoId en orígenes
    /// </summary>
    public static class CircuitBootstrapper
    {
        public static void EnsureEmpresaCircuit(int empresaId)
        {
            if (empresaId <= 0) return;
            if (!DbSession.IsReady) return;

            try
            {
                using (var db = DbSession.OpenDb())
                {
                    try { FacturacionBootstrap.Ensure(db); } catch { }
                    try { ContabilidadBootstrap.Ensure(db); } catch { }

                    // CT_* (diario real)
                    try { DbHelper.EnsureTablasContabilidad(); } catch { }

                    // Columnas de trazabilidad en orígenes (FAC_Facturas, etc.)
                    try { TrazabilidadContableBootstrap.Ensure(db); } catch { }
                }
            }
            catch { }
        }
    }
}
