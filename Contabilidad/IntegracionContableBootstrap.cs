// Archivo: Contabilidad/IntegracionContableBootstrap.cs
using System;
using System.Data;
using LEGYAS.Data;

namespace LEGYAS.Contabilidad
{
    /// <summary>
    /// Integración contable (circuito C_* en BD principal).
    /// IMPORTANTE: NO usar prefijo CT_* aquí (CT_* pertenece a SAMOA.MDB).
    /// </summary>
    public static class IntegracionContableBootstrap
    {
        public const string TableAutoOrigen = "C_AUTO_ORIGEN";
        private const string LegacyTableAutoOrigen = "CT_AUTO_ORIGEN";

        public static void Ensure(AccessDb db)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));

            // Tabla config auto-contabilización por ORIGEN (BD principal)
            AccessSchema.TryCreateTable(db, $@"
CREATE TABLE {TableAutoOrigen} (
    Id AUTOINCREMENT PRIMARY KEY,
    EmpresaId LONG,
    Origen TEXT(50),
    AutoContabilizar YESNO
)");

            AccessSchema.TryCreateIndex(db, "UX_C_AUTO_ORIGEN", TableAutoOrigen, "EmpresaId, Origen");

            // Migración suave: CT_AUTO_ORIGEN (legacy mal prefijado) -> C_AUTO_ORIGEN
            TryMigrateLegacyAutoOrigen(db);
        }

        public static void EnsureDefaults(AccessDb db, int empresaId)
        {
            Ensure(db);

            // Pre-carga “orígenes” típicos
            var defaults = new[] { "TALLER", "RECAMBIOS", "COMERCIAL", "FACTURACION", "RECIBOS", "OTRO" };

            foreach (var o in defaults)
            {
                try
                {
                    // update primero
                    var n = db.Execute(
                        $"UPDATE {TableAutoOrigen} SET AutoContabilizar=? WHERE EmpresaId=? AND Origen=?",
                        AccessDb.P("@p1", false),
                        AccessDb.P("@p2", empresaId),
                        AccessDb.P("@p3", o));

                    if (n == 0)
                    {
                        db.Execute(
                            $"INSERT INTO {TableAutoOrigen} (EmpresaId, Origen, AutoContabilizar) VALUES (?,?,?)",
                            AccessDb.P("@i1", empresaId),
                            AccessDb.P("@i2", o),
                            AccessDb.P("@i3", false));
                    }
                }
                catch { }
            }
        }

        public static DataTable GetAutoOrigenTable(AccessDb db, int empresaId)
        {
            EnsureDefaults(db, empresaId);
            return db.Query(
                $"SELECT Id, Origen, AutoContabilizar FROM {TableAutoOrigen} WHERE EmpresaId=? ORDER BY Origen",
                AccessDb.P("@p1", empresaId));
        }

        private static void TryMigrateLegacyAutoOrigen(AccessDb db)
        {
            try
            {
                if (!AccessSchema.TableExists(db, LegacyTableAutoOrigen)) return;

                // Insertar solo los que no existan en la tabla nueva
                try
                {
                    db.ExecuteNonQuery($@"
INSERT INTO {TableAutoOrigen} (EmpresaId, Origen, AutoContabilizar)
SELECT t.EmpresaId, t.Origen, t.AutoContabilizar
FROM {LegacyTableAutoOrigen} AS t
LEFT JOIN {TableAutoOrigen} AS n
    ON n.EmpresaId=t.EmpresaId AND n.Origen=t.Origen
WHERE n.Id IS NULL");
                }
                catch { /* no romper */ }

                // Eliminar tabla legacy para evitar duplicidad de circuito/nombres
                try { db.ExecuteNonQuery($"DROP TABLE {LegacyTableAutoOrigen}"); } catch { }
            }
            catch { }
        }
    }
}
