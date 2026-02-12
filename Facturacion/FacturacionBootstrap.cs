// Archivo: Facturacion/FacturacionBootstrap.cs  (REEMPLAZAR ENTERO)
using LEGYAS.Data;
using System;

namespace LEGYAS.Facturacion
{
    public static class FacturacionBootstrap
    {
        public static void Ensure(AccessDb db)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));

            EnsureTablaFacturas(db);
            EnsureTablaLineas(db);

            // Columnas base (compat y para que no salten fallbacks raros)
            TryAddColumn(db, "FAC_Facturas", "EmpresaId", "LONG");
            TryAddColumn(db, "FAC_Facturas", "Fecha", "DATETIME");
            TryAddColumn(db, "FAC_Facturas", "Serie", "TEXT(10)");
            TryAddColumn(db, "FAC_Facturas", "Numero", "LONG");
            TryAddColumn(db, "FAC_Facturas", "Ref", "TEXT(50)");
            TryAddColumn(db, "FAC_Facturas", "Cliente", "TEXT(200)");
            // Datos cliente (para impresión 1:1 VBSIR)
            TryAddColumn(db, "FAC_Facturas", "ClienteId", "LONG");
            TryAddColumn(db, "FAC_Facturas", "ClienteCodigo", "TEXT(40)");
            TryAddColumn(db, "FAC_Facturas", "ClienteNif", "TEXT(20)");
            TryAddColumn(db, "FAC_Facturas", "ClienteDireccion", "TEXT(255)");
            TryAddColumn(db, "FAC_Facturas", "ClienteCP", "TEXT(10)");
            TryAddColumn(db, "FAC_Facturas", "ClientePoblacion", "TEXT(80)");
            TryAddColumn(db, "FAC_Facturas", "ClienteProvincia", "TEXT(80)");
            TryAddColumn(db, "FAC_Facturas", "ClientePais", "TEXT(4)");
            TryAddColumn(db, "FAC_Facturas", "ClienteEmail", "TEXT(120)");
            TryAddColumn(db, "FAC_Facturas", "ClienteTelefono", "TEXT(40)");

            TryAddColumn(db, "FAC_Facturas", "Observaciones", "MEMO");
            TryAddColumn(db, "FAC_Facturas", "Estado", "TEXT(20)");
            TryAddColumn(db, "FAC_Facturas", "Base", "DOUBLE");
            TryAddColumn(db, "FAC_Facturas", "Iva", "DOUBLE");
            TryAddColumn(db, "FAC_Facturas", "Total", "DOUBLE");
            TryAddColumn(db, "FAC_Facturas", "CreatedAt", "DATETIME");

            // ✅ CRÍTICO para tu circuito (FacturasService/FacturacionService lo usan)
            TryAddColumn(db, "FAC_Facturas", "AlbaranId", "LONG");

            // Enlaces adicionales (circuitos)
            TryAddColumn(db, "FAC_Facturas", "OrdenTallerId", "LONG");
            TryAddColumn(db, "FAC_Facturas", "PedidoId", "LONG");

            // =========================
            // NUEVO (VBSIR): clasificación
            // =========================
            // Tipo: EXTERNA / INTERNA / CREDITO / RECAMBIOS / TALLER / ...
            TryAddColumn(db, "FAC_Facturas", "Tipo", "TEXT(20)");
            // FormaPago: CONTADO / CREDITO (mínimo para VBSIR)
            TryAddColumn(db, "FAC_Facturas", "FormaPago", "TEXT(20)");

            // extras para inmutabilidad (SIF) ya existentes
            TryAddColumn(db, "FAC_Facturas", "INMUTABLE", "YESNO");
            TryAddColumn(db, "FAC_Facturas", "EMITIDA_HASH", "TEXT(120)");
            TryAddColumn(db, "FAC_Facturas", "EMITIDA_QR", "MEMO");
            TryAddColumn(db, "FAC_Facturas", "EMITIDA_FECHA", "DATETIME");
            TryAddColumn(db, "FAC_Facturas", "EMITIDA_PREVHASH", "TEXT(120)");
            TryAddColumn(db, "FAC_Facturas", "EMITIDA_PREVREF", "TEXT(120)");

            // persistencia TicketBAI
            TryAddColumn(db, "FAC_Facturas", "TBAI_ESTADO", "TEXT(20)");
            TryAddColumn(db, "FAC_Facturas", "TBAI_FECHA_ENVIO", "DATETIME");
            TryAddColumn(db, "FAC_Facturas", "TBAI_ID", "TEXT(120)");
            TryAddColumn(db, "FAC_Facturas", "TBAI_HUELLA", "TEXT(200)");
            TryAddColumn(db, "FAC_Facturas", "TBAI_QR", "MEMO");
            TryAddColumn(db, "FAC_Facturas", "TBAI_RESP", "MEMO");

            // persistencia SII
            TryAddColumn(db, "FAC_Facturas", "SII_ESTADO", "TEXT(20)");
            TryAddColumn(db, "FAC_Facturas", "SII_FECHA_ENVIO", "DATETIME");
            TryAddColumn(db, "FAC_Facturas", "SII_CSV", "TEXT(120)");
            TryAddColumn(db, "FAC_Facturas", "SII_RESP", "MEMO");
            TryAddColumn(db, "FAC_Facturas", "FechaAnulacion", "DATETIME");
            TryAddColumn(db, "FAC_Facturas", "MotivoAnulacion", "TEXT(255)");
            TryAddColumn(db, "FAC_Facturas", "UsuarioAnulacion", "TEXT(60)");

            // índices best-effort
            TryCreateIndex(db, "FAC_Facturas", "IX_FAC_TBAI_ID", "TBAI_ID");
            TryCreateIndex(db, "FAC_Facturas", "IX_FAC_SII_CSV", "SII_CSV");
            TryCreateIndex(db, "FAC_Facturas", "IX_FAC_TIPO", "Tipo");
            TryCreateIndex(db, "FAC_Facturas", "IX_FAC_FORMAPAGO", "FormaPago");
        }

        private static void EnsureTablaFacturas(AccessDb db)
        {
            try
            {
                db.ExecuteNonQuery(@"
CREATE TABLE FAC_Facturas(
    Id AUTOINCREMENT PRIMARY KEY,
    EmpresaId LONG,
    Fecha DATETIME,
    Serie TEXT(10),
    Numero LONG,
    Ref TEXT(50),
    Cliente TEXT(200),
    ClienteId LONG,
    ClienteCodigo TEXT(40),
    ClienteNif TEXT(20),
    ClienteDireccion TEXT(255),
    ClienteCP TEXT(10),
    ClientePoblacion TEXT(80),
    ClienteProvincia TEXT(80),
    ClientePais TEXT(4),
    ClienteEmail TEXT(120),
    ClienteTelefono TEXT(40),
    Observaciones MEMO,
    Estado TEXT(20),
    Base DOUBLE,
    Iva DOUBLE,
    Total DOUBLE,
    CreatedAt DATETIME,
    AlbaranId LONG,
    OrdenTallerId LONG,
    PedidoId LONG,
    Tipo TEXT(20),
    FormaPago TEXT(20)
)");
            }
            catch { }
        }

        private static void EnsureTablaLineas(AccessDb db)
        {
            try
            {
                db.ExecuteNonQuery(@"
CREATE TABLE FAC_FacturaLineas(
    Id AUTOINCREMENT PRIMARY KEY,
    FacturaId LONG,
    Orden LONG,
    ArticuloId LONG,
    Concepto TEXT(255),
    Cantidad DOUBLE,
    Precio DOUBLE,
    DtoPct DOUBLE,
    IvaPct DOUBLE
)");
            }
            catch { }
        }

        private static void TryAddColumn(AccessDb db, string table, string col, string ddlType)
        {
            try { db.ExecuteNonQuery($"ALTER TABLE {table} ADD COLUMN {col} {ddlType}"); }
            catch { }
        }

        private static void TryCreateIndex(AccessDb db, string table, string indexName, string col)
        {
            try { db.ExecuteNonQuery($"CREATE INDEX {indexName} ON {table}({col})"); }
            catch { }
        }
    }
}
