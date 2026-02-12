// Recambios/RecambiosVbsirParityBootstrap.cs (NUEVO)
using System;
using LEGYAS.Data;

namespace LEGYAS.Recambios
{
    public static class RecambiosVbsirParityBootstrap
    {
        public static void Ensure()
        {
            using (var db = DbSession.IsReady ? DbSession.OpenDb() : AccessDb.OpenMain())
                Ensure(db);
        }

        public static void Ensure(AccessDb db)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));

            try { RecambiosBootstrap.Ensure(db); } catch { }

            // Columnas necesarias para alertas / ABC / antigüedad
            AccessSchema.TryAddColumn(db, "R_Articulos", "Stock", "DOUBLE", 0d);
            AccessSchema.TryAddColumn(db, "R_Articulos", "StockMin", "DOUBLE", 0d);
            AccessSchema.TryAddColumn(db, "R_Articulos", "StockMax", "DOUBLE", 0d);
            AccessSchema.TryAddColumn(db, "R_Articulos", "PrecioCoste", "CURRENCY", 0m);
            AccessSchema.TryAddColumn(db, "R_Articulos", "PrecioVenta", "CURRENCY", 0m);
            AccessSchema.TryAddColumn(db, "R_Articulos", "ProveedorId", "LONG", 0);
            AccessSchema.TryAddColumn(db, "R_Articulos", "StockContractual", "DOUBLE", 0d);

            AccessSchema.TryAddColumn(db, "R_Movimientos", "EmpresaId", "LONG", 0);
            AccessSchema.TryAddColumn(db, "R_Movimientos", "Fecha", "DATETIME", null);
            AccessSchema.TryAddColumn(db, "R_Movimientos", "ArticuloId", "LONG", 0);
            AccessSchema.TryAddColumn(db, "R_Movimientos", "Tipo", "TEXT(20)", "");
            AccessSchema.TryAddColumn(db, "R_Movimientos", "Cantidad", "DOUBLE", 0d);
            AccessSchema.TryAddColumn(db, "R_Movimientos", "Precio", "CURRENCY", 0m);

            // Config “Suministro” (recalculo/alisamiento)
            AccessSchema.TryCreateTable(db, @"
CREATE TABLE R_ArticulosCfg(
    Id COUNTER PRIMARY KEY,
    EmpresaId LONG NOT NULL,
    DiasVentana LONG,
    DiasReposicion LONG,
    FactorMax DOUBLE,
    CoefAlisamiento DOUBLE,
    OnlyIfMinZero YESNO,
    OnlyIfMaxZero YESNO,
    UpdatedAt DATETIME
)");
            AccessSchema.TryCreateIndex(db, "IX_R_ArticulosCfg_Emp", "R_ArticulosCfg", "EmpresaId");

            // Pedidos de compra (para imprimir pedidos normal/campaña)
            AccessSchema.TryCreateTable(db, @"
CREATE TABLE R_PedidosCompra(
    Id COUNTER PRIMARY KEY,
    EmpresaId LONG NOT NULL,
    Fecha DATETIME,
    ProveedorId LONG,
    ProveedorNombre TEXT(120),
    Ref TEXT(40),
    Campana TEXT(80),
    Estado TEXT(20),
    Total CURRENCY,
    CreatedAt DATETIME
)");
            AccessSchema.TryCreateIndex(db, "IX_R_PedidosCompra_EmpFecha", "R_PedidosCompra", "EmpresaId, Fecha");
            AccessSchema.TryCreateIndex(db, "IX_R_PedidosCompra_EmpProv", "R_PedidosCompra", "EmpresaId, ProveedorId");

            AccessSchema.TryCreateTable(db, @"
CREATE TABLE R_PedidosCompraLineas(
    Id COUNTER PRIMARY KEY,
    EmpresaId LONG NOT NULL,
    PedidoId LONG NOT NULL,
    Orden LONG,
    ArticuloId LONG,
    Referencia TEXT(40),
    Descripcion TEXT(255),
    Cantidad DOUBLE,
    Precio CURRENCY,
    DtoPct DOUBLE,
    IvaPct DOUBLE,
    Importe CURRENCY,
    CreatedAt DATETIME
)");
            AccessSchema.TryCreateIndex(db, "IX_R_PedidosCompraLineas_EmpPed", "R_PedidosCompraLineas", "EmpresaId, PedidoId");
        }
    }
}
