using System;
using System.Data;
using LEGYAS.Data;

namespace LEGYAS.Recambios
{
    public static class RecambiosReportQueries
    {
        // -------------------------
        // Helpers
        // -------------------------
        private static bool TableExists(AccessDb db, string table)
        {
            try { db.ExecuteScalar("SELECT TOP 1 * FROM " + table); return true; }
            catch { return false; }
        }

        private static string FirstExistingTable(AccessDb db, params string[] tables)
        {
            foreach (var t in tables)
                if (TableExists(db, t)) return t;
            return tables != null && tables.Length > 0 ? tables[0] : "";
        }

        // -------------------------
        // Albaranes pendientes de facturar
        // -------------------------
        public static DataTable AlbaranesPendientesFacturar(AccessDb db, int empresaId, DateTime desde, DateTime hasta)
        {
            var th = FirstExistingTable(db, "ALB_Albaranes", "FAC_Albaranes", "RC_Albaranes");

            // 1) Por FacturaId NULL/0
            try
            {
                return db.Query(
                    $"SELECT Id, Fecha, Serie, Numero, ClienteNombre, Total, FacturaId " +
                    $"FROM {th} " +
                    $"WHERE EmpresaId=? AND Fecha>=? AND Fecha<=? AND (FacturaId IS NULL OR FacturaId=0) " +
                    $"ORDER BY Fecha DESC, Serie, Numero",
                    AccessDb.P("@p1", empresaId),
                    AccessDb.P("@p2", desde),
                    AccessDb.P("@p3", hasta)
                );
            }
            catch { }

            // 2) Por Facturada = FALSE (si existe)
            try
            {
                return db.Query(
                    $"SELECT Id, Fecha, Serie, Numero, ClienteNombre, Total, Facturada " +
                    $"FROM {th} " +
                    $"WHERE EmpresaId=? AND Fecha>=? AND Fecha<=? AND (Facturada=FALSE OR Facturada IS NULL) " +
                    $"ORDER BY Fecha DESC, Serie, Numero",
                    AccessDb.P("@p1", empresaId),
                    AccessDb.P("@p2", desde),
                    AccessDb.P("@p3", hasta)
                );
            }
            catch { }

            return new DataTable();
        }

