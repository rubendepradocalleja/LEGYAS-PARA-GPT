using System;
using LEGYAS.Data;

namespace LEGYAS.Contabilidad
{
    public static class ContabilidadBootstrap
    {
        public static void Ensure(AccessDb db)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));

            // =========================
            // PRE-ASIENTOS (cabecera + líneas)
            // =========================
            db.TryCreateTable(
                "CREATE TABLE C_PreAsientos (" +
                "Id AUTOINCREMENT PRIMARY KEY," +
                "EmpresaId LONG," +
                "Fecha DATETIME," +
                "Origen TEXT(30)," +
                "OrigenId LONG," +
                "Descripcion TEXT(255)," +
                "ImporteTotal CURRENCY," +
                "Estado TEXT(20)" +
                ")");

            db.TryCreateTable(
                "CREATE TABLE C_PreAsientoLineas (" +
                "Id AUTOINCREMENT PRIMARY KEY," +
                "PreAsientoId LONG," +
                "Cuenta TEXT(20)," +
                "Concepto TEXT(255)," +
                "Debe CURRENCY," +
                "Haber CURRENCY" +
                ")");

            // Migración: si venías de una BD anterior sin EmpresaId
            TryAddColumn(db, "C_PreAsientos", "EmpresaId", "LONG");

            // Índices / unicidad (evita duplicar por Origen+OrigenId)
            try { db.Execute("CREATE INDEX IX_C_PreAsientos_EmpresaFecha ON C_PreAsientos (EmpresaId, Fecha)"); } catch { }
            try { db.Execute("CREATE INDEX IX_C_PreAsientos_Estado ON C_PreAsientos (Estado)"); } catch { }
            try { db.Execute("CREATE UNIQUE INDEX UX_C_PreAsientos_Origen ON C_PreAsientos (EmpresaId, Origen, OrigenId)"); } catch { }

            // =========================
            // ASIENTOS (registro definitivo)
            // =========================
            db.TryCreateTable(
                "CREATE TABLE C_Asientos (" +
                "Id AUTOINCREMENT PRIMARY KEY," +
                "EmpresaId LONG," +
                "Fecha DATETIME," +
                "Numero LONG," +
                "Descripcion TEXT(255)," +
                "Origen TEXT(30)," +
                "OrigenId LONG" +
                ")");

            db.TryCreateTable(
                "CREATE TABLE C_AsientoLineas (" +
                "Id AUTOINCREMENT PRIMARY KEY," +
                "AsientoId LONG," +
                "Cuenta TEXT(20)," +
                "Concepto TEXT(255)," +
                "Debe CURRENCY," +
                "Haber CURRENCY" +
                ")");

            TryAddColumn(db, "C_Asientos", "EmpresaId", "LONG");
            try { db.Execute("CREATE INDEX IX_C_Asientos_EmpresaFecha ON C_Asientos (EmpresaId, Fecha)"); } catch { }
        }

        private static void TryAddColumn(AccessDb db, string table, string col, string type)
        {
            try { db.Execute($"ALTER TABLE {table} ADD COLUMN {col} {type}"); } catch { }
        }
    }
}
