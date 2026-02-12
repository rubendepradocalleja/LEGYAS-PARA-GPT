using System;
using System.Data;
using LEGYAS.Data;

namespace LEGYAS.Recambios
{
    public sealed class RecambiosDocumentosService
    {
        private readonly AccessDb _db;
        private readonly RecambiosRepository _repo;

        private int CurrentEmpresaId => LEGYAS.AppState.EmpresaId;

        public RecambiosDocumentosService(AccessDb db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            RecambiosBootstrap.Ensure(_db);
            _repo = new RecambiosRepository(_db);
        }

        // -------------------------
        // Entradas
        // -------------------------
        public long CreateEntrada(DateTime fecha, string serie, long numero, string proveedor, string refDoc, string obs)
            => CreateEntrada(CurrentEmpresaId, fecha, serie, numero, proveedor, refDoc, obs);

        public long CreateEntrada(int empresaId, DateTime fecha, string serie, long numero, string proveedor, string refDoc, string obs)
        {
            if (empresaId <= 0) throw new InvalidOperationException("Empresa no seleccionada.");

            _db.ExecuteNonQuery(
                "INSERT INTO R_Entradas (EmpresaId, Fecha, Serie, Numero, Proveedor, Estado, Ref, Observaciones, CreatedAt, UpdatedAt) VALUES (?,?,?,?,?,?,?,?,?,?)",
                AccessDb.P("@e", empresaId),
                AccessDb.P("@p1", fecha.Date),
                AccessDb.P("@p2", (serie ?? "A").Trim()),
                AccessDb.P("@p3", numero),
                AccessDb.P("@p4", (proveedor ?? "").Trim()),
                AccessDb.P("@p5", "BORRADOR"),
                AccessDb.P("@p6", (refDoc ?? "").Trim()),
                AccessDb.P("@p7", (obs ?? "").Trim()),
                AccessDb.P("@p8", DateTime.Now),
                AccessDb.P("@p9", DateTime.Now)
            );

            return Convert.ToInt64(_db.ExecuteScalar("SELECT @@IDENTITY"));
        }

        public DataTable LoadEntrada(long id) => LoadEntrada(CurrentEmpresaId, id);
        public DataTable LoadEntrada(int empresaId, long id)
            => _db.Query("SELECT * FROM R_Entradas WHERE EmpresaId=? AND Id=?", AccessDb.P("@e", empresaId), AccessDb.P("@p1", id));

        public DataTable LoadEntradaLineas(long entradaId)
            => _db.Query("SELECT * FROM R_EntradaLineas WHERE EntradaId=? ORDER BY Orden", AccessDb.P("@p1", entradaId));

        public void SaveEntradaLineas(long entradaId, DataTable dtLineas)
        {
            _db.ExecuteNonQuery("DELETE FROM R_EntradaLineas WHERE EntradaId=?", AccessDb.P("@p1", entradaId));

            long orden = 1;
            foreach (DataRow r in dtLineas.Rows)
            {
                if (r.RowState == DataRowState.Deleted) continue;

                var articuloId = ToLong(r["ArticuloId"]);
                if (articuloId <= 0) continue;

                _db.ExecuteNonQuery(
                    "INSERT INTO R_EntradaLineas (EntradaId, Orden, ArticuloId, Descripcion, Cantidad, CosteUnit, PrecioUnit) VALUES (?,?,?,?,?,?,?)",
                    AccessDb.P("@p1", entradaId),
                    AccessDb.P("@p2", orden++),
                    AccessDb.P("@p3", articuloId),
                    AccessDb.P("@p4", Convert.ToString(r["Descripcion"]) ?? ""),
                    AccessDb.P("@p5", ToDouble(r["Cantidad"])),
                    AccessDb.P("@p6", ToDecimal(r["CosteUnit"])),
                    AccessDb.P("@p7", ToDecimal(r["PrecioUnit"]))
                );
            }
        }

