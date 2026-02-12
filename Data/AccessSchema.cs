using System;
using System.Data;
using System.Data.OleDb;

namespace LEGYAS.Data
{
    /// <summary>
    /// Helpers robustos para Access: existe tabla/columna, añadir columna, crear índices, etc.
    /// Siempre try/catch => migración suave.
    /// </summary>
    public static class AccessSchema
    {
        public static bool TableExists(AccessDb db, string table)
        {
            try
            {
                db.Query("SELECT * FROM " + table + " WHERE 1=0");
                return true;
            }
            catch { return false; }
        }

        public static bool ColumnExists(AccessDb db, string table, string column)
        {
            try
            {
                db.Query("SELECT " + column + " FROM " + table + " WHERE 1=0");
                return true;
            }
            catch { return false; }
        }

        public static void TryAddColumn(AccessDb db, string table, string column, string ddlType, object defaultValueOrNull)
        {
            try
            {
                if (!TableExists(db, table)) return;
                if (ColumnExists(db, table, column)) return;

                db.ExecuteNonQuery("ALTER TABLE " + table + " ADD COLUMN " + column + " " + ddlType);

                if (defaultValueOrNull != null)
                {
                    try
                    {
                        db.ExecuteNonQuery(
                            "UPDATE " + table + " SET " + column + "=? WHERE " + column + " IS NULL",
                            AccessDb.P("@p1", defaultValueOrNull)
                        );
                    }
                    catch { /* no romper */ }
                }
            }
            catch
            {
                // No romper el arranque por migración
            }
        }

        public static void TryCreateIndex(AccessDb db, string indexName, string table, string columnsCsv)
        {
            try
            {
                if (!TableExists(db, table)) return;
                // Access no tiene IF NOT EXISTS => probamos y si falla, ignoramos
                db.ExecuteNonQuery("CREATE INDEX " + indexName + " ON " + table + " (" + columnsCsv + ")");
            }
            catch { }
        }

        public static void TryCreateTable(AccessDb db, string ddl)
        {
            try { db.ExecuteNonQuery(ddl); } catch { }
        }

        /// <summary>
        /// Asegura EmpresaId en tablas operativas.
        /// IMPORTANTE: en Access/JET, INTEGER = 16-bit. Debe ser LONG (32-bit) para ids/circuito.
        /// </summary>
        public static void TryEnsureEmpresaId(AccessDb db, string table, int defaultEmpresaId)
        {
            TryAddColumn(db, table, "EmpresaId", "LONG", defaultEmpresaId);
            TryCreateIndex(db, "IX_" + table + "_EmpresaId", table, "EmpresaId");
        }

        public static void TryEnsureAuditTable(AccessDb db)
        {
            TryCreateTable(db, @"
CREATE TABLE SYS_AUDIT_LOG (
    Id AUTOINCREMENT PRIMARY KEY,
    EmpresaId LONG,
    Fecha DATETIME,
    Usuario TEXT(80),
    Maquina TEXT(80),
    Modulo TEXT(40),
    Accion TEXT(60),
    Tabla TEXT(60),
    RefId LONG,
    Detalle MEMO
)");
            TryCreateIndex(db, "IX_SYS_AUDIT_LOG_EmpresaId", "SYS_AUDIT_LOG", "EmpresaId");
            TryCreateIndex(db, "IX_SYS_AUDIT_LOG_Fecha", "SYS_AUDIT_LOG", "Fecha");
        }
    }
}
