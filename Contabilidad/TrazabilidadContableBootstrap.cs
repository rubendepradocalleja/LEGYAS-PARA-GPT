// Archivo: Contabilidad/TrazabilidadContableBootstrap.cs
using LEGYAS.Data;

namespace LEGYAS.Contabilidad
{
    /// <summary>
    /// Enforcer de trazabilidad contable:
    /// asegura que los orígenes tengan PreAsientoId y AsientoId
    /// (migración suave, no rompe BDs antiguas).
    /// </summary>
    public static class TrazabilidadContableBootstrap
    {
        public static void Ensure(AccessDb db)
        {
            if (db == null) return;

            // FACTURACION (ya suele existir, pero lo aseguramos)
            AccessSchema.TryAddColumn(db, "FAC_Facturas", "PreAsientoId", "LONG", null);
            AccessSchema.TryAddColumn(db, "FAC_Facturas", "AsientoId", "LONG", null);
            AccessSchema.TryCreateIndex(db, "IX_FAC_Facturas_PreAsientoId", "FAC_Facturas", "PreAsientoId");
            AccessSchema.TryCreateIndex(db, "IX_FAC_Facturas_AsientoId", "FAC_Facturas", "AsientoId");

            // RECIBOS (faltaba asegurar estas columnas)
            AccessSchema.TryAddColumn(db, "REC_Recibos", "PreAsientoId", "LONG", null);
            AccessSchema.TryAddColumn(db, "REC_Recibos", "AsientoId", "LONG", null);
            AccessSchema.TryCreateIndex(db, "IX_REC_Recibos_PreAsientoId", "REC_Recibos", "PreAsientoId");
            AccessSchema.TryCreateIndex(db, "IX_REC_Recibos_AsientoId", "REC_Recibos", "AsientoId");

            // TALLER (movimientos)
            AccessSchema.TryAddColumn(db, "T_MovimientosTaller", "PreAsientoId", "LONG", null);
            AccessSchema.TryAddColumn(db, "T_MovimientosTaller", "AsientoId", "LONG", null);
            AccessSchema.TryAddColumn(db, "T_MovimientosTaller", "Contabilizado", "YESNO", 0);
            AccessSchema.TryCreateIndex(db, "IX_T_MovimientosTaller_PreAsientoId", "T_MovimientosTaller", "PreAsientoId");
            AccessSchema.TryCreateIndex(db, "IX_T_MovimientosTaller_AsientoId", "T_MovimientosTaller", "AsientoId");

            // RECAMBIOS (documentos y movimientos)
            AccessSchema.TryAddColumn(db, "RC_Documentos", "PreAsientoId", "LONG", null);
            AccessSchema.TryAddColumn(db, "RC_Documentos", "AsientoId", "LONG", null);
            AccessSchema.TryCreateIndex(db, "IX_RC_Documentos_PreAsientoId", "RC_Documentos", "PreAsientoId");
            AccessSchema.TryCreateIndex(db, "IX_RC_Documentos_AsientoId", "RC_Documentos", "AsientoId");

            AccessSchema.TryAddColumn(db, "RC_Movimientos", "PreAsientoId", "LONG", null);
            AccessSchema.TryAddColumn(db, "RC_Movimientos", "AsientoId", "LONG", null);
            AccessSchema.TryAddColumn(db, "RC_Movimientos", "Contabilizado", "YESNO", 0);
            AccessSchema.TryCreateIndex(db, "IX_RC_Movimientos_PreAsientoId", "RC_Movimientos", "PreAsientoId");
            AccessSchema.TryCreateIndex(db, "IX_RC_Movimientos_AsientoId", "RC_Movimientos", "AsientoId");
        }
    }
}