        public void EmitirEntrada(int empresaId, long entradaId)
        {
            if (empresaId <= 0) throw new InvalidOperationException("Empresa no seleccionada.");

            var cab = LoadEntrada(empresaId, entradaId);
            if (cab.Rows.Count == 0) throw new InvalidOperationException("Entrada no encontrada.");

            var estado = Convert.ToString(cab.Rows[0]["Estado"]) ?? "";
            if (estado.Equals("EMITIDA", StringComparison.OrdinalIgnoreCase)) return;

            var lineas = LoadEntradaLineas(entradaId);

            foreach (DataRow r in lineas.Rows)
            {
                var artId = ToLong(r["ArticuloId"]);
                var qty = ToDouble(r["Cantidad"]);
                if (artId <= 0 || qty == 0) continue;

                var coste = ToDecimal(r["CosteUnit"]);
                _repo.AddStockWithPolicy(empresaId, artId, qty, "ENTRADA", "ENTRADA", entradaId, coste, DateTime.Now, LEGYAS.AppState.UsuarioLogin);

                // movimiento diario (compatible con ambos esquemas)
                try
                {
                    _db.ExecuteNonQuery(
                        "INSERT INTO R_Movimientos (EmpresaId, Fecha, Tipo, Origen, OrigenId, DocId, DocSerie, DocNumero, ArticuloId, Referencia, Concepto, Cantidad, PrecioCoste, Importe, Usuario) " +
                        "VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?,?)",
                        AccessDb.P("@m1", empresaId),
                        AccessDb.P("@m2", DateTime.Now),
                        AccessDb.P("@m3", "ENT_COMPRA"),
                        AccessDb.P("@m4", "ENTRADA"),
                        AccessDb.P("@m5", entradaId),
                        AccessDb.P("@m6", entradaId),
                        AccessDb.P("@m7", Convert.ToString(cab.Rows[0]["Serie"]) ?? ""),
                        AccessDb.P("@m8", ToLong(cab.Rows[0]["Numero"])),
                        AccessDb.P("@m9", artId),
                        AccessDb.P("@m10", ""), // Referencia opcional
                        AccessDb.P("@m11", Convert.ToString(r["Descripcion"]) ?? ""),
                        AccessDb.P("@m12", qty),
                        AccessDb.P("@m13", coste),
                        AccessDb.P("@m14", (decimal)qty * coste),
                        AccessDb.P("@m15", LEGYAS.AppState.UsuarioLogin ?? "")
                    );
                }
                catch { }
            }

            _db.ExecuteNonQuery("UPDATE R_Entradas SET Estado='EMITIDA', UpdatedAt=? WHERE EmpresaId=? AND Id=?",
                AccessDb.P("@u1", DateTime.Now),
                AccessDb.P("@e", empresaId),
                AccessDb.P("@id", entradaId));
        }

        // -------------------------
        // Salidas
        // -------------------------
        public long CreateSalida(DateTime fecha, string serie, long numero, string cliente, string motivo, long? albaranId, string refDoc, string obs)
            => CreateSalida(CurrentEmpresaId, fecha, serie, numero, cliente, motivo, albaranId, refDoc, obs);

        public long CreateSalida(int empresaId, DateTime fecha, string serie, long numero, string cliente, string motivo, long? albaranId, string refDoc, string obs)
        {
            if (empresaId <= 0) throw new InvalidOperationException("Empresa no seleccionada.");

            _db.ExecuteNonQuery(
                "INSERT INTO R_Salidas (EmpresaId, Fecha, Serie, Numero, Cliente, Motivo, Estado, AlbaranId, Ref, Observaciones) VALUES (?,?,?,?,?,?,?,?,?,?)",
                AccessDb.P("@e", empresaId),
                AccessDb.P("@p1", fecha.Date),
                AccessDb.P("@p2", (serie ?? "A").Trim()),
                AccessDb.P("@p3", numero),
                AccessDb.P("@p4", (cliente ?? "").Trim()),
                AccessDb.P("@p5", (motivo ?? "").Trim()),
                AccessDb.P("@p6", "BORRADOR"),
                AccessDb.P("@p7", (object)albaranId ?? DBNull.Value),
                AccessDb.P("@p8", (refDoc ?? "").Trim()),
                AccessDb.P("@p9", (obs ?? "").Trim())
            );

            return Convert.ToInt64(_db.ExecuteScalar("SELECT @@IDENTITY"));
        }
        public void UpdateSalida(long salidaId, DateTime fecha, string serie, long numero, string cliente, string motivo, long? albaranId, string refDoc, string obs)
    => UpdateSalida(CurrentEmpresaId, salidaId, fecha, serie, numero, cliente, motivo, albaranId, refDoc, obs);

