// NUEVO
// Asegura "paridad VBSIR" (circuitos completos) sin tocar el bootstrap base.
using System;
using LEGYAS.Data;

namespace LEGYAS.Taller
{
    public static class TallerVbsirParityBootstrap
    {
        public static void Ensure()
        {
            using (var db = DbSession.IsReady ? DbSession.OpenDb() : AccessDb.OpenMain())
                Ensure(db);
        }

        public static void Ensure(AccessDb db)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));

            // Base circuito taller
            try { TallerBootstrap.Ensure(db); } catch { }

            // =========================
            // GRÚA (cabecera extendida + cargos)
            // =========================
            AccessSchema.TryAddColumn(db, "TL_ServiciosGrua", "Origen", "TEXT(120)", "");
            AccessSchema.TryAddColumn(db, "TL_ServiciosGrua", "Destino", "TEXT(120)", "");
            AccessSchema.TryAddColumn(db, "TL_ServiciosGrua", "Ref", "TEXT(40)", "");
            AccessSchema.TryAddColumn(db, "TL_ServiciosGrua", "Total", "CURRENCY", 0m);

            AccessSchema.TryAddColumn(db, "TL_ServiciosGrua", "FacturaId", "LONG", 0);
            AccessSchema.TryAddColumn(db, "TL_ServiciosGrua", "FacturaSerie", "TEXT(10)", "");
            AccessSchema.TryAddColumn(db, "TL_ServiciosGrua", "FacturaNumero", "LONG", 0);
            AccessSchema.TryAddColumn(db, "TL_ServiciosGrua", "FechaFactura", "DATETIME", null);

            AccessSchema.TryAddColumn(db, "TL_ServiciosGrua", "FechaAnulacion", "DATETIME", null);
            AccessSchema.TryAddColumn(db, "TL_ServiciosGrua", "MotivoAnulacion", "TEXT(255)", "");
            AccessSchema.TryAddColumn(db, "TL_ServiciosGrua", "UsuarioAnulacion", "TEXT(80)", "");

            AccessSchema.TryCreateTable(db, @"
CREATE TABLE TL_ServiciosGruaCargos(
    Id COUNTER PRIMARY KEY,
    EmpresaId LONG NOT NULL,
    GruaId LONG NOT NULL,
    Orden LONG,
    Concepto TEXT(255),
    Cantidad DOUBLE,
    Precio CURRENCY,
    DtoPct DOUBLE,
    IvaPct DOUBLE,
    Importe CURRENCY,
    CreatedAt DATETIME
)");

            AccessSchema.TryCreateIndex(db, "IX_GruaCargos_EmpGrua", "TL_ServiciosGruaCargos", "EmpresaId, GruaId");
            AccessSchema.TryCreateIndex(db, "IX_GruaCargos_Grua", "TL_ServiciosGruaCargos", "GruaId");

            // =========================
            // GARANTÍAS (proceso)
            // =========================
            AccessSchema.TryAddColumn(db, "TL_Garantias", "IncidenteCodigo", "TEXT(40)", "");
            AccessSchema.TryAddColumn(db, "TL_Garantias", "IncidenteDescripcion", "TEXT(255)", "");
            AccessSchema.TryAddColumn(db, "TL_Garantias", "FechaSolicitud", "DATETIME", null);
            AccessSchema.TryAddColumn(db, "TL_Garantias", "FechaRespuesta", "DATETIME", null);
            AccessSchema.TryAddColumn(db, "TL_Garantias", "FacturaId", "LONG", 0);
            AccessSchema.TryAddColumn(db, "TL_Garantias", "ImporteAbono", "CURRENCY", 0m);

            AccessSchema.TryCreateTable(db, @"
CREATE TABLE TL_GarantiasHistorico(
    Id COUNTER PRIMARY KEY,
    EmpresaId LONG NOT NULL,
    GarantiaId LONG NOT NULL,
    Fecha DATETIME,
    Accion TEXT(80),
    Usuario TEXT(80),
    Detalle MEMO
)");

            AccessSchema.TryCreateIndex(db, "IX_GarHist_EmpGar", "TL_GarantiasHistorico", "EmpresaId, GarantiaId");
        }
    }
}