        // -------------------------
        // Piezas pendientes de recibir (pedidos compra)
        // -------------------------
        public static DataTable PiezasPendientesRecibir(AccessDb db, int empresaId, DateTime desde, DateTime hasta)
        {
            // Preferencia: circuito R_PedidosCompra (reaprovisionamiento)
            if (TableExists(db, "R_PedidosCompra") && TableExists(db, "R_PedidoCompraLineas"))
            {
                try
                {
                    if (TableExists(db, "PRO_Proveedores"))
                    {
                        return db.Query(
                            "SELECT P.Id AS PedidoId, P.Fecha, Nz(PR.Nombre,'') AS ProveedorNombre, " +
                            "L.Referencia, L.Concepto AS Descripcion, L.Cantidad, 0 AS Recibida, L.Cantidad AS Pendiente " +
                            "FROM (R_PedidosCompra P " +
                            "INNER JOIN R_PedidoCompraLineas L ON P.Id=L.PedidoId) " +
                            "LEFT JOIN PRO_Proveedores PR ON PR.Id=P.ProveedorId " +
                            "WHERE P.EmpresaId=? AND P.Fecha>=? AND P.Fecha<=? AND Nz(P.Estado,'')<>'RECIBIDO' " +
                            "ORDER BY P.Fecha DESC, P.Id DESC",
                            AccessDb.P("@p1", empresaId),
                            AccessDb.P("@p2", desde),
                            AccessDb.P("@p3", hasta)
                        );
                    }

                    return db.Query(
                        "SELECT P.Id AS PedidoId, P.Fecha, '' AS ProveedorNombre, " +
                        "L.Referencia, L.Concepto AS Descripcion, L.Cantidad, 0 AS Recibida, L.Cantidad AS Pendiente " +
                        "FROM R_PedidosCompra P INNER JOIN R_PedidoCompraLineas L ON P.Id=L.PedidoId " +
                        "WHERE P.EmpresaId=? AND P.Fecha>=? AND P.Fecha<=? AND Nz(P.Estado,'')<>'RECIBIDO' " +
                        "ORDER BY P.Fecha DESC, P.Id DESC",
                        AccessDb.P("@p1", empresaId),
                        AccessDb.P("@p2", desde),
                        AccessDb.P("@p3", hasta)
                    );
                }
                catch { }
            }

            // Compatibilidad antigua: RC_Pedidos + (RC_PedidoLineas / RC_PedidosLineas)
            if (TableExists(db, "RC_Pedidos"))
            {
                try
                {
                    if (TableExists(db, "RC_PedidoLineas"))
                    {
                        return db.Query(
                            "SELECT P.Id AS PedidoId, P.Fecha, P.ProveedorNombre, " +
                            "L.Referencia, L.Descripcion, L.Cantidad, L.Recibida, " +
                            "(IIF(IsNull(L.Cantidad),0,L.Cantidad) - IIF(IsNull(L.Recibida),0,L.Recibida)) AS Pendiente " +
                            "FROM RC_Pedidos P INNER JOIN RC_PedidoLineas L ON P.Id=L.PedidoId " +
                            "WHERE P.EmpresaId=? AND P.Fecha>=? AND P.Fecha<=? " +
                            "AND (IIF(IsNull(L.Recibida),0,L.Recibida) < IIF(IsNull(L.Cantidad),0,L.Cantidad)) " +
                            "ORDER BY P.Fecha DESC, P.Id DESC",
                            AccessDb.P("@p1", empresaId),
                            AccessDb.P("@p2", desde),
                            AccessDb.P("@p3", hasta)
                        );
                    }
                }
                catch { }

                try
                {
                    if (TableExists(db, "RC_PedidosLineas"))
                    {
                        return db.Query(
                            "SELECT P.Id AS PedidoId, P.Fecha, P.ProveedorNombre, " +
                            "L.Referencia, L.Descripcion, L.Cantidad, L.Recibida, " +
                            "(IIF(IsNull(L.Cantidad),0,L.Cantidad) - IIF(IsNull(L.Recibida),0,L.Recibida)) AS Pendiente " +
                            "FROM RC_Pedidos P INNER JOIN RC_PedidosLineas L ON P.Id=L.PedidoId " +
                            "WHERE P.EmpresaId=? AND P.Fecha>=? AND P.Fecha<=? " +
                            "AND (IIF(IsNull(L.Recibida),0,L.Recibida) < IIF(IsNull(L.Cantidad),0,L.Cantidad)) " +
                            "ORDER BY P.Fecha DESC, P.Id DESC",
                            AccessDb.P("@p1", empresaId),
                            AccessDb.P("@p2", desde),
                            AccessDb.P("@p3", hasta)
                        );
                    }
                }
                catch { }
            }

            return new DataTable();
        }

        // -------------------------
        // Movimientos por referencia
        // -------------------------
        public static DataTable MovimientosPorReferencia(AccessDb db, int empresaId, string referencia, DateTime desde, DateTime hasta)
        {
            referencia = (referencia ?? "").Trim();

            // Preferencia: RC_Movimientos
            if (TableExists(db, "RC_Movimientos"))
            {
                try
                {
                    return db.Query(
                        "SELECT Fecha, TipoMov, DocumentoId, Referencia, Descripcion, Cantidad, Precio, Importe, Usuario " +
                        "FROM RC_Movimientos " +
                        "WHERE EmpresaId=? AND Fecha>=? AND Fecha<=? AND Referencia=? " +
                        "ORDER BY Fecha DESC, Id DESC",
                        AccessDb.P("@p1", empresaId),
                        AccessDb.P("@p2", desde),
                        AccessDb.P("@p3", hasta),
                        AccessDb.P("@p4", referencia)
                    );
                }
                catch { }
            }

            // Fallback: R_Movimientos (si existe)
            if (TableExists(db, "R_Movimientos"))
            {
                try
                {
                    return db.Query(
                        "SELECT Fecha, Tipo, Origen AS DocCodigo, DocId AS DocumentoId, Referencia, Concepto AS Descripcion, " +
                        "Cantidad, Precio, Importe, Usuario " +
                        "FROM R_Movimientos " +
                        "WHERE EmpresaId=? AND Fecha>=? AND Fecha<=? AND Referencia=? " +
                        "ORDER BY Fecha DESC, Id DESC",
                        AccessDb.P("@p1", empresaId),
                        AccessDb.P("@p2", desde),
                        AccessDb.P("@p3", hasta),
                        AccessDb.P("@p4", referencia)
                    );
                }
                catch { }

                // Último fallback: si no hay Referencia en movimientos -> buscar por código de artículo
                try
                {
                    return db.Query(
                        "SELECT M.Fecha, M.Tipo, M.Origen AS DocCodigo, A.Codigo AS Referencia, A.Descripcion, " +
                        "M.Cantidad, M.Precio, (Nz(M.Cantidad,0)*Nz(M.Precio,0)) AS Importe " +
                        "FROM R_Movimientos M INNER JOIN R_Articulos A ON M.ArticuloId=A.Id " +
                        "WHERE M.Fecha>=? AND M.Fecha<=? AND A.Codigo=? " +
                        "ORDER BY M.Fecha DESC, M.Id DESC",
                        AccessDb.P("@p1", desde),
                        AccessDb.P("@p2", hasta),
                        AccessDb.P("@p3", referencia)
                    );
                }
                catch { }
            }

            return new DataTable();
        }

