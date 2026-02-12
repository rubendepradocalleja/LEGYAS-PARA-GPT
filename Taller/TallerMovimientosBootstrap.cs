// File: Taller/TallerMovimientosBootstrap.cs
using System;
using System.Data;
using System.Data.OleDb;

namespace Legyas.Taller
{
    /// <summary>
    /// Bootstrap idempotente del origen contable del circuito de Taller.
    /// Crea T_MovimientosTaller y asegura columnas mínimas usadas por Contabilidad/Tools.
    /// </summary>
    internal static class TallerMovimientosBootstrap
    {
        public static void Ensure(OleDbConnection db)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            if (db.State != ConnectionState.Open) db.Open();

            const string table = "T_MovimientosTaller";

            if (!TableExists(db, table))
            {
                Exec(db, $@"
CREATE TABLE [{table}] (
    [Id] AUTOINCREMENT PRIMARY KEY,
    [EmpresaId] LONG,
    [OrdenId] LONG,
    [FacturaId] LONG,
    [FechaEntrada] DATETIME,
    [FechaSalida] DATETIME,
    [FechaCierre] DATETIME,
    [FechaFactura] DATETIME,
    [Base] DOUBLE,
    [Iva] DOUBLE,
    [Total] DOUBLE,
    [PreAsientoId] LONG,
    [AsientoId] LONG,
    [Contabilizado] YESNO,
    [CreatedAt] DATETIME
)");
                TryExec(db, $"CREATE INDEX IX_{table}_EmpresaId ON [{table}] ([EmpresaId])");
                TryExec(db, $"CREATE INDEX IX_{table}_OrdenId   ON [{table}] ([OrdenId])");
                TryExec(db, $"CREATE INDEX IX_{table}_FacturaId  ON [{table}] ([FacturaId])");
                TryExec(db, $"CREATE INDEX IX_{table}_PreAsiento ON [{table}] ([PreAsientoId])");
                TryExec(db, $"CREATE INDEX IX_{table}_Asiento    ON [{table}] ([AsientoId])");
            }
            else
            {
                EnsureColumn(db, table, "EmpresaId", "LONG");
                EnsureColumn(db, table, "OrdenId", "LONG");
                EnsureColumn(db, table, "FacturaId", "LONG");
                EnsureColumn(db, table, "FechaEntrada", "DATETIME");
                EnsureColumn(db, table, "FechaSalida", "DATETIME");
                EnsureColumn(db, table, "FechaCierre", "DATETIME");
                EnsureColumn(db, table, "FechaFactura", "DATETIME");
                EnsureColumn(db, table, "Base", "DOUBLE");
                EnsureColumn(db, table, "Iva", "DOUBLE");
                EnsureColumn(db, table, "Total", "DOUBLE");
                EnsureColumn(db, table, "PreAsientoId", "LONG");
                EnsureColumn(db, table, "AsientoId", "LONG");
                EnsureColumn(db, table, "Contabilizado", "YESNO");
                EnsureColumn(db, table, "CreatedAt", "DATETIME");
            }
        }

        private static bool TableExists(OleDbConnection db, string tableName)
        {
            try
            {
                using (var cmd = db.CreateCommand())
                {
                    cmd.CommandText = $"SELECT TOP 1 * FROM [{tableName}]";
                    cmd.ExecuteScalar();
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        private static bool ColumnExists(OleDbConnection db, string tableName, string colName)
        {
            using (var schema = db.GetOleDbSchemaTable(OleDbSchemaGuid.Columns,
                new object[] { null, null, tableName, null }))
            {
                if (schema == null) return false;

                foreach (DataRow row in schema.Rows)
                {
                    var name = Convert.ToString(row["COLUMN_NAME"]);
                    if (string.Equals(name, colName, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
                return false;
            }
        }

        private static void EnsureColumn(OleDbConnection db, string tableName, string colName, string colType)
        {
            if (ColumnExists(db, tableName, colName)) return;
            Exec(db, $"ALTER TABLE [{tableName}] ADD COLUMN [{colName}] {colType}");
        }

        private static void Exec(OleDbConnection db, string sql)
        {
            using (var cmd = db.CreateCommand())
            {
                cmd.CommandText = sql;
                cmd.ExecuteNonQuery();
            }
        }

        private static void TryExec(OleDbConnection db, string sql)
        {
            try { Exec(db, sql); } catch { /* idempotencia */ }
        }
    }
}
