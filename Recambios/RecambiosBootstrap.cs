using System;
using LEGYAS.Data;

namespace LEGYAS.Recambios
{
    // Bootstrap ADD-ONLY del circuito Recambios (BD principal).
    // Objetivo:
    // - No duplicar: stock único en R_Articulos.Stock
    // - Asegurar tablas faltantes (Entradas/Inventarios/PedidosCompra)
    // - Consolidar esquema de R_Movimientos para todos los formularios
    public static class RecambiosBootstrap
    {
        public static void Ensure()
        {
            using (var db = AccessDb.OpenMain())
                Ensure(db);
        }

        public static void Ensure(AccessDb db)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));

            // ------------------------
            // Artículos (stock único)
            // ------------------------
            TryCreate(db, "R_Articulos",
                "CREATE TABLE R_Articulos (" +
                "Id AUTOINCREMENT PRIMARY KEY, " +
                "EmpresaId LONG, " +
                "Codigo TEXT(60), " +
                "Descripcion TEXT(255), " +
                "Marca TEXT(80), " +
                "Familia TEXT(80), " +
                "ProveedorId LONG, " +
                "IvaId LONG, " +
                "Stock DOUBLE, " +
                "StockMin DOUBLE, " +
                "StockMax DOUBLE, " +
                "PrecioCoste CURRENCY, " +
                "PrecioVenta CURRENCY, " +
                "Activo YESNO, " +
                "CreatedAt DATETIME, " +
                "UpdatedAt DATETIME, " +
                "UltAct DATETIME)");

            TryAdd(db, "R_Articulos", "EmpresaId", "LONG");
            TryAdd(db, "R_Articulos", "Codigo", "TEXT(60)");
            TryAdd(db, "R_Articulos", "Descripcion", "TEXT(255)");
            TryAdd(db, "R_Articulos", "Marca", "TEXT(80)");
            TryAdd(db, "R_Articulos", "Familia", "TEXT(80)");
            TryAdd(db, "R_Articulos", "ProveedorId", "LONG");
            TryAdd(db, "R_Articulos", "IvaId", "LONG");
            TryAdd(db, "R_Articulos", "Stock", "DOUBLE");
            TryAdd(db, "R_Articulos", "StockMin", "DOUBLE");
            TryAdd(db, "R_Articulos", "StockMax", "DOUBLE");
            TryAdd(db, "R_Articulos", "PrecioCoste", "CURRENCY");
            TryAdd(db, "R_Articulos", "PrecioVenta", "CURRENCY");
            TryAdd(db, "R_Articulos", "Activo", "YESNO");
            TryAdd(db, "R_Articulos", "CreatedAt", "DATETIME");
            TryAdd(db, "R_Articulos", "UpdatedAt", "DATETIME");
            TryAdd(db, "R_Articulos", "UltAct", "DATETIME");

            Try(db, "CREATE INDEX IX_R_Articulos_Empresa ON R_Articulos (EmpresaId)");
            Try(db, "CREATE UNIQUE INDEX UX_R_Articulos_Empresa_Codigo ON R_Articulos (EmpresaId, Codigo)");

            // CFG (ubicación + reposición)
            TryCreate(db, "R_ArticulosCfg",
                "CREATE TABLE R_ArticulosCfg (" +
                "ArticuloId LONG PRIMARY KEY, " +
                "Ubicacion TEXT(60), " +
                "PrecioReposicion CURRENCY, " +
                "UpdatedAt DATETIME)");

            TryAdd(db, "R_ArticulosCfg", "ArticuloId", "LONG");
            TryAdd(db, "R_ArticulosCfg", "Ubicacion", "TEXT(60)");
            TryAdd(db, "R_ArticulosCfg", "PrecioReposicion", "CURRENCY");
            TryAdd(db, "R_ArticulosCfg", "UpdatedAt", "DATETIME");

            Try(db, "CREATE INDEX IX_R_ArticulosCfg_Ubicacion ON R_ArticulosCfg (Ubicacion)");

            // ------------------------
            // Entradas (compras / recepciones)
            // ------------------------
            TryCreate(db, "R_Entradas",
                "CREATE TABLE R_Entradas (" +
                "Id AUTOINCREMENT PRIMARY KEY, " +
                "EmpresaId LONG, " +
                "Fecha DATETIME, " +
                "Serie TEXT(8), " +
                "Numero LONG, " +
                "Proveedor TEXT(255), " +
                "Estado TEXT(20), " +
                "Ref TEXT(80), " +
                "Observaciones MEMO, " +
                "CreatedAt DATETIME, " +
                "UpdatedAt DATETIME)");

            TryAdd(db, "R_Entradas", "EmpresaId", "LONG");
            TryAdd(db, "R_Entradas", "Fecha", "DATETIME");
            TryAdd(db, "R_Entradas", "Serie", "TEXT(8)");
            TryAdd(db, "R_Entradas", "Numero", "LONG");
            TryAdd(db, "R_Entradas", "Proveedor", "TEXT(255)");
            TryAdd(db, "R_Entradas", "Estado", "TEXT(20)");
            TryAdd(db, "R_Entradas", "Ref", "TEXT(80)");
            TryAdd(db, "R_Entradas", "Observaciones", "MEMO");
            TryAdd(db, "R_Entradas", "CreatedAt", "DATETIME");
            TryAdd(db, "R_Entradas", "UpdatedAt", "DATETIME");

            Try(db, "CREATE INDEX IX_R_Entradas_Fecha ON R_Entradas (Fecha)");
            Try(db, "CREATE UNIQUE INDEX UX_R_Entradas_Emp_Serie_Num ON R_Entradas (EmpresaId, Serie, Numero)");

            TryCreate(db, "R_EntradaLineas",
                "CREATE TABLE R_EntradaLineas (" +
                "Id AUTOINCREMENT PRIMARY KEY, " +
                "EntradaId LONG, " +
                "Orden LONG, " +
                "ArticuloId LONG, " +
                "Descripcion TEXT(255), " +
                "Cantidad DOUBLE, " +
                "CosteUnit CURRENCY, " +
                "PrecioUnit CURRENCY)");

            TryAdd(db, "R_EntradaLineas", "EntradaId", "LONG");
            TryAdd(db, "R_EntradaLineas", "Orden", "LONG");
            TryAdd(db, "R_EntradaLineas", "ArticuloId", "LONG");
            TryAdd(db, "R_EntradaLineas", "Descripcion", "TEXT(255)");
            TryAdd(db, "R_EntradaLineas", "Cantidad", "DOUBLE");
            TryAdd(db, "R_EntradaLineas", "CosteUnit", "CURRENCY");
            TryAdd(db, "R_EntradaLineas", "PrecioUnit", "CURRENCY");
            Try(db, "CREATE INDEX IX_R_EntradaLineas_EntradaId ON R_EntradaLineas (EntradaId)");

            // ------------------------
            // Salidas (ventas / mostrador / consumos)
            // ------------------------
            TryCreate(db, "R_Salidas",
                "CREATE TABLE R_Salidas (" +
                "Id AUTOINCREMENT PRIMARY KEY, " +
                "EmpresaId LONG, " +
                "Fecha DATETIME, " +
                "Serie TEXT(8), " +
                "Numero LONG, " +
                "Cliente TEXT(255), " +
                "Motivo TEXT(30), " +
                "Estado TEXT(20), " +
                "AlbaranId LONG, " +
                "Ref TEXT(80), " +
                "Observaciones MEMO)");

            TryAdd(db, "R_Salidas", "EmpresaId", "LONG");
            TryAdd(db, "R_Salidas", "Fecha", "DATETIME");
            TryAdd(db, "R_Salidas", "Serie", "TEXT(8)");
            TryAdd(db, "R_Salidas", "Numero", "LONG");
            TryAdd(db, "R_Salidas", "Cliente", "TEXT(255)");
            TryAdd(db, "R_Salidas", "Motivo", "TEXT(30)");
            TryAdd(db, "R_Salidas", "Estado", "TEXT(20)");
            TryAdd(db, "R_Salidas", "AlbaranId", "LONG");
            TryAdd(db, "R_Salidas", "Ref", "TEXT(80)");
            TryAdd(db, "R_Salidas", "Observaciones", "MEMO");

            Try(db, "CREATE INDEX IX_R_Salidas_Fecha ON R_Salidas (Fecha)");
            Try(db, "CREATE UNIQUE INDEX UX_R_Salidas_Emp_Serie_Num ON R_Salidas (EmpresaId, Serie, Numero)");

            TryCreate(db, "R_SalidaLineas",
                "CREATE TABLE R_SalidaLineas (" +
                "Id AUTOINCREMENT PRIMARY KEY, " +
                "SalidaId LONG, " +
                "Orden LONG, " +
                "ArticuloId LONG, " +
                "Descripcion TEXT(255), " +
                "Cantidad DOUBLE, " +
                "CosteUnit CURRENCY, " +
                "PrecioUnit CURRENCY)");

            TryAdd(db, "R_SalidaLineas", "SalidaId", "LONG");
            TryAdd(db, "R_SalidaLineas", "Orden", "LONG");
            TryAdd(db, "R_SalidaLineas", "ArticuloId", "LONG");
            TryAdd(db, "R_SalidaLineas", "Descripcion", "TEXT(255)");
            TryAdd(db, "R_SalidaLineas", "Cantidad", "DOUBLE");
            TryAdd(db, "R_SalidaLineas", "CosteUnit", "CURRENCY");
            TryAdd(db, "R_SalidaLineas", "PrecioUnit", "CURRENCY");
            Try(db, "CREATE INDEX IX_R_SalidaLineas_SalidaId ON R_SalidaLineas (SalidaId)");

            // ------------------------
            // Inventarios
            // ------------------------
            TryCreate(db, "R_Inventarios",
                "CREATE TABLE R_Inventarios (" +
                "Id AUTOINCREMENT PRIMARY KEY, " +
                "EmpresaId LONG, " +
                "Fecha DATETIME, " +
                "Motivo TEXT(255), " +
                "Estado TEXT(20), " +
                "Ref TEXT(80), " +
                "Observaciones MEMO, " +
                "CreatedAt DATETIME, " +
                "UpdatedAt DATETIME)");

            TryAdd(db, "R_Inventarios", "EmpresaId", "LONG");
            TryAdd(db, "R_Inventarios", "Fecha", "DATETIME");
            TryAdd(db, "R_Inventarios", "Motivo", "TEXT(255)");
            TryAdd(db, "R_Inventarios", "Estado", "TEXT(20)");
            TryAdd(db, "R_Inventarios", "Ref", "TEXT(80)");
            TryAdd(db, "R_Inventarios", "Observaciones", "MEMO");
            TryAdd(db, "R_Inventarios", "CreatedAt", "DATETIME");
            TryAdd(db, "R_Inventarios", "UpdatedAt", "DATETIME");
            Try(db, "CREATE INDEX IX_R_Inventarios_Fecha ON R_Inventarios (Fecha)");

            TryCreate(db, "R_InventarioLineas",
                "CREATE TABLE R_InventarioLineas (" +
                "Id AUTOINCREMENT PRIMARY KEY, " +
                "InventarioId LONG, " +
                "Orden LONG, " +
                "ArticuloId LONG, " +
                "Descripcion TEXT(255), " +
                "CantidadSistema DOUBLE, " +
                "CantidadConteo DOUBLE, " +
                "Diferencia DOUBLE, " +
                "CosteUnit CURRENCY)");

            TryAdd(db, "R_InventarioLineas", "InventarioId", "LONG");
            TryAdd(db, "R_InventarioLineas", "Orden", "LONG");
            TryAdd(db, "R_InventarioLineas", "ArticuloId", "LONG");
            TryAdd(db, "R_InventarioLineas", "Descripcion", "TEXT(255)");
            TryAdd(db, "R_InventarioLineas", "CantidadSistema", "DOUBLE");
            TryAdd(db, "R_InventarioLineas", "CantidadConteo", "DOUBLE");
            TryAdd(db, "R_InventarioLineas", "Diferencia", "DOUBLE");
            TryAdd(db, "R_InventarioLineas", "CosteUnit", "CURRENCY");
            Try(db, "CREATE INDEX IX_R_InventarioLineas_InvId ON R_InventarioLineas (InventarioId)");

            // ------------------------
            // Pedidos de compra (reaprovisionamiento)
            // ------------------------
            TryCreate(db, "R_PedidosCompra",
                "CREATE TABLE R_PedidosCompra (" +
                "Id AUTOINCREMENT PRIMARY KEY, " +
                "EmpresaId LONG, " +
                "Fecha DATETIME, " +
                "ProveedorId LONG, " +
                "ProveedorNombre TEXT(255), " +
                "Estado TEXT(20), " +
                "Ref TEXT(80), " +
                "Observaciones MEMO)");

            TryAdd(db, "R_PedidosCompra", "EmpresaId", "LONG");
            TryAdd(db, "R_PedidosCompra", "Fecha", "DATETIME");
            TryAdd(db, "R_PedidosCompra", "ProveedorId", "LONG");
            TryAdd(db, "R_PedidosCompra", "ProveedorNombre", "TEXT(255)");
            TryAdd(db, "R_PedidosCompra", "Estado", "TEXT(20)");
            TryAdd(db, "R_PedidosCompra", "Ref", "TEXT(80)");
            TryAdd(db, "R_PedidosCompra", "Observaciones", "MEMO");
            Try(db, "CREATE INDEX IX_R_PedidosCompra_Fecha ON R_PedidosCompra (Fecha)");

            TryCreate(db, "R_PedidoCompraLineas",
                "CREATE TABLE R_PedidoCompraLineas (" +
                "Id AUTOINCREMENT PRIMARY KEY, " +
                "PedidoId LONG, " +
                "Orden LONG, " +
                "ArticuloId LONG, " +
                "Referencia TEXT(60), " +
                "Concepto TEXT(255), " +
                "Cantidad DOUBLE, " +
                "PrecioCoste CURRENCY, " +
                "Importe CURRENCY)");

            TryAdd(db, "R_PedidoCompraLineas", "PedidoId", "LONG");
            TryAdd(db, "R_PedidoCompraLineas", "Orden", "LONG");
            TryAdd(db, "R_PedidoCompraLineas", "ArticuloId", "LONG");
            TryAdd(db, "R_PedidoCompraLineas", "Referencia", "TEXT(60)");
            TryAdd(db, "R_PedidoCompraLineas", "Concepto", "TEXT(255)");
            TryAdd(db, "R_PedidoCompraLineas", "Cantidad", "DOUBLE");
            TryAdd(db, "R_PedidoCompraLineas", "PrecioCoste", "CURRENCY");
            TryAdd(db, "R_PedidoCompraLineas", "Importe", "CURRENCY");
            Try(db, "CREATE INDEX IX_R_PedidoCompraLineas_PedidoId ON R_PedidoCompraLineas (PedidoId)");

            // ------------------------
            // Propuestas de reaprovisionamiento (VBSIR)
            // Tabla usada por RecambiosPropuestaPiezasForm (EmbeddedTableForm).
            // Add-only, idempotente.
            // ------------------------
            TryCreate(db, "R_RepoPropuestas",
                "CREATE TABLE R_RepoPropuestas (" +
                "Id AUTOINCREMENT PRIMARY KEY, " +
                "EmpresaId LONG, " +
                "Fecha DATETIME, " +
                "Estado TEXT(20), " +
                "Ref TEXT(80), " +
                "Observaciones MEMO, " +
                "CreatedAt DATETIME)");

            TryAdd(db, "R_RepoPropuestas", "EmpresaId", "LONG");
            TryAdd(db, "R_RepoPropuestas", "Fecha", "DATETIME");
            TryAdd(db, "R_RepoPropuestas", "Estado", "TEXT(20)");
            TryAdd(db, "R_RepoPropuestas", "Ref", "TEXT(80)");
            TryAdd(db, "R_RepoPropuestas", "Observaciones", "MEMO");
            TryAdd(db, "R_RepoPropuestas", "CreatedAt", "DATETIME");
            Try(db, "CREATE INDEX IX_R_RepoPropuestas_EmpresaId ON R_RepoPropuestas (EmpresaId)");
            Try(db, "CREATE INDEX IX_R_RepoPropuestas_Fecha ON R_RepoPropuestas (Fecha)");

            TryCreate(db, "R_RepoPropuestaLineas",
                "CREATE TABLE R_RepoPropuestaLineas (" +
                "Id AUTOINCREMENT PRIMARY KEY, " +
                "PropuestaId LONG, " +
                "Orden LONG, " +
                "ArticuloId LONG, " +
                "Referencia TEXT(60), " +
                "Concepto TEXT(255), " +
                "Cantidad DOUBLE, " +
                "PrecioCoste CURRENCY, " +
                "Importe CURRENCY)");

            TryAdd(db, "R_RepoPropuestaLineas", "PropuestaId", "LONG");
            TryAdd(db, "R_RepoPropuestaLineas", "Orden", "LONG");
            TryAdd(db, "R_RepoPropuestaLineas", "ArticuloId", "LONG");
            TryAdd(db, "R_RepoPropuestaLineas", "Referencia", "TEXT(60)");
            TryAdd(db, "R_RepoPropuestaLineas", "Concepto", "TEXT(255)");
            TryAdd(db, "R_RepoPropuestaLineas", "Cantidad", "DOUBLE");
            TryAdd(db, "R_RepoPropuestaLineas", "PrecioCoste", "CURRENCY");
            TryAdd(db, "R_RepoPropuestaLineas", "Importe", "CURRENCY");
            Try(db, "CREATE INDEX IX_R_RepoPropuestaLineas_PropuestaId ON R_RepoPropuestaLineas (PropuestaId)");


            // ------------------------
            // Movimientos (diario) - consolidado
            // ------------------------
            TryCreate(db, "R_Movimientos",
                "CREATE TABLE R_Movimientos (" +
                "Id AUTOINCREMENT PRIMARY KEY, " +
                "EmpresaId LONG, " +
                "Fecha DATETIME, " +
                "Tipo TEXT(20), " +
                "Origen TEXT(20), " +
                "OrigenId LONG, " +
                "OrdenId LONG, " +
                "DocId LONG, " +
                "DocSerie TEXT(8), " +
                "DocNumero LONG, " +
                "DocCodigo TEXT(30), " +
                "ArticuloId LONG, " +
                "Referencia TEXT(60), " +
                "Concepto TEXT(255), " +
                "Cantidad DOUBLE, " +
                "Precio CURRENCY, " +
                "PrecioCoste CURRENCY, " +
                "Importe CURRENCY, " +
                "Observaciones MEMO, " +
                "Usuario TEXT(80))");

            TryAdd(db, "R_Movimientos", "EmpresaId", "LONG");
            TryAdd(db, "R_Movimientos", "Fecha", "DATETIME");
            TryAdd(db, "R_Movimientos", "Tipo", "TEXT(20)");
            TryAdd(db, "R_Movimientos", "Origen", "TEXT(20)");
            TryAdd(db, "R_Movimientos", "OrigenId", "LONG");
            TryAdd(db, "R_Movimientos", "OrdenId", "LONG");
            TryAdd(db, "R_Movimientos", "DocId", "LONG");
            TryAdd(db, "R_Movimientos", "DocSerie", "TEXT(8)");
            TryAdd(db, "R_Movimientos", "DocNumero", "LONG");
            TryAdd(db, "R_Movimientos", "DocCodigo", "TEXT(30)");
            TryAdd(db, "R_Movimientos", "ArticuloId", "LONG");
            TryAdd(db, "R_Movimientos", "Referencia", "TEXT(60)");
            TryAdd(db, "R_Movimientos", "Concepto", "TEXT(255)");
            TryAdd(db, "R_Movimientos", "Cantidad", "DOUBLE");
            TryAdd(db, "R_Movimientos", "Precio", "CURRENCY");
            TryAdd(db, "R_Movimientos", "PrecioCoste", "CURRENCY");
            TryAdd(db, "R_Movimientos", "Importe", "CURRENCY");
            TryAdd(db, "R_Movimientos", "Observaciones", "MEMO");
            TryAdd(db, "R_Movimientos", "Usuario", "TEXT(80)");

            Try(db, "CREATE INDEX IX_R_Movimientos_Fecha ON R_Movimientos (Fecha)");
            Try(db, "CREATE INDEX IX_R_Movimientos_Art ON R_Movimientos (ArticuloId)");