        // =========================================================
        // NUEVO (y seguro): contado/crédito coherente = AlbaranId>0
        // =========================================================
        public static DataTable VentasDiariasContadoCredito(AccessDb db, int empresaId, DateTime desde, DateTime hasta)
        {
            try
            {
                return db.Query(
                    "SELECT S.Fecha AS Dia, " +
                    "IIF(Nz(S.AlbaranId,0)<>0,'CREDITO','CONTADO') AS TipoVenta, " +
                    "COUNT(S.Id) AS Documentos, " +
                    "SUM(Nz(L.Cantidad,0)*Nz(L.PrecioUnit,0)) AS Total " +
                    "FROM R_Salidas S LEFT JOIN R_SalidaLineas L ON S.Id=L.SalidaId " +
                    "WHERE S.EmpresaId=? AND S.Fecha>=? AND S.Fecha<=? AND UCASE(Nz(S.Estado,''))='EMITIDA' " +
                    "GROUP BY S.Fecha, IIF(Nz(S.AlbaranId,0)<>0,'CREDITO','CONTADO') " +
                    "ORDER BY S.Fecha",
                    AccessDb.P("@p1", empresaId),
                    AccessDb.P("@p2", desde.Date),
                    AccessDb.P("@p3", hasta)
                );
            }
            catch { return new DataTable(); }
        }

        public static DataTable VentasPorCliente(AccessDb db, int empresaId, DateTime desde, DateTime hasta)
        {
            try
            {
                return db.Query(
                    "SELECT Nz(S.Cliente,'') AS Cliente, " +
                    "IIF(Nz(S.AlbaranId,0)<>0,'CREDITO','CONTADO') AS TipoVenta, " +
                    "COUNT(S.Id) AS Documentos, " +
                    "SUM(Nz(L.Cantidad,0)*Nz(L.PrecioUnit,0)) AS Total " +
                    "FROM R_Salidas S LEFT JOIN R_SalidaLineas L ON S.Id=L.SalidaId " +
                    "WHERE S.EmpresaId=? AND S.Fecha>=? AND S.Fecha<=? AND UCASE(Nz(S.Estado,''))='EMITIDA' " +
                    "GROUP BY Nz(S.Cliente,''), IIF(Nz(S.AlbaranId,0)<>0,'CREDITO','CONTADO') " +
                    "ORDER BY Nz(S.Cliente,''), TipoVenta",
                    AccessDb.P("@p1", empresaId),
                    AccessDb.P("@p2", desde.Date),
                    AccessDb.P("@p3", hasta)
                );
            }
            catch { return new DataTable(); }
        }

