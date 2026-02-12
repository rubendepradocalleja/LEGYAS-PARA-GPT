// Archivo: Taller/TallerBootstrap.cs  (REEMPLAZAR ENTERO)
using System;
using LEGYAS.Core;
using LEGYAS.Data;

namespace LEGYAS.Taller
{
    /// <summary>
    /// Bootstrap del circuito TALLER (TL_* en BD principal).
    /// ADD-ONLY: crea tablas y columnas mínimas usadas por formularios.
    /// </summary>
    public static class TallerBootstrap
    {
        public static void Ensure()
        {
            using (var db = OpenDbSmart())
                Ensure(db);
        }

        public static void EnsureTables() => Ensure();
        public static void EnsureTables(AccessDb db) => Ensure(db);

        public static void Ensure(AccessDb db)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));

            // =========================
            // Tablas base (OT)
            // =========================
            AccessSchema.TryCreateTable(db, @"
CREATE TABLE TL_Ordenes(
    Id COUNTER PRIMARY KEY,
    EmpresaId LONG NOT NULL,
    Serie TEXT(10),
    Numero LONG,
    FechaApertura DATETIME,
    FechaCierre DATETIME,
    Estado TEXT(20),
    TipoOrden TEXT(20),
    Actividad TEXT(20),
    ClienteNombre TEXT(120),
    ClienteNif TEXT(20),
    VehiculoMatricula TEXT(20),
    VehiculoModelo TEXT(80),
    Km LONG,
    Obs MEMO,
    TotalMO CURRENCY,
    TotalMAT CURRENCY,
    Total CURRENCY,
    Usuario TEXT(80)
)");


// -------------------------
// Compat: columnas que usan pantallas legacy
// -------------------------
// TL_Ordenes usa "Obs" (MEMO). Algunas pantallas/servicios usan "Observ".
AccessSchema.TryAddColumn(db, "TL_Ordenes", "Observ", "MEMO", null);
try
{
    // Migración suave: si Observ vacío, copia Obs.
    db.ExecuteNonQuery("UPDATE TL_Ordenes SET Observ=Obs WHERE (Observ IS NULL OR Observ='') AND (Obs IS NOT NULL AND Obs<>'')");
}
catch { }


            AccessSchema.TryCreateTable(db, @"
CREATE TABLE TL_Lineas(
    Id COUNTER PRIMARY KEY,
    EmpresaId LONG NOT NULL,
    OrdenId LONG NOT NULL,
    Tipo TEXT(10),
    Descripcion TEXT(255),
    Unidades DOUBLE,
    Precio CURRENCY,
    Importe CURRENCY
)");

            AccessSchema.TryCreateTable(db, @"
CREATE TABLE TL_OrdenTrabajos(
    Id COUNTER PRIMARY KEY,
    EmpresaId LONG NOT NULL,
    OrdenId LONG NOT NULL,
    OperarioId LONG,
    Operacion TEXT(120),
    Minutos LONG,
    PrecioHora CURRENCY,
    Importe CURRENCY,
    Fecha DATETIME
)");

            AccessSchema.TryCreateTable(db, @"
CREATE TABLE TL_OrdenPiezas(
    Id COUNTER PRIMARY KEY,
    EmpresaId LONG NOT NULL,
    OrdenId LONG NOT NULL,
    Referencia TEXT(40),
    Descripcion TEXT(255),
    Unidades DOUBLE,
    Precio CURRENCY,
    Importe CURRENCY,
    Fecha DATETIME
)");

            AccessSchema.TryCreateTable(db, @"
CREATE TABLE TL_Operarios(
    Id COUNTER PRIMARY KEY,
    EmpresaId LONG NOT NULL,
    Codigo TEXT(20),
    Nombre TEXT(120),
    Activo YESNO
)");

            AccessSchema.TryCreateTable(db, @"
CREATE TABLE TL_Seguros(
    Id COUNTER PRIMARY KEY,
    EmpresaId LONG NOT NULL,
    Codigo TEXT(20),
    Nombre TEXT(120),
    Telefono TEXT(30),
    Email TEXT(120),
    Direccion TEXT(255),
    Observaciones MEMO,
    Activo YESNO
)");


// Compat TL_Seguros (pantallas legacy): columnas que se consultan en formularios
AccessSchema.TryAddColumn(db, "TL_Seguros", "Observ", "MEMO", null);
AccessSchema.TryAddColumn(db, "TL_Seguros", "CuentaContable", "TEXT(20)", "");
AccessSchema.TryAddColumn(db, "TL_Seguros", "CreatedAt", "DATETIME", null);
AccessSchema.TryAddColumn(db, "TL_Seguros", "UpdatedAt", "DATETIME", null);
try
{
    // Migración suave: Observ <- Observaciones
    db.ExecuteNonQuery("UPDATE TL_Seguros SET Observ=Observaciones WHERE (Observ IS NULL OR Observ='') AND (Observaciones IS NOT NULL AND Observaciones<>'')");
}
catch { }


            // =========================
            // NUEVO: tablas que faltaban (evita crashes)
            // =========================

            // Vehículos (usado por TallerVehiculosForm)
            AccessSchema.TryCreateTable(db, @"
CREATE TABLE TL_Vehiculos(
    Id COUNTER PRIMARY KEY,
    EmpresaId LONG NOT NULL,
    Matricula TEXT(20),
    Marca TEXT(50),
    Modelo TEXT(80),
    Bastidor TEXT(40),
    Km LONG,
    ClienteId LONG,
    Observaciones MEMO,
    Activo YESNO
)");

            // Baremo (usado por TallerBaremoOperacionesForm / ManoObraAuto)
            AccessSchema.TryCreateTable(db, @"
CREATE TABLE TL_Baremo(
    Id COUNTER PRIMARY KEY,
    EmpresaId LONG NOT NULL,
    Codigo TEXT(30),
    Descripcion TEXT(255),
    Minutos LONG,
    PrecioHora CURRENCY,
    Importe CURRENCY,
    Activo YESNO
)");

            // Garantías (usado por TallerGarantiasForm)
            AccessSchema.TryCreateTable(db, @"
CREATE TABLE TL_Garantias(
    Id COUNTER PRIMARY KEY,
    EmpresaId LONG NOT NULL,
    Fecha DATETIME,
    OrdenId LONG,
    ClienteNombre TEXT(120),
    VehiculoMatricula TEXT(20),
    Descripcion TEXT(255),
    Estado TEXT(20),
    Observaciones MEMO
)");

            // Servicio grúa (usado por TallerServicioGruaForm)
            AccessSchema.TryCreateTable(db, @"
CREATE TABLE TL_ServiciosGrua(
    Id COUNTER PRIMARY KEY,
    EmpresaId LONG NOT NULL,
    Fecha DATETIME,
    ClienteNombre TEXT(120),
    VehiculoMatricula TEXT(20),
    Origen TEXT(120),
    Destino TEXT(120),
    Estado TEXT(20),
    Importe CURRENCY,
    Observaciones MEMO
)");

            // Control fichaje (usado por TallerControlFichajeForm / FichajesEnCurso)
            AccessSchema.TryCreateTable(db, @"
CREATE TABLE TL_Fichajes(
    Id COUNTER PRIMARY KEY,
    EmpresaId LONG NOT NULL,
    OperarioId LONG,
    OrdenId LONG,
    Operacion TEXT(120),
    FechaInicio DATETIME,
    FechaFin DATETIME,
    Estado TEXT(20),
    Minutos LONG,
    Observaciones MEMO
)");

            // =========================
            // Origen contable (NO duplicar): T_MovimientosTaller
            // =========================
            AccessSchema.TryCreateTable(db, @"
CREATE TABLE T_MovimientosTaller(
    Id COUNTER PRIMARY KEY,
    EmpresaId LONG,
    OrdenId LONG,
    FacturaId LONG,
    OrdenNumero LONG,
    Fecha DATETIME,
    Tipo TEXT(20),
    ClienteId LONG,
    VehiculoId LONG,
    ImporteMO CURRENCY,
    ImportePiezas CURRENCY,
    ImporteTotal CURRENCY,
    PreAsientoId LONG,
    AsientoId LONG,
    Contabilizado YESNO,
    Observaciones MEMO,
    CreatedAt DATETIME
)");

            // =========================
            // Multiempresa + migraciones suaves
            // =========================
            int defEmpresa = EmpresaScope.EmpresaIdSafe;

            AccessSchema.TryEnsureEmpresaId(db, "TL_Ordenes", defEmpresa);
            AccessSchema.TryEnsureEmpresaId(db, "TL_Lineas", defEmpresa);
            AccessSchema.TryEnsureEmpresaId(db, "TL_OrdenTrabajos", defEmpresa);
            AccessSchema.TryEnsureEmpresaId(db, "TL_OrdenPiezas", defEmpresa);
            AccessSchema.TryEnsureEmpresaId(db, "TL_Operarios", defEmpresa);
            AccessSchema.TryEnsureEmpresaId(db, "TL_Seguros", defEmpresa);

            AccessSchema.TryEnsureEmpresaId(db, "TL_Vehiculos", defEmpresa);
            AccessSchema.TryEnsureEmpresaId(db, "TL_Baremo", defEmpresa);
            AccessSchema.TryEnsureEmpresaId(db, "TL_Garantias", defEmpresa);
            AccessSchema.TryEnsureEmpresaId(db, "TL_ServiciosGrua", defEmpresa);
            AccessSchema.TryEnsureEmpresaId(db, "TL_Fichajes", defEmpresa);

            // Para circuito contable (si vienes de BD parcial/antigua)
            AccessSchema.TryEnsureEmpresaId(db, "T_MovimientosTaller", defEmpresa);

            AccessSchema.TryAddColumn(db, "TL_Ordenes", "FacturaId", "LONG", 0);
            AccessSchema.TryAddColumn(db, "TL_Ordenes", "ClienteId", "LONG", 0);
            AccessSchema.TryAddColumn(db, "TL_Ordenes", "VehiculoId", "LONG", 0);
            AccessSchema.TryAddColumn(db, "TL_Ordenes", "SeguroId", "LONG", 0);

            // Asegurar columnas mínimas del origen contable (idempotente)
            AccessSchema.TryAddColumn(db, "T_MovimientosTaller", "EmpresaId", "LONG", defEmpresa);
            AccessSchema.TryAddColumn(db, "T_MovimientosTaller", "OrdenId", "LONG", 0);
            AccessSchema.TryAddColumn(db, "T_MovimientosTaller", "OrdenNumero", "LONG", 0);
            AccessSchema.TryAddColumn(db, "T_MovimientosTaller", "Fecha", "DATETIME", null);
            AccessSchema.TryAddColumn(db, "T_MovimientosTaller", "Tipo", "TEXT(20)", "FACTURADA");
            AccessSchema.TryAddColumn(db, "T_MovimientosTaller", "ClienteId", "LONG", null);
            AccessSchema.TryAddColumn(db, "T_MovimientosTaller", "VehiculoId", "LONG", null);
            AccessSchema.TryAddColumn(db, "T_MovimientosTaller", "ImporteMO", "CURRENCY", 0);
            AccessSchema.TryAddColumn(db, "T_MovimientosTaller", "ImportePiezas", "CURRENCY", 0);
            AccessSchema.TryAddColumn(db, "T_MovimientosTaller", "ImporteTotal", "CURRENCY", 0);
            AccessSchema.TryAddColumn(db, "T_MovimientosTaller", "PreAsientoId", "LONG", null);
            AccessSchema.TryAddColumn(db, "T_MovimientosTaller", "AsientoId", "LONG", null);
            AccessSchema.TryAddColumn(db, "T_MovimientosTaller", "Contabilizado", "YESNO", 0);
            AccessSchema.TryAddColumn(db, "T_MovimientosTaller", "Observaciones", "MEMO", null);
            AccessSchema.TryAddColumn(db, "T_MovimientosTaller", "CreatedAt", "DATETIME", null);

            // Índices
            AccessSchema.TryCreateIndex(db, "IX_TL_Ordenes_Empresa_Fecha", "TL_Ordenes", "EmpresaId, FechaApertura");
            AccessSchema.TryCreateIndex(db, "IX_TL_Lineas_Orden", "TL_Lineas", "OrdenId");
            AccessSchema.TryCreateIndex(db, "IX_TL_Trabajos_Orden", "TL_OrdenTrabajos", "OrdenId");
            AccessSchema.TryCreateIndex(db, "IX_TL_Piezas_Orden", "TL_OrdenPiezas", "OrdenId");

            AccessSchema.TryCreateIndex(db, "IX_TL_Vehiculos_Empresa_Mat", "TL_Vehiculos", "EmpresaId, Matricula");
            AccessSchema.TryCreateIndex(db, "IX_TL_Baremo_Empresa_Cod", "TL_Baremo", "EmpresaId, Codigo");
            AccessSchema.TryCreateIndex(db, "IX_TL_Fichajes_Empresa_Est", "TL_Fichajes", "EmpresaId, Estado");

            AccessSchema.TryCreateIndex(db, "IX_T_MovTaller_Empresa_Fecha", "T_MovimientosTaller", "EmpresaId, Fecha");
            AccessSchema.TryCreateIndex(db, "IX_T_MovTaller_OrdenId", "T_MovimientosTaller", "OrdenId");
            AccessSchema.TryCreateIndex(db, "IX_T_MovTaller_Tipo", "T_MovimientosTaller", "Tipo");
            AccessSchema.TryCreateIndex(db, "IX_T_MovTaller_PreAsientoId", "T_MovimientosTaller", "PreAsientoId");
            AccessSchema.TryCreateIndex(db, "IX_T_MovTaller_AsientoId", "T_MovimientosTaller", "AsientoId");
        }

        private static AccessDb OpenDbSmart()
        {
            if (DbSession.IsReady) return DbSession.OpenDb();
            return AccessDb.OpenMain();
        }
    }
}