        public void UpdateSalida(int empresaId, long salidaId, DateTime fecha, string serie, long numero, string cliente, string motivo, long? albaranId, string refDoc, string obs)
        {
            if (empresaId <= 0) throw new InvalidOperationException("Empresa no seleccionada.");
            if (salidaId <= 0) throw new ArgumentOutOfRangeException(nameof(salidaId));

            _db.ExecuteNonQuery(
                "UPDATE R_Salidas SET Fecha=?, Serie=?, Numero=?, Cliente=?, Motivo=?, AlbaranId=?, Ref=?, Observaciones=? WHERE EmpresaId=? AND Id=?",
                AccessDb.P("@p1", fecha.Date),
                AccessDb.P("@p2", (serie ?? "A").Trim()),
                AccessDb.P("@p3", numero),
                AccessDb.P("@p4", (cliente ?? "").Trim()),
                AccessDb.P("@p5", (motivo ?? "").Trim()),
                AccessDb.P("@p6", (object)albaranId ?? DBNull.Value),
                AccessDb.P("@p7", (refDoc ?? "").Trim()),
                AccessDb.P("@p8", (obs ?? "").Trim()),
                AccessDb.P("@e", empresaId),
                AccessDb.P("@id", salidaId)
            );
        }

        public DataTable BuildSalidaLineasTable()
        {
            var dt = new DataTable();
            dt.Columns.Add("Id", typeof(long));
            dt.Columns.Add("SalidaId", typeof(long));
            dt.Columns.Add("Orden", typeof(long));
            dt.Columns.Add("ArticuloId", typeof(long));
            dt.Columns.Add("Descripcion", typeof(string));
            dt.Columns.Add("Cantidad", typeof(double));
            dt.Columns.Add("CosteUnit", typeof(decimal));
            dt.Columns.Add("PrecioUnit", typeof(decimal));
            return dt;
        }

        public DataTable LoadSalida(long id) => LoadSalida(CurrentEmpresaId, id);
        public DataTable LoadSalida(int empresaId, long id)
            => _db.Query("SELECT * FROM R_Salidas WHERE EmpresaId=? AND Id=?", AccessDb.P("@e", empresaId), AccessDb.P("@p1", id));

        public DataTable LoadSalidaLineas(long salidaId)
            => _db.Query("SELECT * FROM R_SalidaLineas WHERE SalidaId=? ORDER BY Orden", AccessDb.P("@p1", salidaId));

        public void SaveSalidaLineas(long salidaId, DataTable dtLineas)
        {
            _db.ExecuteNonQuery("DELETE FROM R_SalidaLineas WHERE SalidaId=?", AccessDb.P("@p1", salidaId));

            long orden = 1;
            foreach (DataRow r in dtLineas.Rows)
            {
                if (r.RowState == DataRowState.Deleted) continue;

                var articuloId = ToLong(r["ArticuloId"]);
                if (articuloId <= 0) continue;

                _db.ExecuteNonQuery(
                    "INSERT INTO R_SalidaLineas (SalidaId, Orden, ArticuloId, Descripcion, Cantidad, CosteUnit, PrecioUnit) VALUES (?,?,?,?,?,?,?)",
                    AccessDb.P("@p1", salidaId),
                    AccessDb.P("@p2", orden++),
                    AccessDb.P("@p3", articuloId),
                    AccessDb.P("@p4", Convert.ToString(r["Descripcion"]) ?? ""),
                    AccessDb.P("@p5", ToDouble(r["Cantidad"])),
                    AccessDb.P("@p6", ToDecimal(r["CosteUnit"])),
                    AccessDb.P("@p7", ToDecimal(r["PrecioUnit"]))
                );
            }
        }