        public static DataTable FaltasAlmacen(AccessDb db, int empresaId)
        {
            // Si no existe cfg, cae a A.PrecioCoste
            try
            {
                if (TableExists(db, "R_ArticulosCfg"))
                {
                    return db.Query(
                        "SELECT A.Codigo, A.Descripcion, Nz(C.Ubicacion,'') AS Ubicacion, " +
                        "Nz(A.Stock,0) AS Stock, Nz(A.StockMin,0) AS StockMin, Nz(A.StockMax,0) AS StockMax, " +
                        "IIF(Nz(A.StockMax,0)>0, Nz(A.StockMax,0)-Nz(A.Stock,0), Nz(A.StockMin,0)-Nz(A.Stock,0)) AS Sugerido, " +
                        "Nz(C.PrecioReposicion, Nz(A.PrecioCoste,0)) AS PrecioReposicion, " +
                        "(IIF(Nz(A.StockMax,0)>0, Nz(A.StockMax,0)-Nz(A.Stock,0), Nz(A.StockMin,0)-Nz(A.Stock,0)) * Nz(C.PrecioReposicion, Nz(A.PrecioCoste,0))) AS ImporteReposicion " +
                        "FROM R_Articulos A LEFT JOIN R_ArticulosCfg C ON A.Id=C.ArticuloId " +
                        "WHERE A.EmpresaId=? AND Nz(A.StockMin,0)>0 AND Nz(A.Stock,0) < Nz(A.StockMin,0) " +
                        "ORDER BY (Nz(A.StockMin,0)-Nz(A.Stock,0)) DESC, A.Codigo",
                        AccessDb.P("@p1", empresaId)
                    );
                }
            }
            catch { }

            try
            {
                return db.Query(
                    "SELECT A.Codigo, A.Descripcion, '' AS Ubicacion, " +
                    "Nz(A.Stock,0) AS Stock, Nz(A.StockMin,0) AS StockMin, Nz(A.StockMax,0) AS StockMax, " +
                    "IIF(Nz(A.StockMax,0)>0, Nz(A.StockMax,0)-Nz(A.Stock,0), Nz(A.StockMin,0)-Nz(A.Stock,0)) AS Sugerido, " +
                    "Nz(A.PrecioCoste,0) AS PrecioReposicion, " +
                    "(IIF(Nz(A.StockMax,0)>0, Nz(A.StockMax,0)-Nz(A.Stock,0), Nz(A.StockMin,0)-Nz(A.Stock,0)) * Nz(A.PrecioCoste,0)) AS ImporteReposicion " +
                    "FROM R_Articulos A " +
                    "WHERE A.EmpresaId=? AND Nz(A.StockMin,0)>0 AND Nz(A.Stock,0) < Nz(A.StockMin,0) " +
                    "ORDER BY (Nz(A.StockMin,0)-Nz(A.Stock,0)) DESC, A.Codigo",
                    AccessDb.P("@p1", empresaId)
                );
            }
            catch { return new DataTable(); }
        }
        public static DataTable DiarioActividadValorado(AccessDb db, int empresaId, DateTime desde, DateTime hasta)
        {
            if (db == null) return new DataTable();
            if (!TableExists(db, "R_Movimientos")) return new DataTable();

            try
            {
                return db.Query(
                    "SELECT DateValue([Fecha]) AS Dia, " +
                    "SUM(IIF(Nz(Cantidad,0)>0, Nz(Cantidad,0), 0)) AS Entradas, " +
                    "SUM(IIF(Nz(Cantidad,0)>0, Nz(Importe,0), 0)) AS ValorEntradas, " +
                    "SUM(IIF(Nz(Cantidad,0)<0, -Nz(Cantidad,0), 0)) AS Salidas, " +
                    "SUM(IIF(Nz(Cantidad,0)<0, -Nz(Importe,0), 0)) AS ValorSalidas, " +
                    "COUNT(*) AS Movimientos " +
                    "FROM R_Movimientos " +
                    "WHERE EmpresaId=? AND Fecha>=? AND Fecha<=? " +
                    "GROUP BY DateValue([Fecha]) " +
                    "ORDER BY DateValue([Fecha]) DESC",
                    AccessDb.P("@e", empresaId),
                    AccessDb.P("@d1", desde.Date),
                    AccessDb.P("@d2", hasta.Date.AddDays(1).AddSeconds(-1))
                );
            }
            catch { return new DataTable(); }
        }

