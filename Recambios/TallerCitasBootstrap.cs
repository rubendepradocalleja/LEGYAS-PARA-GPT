// NUEVO: Taller/TallerCitasBootstrap.cs
using LEGYAS.Common;
using LEGYAS.Data;

namespace LEGYAS.Taller
{
    /// <summary>
    /// Bootstrap de Cita previa / Sala espera (VBSIR).
    /// ADD-ONLY: crea TL_Citas si no existe.
    /// </summary>
    public static class TallerCitasBootstrap
    {
        public static void Ensure(AccessDb db)
        {
            if (db == null) return;

            TallerBootstrap.Ensure(db);

            db.TryCreateTable(
                "CREATE TABLE TL_Citas (" +
                "Id AUTOINCREMENT PRIMARY KEY, " +
                "EmpresaId LONG, " +
                "Fecha DATETIME, " +
                "Hora TEXT(10), " +
                "ClienteNombre TEXT(120), " +
                "ClienteNif TEXT(20), " +
                "Telefono TEXT(30), " +
                "VehiculoMatricula TEXT(20), " +
                "VehiculoModelo TEXT(80), " +
                "Km LONG, " +
                "Observ MEMO, " +
                "Estado TEXT(30), " +           // PENDIENTE / EN_ESPERA / EN_TALLER / FINALIZADA / ANULADA
                "OrdenId LONG, " +             // vínculo a OT si se crea
                "CreatedAt DATETIME, " +
                "UpdatedAt DATETIME" +
                ")"
            );

            SchemaUtils.TryAddColumn(db, "TL_Citas", "EmpresaId", "LONG");
            SchemaUtils.TryAddColumn(db, "TL_Citas", "Fecha", "DATETIME");
            SchemaUtils.TryAddColumn(db, "TL_Citas", "Hora", "TEXT(10)");
            SchemaUtils.TryAddColumn(db, "TL_Citas", "ClienteNombre", "TEXT(120)");
            SchemaUtils.TryAddColumn(db, "TL_Citas", "ClienteNif", "TEXT(20)");
            SchemaUtils.TryAddColumn(db, "TL_Citas", "Telefono", "TEXT(30)");
            SchemaUtils.TryAddColumn(db, "TL_Citas", "VehiculoMatricula", "TEXT(20)");
            SchemaUtils.TryAddColumn(db, "TL_Citas", "VehiculoModelo", "TEXT(80)");
            SchemaUtils.TryAddColumn(db, "TL_Citas", "Km", "LONG");
            SchemaUtils.TryAddColumn(db, "TL_Citas", "Observ", "MEMO");
            SchemaUtils.TryAddColumn(db, "TL_Citas", "Estado", "TEXT(30)");
            SchemaUtils.TryAddColumn(db, "TL_Citas", "OrdenId", "LONG");
            SchemaUtils.TryAddColumn(db, "TL_Citas", "CreatedAt", "DATETIME");
            SchemaUtils.TryAddColumn(db, "TL_Citas", "UpdatedAt", "DATETIME");

            SchemaUtils.TryCreateIndex(db, "IX_TL_Citas_EmpFecha", "TL_Citas", "EmpresaId, Fecha");
            SchemaUtils.TryCreateIndex(db, "IX_TL_Citas_Estado", "TL_Citas", "EmpresaId, Estado");
        }
    }
}
