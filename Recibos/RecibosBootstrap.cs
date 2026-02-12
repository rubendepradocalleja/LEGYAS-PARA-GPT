// REEMPLAZAR ENTERO: Recibos/RecibosBootstrap.cs
using LEGYAS.Bancos;
using LEGYAS.Common;
using LEGYAS.Data;
using LEGYAS.Facturacion;

namespace LEGYAS.Recibos
{
    /// <summary>
    /// Bootstrap del circuito de Recibos:
    /// - REC_Recibos (cartera / vínculo factura)
    /// - R_MovRecibo (trazabilidad)
    /// - REC_Conceptos (plantillas de concepto)
    /// </summary>
    public static class RecibosBootstrap
    {
        public static void Ensure(AccessDb db)
        {
            if (db == null) return;

            // Dependencias
            FacturacionBootstrap.Ensure(db);
            BancosBootstrap.Ensure(db);

            EnsureRecibos(db);
            EnsureMovimientos(db);
            EnsureConceptos(db);

            // Remesas (ambos bootstraps coexistiendo)
            try { RecibosRemesasBootstrap.Ensure(db); } catch { }
            try { RecibosRemesasBootstrapPlus.Ensure(db); } catch { }
        }

        private static void EnsureRecibos(AccessDb db)
        {
            // Tabla base (si no existe)
            db.TryCreateTable(
                "CREATE TABLE REC_Recibos (" +
                "Id AUTOINCREMENT PRIMARY KEY, " +
                "EmpresaId LONG, " +
                "FechaEmision DATETIME, " +
                "FechaVencimiento DATETIME, " +
                "Serie TEXT(10), " +
                "Numero LONG, " +
                "Cliente TEXT(120), " +
                "FacturaId LONG, " +
                "Importe CURRENCY, " +
                "Estado TEXT(20), " +
                "Banco TEXT(120), " +
                "Concepto TEXT(255), " +
                "Domiciliado YESNO, " +
                "BancoId LONG, " +
                "MandatoId LONG, " +
                "RemesaId LONG, " +
                "FechaRemesa DATETIME, " +
                "FechaCobro DATETIME, " +
                "FechaImpago DATETIME, " +
                "MotivoImpago TEXT(255), " +
                "CuentaTesoreria TEXT(20), " +
                "PreAsientoId LONG, " +
                "AsientoId LONG, " +
                "Archivado YESNO, " +
                "FechaArchivo DATETIME, " +
                "Usuario TEXT(60), " +
                "CreatedAt DATETIME" +
                ")"
            );

            // Migraciones best-effort
            SchemaUtils.TryAddColumn(db, "REC_Recibos", "EmpresaId", "LONG");
            SchemaUtils.TryAddColumn(db, "REC_Recibos", "FechaEmision", "DATETIME");
            SchemaUtils.TryAddColumn(db, "REC_Recibos", "FechaVencimiento", "DATETIME");
            SchemaUtils.TryAddColumn(db, "REC_Recibos", "Serie", "TEXT(10)");
            SchemaUtils.TryAddColumn(db, "REC_Recibos", "Numero", "LONG");
            SchemaUtils.TryAddColumn(db, "REC_Recibos", "Cliente", "TEXT(120)");
            SchemaUtils.TryAddColumn(db, "REC_Recibos", "FacturaId", "LONG");
            SchemaUtils.TryAddColumn(db, "REC_Recibos", "Importe", "CURRENCY");
            SchemaUtils.TryAddColumn(db, "REC_Recibos", "Estado", "TEXT(20)");
            SchemaUtils.TryAddColumn(db, "REC_Recibos", "Banco", "TEXT(120)");
            SchemaUtils.TryAddColumn(db, "REC_Recibos", "Concepto", "TEXT(255)");
            SchemaUtils.TryAddColumn(db, "REC_Recibos", "Domiciliado", "YESNO");
            SchemaUtils.TryAddColumn(db, "REC_Recibos", "BancoId", "LONG");
            SchemaUtils.TryAddColumn(db, "REC_Recibos", "MandatoId", "LONG");
            SchemaUtils.TryAddColumn(db, "REC_Recibos", "RemesaId", "LONG");
            SchemaUtils.TryAddColumn(db, "REC_Recibos", "FechaRemesa", "DATETIME");
            SchemaUtils.TryAddColumn(db, "REC_Recibos", "FechaCobro", "DATETIME");
            SchemaUtils.TryAddColumn(db, "REC_Recibos", "FechaImpago", "DATETIME");
            SchemaUtils.TryAddColumn(db, "REC_Recibos", "MotivoImpago", "TEXT(255)");
            SchemaUtils.TryAddColumn(db, "REC_Recibos", "CuentaTesoreria", "TEXT(20)");
            SchemaUtils.TryAddColumn(db, "REC_Recibos", "PreAsientoId", "LONG");
            SchemaUtils.TryAddColumn(db, "REC_Recibos", "AsientoId", "LONG");
            SchemaUtils.TryAddColumn(db, "REC_Recibos", "Archivado", "YESNO");
            SchemaUtils.TryAddColumn(db, "REC_Recibos", "FechaArchivo", "DATETIME");
            SchemaUtils.TryAddColumn(db, "REC_Recibos", "Usuario", "TEXT(60)");
            SchemaUtils.TryAddColumn(db, "REC_Recibos", "CreatedAt", "DATETIME");

            // Si existe el índice único del prototipo, lo quitamos (rompe plazos>1)
            try { db.ExecuteNonQuery("DROP INDEX UX_REC_Recibos_EmpresaFactura ON REC_Recibos"); } catch { }

            // Índices útiles
            SchemaUtils.TryCreateIndex(db, "IX_REC_Recibos_Factura", "REC_Recibos", "EmpresaId, FacturaId");
            SchemaUtils.TryCreateIndex(db, "IX_REC_Recibos_Estado", "REC_Recibos", "EmpresaId, Estado");
            SchemaUtils.TryCreateIndex(db, "IX_REC_Recibos_Vto", "REC_Recibos", "EmpresaId, FechaVencimiento");
            SchemaUtils.TryCreateIndex(db, "IX_REC_Recibos_Remesa", "REC_Recibos", "EmpresaId, RemesaId");
            SchemaUtils.TryCreateIndex(db, "IX_REC_Recibos_Arch", "REC_Recibos", "EmpresaId, Archivado");
        }