        public static DataTable InventarioValorado(AccessDb db, int empresaId)
        {
            if (db == null) return new DataTable();
            if (!TableExists(db, "R_Articulos")) return new DataTable();

            try
            {
                if (TableExists(db, "R_ArticulosCfg"))
                {
                    return db.Query(
                        "SELECT A.Id, Nz(A.Codigo,'') AS Codigo, Nz(A.Descripcion,'') AS Descripcion, Nz(A.Familia,'') AS Familia, " +
                        "Nz(C.Ubicacion,'') AS Ubicacion, Nz(A.Stock,0) AS Stock, Nz(A.PrecioCoste,0) AS CosteUnit, " +
                        "(Nz(A.Stock,0)*Nz(A.PrecioCoste,0)) AS Valor " +
                        "FROM R_Articulos A LEFT JOIN R_ArticulosCfg C ON A.Id=C.ArticuloId " +
                        "WHERE A.EmpresaId=? " +
                        "ORDER BY Nz(C.Ubicacion,''), A.Codigo",
                        AccessDb.P("@e", empresaId)
                    );
                }

                return db.Query(
                    "SELECT A.Id, Nz(A.Codigo,'') AS Codigo, Nz(A.Descripcion,'') AS Descripcion, Nz(A.Familia,'') AS Familia, " +
                    "'' AS Ubicacion, Nz(A.Stock,0) AS Stock, Nz(A.PrecioCoste,0) AS CosteUnit, " +
                    "(Nz(A.Stock,0)*Nz(A.PrecioCoste,0)) AS Valor " +
                    "FROM R_Articulos A " +
                    "WHERE A.EmpresaId=? " +
                    "ORDER BY A.Codigo",
                    AccessDb.P("@e", empresaId)
                );
            }
            catch { return new DataTable(); }
        }

        public static DataTable ExcedentesSinMovimiento(AccessDb db, int empresaId, int mesesSinMov)
        {
            if (db == null) return new DataTable();
            if (!TableExists(db, "R_Articulos")) return new DataTable();
            if (!TableExists(db, "R_Movimientos")) return new DataTable();

            if (mesesSinMov < 0) mesesSinMov = 0;
            var cutoff = DateTime.Today.AddMonths(-mesesSinMov).Date;

            try
            {
                var joinCfg = TableExists(db, "R_ArticulosCfg")
                    ? "LEFT JOIN R_ArticulosCfg C ON A.Id=C.ArticuloId "
                    : "LEFT JOIN (SELECT 0 AS ArticuloId, '' AS Ubicacion) C ON 1=0 ";

                return db.Query(
                    "SELECT A.Id, Nz(A.Codigo,'') AS Codigo, Nz(A.Descripcion,'') AS Descripcion, " +
                    "Nz(C.Ubicacion,'') AS Ubicacion, Nz(A.Stock,0) AS Stock, Nz(A.PrecioCoste,0) AS CosteUnit, " +
                    "(Nz(A.Stock,0)*Nz(A.PrecioCoste,0)) AS Valor, " +
                    "LM.UltMov AS UltimoMovimiento " +
                    "FROM (R_Articulos A " + joinCfg + ") " +
                    "LEFT JOIN (SELECT ArticuloId, MAX(Fecha) AS UltMov FROM R_Movimientos WHERE EmpresaId=? GROUP BY ArticuloId) LM " +
                    "ON LM.ArticuloId=A.Id " +
                    "WHERE A.EmpresaId=? AND Nz(A.Stock,0)<>0 AND (LM.UltMov IS NULL OR LM.UltMov<=?) " +
                    "ORDER BY Nz(LM.UltMov, #1900-01-01#) ASC, A.Codigo",
                    AccessDb.P("@e1", empresaId),
                    AccessDb.P("@e2", empresaId),
                    AccessDb.P("@cut", cutoff)
                );
            }
            catch { return new DataTable(); }
        }

