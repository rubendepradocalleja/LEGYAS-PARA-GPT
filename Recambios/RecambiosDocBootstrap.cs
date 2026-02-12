// Archivo: Recambios/RecambiosDocBootstrap.cs
using LEGYAS.Data;

namespace LEGYAS.Recambios
{
    public static class RecambiosDocBootstrap
    {
        public static void Ensure(AccessDb db)
        {
            // Series por tipo+serie
            try
            {
                db.Execute(
                    "CREATE TABLE RC_Series (" +
                    "Id AUTOINCREMENT PRIMARY KEY, " +
                    "EmpresaId LONG, " +
                    "TipoDoc TEXT(30), " +
                    "Serie TEXT(10), " +
                    "UltimoNumero LONG" +
                    ")");
            }
            catch { }

            try
            {
                db.Execute("CREATE UNIQUE INDEX UX_RC_Series ON RC_Series (EmpresaId, TipoDoc, Serie)");
            }
            catch { }

            // Cabecera documento
            try
            {
                db.Execute(
                    "CREATE TABLE RC_Documentos (" +
                    "Id AUTOINCREMENT PRIMARY KEY, " +
                    "EmpresaId LONG, " +
                    "TipoDoc TEXT(30), " +
                    "Serie TEXT(10), " +
                    "Numero LONG, " +
                    "Fecha DATETIME, " +
                    "TerceroNombre TEXT(100), " +
                    "TerceroNif TEXT(20), " +
                    "Total DOUBLE, " +
                    "Observ TEXT(255), " +
                    "Usuario TEXT(50)" +
                    ")");
            }
            catch { }

            try
            {
                db.Execute("CREATE UNIQUE INDEX UX_RC_Documentos ON RC_Documentos (EmpresaId, TipoDoc, Serie, Numero)");
            }
            catch { }

            // Líneas/movimientos
            try
            {
                db.Execute(
                    "CREATE TABLE RC_Movimientos (" +
                    "Id AUTOINCREMENT PRIMARY KEY, " +
                    "EmpresaId LONG, " +
                    "DocumentoId LONG, " +
                    "Fecha DATETIME, " +
                    "TipoMov TEXT(30), " +
                    "Referencia TEXT(50), " +
                    "Descripcion TEXT(255), " +
                    "Cantidad DOUBLE, " +
                    "Precio DOUBLE, " +
                    "Importe DOUBLE, " +
                    "Usuario TEXT(50)" +
                    ")");
            }
            catch { }

            try
            {
                db.Execute("CREATE INDEX IX_RC_Mov_Doc ON RC_Movimientos (DocumentoId)");
            }
            catch { }

            // Artículos mínimo (si no existe otro almacén)
            try
            {
                db.Execute(
                    "CREATE TABLE RC_Articulos (" +
                    "Id AUTOINCREMENT PRIMARY KEY, " +
                    "EmpresaId LONG, " +
                    "Referencia TEXT(50), " +
                    "Descripcion TEXT(255), " +
                    "Stock DOUBLE, " +
                    "CosteMedio DOUBLE, " +
                    "Pvp DOUBLE" +
                    ")");
            }
            catch { }

            try
            {
                db.Execute("CREATE UNIQUE INDEX UX_RC_Articulos ON RC_Articulos (EmpresaId, Referencia)");
            }
            catch { }

            // Mapeo Documento->PreAsiento (para evitar duplicados)
            try
            {
                db.Execute(
                    "CREATE TABLE RC_DocPreAsientoMap (" +
                    "Id AUTOINCREMENT PRIMARY KEY, " +
                    "EmpresaId LONG, " +
                    "DocumentoId LONG, " +
                    "PreAsientoId LONG" +
                    ")");
            }
            catch { }

            // Migración suave: trazabilidad contable (no rompe si ya existe)
            try { db.Execute("ALTER TABLE RC_Documentos ADD COLUMN PreAsientoId LONG"); } catch { }
            try { db.Execute("ALTER TABLE RC_Documentos ADD COLUMN AsientoId LONG"); } catch { }

            try { db.Execute("ALTER TABLE RC_Movimientos ADD COLUMN PreAsientoId LONG"); } catch { }
            try { db.Execute("ALTER TABLE RC_Movimientos ADD COLUMN AsientoId LONG"); } catch { }
            try { db.Execute("ALTER TABLE RC_Movimientos ADD COLUMN Contabilizado YESNO"); } catch { }

            // Índices best-effort
            try { db.Execute("CREATE INDEX IX_RC_Documentos_Pre ON RC_Documentos (EmpresaId, PreAsientoId)"); } catch { }
            try { db.Execute("CREATE INDEX IX_RC_Documentos_Asiento ON RC_Documentos (EmpresaId, AsientoId)"); } catch { }
            try { db.Execute("CREATE INDEX IX_RC_Mov_Pre ON RC_Movimientos (EmpresaId, PreAsientoId)"); } catch { }
            try { db.Execute("CREATE INDEX IX_RC_Mov_Asiento ON RC_Movimientos (EmpresaId, AsientoId)"); } catch { }
            try { db.Execute("CREATE INDEX IX_RC_Mov_Contab ON RC_Movimientos (EmpresaId, Contabilizado)"); } catch { }

            try
            {
                db.Execute("CREATE UNIQUE INDEX UX_RC_DocPreAsientoMap ON RC_DocPreAsientoMap (EmpresaId, DocumentoId)");
            }
            catch { }
        }
    }
}