        public void EmitirSalida(int empresaId, long salidaId)
        {
            if (empresaId <= 0) throw new InvalidOperationException("Empresa no seleccionada.");

            var cab = LoadSalida(empresaId, salidaId);
            if (cab.Rows.Count == 0) throw new InvalidOperationException("Salida no encontrada.");

            var estado = Convert.ToString(cab.Rows[0]["Estado"]) ?? "";
            if (estado.Equals("EMITIDA", StringComparison.OrdinalIgnoreCase)) return;

            var motivo = (Convert.ToString(cab.Rows[0]["Motivo"]) ?? "").Trim();
            var tipoMov = MapMotivoToTipoMov(motivo);

            var lineas = LoadSalidaLineas(salidaId);

            foreach (DataRow r in lineas.Rows)
            {
                var artId = ToLong(r["ArticuloId"]);
                var qty = ToDouble(r["Cantidad"]);
                if (artId <= 0 || qty == 0) continue;

                var coste = ToDecimal(r["CosteUnit"]);
                _repo.AddStockWithPolicy(empresaId, artId, -qty, "SALIDA", "SALIDA", salidaId, coste, DateTime.Now, LEGYAS.AppState.UsuarioLogin);

                try
                {
                    _db.ExecuteNonQuery(
                        "INSERT INTO R_Movimientos (EmpresaId, Fecha, Tipo, Origen, OrigenId, DocId, DocSerie, DocNumero, ArticuloId, Referencia, Concepto, Cantidad, PrecioCoste, Importe, Usuario) " +
                        "VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?,?)",
                        AccessDb.P("@m1", empresaId),
                        AccessDb.P("@m2", DateTime.Now),
                        AccessDb.P("@m3", tipoMov),
                        AccessDb.P("@m4", "SALIDA"),
                        AccessDb.P("@m5", salidaId),
                        AccessDb.P("@m6", salidaId),
                        AccessDb.P("@m7", Convert.ToString(cab.Rows[0]["Serie"]) ?? ""),
                        AccessDb.P("@m8", ToLong(cab.Rows[0]["Numero"])),
                        AccessDb.P("@m9", artId),
                        AccessDb.P("@m10", ""),
                        AccessDb.P("@m11", Convert.ToString(r["Descripcion"]) ?? ""),
                        AccessDb.P("@m12", -qty),
                        AccessDb.P("@m13", coste),
                        AccessDb.P("@m14", (decimal)(-qty) * coste),
                        AccessDb.P("@m15", LEGYAS.AppState.UsuarioLogin ?? "")
                    );
                }
                catch { }
            }

            _db.ExecuteNonQuery("UPDATE R_Salidas SET Estado='EMITIDA' WHERE EmpresaId=? AND Id=?",
                AccessDb.P("@e", empresaId),
                AccessDb.P("@p1", salidaId)
            );
        }

        // helper dentro de la clase (añádelo si no existe)
        private static string MapMotivoToTipoMov(string motivo)
        {
            motivo = (motivo ?? "").Trim().ToUpperInvariant();

            if (motivo == "MOSTRADOR" || motivo == "VENTA" || motivo == "VENTA MOSTRADOR")
                return "SAL_MOSTRADOR";
            if (motivo == "INTERNA" || motivo == "SALIDA INTERNA")
                return "SAL_INTERNA";
            if (motivo == "INTERCENTRO" || motivo == "TRASPASO" || motivo == "TRANSFER")
                return "SAL_INTERCENTRO";
            if (motivo == "TALLER")
                return "SAL_TALLER";

            return "SALIDA";
        }


        // -------------------------
        // Inventarios
        // -------------------------
        public long CreateInventario(DateTime fecha, string motivo, string refDoc, string obs)
            => CreateInventario(CurrentEmpresaId, fecha, motivo, refDoc, obs);