        public static DataTable ClasificacionABC(AccessDb db, int empresaId, DateTime desde, DateTime hasta)
        {
            if (db == null) return new DataTable();
            if (!TableExists(db, "R_Movimientos")) return new DataTable();

            DataTable dt;
            try
            {
                dt = db.Query(
                    "SELECT M.ArticuloId, Nz(A.Codigo,'') AS Codigo, Nz(A.Descripcion,'') AS Descripcion, " +
                    "SUM(IIF(Nz(M.Cantidad,0)<0, -Nz(M.Importe,0), 0)) AS ConsumoValor " +
                    "FROM R_Movimientos M LEFT JOIN R_Articulos A ON M.ArticuloId=A.Id " +
                    "WHERE M.EmpresaId=? AND M.Fecha>=? AND M.Fecha<=? " +
                    "GROUP BY M.ArticuloId, A.Codigo, A.Descripcion " +
                    "HAVING SUM(IIF(Nz(M.Cantidad,0)<0, -Nz(M.Importe,0), 0)) > 0 " +
                    "ORDER BY SUM(IIF(Nz(M.Cantidad,0)<0, -Nz(M.Importe,0), 0)) DESC",
                    AccessDb.P("@e", empresaId),
                    AccessDb.P("@d1", desde.Date),
                    AccessDb.P("@d2", hasta.Date.AddDays(1).AddSeconds(-1))
                );
            }
            catch
            {
                return new DataTable();
            }

            if (!dt.Columns.Contains("Porcentaje")) dt.Columns.Add("Porcentaje", typeof(double));
            if (!dt.Columns.Contains("Acumulado")) dt.Columns.Add("Acumulado", typeof(double));
            if (!dt.Columns.Contains("Clase")) dt.Columns.Add("Clase", typeof(string));

            double total = 0.0;
            foreach (DataRow r in dt.Rows)
                total += ToDouble(r["ConsumoValor"]);

            double acum = 0.0;
            foreach (DataRow r in dt.Rows)
            {
                var v = ToDouble(r["ConsumoValor"]);
                var pct = total > 0 ? (v / total) * 100.0 : 0.0;
                acum += pct;

                r["Porcentaje"] = Math.Round(pct, 2);
                r["Acumulado"] = Math.Round(acum, 2);
                r["Clase"] = (acum <= 80.0) ? "A" : (acum <= 95.0) ? "B" : "C";
            }

            return dt;
        }

        private static double ToDouble(object o)
        {
            try
            {
                if (o == null || o == DBNull.Value) return 0.0;
                return Convert.ToDouble(o);
            }
            catch { return 0.0; }
        }

        // -------------------------
        // Backorder (pendiente recibir) agrupado por referencia
        // -------------------------
        public static DataTable Backorder(AccessDb db, int empresaId)
        {
            if (db == null) return new DataTable();

            // Reutilizamos circuito R_PedidosCompra (si existe)
            try
            {
                if (TableExists(db, "R_PedidosCompra") && TableExists(db, "R_PedidoCompraLineas"))
                {
                    // Pendiente = suma cantidades de pedidos NO RECIBIDOS
                    // Stock = R_Articulos.Stock (si hay ArticuloId o coincidencia por codigo)
                    return db.Query(
                        "SELECT " +
                        "Nz(L.Referencia,'') AS Referencia, " +
                        "Nz(L.Descripcion,'') AS Descripcion, " +
                        "SUM(Nz(L.Cantidad,0)) AS Pendiente, " +
                        "Nz(A.Stock,0) AS Stock, " +
                        "Nz(A.StockMin,0) AS StockMin, " +
                        "Nz(C.StockContractual,0) AS StockContractual " +
                        "FROM (R_PedidosCompra P INNER JOIN R_PedidoCompraLineas L ON P.Id=L.PedidoId) " +
                        "LEFT JOIN R_Articulos A ON A.Id=L.ArticuloId " +
                        "LEFT JOIN R_ArticulosCfg C ON C.ArticuloId=A.Id " +
                        "WHERE P.EmpresaId=? AND Nz(P.Estado,'')<>'RECIBIDO' " +
                        "GROUP BY Nz(L.Referencia,''), Nz(L.Descripcion,''), Nz(A.Stock,0), Nz(A.StockMin,0), Nz(C.StockContractual,0) " +
                        "ORDER BY SUM(Nz(L.Cantidad,0)) DESC, Nz(L.Referencia,'')",
                        AccessDb.P("@e", empresaId)
                    );
                }
            }
            catch { }

            return new DataTable();
        }

