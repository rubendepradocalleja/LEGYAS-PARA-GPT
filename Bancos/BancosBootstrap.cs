// Archivo: Bancos/BancosBootstrap.cs
using LEGYAS.Data;

namespace LEGYAS.Bancos
{
    public static class BancosBootstrap
    {
        public static void Ensure(AccessDb db)
        {
            TryCreateTables(db);
            TryAddColumns(db);
            TryCreateIndexes(db);
        }

        private static void TryCreateTables(AccessDb db)
        {
            // B_Bancos
            try
            {
                db.Execute(
                    "CREATE TABLE B_Bancos (" +
                    "Id AUTOINCREMENT PRIMARY KEY, " +
                    "EmpresaId INTEGER, " +
                    "Codigo TEXT(10), " +
                    "Nombre TEXT(80), " +
                    "IBAN TEXT(34), " +
                    "BIC TEXT(11), " +
                    "Notas MEMO, " +              // ✅ requerido por BancosService
                    "CuentaContable TEXT(20), " +
                    "Activo YESNO" +
                    ")"
                );
            }
            catch { }

            // B_Mandatos
            try
            {
                db.Execute(
                    "CREATE TABLE B_Mandatos (" +
                    "Id AUTOINCREMENT PRIMARY KEY, " +
                    "EmpresaId INTEGER, " +
                    "ClienteId LONG, " +
                    "Cliente TEXT(40), " +
                    "ClienteNombre TEXT(80), " +
                    "BancoId LONG, " +
                    "IBAN TEXT(34), " +
                    "BIC TEXT(11), " +
                    "Titular TEXT(80), " +
                    "NIF TEXT(20), " +
                    "Referencia TEXT(35), " +
                    "FechaFirma DATETIME, " +
                    "Activo YESNO" +
                    ")"
                );
            }
            catch { }
        }

        private static void TryAddColumns(AccessDb db)
        {
            // B_Bancos
            TryAdd(db, "ALTER TABLE B_Bancos ADD COLUMN EmpresaId INTEGER");
            TryAdd(db, "ALTER TABLE B_Bancos ADD COLUMN Codigo TEXT(10)");
            TryAdd(db, "ALTER TABLE B_Bancos ADD COLUMN Nombre TEXT(80)");
            TryAdd(db, "ALTER TABLE B_Bancos ADD COLUMN IBAN TEXT(34)");
            TryAdd(db, "ALTER TABLE B_Bancos ADD COLUMN BIC TEXT(11)");
            TryAdd(db, "ALTER TABLE B_Bancos ADD COLUMN Notas MEMO");           // ✅
            TryAdd(db, "ALTER TABLE B_Bancos ADD COLUMN CuentaContable TEXT(20)");
            TryAdd(db, "ALTER TABLE B_Bancos ADD COLUMN Activo YESNO");

            // B_Mandatos
            TryAdd(db, "ALTER TABLE B_Mandatos ADD COLUMN EmpresaId INTEGER");
            TryAdd(db, "ALTER TABLE B_Mandatos ADD COLUMN ClienteId LONG");
            TryAdd(db, "ALTER TABLE B_Mandatos ADD COLUMN Cliente TEXT(40)");
            TryAdd(db, "ALTER TABLE B_Mandatos ADD COLUMN ClienteNombre TEXT(80)");
            TryAdd(db, "ALTER TABLE B_Mandatos ADD COLUMN BancoId LONG");
            TryAdd(db, "ALTER TABLE B_Mandatos ADD COLUMN IBAN TEXT(34)");
            TryAdd(db, "ALTER TABLE B_Mandatos ADD COLUMN BIC TEXT(11)");
            TryAdd(db, "ALTER TABLE B_Mandatos ADD COLUMN Titular TEXT(80)");
            TryAdd(db, "ALTER TABLE B_Mandatos ADD COLUMN NIF TEXT(20)");
            TryAdd(db, "ALTER TABLE B_Mandatos ADD COLUMN Referencia TEXT(35)");
            TryAdd(db, "ALTER TABLE B_Mandatos ADD COLUMN FechaFirma DATETIME");
            TryAdd(db, "ALTER TABLE B_Mandatos ADD COLUMN Activo YESNO");
        }

        private static void TryCreateIndexes(AccessDb db)
        {
            // best-effort, no romper BDs antiguas
            TryAdd(db, "CREATE INDEX IX_B_Bancos_Empresa ON B_Bancos (EmpresaId)");
            TryAdd(db, "CREATE INDEX IX_B_Bancos_Codigo ON B_Bancos (EmpresaId, Codigo)");

            TryAdd(db, "CREATE INDEX IX_B_Mandatos_Empresa ON B_Mandatos (EmpresaId)");
            TryAdd(db, "CREATE INDEX IX_B_Mandatos_Cliente ON B_Mandatos (EmpresaId, ClienteId)");
            TryAdd(db, "CREATE INDEX IX_B_Mandatos_Banco ON B_Mandatos (EmpresaId, BancoId)");
            TryAdd(db, "CREATE INDEX IX_B_Mandatos_Activo ON B_Mandatos (EmpresaId, Activo)");
        }

        private static void TryAdd(AccessDb db, string sql)
        {
            try { db.Execute(sql); } catch { }
        }
    }
}