        private static void EnsureMovimientos(AccessDb db)
        {
            db.TryCreateTable(
                "CREATE TABLE R_MovRecibo (" +
                "Id AUTOINCREMENT PRIMARY KEY, " +
                "ReciboId LONG, " +
                "Fecha DATETIME, " +
                "EstadoNuevo TEXT(20), " +
                "Usuario TEXT(60), " +
                "Nota TEXT(255)" +
                ")"
            );

            SchemaUtils.TryCreateIndex(db, "IX_R_MovRecibo_Recibo", "R_MovRecibo", "ReciboId, Fecha");
        }

        private static void EnsureConceptos(AccessDb db)
        {
            // Plantillas de concepto
            db.TryCreateTable(
                "CREATE TABLE REC_Conceptos (" +
                "Id AUTOINCREMENT PRIMARY KEY, " +
                "EmpresaId LONG, " +
                "Codigo TEXT(30), " +
                "Nombre TEXT(80), " +
                "Template TEXT(255), " +
                "Origen TEXT(30), " +     // FACTURACION / TALLER / RECAMBIOS / GENERAL
                "Activo YESNO, " +
                "Orden LONG" +
                ")"
            );

            SchemaUtils.TryAddColumn(db, "REC_Conceptos", "EmpresaId", "LONG");
            SchemaUtils.TryAddColumn(db, "REC_Conceptos", "Codigo", "TEXT(30)");
            SchemaUtils.TryAddColumn(db, "REC_Conceptos", "Nombre", "TEXT(80)");
            SchemaUtils.TryAddColumn(db, "REC_Conceptos", "Template", "TEXT(255)");
            SchemaUtils.TryAddColumn(db, "REC_Conceptos", "Origen", "TEXT(30)");
            SchemaUtils.TryAddColumn(db, "REC_Conceptos", "Activo", "YESNO");
            SchemaUtils.TryAddColumn(db, "REC_Conceptos", "Orden", "LONG");

            SchemaUtils.TryCreateIndex(db, "IX_REC_Conceptos_Emp", "REC_Conceptos", "EmpresaId");
            try { db.ExecuteNonQuery("CREATE UNIQUE INDEX UX_REC_Conceptos_EmpCod ON REC_Conceptos (EmpresaId, Codigo)"); } catch { }
        }
    }
}