        // -------------------------
        // Grado de servicio (proxy por stock vs mínimos)
        // -------------------------
        public static DataTable GradoServicioStock(AccessDb db, int empresaId)
        {
            if (db == null) return new DataTable();
            if (!TableExists(db, "R_Articulos")) return new DataTable();

            try
            {
                if (TableExists(db, "R_ArticulosCfg"))
                {
                    return db.Query(
                        "SELECT A.Codigo, A.Descripcion, Nz(A.Familia,'') AS Familia, Nz(C.Ubicacion,'') AS Ubicacion, " +
                        "Nz(A.Stock,0) AS Stock, Nz(A.StockMin,0) AS StockMin, " +
                        "IIF(Nz(A.StockMin,0)<=0, 100, ROUND((Nz(A.Stock,0)/Nz(A.StockMin,0))*100, 2)) AS GradoServicioPct " +
                        "FROM R_Articulos A LEFT JOIN R_ArticulosCfg C ON A.Id=C.ArticuloId " +
                        "WHERE A.EmpresaId=? " +
                        "ORDER BY IIF(Nz(A.StockMin,0)<=0, 100, (Nz(A.Stock,0)/Nz(A.StockMin,0))*100) ASC, A.Codigo",
                        AccessDb.P("@e", empresaId)
                    );
                }
            }
            catch { }

            try
            {
                return db.Query(
                    "SELECT A.Codigo, A.Descripcion, Nz(A.Familia,'') AS Familia, '' AS Ubicacion, " +
                    "Nz(A.Stock,0) AS Stock, Nz(A.StockMin,0) AS StockMin, " +
                    "IIF(Nz(A.StockMin,0)<=0, 100, ROUND((Nz(A.Stock,0)/Nz(A.StockMin,0))*100, 2)) AS GradoServicioPct " +
                    "FROM R_Articulos A " +
                    "WHERE A.EmpresaId=? " +
                    "ORDER BY IIF(Nz(A.StockMin,0)<=0, 100, (Nz(A.Stock,0)/Nz(A.StockMin,0))*100) ASC, A.Codigo",
                    AccessDb.P("@e", empresaId)
                );
            }
            catch { return new DataTable(); }
        }

        // -------------------------
        // Stock contractual (si se usa R_ArticulosCfg.StockContractual)
        // -------------------------
        public static DataTable StockContractual(AccessDb db, int empresaId)
        {
            if (db == null) return new DataTable();
            if (!TableExists(db, "R_Articulos") || !TableExists(db, "R_ArticulosCfg")) return new DataTable();

            try
            {
                return db.Query(
                    "SELECT A.Codigo, A.Descripcion, Nz(C.StockContractual,0) AS StockContractual, Nz(A.Stock,0) AS Stock, " +
                    "(Nz(A.Stock,0) - Nz(C.StockContractual,0)) AS Diferencia, Nz(C.Ubicacion,'') AS Ubicacion " +
                    "FROM R_Articulos A INNER JOIN R_ArticulosCfg C ON A.Id=C.ArticuloId " +
                    "WHERE A.EmpresaId=? AND Nz(C.StockContractual,0)>0 " +
                    "ORDER BY (Nz(A.Stock,0) - Nz(C.StockContractual,0)) ASC, A.Codigo",
                    AccessDb.P("@e", empresaId)
                );
            }
            catch { return new DataTable(); }
        }

        // -------------------------
        // Gran rotación (Top salidas por cantidad / rango fechas)
        // -------------------------
        public static DataTable GranRotacion(AccessDb db, int empresaId, DateTime desde, DateTime hasta, int top = 50)
        {
            if (db == null) return new DataTable();
            if (!TableExists(db, "R_Movimientos")) return new DataTable();

            if (top < 1) top = 50;
            if (top > 500) top = 500;

            try
            {
                return db.Query(
                    "SELECT TOP " + top + " " +
                    "Nz(Referencia,'') AS Referencia, Nz(Concepto,'') AS Descripcion, " +
                    "SUM(IIF(Nz(Cantidad,0)<0, -Nz(Cantidad,0), 0)) AS Salidas, " +
                    "SUM(IIF(Nz(Cantidad,0)<0, -Nz(Importe,0), 0)) AS ValorSalidas, " +
                    "COUNT(*) AS Movimientos " +
                    "FROM R_Movimientos " +
                    "WHERE EmpresaId=? AND Fecha>=? AND Fecha<=? " +
                    "GROUP BY Nz(Referencia,''), Nz(Concepto,'') " +
                    "ORDER BY SUM(IIF(Nz(Cantidad,0)<0, -Nz(Cantidad,0), 0)) DESC, Nz(Referencia,'')",
                    AccessDb.P("@e", empresaId),
                    AccessDb.P("@d1", desde.Date),
                    AccessDb.P("@d2", hasta.Date.AddDays(1).AddSeconds(-1))
                );
            }
            catch { return new DataTable(); }
        }

    }
}