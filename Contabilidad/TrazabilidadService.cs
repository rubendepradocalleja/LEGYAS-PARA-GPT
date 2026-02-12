using LEGYAS.Common;
using LEGYAS.Data;

namespace LEGYAS.Contabilidad
{
    public static class TrazabilidadService
    {
        public static void EnsureOrigenColumns(AccessDb db, string table)
        {
            SchemaUtils.TryAddColumn(db, table, "PreAsientoId", "LONG");
            SchemaUtils.TryAddColumn(db, table, "AsientoId", "LONG");
        }

        public static void TrySetPreAsiento(AccessDb db, string table, long id, long preAsientoId)
        {
            try
            {
                if (!SchemaUtils.HasColumn(db, table, "PreAsientoId")) return;
                db.ExecuteNonQuery("UPDATE " + table + " SET PreAsientoId=? WHERE Id=?",
                    AccessDb.P("@p1", preAsientoId),
                    AccessDb.P("@p2", id));
            }
            catch { }
        }

        public static void TrySetAsiento(AccessDb db, string table, long id, long asientoId)
        {
            try
            {
                if (!SchemaUtils.HasColumn(db, table, "AsientoId")) return;
                db.ExecuteNonQuery("UPDATE " + table + " SET AsientoId=? WHERE Id=?",
                    AccessDb.P("@p1", asientoId),
                    AccessDb.P("@p2", id));
            }
            catch { }
        }
    }
}