// ------------------------
// Consumos taller (idempotencia al descontar stock desde OT)
// ------------------------
TryCreate(db, "R_ConsumosTaller",
    "CREATE TABLE R_ConsumosTaller (" +
    "Id AUTOINCREMENT PRIMARY KEY, " +
    "OrdenPiezaId LONG, " +
    "OrdenId LONG, " +
    "MovimientoId LONG, " +
    "Fecha DATETIME, " +
    "Usuario TEXT(80)" +
    ")"
);
Try(db, "CREATE INDEX IX_R_ConsumosTaller_OrdenPiezaId ON R_ConsumosTaller (OrdenPiezaId)");
Try(db, "CREATE INDEX IX_R_ConsumosTaller_OrdenId ON R_ConsumosTaller (OrdenId)");

// ------------------------
// Precios múltiples (Tarifas)
// ------------------------
TryCreate(db, "R_Tarifas",
    "CREATE TABLE R_Tarifas (" +
    "Id AUTOINCREMENT PRIMARY KEY, " +
    "EmpresaId LONG, " +
    "Codigo TEXT(20), " +
    "Nombre TEXT(120), " +
    "Activo YESNO, " +
    "CreatedAt DATETIME, " +
    "UpdatedAt DATETIME" +
    ")"
);
Try(db, "CREATE INDEX IX_R_Tarifas_EmpresaCodigo ON R_Tarifas (EmpresaId, Codigo)");

TryCreate(db, "R_TarifaPrecios",
    "CREATE TABLE R_TarifaPrecios (" +
    "Id AUTOINCREMENT PRIMARY KEY, " +
    "TarifaId LONG, " +
    "ArticuloId LONG, " +
    "Precio CURRENCY, " +
    "UpdatedAt DATETIME" +
    ")"
);
Try(db, "CREATE INDEX IX_R_TarifaPrecios_TarifaArticulo ON R_TarifaPrecios (TarifaId, ArticuloId)");

        }

        private static bool TableExists(AccessDb db, string table)
        {
            try { db.Query("SELECT TOP 1 * FROM " + table); return true; }
            catch { return false; }
        }
        private static void TryCreate(AccessDb db, string table, string ddl)
        {
            if (TableExists(db, table)) return;
            Try(db, ddl);
        }

        private static void TryAdd(AccessDb db, string table, string col, string ddlType)
        {
            try { db.ExecuteNonQuery($"ALTER TABLE [{table}] ADD COLUMN [{col}] {ddlType}"); }
            catch { }
        }

        private static void Try(AccessDb db, string sql)
        {
            try { db.ExecuteNonQuery(sql); } catch { }
        }
    }
}