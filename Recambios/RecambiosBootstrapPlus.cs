// NUEVO: Recambios/RecambiosBootstrapPlus.cs
using LEGYAS.Data;

namespace LEGYAS.Recambios
{
    /// <summary>
    /// Bootstrap ADICIONAL (sin duplicar RecambiosBootstrap):
    /// - añade columnas opcionales usadas por informes avanzados (VBSIR)
    /// </summary>
    public static class RecambiosBootstrapPlus
    {
        public static void Ensure(AccessDb db)
        {
            if (db == null) return;

            // Base
            RecambiosBootstrap.Ensure(db);

            // Extensiones en cfg
            try { db.ExecuteNonQuery("ALTER TABLE R_ArticulosCfg ADD COLUMN StockContractual DOUBLE"); } catch { }
            try { db.ExecuteNonQuery("ALTER TABLE R_ArticulosCfg ADD COLUMN ConsumoMedio DOUBLE"); } catch { }
            try { db.ExecuteNonQuery("ALTER TABLE R_ArticulosCfg ADD COLUMN RotacionDias LONG"); } catch { }

            // Índices best-effort
            try { db.ExecuteNonQuery("CREATE INDEX IX_R_ArticulosCfg_Contract ON R_ArticulosCfg (StockContractual)"); } catch { }
        }
    }
}
