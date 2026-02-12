using System;
using LEGYAS.Data;

namespace LEGYAS.Recibos
{
    public static class RecibosRemesasBootstrap
    {
        public static void Ensure(AccessDb db)
        {
            LEGYAS.Bancos.BancosBootstrap.Ensure(db);
            if (db == null) throw new ArgumentNullException(nameof(db));

            // Cabecera de remesa
            db.TryCreateTable(
                "CREATE TABLE R_Remesas (" +
                "Id AUTOINCREMENT PRIMARY KEY," +
                "EmpresaId LONG," +
                "FechaCreacion DATETIME," +
                "Desde DATETIME," +
                "Hasta DATETIME," +
                "OrigenIBAN TEXT(34)," +
                "PresentadorNIF TEXT(20)," +
                "PresentadorNombre TEXT(120)," +
                "OrdenanteNIF TEXT(20)," +
                "OrdenanteNombre TEXT(120)," +
                "IdentificadorPresentador TEXT(35)," +
                "IdentificadorOrdenante TEXT(35)," +
                "TotalImporte CURRENCY," +
                "TotalRecibos LONG," +
                "File1914 TEXT(255)," +
                "File1915 TEXT(255)," +
                "File1944 TEXT(255)," +
                "Usuario TEXT(60)" +
                ")"
            );

            // Líneas de remesa (trazabilidad)
            db.TryCreateTable(
                "CREATE TABLE R_RemesaLineas (" +
                "Id AUTOINCREMENT PRIMARY KEY," +
                "RemesaId LONG," +
                "ReciboId LONG," +
                "FechaVencimiento DATETIME," +
                "Cliente TEXT(120)," +
                "Importe CURRENCY," +
                "DebtorIBAN TEXT(34)," +
                "MandatoId LONG," +
                "Concepto TEXT(255)" +
                ")"
            );

            // Marcado en recibos para no repetir
            TryAddColumn(db, "REC_Recibos", "RemesaId", "LONG");

            // Índices
            try { db.ExecuteNonQuery("CREATE INDEX IX_R_Remesas_EmpresaFecha ON R_Remesas (EmpresaId, FechaCreacion)"); } catch { }
            try { db.ExecuteNonQuery("CREATE INDEX IX_R_RemesaLineas_Remesa ON R_RemesaLineas (RemesaId)"); } catch { }
            try { db.ExecuteNonQuery("CREATE INDEX IX_REC_Recibos_RemesaId ON REC_Recibos (RemesaId)"); } catch { }
        }

        private static void TryAddColumn(AccessDb db, string table, string col, string type)
        {
            try { db.ExecuteNonQuery($"ALTER TABLE {table} ADD COLUMN {col} {type}"); } catch { }
        }
    }
}
