using System;
using LEGYAS.Data;

namespace LEGYAS.Comercial
{
    public static class ComercialBootstrap
    {
        public static void Ensure(AccessDb db)
        {
            // =========================
            // Tablas principales
            // =========================

            // Vehículos (almacén comercial)
            AccessSchema.TryCreateTable(db, @"
CREATE TABLE V_Vehiculos (
    Id AUTOINCREMENT PRIMARY KEY,
    EmpresaId INTEGER,
    Matricula TEXT(20),
    Marca TEXT(60),
    Modelo TEXT(60),
    Version TEXT(60),
    Km LONG,
    Anio INTEGER,
    Estado TEXT(20),
    FechaEntrada DATETIME,
    FechaAlta DATETIME,
    CosteCompra CURRENCY,
    Gastos CURRENCY,
    CosteTotal CURRENCY,
    Pvp CURRENCY,
    Observaciones MEMO
)");

            // Operaciones (propuesta/venta/cambio/mejora)
            AccessSchema.TryCreateTable(db, @"
CREATE TABLE V_Operaciones (
    Id AUTOINCREMENT PRIMARY KEY,
    EmpresaId INTEGER,
    VehiculoId LONG,
    Tipo TEXT(20),
    Fecha DATETIME,
    ClienteId LONG,
    Estado TEXT(20),
    Total DOUBLE,
    Margen DOUBLE,
    FacturaId LONG,
    Observaciones MEMO
)");

            // Líneas de operación (conceptos e importes)
            AccessSchema.TryCreateTable(db, @"
CREATE TABLE V_OperacionLineas (
    Id AUTOINCREMENT PRIMARY KEY,
    EmpresaId INTEGER,
    OperacionId LONG,
    Concepto TEXT(255),
    Importe DOUBLE
)");

            // =========================
            // Migración suave / Multiempresa
            // =========================
            int def = LEGYAS.Core.EmpresaScope.EmpresaIdSafe;

            AccessSchema.TryEnsureEmpresaId(db, "V_Vehiculos", def);
            AccessSchema.TryEnsureEmpresaId(db, "V_Operaciones", def);
            AccessSchema.TryEnsureEmpresaId(db, "V_OperacionLineas", def);

            // Columnas que usan los informes (compat BDs antiguas)
            AccessSchema.TryAddColumn(db, "V_Vehiculos", "Version", "TEXT(60)", "");
            AccessSchema.TryAddColumn(db, "V_Vehiculos", "Km", "LONG", 0);
            AccessSchema.TryAddColumn(db, "V_Vehiculos", "Anio", "INTEGER", 0);
            AccessSchema.TryAddColumn(db, "V_Vehiculos", "FechaEntrada", "DATETIME", null);
            AccessSchema.TryAddColumn(db, "V_Vehiculos", "CosteCompra", "CURRENCY", 0);
            AccessSchema.TryAddColumn(db, "V_Vehiculos", "Gastos", "CURRENCY", 0);
            AccessSchema.TryAddColumn(db, "V_Vehiculos", "Observaciones", "MEMO", null);

            // Backfills: FechaEntrada <- FechaAlta (si venimos de versiones anteriores)
            try
            {
                if (AccessSchema.ColumnExists(db, "V_Vehiculos", "FechaEntrada") &&
                    AccessSchema.ColumnExists(db, "V_Vehiculos", "FechaAlta"))
                {
                    db.ExecuteNonQuery(
                        "UPDATE V_Vehiculos SET FechaEntrada=FechaAlta " +
                        "WHERE FechaEntrada IS NULL AND FechaAlta IS NOT NULL"
                    );
                }
            }
            catch { }

            // Backfill: CosteTotal <- CosteCompra+Gastos (solo si falta o es 0)
            try
            {
                if (AccessSchema.ColumnExists(db, "V_Vehiculos", "CosteTotal") &&
                    AccessSchema.ColumnExists(db, "V_Vehiculos", "CosteCompra") &&
                    AccessSchema.ColumnExists(db, "V_Vehiculos", "Gastos"))
                {
                    db.ExecuteNonQuery(
                        "UPDATE V_Vehiculos SET CosteTotal = Nz(CosteCompra,0)+Nz(Gastos,0) " +
                        "WHERE (CosteTotal IS NULL OR CosteTotal=0)"
                    );
                }
            }
            catch { }

            // Índices útiles
            AccessSchema.TryCreateIndex(db, "IX_V_Vehiculos_Empresa_Matricula", "V_Vehiculos", "EmpresaId, Matricula");
            AccessSchema.TryCreateIndex(db, "IX_V_Operaciones_Vehiculo", "V_Operaciones", "VehiculoId");
            AccessSchema.TryCreateIndex(db, "IX_V_OperacionLineas_Operacion", "V_OperacionLineas", "OperacionId");
        }
    }
}
