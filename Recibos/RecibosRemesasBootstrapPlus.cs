using LEGYAS.Common;
using LEGYAS.Data;

namespace LEGYAS.Recibos
{
    public static class RecibosRemesasBootstrapPlus
    {
        public static void Ensure(AccessDb db)
        {
            // Tablas (best-effort)
            TryCreateTables(db);

            // Columnas necesarias en REC_Recibos
            SchemaUtils.TryAddColumn(db, "REC_Recibos", "BancoId", "LONG");
            SchemaUtils.TryAddColumn(db, "REC_Recibos", "MandatoId", "LONG");
            SchemaUtils.TryAddColumn(db, "REC_Recibos", "RemesaId", "LONG");
            SchemaUtils.TryAddColumn(db, "REC_Recibos", "FechaRemesa", "DATETIME");

            // Índices
            SchemaUtils.TryCreateIndex(db, "IX_REC_Recibos_Remesa", "REC_Recibos", "EmpresaId, RemesaId");
            SchemaUtils.TryCreateIndex(db, "IX_REC_Remesas_Emp", "REC_Remesas", "EmpresaId, Fecha");
            SchemaUtils.TryCreateIndex(db, "IX_REC_RemesaLineas_Rem", "REC_RemesaLineas", "RemesaId, ReciboId");
        }

        private static void TryCreateTables(AccessDb db)
        {
            try
            {
                db.ExecuteNonQuery(
                    "CREATE TABLE REC_Remesas (" +
                    "Id AUTOINCREMENT PRIMARY KEY, " +
                    "EmpresaId LONG, " +
                    "Fecha DATETIME, " +
                    "Nombre TEXT(80), " +
                    "Tipo TEXT(20), " +
                    "MessageId TEXT(50), " +
                    "PaymentInfoId TEXT(50), " +
                    "Total CURRENCY, " +
                    "NumRecibos LONG, " +
                    "XmlPath TEXT(255), " +
                    "Estado TEXT(20)" +
                    ")"
                );
            }
            catch { }

            try
            {
                db.ExecuteNonQuery(
                    "CREATE TABLE REC_RemesaLineas (" +
                    "Id AUTOINCREMENT PRIMARY KEY, " +
                    "RemesaId LONG, " +
                    "ReciboId LONG, " +
                    "Importe CURRENCY, " +
                    "MandatoId LONG, " +
                    "BancoId LONG" +
                    ")"
                );
            }
            catch { }
        }
    }
}