        public long CreateInventario(int empresaId, DateTime fecha, string motivo, string refDoc, string obs)
        {
            if (empresaId <= 0) throw new InvalidOperationException("Empresa no seleccionada.");

            _db.ExecuteNonQuery(
                "INSERT INTO R_Inventarios (EmpresaId, Fecha, Motivo, Estado, Ref, Observaciones, CreatedAt, UpdatedAt) VALUES (?,?,?,?,?,?,?,?)",
                AccessDb.P("@e", empresaId),
                AccessDb.P("@p1", fecha.Date),
                AccessDb.P("@p2", (motivo ?? "").Trim()),
                AccessDb.P("@p3", "BORRADOR"),
                AccessDb.P("@p4", (refDoc ?? "").Trim()),
                AccessDb.P("@p5", (obs ?? "").Trim()),
                AccessDb.P("@p6", DateTime.Now),
                AccessDb.P("@p7", DateTime.Now)
            );

            return Convert.ToInt64(_db.ExecuteScalar("SELECT @@IDENTITY"));
        }

        public DataTable LoadInventario(long id) => LoadInventario(CurrentEmpresaId, id);
        public DataTable LoadInventario(int empresaId, long id)
            => _db.Query("SELECT * FROM R_Inventarios WHERE EmpresaId=? AND Id=?", AccessDb.P("@e", empresaId), AccessDb.P("@p1", id));

        public DataTable LoadInventarioLineas(long invId)
            => _db.Query("SELECT * FROM R_InventarioLineas WHERE InventarioId=? ORDER BY Orden", AccessDb.P("@p1", invId));

        public void SaveInventarioLineas(long invId, DataTable dtLineas, int empresaId)
        {
            _db.ExecuteNonQuery("DELETE FROM R_InventarioLineas WHERE InventarioId=?", AccessDb.P("@p1", invId));

            long orden = 1;
            foreach (DataRow r in dtLineas.Rows)
            {
                if (r.RowState == DataRowState.Deleted) continue;

                var articuloId = ToLong(r["ArticuloId"]);
                if (articuloId <= 0) continue;

                var conteo = ToDouble(r["CantidadConteo"]);
                var coste = ToDecimal(r["CosteUnit"]);

                var sistema = _repo.GetStock(articuloId);
                var diff = conteo - sistema;

                _db.ExecuteNonQuery(
                    "INSERT INTO R_InventarioLineas (InventarioId, Orden, ArticuloId, Descripcion, CantidadSistema, CantidadConteo, Diferencia, CosteUnit) VALUES (?,?,?,?,?,?,?,?)",
                    AccessDb.P("@p1", invId),
                    AccessDb.P("@p2", orden++),
                    AccessDb.P("@p3", articuloId),
                    AccessDb.P("@p4", Convert.ToString(r["Descripcion"]) ?? ""),
                    AccessDb.P("@p5", sistema),
                    AccessDb.P("@p6", conteo),
                    AccessDb.P("@p7", diff),
                    AccessDb.P("@p8", coste));
            }
        }

