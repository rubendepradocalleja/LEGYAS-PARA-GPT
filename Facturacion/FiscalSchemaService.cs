using System;
using System.Data;
using System.Data.OleDb;

namespace LEGYAS.Facturacion
{
    public static class FiscalSchemaService
    {
        private const string MDB = "SAMOA.MDB";

        public static void EnsureFiscalSchemas()
        {
            using (var cn = DbHelper.OpenConnection(MDB))
            {                using (var tx = cn.BeginTransaction())
                {
                    // =========================================================
                    // COLAS SII / TBAI
                    // =========================================================
                    EnsureTable(cn, tx, "FC_SII_ENVIO",
                        "CREATE TABLE FC_SII_ENVIO (" +
                        " [ID] AUTOINCREMENT PRIMARY KEY," +
                        " [EMPRESA_ID] LONG NOT NULL," +
                        " [FACTURA_ID] LONG NOT NULL," +
                        " [TIPO] TEXT(20)," +
                        " [FECHA_ENCOLADO] DATETIME," +
                        " [FECHA_ENVIO] DATETIME," +
                        " [NEXT_AT] DATETIME," +
                        " [LOCKED_AT] DATETIME," +   // ✅ necesario para TryLock()
                        " [ESTADO] TEXT(20) NOT NULL," +
                        " [ERROR] MEMO," +
                        " [PAYLOAD] MEMO," +
                        " [RESPUESTA] MEMO," +
                        " [INTENTOS] LONG NOT NULL," +
                        " [CREATED_AT] DATETIME" +
                        ")"
                    );

                    EnsureTable(cn, tx, "FC_TBAI_ENVIO",
                        "CREATE TABLE FC_TBAI_ENVIO (" +
                        " [ID] AUTOINCREMENT PRIMARY KEY," +
                        " [EMPRESA_ID] LONG NOT NULL," +
                        " [FACTURA_ID] LONG NOT NULL," +
                        " [TIPO] TEXT(20)," +
                        " [FECHA_ENCOLADO] DATETIME," +
                        " [FECHA_ENVIO] DATETIME," +
                        " [NEXT_AT] DATETIME," +
                        " [LOCKED_AT] DATETIME," +   // ✅ necesario para TryLock()
                        " [ESTADO] TEXT(20) NOT NULL," +
                        " [ERROR] MEMO," +
                        " [PAYLOAD] MEMO," +
                        " [RESPUESTA] MEMO," +
                        " [INTENTOS] LONG NOT NULL," +
                        " [CREATED_AT] DATETIME" +
                        ")"
                    );

                    // =========================================================
                    // LROE EXPORT (debe cuadrar con LroeService + monitor)
                    // =========================================================
                    EnsureTable(cn, tx, "FC_LROE_EXPORT",
                        "CREATE TABLE FC_LROE_EXPORT (" +
                        " [ID] AUTOINCREMENT PRIMARY KEY," +
                        " [EMPRESA_ID] LONG NOT NULL," +
                        " [TIPO] TEXT(20) NOT NULL," +
                        " [DESDE] DATETIME," +
                        " [HASTA] DATETIME," +
                        " [RUTA] TEXT(255)," +
                        " [CSV] MEMO," +
                        " [FECHA_EXPORT] DATETIME," +
                        " [ESTADO] TEXT(20)," +
                        " [ERROR] MEMO," +
                        " [RESPUESTA] MEMO," +
                        " [CREATED_AT] DATETIME" +
                        ")"
                    );

                    // =========================================================
                    // CONFIG EMPRESA
                    // =========================================================
                    EnsureTable(cn, tx, "FC_EMPRESA_CONFIG",
                        "CREATE TABLE FC_EMPRESA_CONFIG (" +
                        " [ID] AUTOINCREMENT PRIMARY KEY," +
                        " [EMPRESA_ID] LONG NOT NULL," +

                        " [SII_ACTIVO] YESNO," +
                        " [SII_ENTORNO] TEXT(20)," +
                        " [SII_TERRITORIO] TEXT(20)," +
                        " [SII_CERT_RUTA] TEXT(255)," +
                        " [SII_CERT_PASS] TEXT(255)," +

                        " [TBAI_ACTIVO] YESNO," +
                        " [TBAI_ENTORNO] TEXT(20)," +
                        " [TBAI_TERRITORIO] TEXT(20)," +
                        " [TBAI_CERT_RUTA] TEXT(255)," +
                        " [TBAI_CERT_PASS] TEXT(255)," +

                        " [TBAI_LICENCIA] TEXT(80)," +
                        " [TBAI_SW_NOMBRE] TEXT(80)," +
                        " [TBAI_SW_VERSION] TEXT(40)," +
                        " [TBAI_SW_NUM_INST] TEXT(40)," +
                        " [TBAI_SW_NIF_DES] TEXT(20)," +
                        " [TBAI_SW_NOMBRE_DES] TEXT(120)," +

                        " [TBAI_POLICY_URL] TEXT(255)," +
                        " [TBAI_POLICY_HASH_B64] TEXT(255)," +
                        " [TBAI_POLICY_HASH_ALG] TEXT(255)," +
                        " [TBAI_POLICY_QUALIFIER_URL] TEXT(255)," +

                        " [LROE_RUTA_EXPORT] TEXT(255)," +

                        " [SIF_ACTIVO] YESNO," +
                        " [SIF_CERT_RUTA] TEXT(255)," +
                        " [SIF_CERT_PASS] TEXT(255)," +

                        " [CREATED_AT] DATETIME" +
                        ")"
                    );

                    // =========================================================
                    // LOG
                    // =========================================================
                    EnsureTable(cn, tx, "FC_ENVIO_LOG",
                        "CREATE TABLE FC_ENVIO_LOG (" +
                        " [ID] AUTOINCREMENT PRIMARY KEY," +
                        " [EMPRESA_ID] LONG," +
                        " [MODULO] TEXT(20)," +
                        " [OPERACION] TEXT(40)," +
                        " [REF_ID] LONG," +
                        " [ESTADO] TEXT(20)," +
                        " [MENSAJE] MEMO," +
                        " [PAYLOAD] MEMO," +
                        " [RESPUESTA] MEMO," +
                        " [CREATED_AT] DATETIME" +
                        ")"
                    );

                    // =========================================================
                    // SOFT MIGRATIONS (añadir columnas si faltan)
                    // =========================================================
                    // Colas
                    TryAddColumn(cn, tx, "FC_SII_ENVIO", "NEXT_AT", "DATETIME");
                    TryAddColumn(cn, tx, "FC_SII_ENVIO", "LOCKED_AT", "DATETIME");
                    TryAddColumn(cn, tx, "FC_SII_ENVIO", "RESPUESTA", "MEMO");
                    TryAddColumn(cn, tx, "FC_SII_ENVIO", "PAYLOAD", "MEMO");
                    TryAddColumn(cn, tx, "FC_SII_ENVIO", "CREATED_AT", "DATETIME");
                    TryAddColumn(cn, tx, "FC_SII_ENVIO", "TIPO", "TEXT(20)");

                    TryAddColumn(cn, tx, "FC_TBAI_ENVIO", "NEXT_AT", "DATETIME");
                    TryAddColumn(cn, tx, "FC_TBAI_ENVIO", "LOCKED_AT", "DATETIME");
                    TryAddColumn(cn, tx, "FC_TBAI_ENVIO", "RESPUESTA", "MEMO");
                    TryAddColumn(cn, tx, "FC_TBAI_ENVIO", "PAYLOAD", "MEMO");
                    TryAddColumn(cn, tx, "FC_TBAI_ENVIO", "CREATED_AT", "DATETIME");
                    TryAddColumn(cn, tx, "FC_TBAI_ENVIO", "TIPO", "TEXT(20)");

                    // LROE
                    TryAddColumn(cn, tx, "FC_LROE_EXPORT", "ESTADO", "TEXT(20)");
                    TryAddColumn(cn, tx, "FC_LROE_EXPORT", "ERROR", "MEMO");
                    TryAddColumn(cn, tx, "FC_LROE_EXPORT", "CSV", "MEMO");
                    TryAddColumn(cn, tx, "FC_LROE_EXPORT", "RESPUESTA", "MEMO");
                    TryAddColumn(cn, tx, "FC_LROE_EXPORT", "CREATED_AT", "DATETIME");
                    TryAddColumn(cn, tx, "FC_LROE_EXPORT", "DESDE", "DATETIME");
                    TryAddColumn(cn, tx, "FC_LROE_EXPORT", "HASTA", "DATETIME");

                    // Config: asegurar campos (por si BD vieja)
                    TryAddColumn(cn, tx, "FC_EMPRESA_CONFIG", "SII_TERRITORIO", "TEXT(20)");
                    TryAddColumn(cn, tx, "FC_EMPRESA_CONFIG", "TBAI_LICENCIA", "TEXT(80)");
                    TryAddColumn(cn, tx, "FC_EMPRESA_CONFIG", "TBAI_SW_NOMBRE", "TEXT(80)");
                    TryAddColumn(cn, tx, "FC_EMPRESA_CONFIG", "TBAI_SW_VERSION", "TEXT(40)");
                    TryAddColumn(cn, tx, "FC_EMPRESA_CONFIG", "TBAI_SW_NUM_INST", "TEXT(40)");
                    TryAddColumn(cn, tx, "FC_EMPRESA_CONFIG", "TBAI_SW_NIF_DES", "TEXT(20)");
                    TryAddColumn(cn, tx, "FC_EMPRESA_CONFIG", "TBAI_SW_NOMBRE_DES", "TEXT(120)");
                    TryAddColumn(cn, tx, "FC_EMPRESA_CONFIG", "TBAI_POLICY_URL", "TEXT(255)");
                    TryAddColumn(cn, tx, "FC_EMPRESA_CONFIG", "TBAI_POLICY_HASH_B64", "TEXT(255)");
                    TryAddColumn(cn, tx, "FC_EMPRESA_CONFIG", "TBAI_POLICY_HASH_ALG", "TEXT(255)");
                    TryAddColumn(cn, tx, "FC_EMPRESA_CONFIG", "TBAI_POLICY_QUALIFIER_URL", "TEXT(255)");

                    // =========================================================
                    // ÍNDICES (best-effort)
                    // =========================================================
                    TryCreateIndex(cn, tx, "FC_SII_ENVIO", "IX_FC_SII_ENVIO_ESTADO", "ESTADO");
                    TryCreateIndex(cn, tx, "FC_SII_ENVIO", "IX_FC_SII_ENVIO_EMP_FACT_TIPO", "EMPRESA_ID, FACTURA_ID, TIPO");
                    TryCreateIndex(cn, tx, "FC_SII_ENVIO", "IX_FC_SII_ENVIO_ESTADO_NEXT", "ESTADO, NEXT_AT");

                    TryCreateIndex(cn, tx, "FC_TBAI_ENVIO", "IX_FC_TBAI_ENVIO_ESTADO", "ESTADO");
                    TryCreateIndex(cn, tx, "FC_TBAI_ENVIO", "IX_FC_TBAI_ENVIO_EMP_FACT_TIPO", "EMPRESA_ID, FACTURA_ID, TIPO");
                    TryCreateIndex(cn, tx, "FC_TBAI_ENVIO", "IX_FC_TBAI_ENVIO_ESTADO_NEXT", "ESTADO, NEXT_AT");

                    TryCreateIndex(cn, tx, "FC_LROE_EXPORT", "IX_FC_LROE_EXPORT_EMP", "EMPRESA_ID");
                    TryCreateIndex(cn, tx, "FC_LROE_EXPORT", "IX_FC_LROE_EXPORT_ESTADO", "ESTADO");

                    tx.Commit();
                }
            }
        }

