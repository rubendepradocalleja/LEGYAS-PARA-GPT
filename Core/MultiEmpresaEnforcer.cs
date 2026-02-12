using LEGYAS.Data;

namespace LEGYAS.Core
{
    public static class MultiEmpresaEnforcer
    {
        public static void EnsureAllBusinessTables(int defaultEmpresaId)
        {
            string path = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(path)) return;

            using (var db = new AccessDb(path))
            {
                AccessSchema.TryEnsureAuditTable(db);

                // ✅ Tablas reales del circuito (EmpresaId camel-case)
                AccessSchema.TryEnsureEmpresaId(db, "FAC_Facturas", defaultEmpresaId);
                AccessSchema.TryEnsureEmpresaId(db, "REC_Recibos", defaultEmpresaId);
                AccessSchema.TryEnsureEmpresaId(db, "B_Bancos", defaultEmpresaId);

                AccessSchema.TryEnsureEmpresaId(db, "ALB_Albaranes", defaultEmpresaId);

                AccessSchema.TryEnsureEmpresaId(db, "C_PreAsientos", defaultEmpresaId);

                // Taller / recambios si existen
                AccessSchema.TryEnsureEmpresaId(db, "TL_Ordenes", defaultEmpresaId);
                AccessSchema.TryEnsureEmpresaId(db, "R_Articulos", defaultEmpresaId);
                AccessSchema.TryEnsureEmpresaId(db, "R_Movimientos", defaultEmpresaId);
                AccessSchema.TryEnsureEmpresaId(db, "R_SalidasTaller", defaultEmpresaId);
            }
        }
    }
}