        public void AplicarInventario(int empresaId, long invId)
        {
            var cab = LoadInventario(empresaId, invId);
            if (cab.Rows.Count == 0) throw new InvalidOperationException("Inventario no encontrado.");

            var estado = Convert.ToString(cab.Rows[0]["Estado"]) ?? "";
            if (estado.Equals("APLICADO", StringComparison.OrdinalIgnoreCase)) return;

            var lin = LoadInventarioLineas(invId);
            foreach (DataRow r in lin.Rows)
            {
                var artId = ToLong(r["ArticuloId"]);
                if (artId <= 0) continue;

                var sistema = ToDouble(r["CantidadSistema"]);
                var conteo = ToDouble(r["CantidadConteo"]);
                var diff = conteo - sistema;
                if (diff == 0) continue;

                var coste = ToDecimal(r["CosteUnit"]);
                _repo.AddStockWithPolicy(empresaId, artId, diff, "INVENTARIO", "INVENTARIO", invId, coste, DateTime.Now, LEGYAS.AppState.UsuarioLogin);

                try
                {
                    _db.ExecuteNonQuery(
                        "INSERT INTO R_Movimientos (EmpresaId, Fecha, Tipo, Origen, OrigenId, DocId, ArticuloId, Concepto, Cantidad, PrecioCoste, Importe, Usuario, Observaciones) VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?)",
                        AccessDb.P("@m1", empresaId),
                        AccessDb.P("@m2", DateTime.Now),
                        AccessDb.P("@m3", "INV"),
                        AccessDb.P("@m4", "INVENTARIO"),
                        AccessDb.P("@m5", invId),
                        AccessDb.P("@m6", invId),
                        AccessDb.P("@m7", artId),
                        AccessDb.P("@m8", Convert.ToString(r["Descripcion"]) ?? ""),
                        AccessDb.P("@m9", diff),
                        AccessDb.P("@m10", coste),
                        AccessDb.P("@m11", (decimal)diff * coste),
                        AccessDb.P("@m12", LEGYAS.AppState.UsuarioLogin ?? ""),
                        AccessDb.P("@m13", "Regularización inventario")
                    );
                }
                catch { }
            }

            _db.ExecuteNonQuery("UPDATE R_Inventarios SET Estado='APLICADO', UpdatedAt=? WHERE EmpresaId=? AND Id=?",
                AccessDb.P("@u", DateTime.Now),
                AccessDb.P("@e", empresaId),
                AccessDb.P("@id", invId));
        }

        public DataTable ListInventarios(int empresaId, DateTime desde, DateTime hasta)
        {
            return _db.Query(
                "SELECT Id, Fecha, Motivo, Estado, Ref FROM R_Inventarios WHERE EmpresaId=? AND Fecha>=? AND Fecha<=? ORDER BY Fecha DESC, Id DESC",
                AccessDb.P("@e", empresaId),
                AccessDb.P("@d1", desde.Date),
                AccessDb.P("@d2", hasta.Date)
            );
        }

        public DataTable LoadInventarioLineasView(long invId)
        {
            // vista con info de artículos (sin R_Stock)
            return _db.Query(
                "SELECT L.InventarioId, L.Orden, L.ArticuloId, A.Codigo, A.Descripcion, Nz(C.Ubicacion,'') AS Ubicacion, " +
                "L.CantidadSistema, L.CantidadConteo, L.Diferencia, Nz(A.PrecioCoste,0) AS CosteUnit " +
                "FROM (R_InventarioLineas L INNER JOIN R_Articulos A ON L.ArticuloId=A.Id) " +
                "LEFT JOIN R_ArticulosCfg C ON C.ArticuloId=A.Id " +
                "WHERE L.InventarioId=? ORDER BY L.Orden",
                AccessDb.P("@p1", invId)
            );
        }

        public void DeleteInventario(long invId)
        {
            _db.ExecuteNonQuery("DELETE FROM R_InventarioLineas WHERE InventarioId=?", AccessDb.P("@p1", invId));
            _db.ExecuteNonQuery("DELETE FROM R_Inventarios WHERE Id=?", AccessDb.P("@p1", invId));
        }