        private static void EnsureTable(OleDbConnection cn, OleDbTransaction tx, string name, string createSql)
        {
            if (TableExists(cn, name)) return;
            using (var cmd = new OleDbCommand(createSql, cn, tx))
                cmd.ExecuteNonQuery();
        }

        private static bool TableExists(OleDbConnection cn, string table)
        {
            try
            {
                var dt = cn.GetSchema("Tables");
                foreach (DataRow r in dt.Rows)
                {
                    var t = Convert.ToString(r["TABLE_NAME"] ?? "");
                    if (string.Equals(t, table, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }
            catch { }
            return false;
        }

        private static void TryAddColumn(OleDbConnection cn, OleDbTransaction tx, string table, string col, string type)
        {
            try
            {
                if (ColumnExists(cn, table, col)) return;
                using (var cmd = new OleDbCommand($"ALTER TABLE {table} ADD COLUMN [{col}] {type}", cn, tx))
                    cmd.ExecuteNonQuery();
            }
            catch { }
        }

        private static bool ColumnExists(OleDbConnection cn, string table, string col)
        {
            try
            {
                var dt = cn.GetSchema("Columns", new string[] { null, null, table, null });
                foreach (DataRow r in dt.Rows)
                {
                    var c = Convert.ToString(r["COLUMN_NAME"] ?? "");
                    if (string.Equals(c, col, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }
            catch { }
            return false;
        }

        private static void TryCreateIndex(OleDbConnection cn, OleDbTransaction tx, string table, string indexName, string columns)
        {
            try
            {
                using (var cmd = new OleDbCommand($"CREATE INDEX {indexName} ON {table} ({columns})", cn, tx))
                    cmd.ExecuteNonQuery();
            }
            catch { }
        }
    }
}