        // -------------------------
        // Artículos para inventario (sin R_Stock)
        // -------------------------
        public DataTable GetArticulosInventarioGeneral(bool soloConStock, string familiaFiltro, string ubicacionFiltro, bool ordenarPorUbicacion)
        {
            var emp = CurrentEmpresaId;
            var where = "WHERE A.EmpresaId=? ";
            if (soloConStock) where += "AND Nz(A.Stock,0)<>0 ";
            if (!string.IsNullOrWhiteSpace(familiaFiltro)) where += "AND Nz(A.Familia,'') LIKE ? ";
            if (!string.IsNullOrWhiteSpace(ubicacionFiltro)) where += "AND Nz(C.Ubicacion,'') LIKE ? ";

            var order = ordenarPorUbicacion
                ? "ORDER BY Nz(C.Ubicacion,''), A.Codigo"
                : "ORDER BY A.Codigo";

            var sql =
                "SELECT A.Id AS ArticuloId, A.Codigo, A.Descripcion, " +
                "Nz(A.Stock,0) AS Stock, Nz(A.PrecioCoste,0) AS CosteUnit, Nz(C.Ubicacion,'') AS Ubicacion " +
                "FROM R_Articulos AS A " +
                "LEFT JOIN R_ArticulosCfg AS C ON A.Id=C.ArticuloId " +
                where + order;

            var ps = new System.Collections.Generic.List<System.Data.OleDb.OleDbParameter>();
            ps.Add(AccessDb.P("@e", emp));
            if (!string.IsNullOrWhiteSpace(familiaFiltro))
                ps.Add(AccessDb.P("@pF", "%" + familiaFiltro.Trim() + "%"));
            if (!string.IsNullOrWhiteSpace(ubicacionFiltro))
                ps.Add(AccessDb.P("@pU", "%" + ubicacionFiltro.Trim() + "%"));

            return _db.Query(sql, ps.ToArray());
        }
        public DataTable GetArticulosInventarioRotativo(
    int mesesSinContar,
    int maxArticulos,
    bool soloConStock,
    string familiaFiltro,
    string ubicacionFiltro,
    bool ordenarPorUbicacion)
        {
            var emp = CurrentEmpresaId;
            if (emp <= 0) throw new InvalidOperationException("Empresa no seleccionada.");

            if (mesesSinContar < 0) mesesSinContar = 0;
            if (maxArticulos <= 0) maxArticulos = 200;
            if (maxArticulos > 5000) maxArticulos = 5000;

            var cutoff = DateTime.Today.AddMonths(-mesesSinContar).Date;

            // Si aún no existen inventarios/lineas (BD nueva), fallback limpio
            try
            {
                _db.ExecuteScalar("SELECT TOP 1 Id FROM R_Inventarios");
                _db.ExecuteScalar("SELECT TOP 1 Id FROM R_InventarioLineas");
            }
            catch
            {
                var dtAll = GetArticulosInventarioGeneral(soloConStock, familiaFiltro, ubicacionFiltro, ordenarPorUbicacion);
                if (dtAll.Rows.Count <= maxArticulos) return dtAll;

                var dt = dtAll.Clone();
                for (int i = 0; i < dtAll.Rows.Count && i < maxArticulos; i++)
                    dt.ImportRow(dtAll.Rows[i]);
                return dt;
            }

            var where = "WHERE A.EmpresaId=? AND (LC.LastFecha IS NULL OR LC.LastFecha<=?) ";
            if (soloConStock) where += "AND Nz(A.Stock,0)<>0 ";
            if (!string.IsNullOrWhiteSpace(familiaFiltro)) where += "AND Nz(A.Familia,'') LIKE ? ";
            if (!string.IsNullOrWhiteSpace(ubicacionFiltro)) where += "AND Nz(C.Ubicacion,'') LIKE ? ";

            var order = ordenarPorUbicacion
                ? "ORDER BY Nz(LC.LastFecha, #1900-01-01#) ASC, Nz(C.Ubicacion,''), A.Codigo"
                : "ORDER BY Nz(LC.LastFecha, #1900-01-01#) ASC, A.Codigo";

            var sql =
                $"SELECT TOP {maxArticulos} " +
                "A.Id AS ArticuloId, A.Codigo, A.Descripcion, " +
                "Nz(A.Stock,0) AS Stock, Nz(A.PrecioCoste,0) AS CosteUnit, Nz(C.Ubicacion,'') AS Ubicacion " +
                "FROM (R_Articulos AS A " +
                "LEFT JOIN R_ArticulosCfg AS C ON A.Id=C.ArticuloId) " +
                "LEFT JOIN (" +
                "   SELECT L.ArticuloId, MAX(I.Fecha) AS LastFecha " +
                "   FROM R_InventarioLineas L INNER JOIN R_Inventarios I ON L.InventarioId=I.Id " +
                "   WHERE I.EmpresaId=? " +
                "   GROUP BY L.ArticuloId" +
                ") AS LC ON LC.ArticuloId=A.Id " +
                where + order;

            var ps = new System.Collections.Generic.List<System.Data.OleDb.OleDbParameter>();
            ps.Add(AccessDb.P("@e1", emp));      // subquery I.EmpresaId
            ps.Add(AccessDb.P("@e2", emp));      // where A.EmpresaId
            ps.Add(AccessDb.P("@cut", cutoff));  // cutoff

            if (!string.IsNullOrWhiteSpace(familiaFiltro))
                ps.Add(AccessDb.P("@pF", "%" + familiaFiltro.Trim() + "%"));
            if (!string.IsNullOrWhiteSpace(ubicacionFiltro))
                ps.Add(AccessDb.P("@pU", "%" + ubicacionFiltro.Trim() + "%"));

            return _db.Query(sql, ps.ToArray());
        }


        public DataTable GetArticulosInventarioRotativo(string desdeRef, string hastaRef, bool ordenarPorUbicacion)
        {
            var emp = CurrentEmpresaId;
            var where = "WHERE A.EmpresaId=? ";
            if (!string.IsNullOrWhiteSpace(desdeRef)) where += "AND A.Codigo>=? ";
            if (!string.IsNullOrWhiteSpace(hastaRef)) where += "AND A.Codigo<=? ";

            var order = ordenarPorUbicacion
                ? "ORDER BY Nz(C.Ubicacion,''), A.Codigo"
                : "ORDER BY A.Codigo";

            var sql =
                "SELECT A.Id AS ArticuloId, A.Codigo, A.Descripcion, " +
                "Nz(A.Stock,0) AS Stock, Nz(A.PrecioCoste,0) AS CosteUnit, Nz(C.Ubicacion,'') AS Ubicacion " +
                "FROM R_Articulos AS A " +
                "LEFT JOIN R_ArticulosCfg AS C ON A.Id=C.ArticuloId " +
                where + order;

            var ps = new System.Collections.Generic.List<System.Data.OleDb.OleDbParameter>();
            ps.Add(AccessDb.P("@e", emp));
            if (!string.IsNullOrWhiteSpace(desdeRef))
                ps.Add(AccessDb.P("@d", desdeRef.Trim()));
            if (!string.IsNullOrWhiteSpace(hastaRef))
                ps.Add(AccessDb.P("@h", hastaRef.Trim()));

            return _db.Query(sql, ps.ToArray());
        }

        public void SeedInventarioLineasFromArticulos(long invId, DataTable articulos, bool conteoIgualSistema)
        {
            var dt = new DataTable();
            dt.Columns.Add("ArticuloId", typeof(long));
            dt.Columns.Add("Descripcion", typeof(string));
            dt.Columns.Add("CantidadConteo", typeof(double));
            dt.Columns.Add("CosteUnit", typeof(decimal));

            if (articulos != null)
            {
                foreach (DataRow r in articulos.Rows)
                {
                    var artId = ToLong(r["ArticuloId"]);
                    if (artId <= 0) continue;

                    var desc = Convert.ToString(r["Descripcion"]) ?? "";
                    var stock = 0.0;
                    try { stock = Convert.ToDouble(r["Stock"]); } catch { stock = 0.0; }

                    var coste = 0m;
                    try { coste = Convert.ToDecimal(r["CosteUnit"]); } catch { coste = 0m; }

                    dt.Rows.Add(
                        artId,
                        desc,
                        conteoIgualSistema ? stock : 0.0,
                        coste
                    );
                }
            }

            SaveInventarioLineas(invId, dt, empresaId: CurrentEmpresaId);
        }

        private static long ToLong(object o)
        {
            if (o == null || o == DBNull.Value) return 0;
            long n; long.TryParse(Convert.ToString(o), out n); return n;
        }

        private static double ToDouble(object o)
        {
            if (o == null || o == DBNull.Value) return 0.0;
            double n; double.TryParse(Convert.ToString(o), out n); return n;
        }

        private static decimal ToDecimal(object o)
        {
            if (o == null || o == DBNull.Value) return 0m;
            decimal n; decimal.TryParse(Convert.ToString(o), out n); return n;
        }
    }
}