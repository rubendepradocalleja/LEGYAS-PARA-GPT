// Archivo: Recambios/RecambiosRepository.cs
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using LEGYAS.Config;
using LEGYAS.Data;

namespace LEGYAS.Recambios
{
    /// <summary>
    /// Repositorio único de almacén (R_*), pero mantiene API legacy
    /// para no romper forms/servicios existentes (UpsertArticulo, ListArticulos, GetStock, AddStock...).
    /// </summary>
    public sealed class RecambiosRepository
    {
        private readonly AccessDb _db;

        public RecambiosRepository(AccessDb db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            RecambiosBootstrap.Ensure(_db);
        }

        // ============================================================
        //  API LEGACY (lo que tu solución ya usa)
        // ============================================================

        public DataTable ListArticulos(int empresaId, string filtro = "")
        {
            filtro = (filtro ?? "").Trim();
            var like = "*" + filtro + "*";

            if (filtro.Length == 0)
            {
                return _db.Query(
                    "SELECT Id, Codigo, Descripcion, Nz(Stock,0) AS Stock, Nz(PrecioCoste,0) AS PrecioCoste, Nz(PrecioVenta,0) AS PrecioVenta, " +
                    "Nz(StockMin,0) AS StockMin, Nz(StockMax,0) AS StockMax, Nz(ProveedorId,0) AS ProveedorId, Nz(Activo,TRUE) AS Activo " +
                    "FROM R_Articulos WHERE EmpresaId=? ORDER BY Codigo",
                    AccessDb.P("@p1", empresaId)
                );
            }

            return _db.Query(
                "SELECT Id, Codigo, Descripcion, Nz(Stock,0) AS Stock, Nz(PrecioCoste,0) AS PrecioCoste, Nz(PrecioVenta,0) AS PrecioVenta, " +
                "Nz(StockMin,0) AS StockMin, Nz(StockMax,0) AS StockMax, Nz(ProveedorId,0) AS ProveedorId, Nz(Activo,TRUE) AS Activo " +
                "FROM R_Articulos " +
                "WHERE EmpresaId=? AND (Codigo LIKE ? OR Descripcion LIKE ?) " +
                "ORDER BY Codigo",
                AccessDb.P("@p1", empresaId),
                AccessDb.P("@p2", like),
                AccessDb.P("@p3", like)
            );
        }

        public double GetStock(int empresaId, long articuloId)
        {
            var dt = _db.Query(
                "SELECT Nz(Stock,0) AS Stock FROM R_Articulos WHERE EmpresaId=? AND Id=?",
                AccessDb.P("@p1", empresaId),
                AccessDb.P("@p2", articuloId)
            );
            if (dt.Rows.Count == 0) return 0d;
            return ToDouble(dt.Rows[0]["Stock"]);
        }

        // (Por si algún sitio lo usa sin empresa)
        public double GetStock(long articuloId)
        {
            var dt = _db.Query("SELECT Nz(Stock,0) AS Stock FROM R_Articulos WHERE Id=?", AccessDb.P("@p1", articuloId));
            if (dt.Rows.Count == 0) return 0d;
            return ToDouble(dt.Rows[0]["Stock"]);
        }

        // Alias legacy
        public void AddStock(int empresaId, long articuloId, double cantidad, string tipo, string origen, long docId, decimal precio, DateTime fecha, string usuario)
        {
            AddStockWithPolicy(empresaId, articuloId, cantidad, tipo, origen, docId, precio, fecha, usuario);
        }

        // Overload legacy: sin fecha/usuario
        public void AddStock(int empresaId, long articuloId, double cantidad, string tipo, string origen, long docId, decimal precio)
        {
            var user = (LEGYAS.AppState.UsuarioLogin ?? "").Trim();
            if (user.Length == 0) user = LEGYAS.AppState.UsuarioNombre ?? "";
            AddStockWithPolicy(empresaId, articuloId, cantidad, tipo, origen, docId, precio, DateTime.Now, user);
        }

        // ============================================================
        //  AddStockWithPolicy (OVERLOADS para casar con llamadas existentes)
        // ============================================================

        // Firma típica que te está fallando (por orden: ..., docId, precio, fecha, usuario)
        public void AddStockWithPolicy(int empresaId, long articuloId, double cantidad, string tipo, string origen, long docId, decimal precio, DateTime fecha, string usuario)
        {
            ApplyDelta(empresaId, articuloId, (decimal)cantidad, tipo, origen, docId, null, 0, precio, fecha, usuario);
        }

        // Variante (si algún sitio no pasa precio)
        public void AddStockWithPolicy(int empresaId, long articuloId, double cantidad, string tipo, string origen, long docId, DateTime fecha, string usuario)
        {
            ApplyDelta(empresaId, articuloId, (decimal)cantidad, tipo, origen, docId, null, 0, 0m, fecha, usuario);
        }

        // Variante moderna (delta directo + fecha en 6)
        public void AddStockWithPolicy(int empresaId, long articuloId, decimal deltaCantidad, string tipo, string origen, DateTime fecha, string usuario, string docSerie = null, long docNumero = 0, long docId = 0, decimal precio = 0m)
        {
            ApplyDelta(empresaId, articuloId, deltaCantidad, tipo, origen, docId, docSerie, docNumero, precio, fecha, usuario);
        }

        // ============================================================
        //  UpsertArticulo (OVERLOADS compatibles)
        // ============================================================
        // Overload: falta stockMax (compatibilidad)
        public long UpsertArticulo(
            int empresaId,
            long id,
            string codigo,
            string descripcion,
            double stock,
            double precioCoste,
            double precioVenta,
            double stockMin,
            long proveedorId,
            bool activo)
        {
            return UpsertArticulo(
                empresaId, id, codigo, descripcion,
                stock, precioCoste, precioVenta,
                stockMin, 0d, proveedorId, activo
            );
        }

        // Overload: falta stockMin y stockMax (por si aparece en otro sitio)
        public long UpsertArticulo(
            int empresaId,
            long id,
            string codigo,
            string descripcion,
            double stock,
            double precioCoste,
            double precioVenta,
            long proveedorId,
            bool activo)
        {
            return UpsertArticulo(
                empresaId, id, codigo, descripcion,
                stock, precioCoste, precioVenta,
                0d, 0d, proveedorId, activo
            );
        }
        // Compatibilidad: AddStock sin fecha (usa DateTime.Now)
        public void AddStock(
            int empresaId,
            long articuloId,
            double cantidad,
            string tipo,
            string origen,
            long docId,
            decimal precio,
            string usuario)
        {
            AddStockWithPolicy(empresaId, articuloId, cantidad, tipo, origen, docId, precio, DateTime.Now, usuario);
        }

        // Compatibilidad: AddStockWithPolicy sin fecha (usa DateTime.Now)
        public void AddStockWithPolicy(
            int empresaId,
            long articuloId,
            double cantidad,
            string tipo,
            string origen,
            long docId,
            decimal precio,
            string usuario)
        {
            AddStockWithPolicy(empresaId, articuloId, cantidad, tipo, origen, docId, precio, DateTime.Now, usuario);
        }


        // ============================================================
        // Compatibilidad VBSIR: llamadas sin EmpresaId (usa empresa activa)
        // Firma: (articuloId, cantidad, tipo, origen, docId, precio, usuario/concepto)
        // ============================================================
        public void AddStock(
            long articuloId,
            double cantidad,
            string tipo,
            string origen,
            long docId,
            decimal precio,
            string usuario)
        {
            var emp = LEGYAS.AppState.EmpresaId;
            if (emp <= 0) throw new InvalidOperationException("Empresa no seleccionada.");
            AddStock(emp, articuloId, cantidad, tipo, origen, docId, precio, usuario);
        }

        public void AddStockWithPolicy(
            long articuloId,
            double cantidad,
            string tipo,
            string origen,
            long docId,
            decimal precio,
            string usuario)
        {
            var emp = LEGYAS.AppState.EmpresaId;
            if (emp <= 0) throw new InvalidOperationException("Empresa no seleccionada.");
            AddStockWithPolicy(emp, articuloId, cantidad, tipo, origen, docId, precio, usuario);
        }

        // Compatibilidad: permite named parameter precioCoste / precioVenta
        public long AddStockByReferencia(
            int empresaId,
            string referencia,
            string descripcion,
            decimal deltaCantidad,
            string tipo,
            string origen,
            DateTime fecha,
            string usuario,
            decimal precioCoste = 0m,
            decimal precioVenta = 0m,
            long docId = 0,
            string docSerie = null,
            long docNumero = 0)
        {
            var artId = GetOrCreateArticuloId(empresaId, referencia, descripcion, precioCoste, precioVenta);
            AddStockWithPolicy(empresaId, artId, deltaCantidad, tipo, origen, fecha, usuario, docSerie, docNumero, docId, precioCoste);
            return artId;
        }
        // Compatibilidad: algunos forms llaman (filtro, empresaId)
        public DataTable ListArticulos(string filtro, int empresaId)
        {
            return ListArticulos(empresaId, filtro);
        }

        // Overload comodidad: usa empresa activa
        public DataTable ListArticulos(string filtro = "")
        {
            var emp = LEGYAS.AppState.EmpresaId;
            if (emp <= 0) throw new InvalidOperationException("Empresa no seleccionada.");
            return ListArticulos(emp, filtro);
        }

        
        // Overload legacy (usado por editor/import): no exige empresaId y permite Marca/Familia/Iva + precios opcionales
        public long UpsertArticulo(string codigo, string descripcion, string marca, string familia, long? ivaId, decimal? precioCoste, decimal? precioVenta, bool activo)
        {
            var emp = LEGYAS.AppState.EmpresaId;
            if (emp <= 0) throw new InvalidOperationException("Empresa no seleccionada.");

            codigo = (codigo ?? "").Trim();
            descripcion = (descripcion ?? "").Trim();
            marca = (marca ?? "").Trim();
            familia = (familia ?? "").Trim();

            if (codigo.Length == 0) throw new InvalidOperationException("Código/Referencia vacío.");

            long id = 0;
            var ex = _db.Query("SELECT TOP 1 Id FROM R_Articulos WHERE EmpresaId=? AND Codigo=?",
                AccessDb.P("@p1", emp),
                AccessDb.P("@p2", codigo)
            );
            if (ex.Rows.Count > 0) id = ToLong(ex.Rows[0]["Id"]);

            if (id > 0)
            {
                var sets = new List<string>();
                var ps = new List<OleDbParameter>();

                // Siempre actualizamos descripción, marca/familia y activo
                sets.Add("Descripcion=?"); ps.Add(AccessDb.P("@u1", descripcion));
                sets.Add("Marca=?"); ps.Add(AccessDb.P("@u2", marca));
                sets.Add("Familia=?"); ps.Add(AccessDb.P("@u3", familia));

                if (ivaId.HasValue) { sets.Add("IvaId=?"); ps.Add(AccessDb.P("@u4", ivaId.Value)); }
                if (precioCoste.HasValue) { sets.Add("PrecioCoste=?"); ps.Add(AccessDb.P("@u5", precioCoste.Value)); }
                if (precioVenta.HasValue) { sets.Add("PrecioVenta=?"); ps.Add(AccessDb.P("@u6", precioVenta.Value)); }

                sets.Add("Activo=?"); ps.Add(AccessDb.P("@u7", activo));
                sets.Add("UltAct=?"); ps.Add(AccessDb.P("@u8", DateTime.Now));

                var sql = "UPDATE R_Articulos SET " + string.Join(", ", sets) + " WHERE Id=? AND EmpresaId=?";
                ps.Add(AccessDb.P("@u9", id));
                ps.Add(AccessDb.P("@u10", emp));

                _db.Execute(sql, ps.ToArray());
                return id;
            }

            // Insert nuevo
            _db.Execute(
                "INSERT INTO R_Articulos (EmpresaId, Codigo, Descripcion, Marca, Familia, IvaId, PrecioCoste, PrecioVenta, Stock, StockMin, StockMax, ProveedorId, Activo, UltAct) " +
                "VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?)",
                AccessDb.P("@i1", emp),
                AccessDb.P("@i2", codigo),
                AccessDb.P("@i3", descripcion),
                AccessDb.P("@i4", marca),
                AccessDb.P("@i5", familia),
                AccessDb.P("@i6", (object)ivaId ?? DBNull.Value),
                AccessDb.P("@i7", (object)precioCoste ?? DBNull.Value),
                AccessDb.P("@i8", (object)precioVenta ?? DBNull.Value),
                AccessDb.P("@i9", 0d),
                AccessDb.P("@i10", 0d),
                AccessDb.P("@i11", 0d),
                AccessDb.P("@i12", 0L),
                AccessDb.P("@i13", activo),
                AccessDb.P("@i14", DateTime.Now)
            );

            return GetIdentity();
        }

public long UpsertArticulo(int empresaId, string codigo, string descripcion, decimal precioCoste, decimal precioVenta)
            => UpsertArticulo(empresaId, 0, codigo, descripcion, 0d, (double)precioCoste, (double)precioVenta, 0d, 0d, 0, true);

        public long UpsertArticulo(int empresaId, string codigo, string descripcion, double precioCoste, double precioVenta)
            => UpsertArticulo(empresaId, 0, codigo, descripcion, 0d, precioCoste, precioVenta, 0d, 0d, 0, true);

        public long UpsertArticulo(int empresaId, long id, string codigo, string descripcion, decimal precioCoste, decimal precioVenta)
            => UpsertArticulo(empresaId, id, codigo, descripcion, 0d, (double)precioCoste, (double)precioVenta, 0d, 0d, 0, true);

        public long UpsertArticulo(int empresaId, long id, string codigo, string descripcion, double precioCoste, double precioVenta)
            => UpsertArticulo(empresaId, id, codigo, descripcion, 0d, precioCoste, precioVenta, 0d, 0d, 0, true);

        // Overload “completo” típico de editor/import
        public long UpsertArticulo(int empresaId, long id, string codigo, string descripcion, double stock, double precioCoste, double precioVenta, double stockMin, double stockMax, long proveedorId, bool activo)
        {
            codigo = (codigo ?? "").Trim();
            descripcion = (descripcion ?? "").Trim();
            if (codigo.Length == 0) throw new InvalidOperationException("Código/Referencia vacío.");

            // Si no viene Id, busca por EmpresaId+Codigo
            if (id <= 0)
            {
                var ex = _db.Query(
                    "SELECT TOP 1 Id FROM R_Articulos WHERE EmpresaId=? AND Codigo=?",
                    AccessDb.P("@p1", empresaId),
                    AccessDb.P("@p2", codigo)
                );
                if (ex.Rows.Count > 0) id = ToLong(ex.Rows[0]["Id"]);
            }

            if (id > 0)
            {
                _db.Execute(
                    "UPDATE R_Articulos SET Codigo=?, Descripcion=?, PrecioCoste=?, PrecioVenta=?, Stock=?, StockMin=?, StockMax=?, ProveedorId=?, Activo=?, UltAct=? " +
                    "WHERE Id=? AND EmpresaId=?",
                    AccessDb.P("@u1", codigo),
                    AccessDb.P("@u2", descripcion),
                    AccessDb.P("@u3", precioCoste),
                    AccessDb.P("@u4", precioVenta),
                    AccessDb.P("@u5", stock),
                    AccessDb.P("@u6", stockMin),
                    AccessDb.P("@u7", stockMax),
                    AccessDb.P("@u8", proveedorId),
                    AccessDb.P("@u9", activo),
                    AccessDb.P("@u10", DateTime.Now),
                    AccessDb.P("@u11", id),
                    AccessDb.P("@u12", empresaId)
                );
                return id;
            }

            // Insert nuevo
            _db.Execute(
                "INSERT INTO R_Articulos (EmpresaId, Codigo, Descripcion, PrecioCoste, PrecioVenta, Stock, StockMin, StockMax, ProveedorId, Activo, UltAct) " +
                "VALUES (?,?,?,?,?,?,?,?,?,?,?)",
                AccessDb.P("@i1", empresaId),
                AccessDb.P("@i2", codigo),
                AccessDb.P("@i3", descripcion),
                AccessDb.P("@i4", precioCoste),
                AccessDb.P("@i5", precioVenta),
                AccessDb.P("@i6", stock),
                AccessDb.P("@i7", stockMin),
                AccessDb.P("@i8", stockMax),
                AccessDb.P("@i9", proveedorId),
                AccessDb.P("@i10", activo),
                AccessDb.P("@i11", DateTime.Now)
            );

            return GetIdentity();
        }

        // ============================================================
        //  Utilidades para documentos (por referencia)
        // ============================================================

        public long GetOrCreateArticuloId(int empresaId, string referencia, string descripcion, decimal precioCoste = 0m, decimal precioVenta = 0m)
        {
            referencia = (referencia ?? "").Trim();
            if (referencia.Length == 0) throw new InvalidOperationException("Referencia vacía.");

            var dt = _db.Query("SELECT TOP 1 Id FROM R_Articulos WHERE EmpresaId=? AND Codigo=?",
                AccessDb.P("@p1", empresaId),
                AccessDb.P("@p2", referencia));

            if (dt.Rows.Count > 0)
                return ToLong(dt.Rows[0]["Id"]);

            _db.Execute(
                "INSERT INTO R_Articulos (EmpresaId, Codigo, Descripcion, PrecioCoste, PrecioVenta, Stock, Activo, UltAct) VALUES (?,?,?,?,?,?,?,?)",
                AccessDb.P("@i1", empresaId),
                AccessDb.P("@i2", referencia),
                AccessDb.P("@i3", (descripcion ?? "").Trim()),
                AccessDb.P("@i4", (double)precioCoste),
                AccessDb.P("@i5", (double)precioVenta),
                AccessDb.P("@i6", 0d),
                AccessDb.P("@i7", true),
                AccessDb.P("@i8", DateTime.Now));

            return GetIdentity();
        }

        public long AddStockByReferencia(int empresaId, string referencia, string descripcion, decimal deltaCantidad, string tipo, string origen, DateTime fecha, string usuario, decimal precio = 0m, long docId = 0, string docSerie = null, long docNumero = 0)
        {
            var artId = GetOrCreateArticuloId(empresaId, referencia, descripcion, precioCoste: precio, precioVenta: precio);
            AddStockWithPolicy(empresaId, artId, deltaCantidad, tipo, origen, fecha, usuario, docSerie, docNumero, docId, precio);
            return artId;
        }

        // ============================================================
        //  Núcleo único (stock + movimiento)
        // ============================================================

        private void ApplyDelta(int empresaId, long articuloId, decimal deltaCantidad, string tipo, string origen, long docId, string docSerie, long docNumero, decimal precio, DateTime fecha, string usuario)
        {
            if (empresaId <= 0) throw new InvalidOperationException("EmpresaId inválido.");
            if (articuloId <= 0) throw new InvalidOperationException("ArticuloId inválido.");

            // Política de stock negativo
            var ps = new ParametrosService(_db);
            ps.Ensure();
            bool permitirNeg = ps.GetBool(empresaId, "STOCK_PERMITIR_NEGATIVO", false);

            var art = _db.Query(
                "SELECT Id, Codigo, Descripcion, Nz(Stock,0) AS Stock FROM R_Articulos WHERE EmpresaId=? AND Id=?",
                AccessDb.P("@p1", empresaId),
                AccessDb.P("@p2", articuloId)
            );

            if (art.Rows.Count == 0)
                throw new InvalidOperationException("Artículo no encontrado (Id=" + articuloId + ").");

            var codigo = Convert.ToString(art.Rows[0]["Codigo"]) ?? "";
            var desc = Convert.ToString(art.Rows[0]["Descripcion"]) ?? "";
            var stock = ToDec(art.Rows[0]["Stock"]);
            var newStock = stock + deltaCantidad;

            if (!permitirNeg && newStock < 0m)
                throw new InvalidOperationException("Stock negativo no permitido. Artículo " + codigo + " quedaría en " + newStock);

            _db.Execute(
                "UPDATE R_Articulos SET Stock=?, UltAct=? WHERE EmpresaId=? AND Id=?",
                AccessDb.P("@u1", (double)newStock),
                AccessDb.P("@u2", fecha),
                AccessDb.P("@u3", empresaId),
                AccessDb.P("@u4", articuloId)
            );

            var importe = deltaCantidad * precio;

            _db.Execute(
                "INSERT INTO R_Movimientos (EmpresaId, Fecha, Tipo, Origen, DocId, DocSerie, DocNumero, ArticuloId, Referencia, Concepto, Cantidad, Precio, Importe, Usuario) " +
                "VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?)",
                AccessDb.P("@m1", empresaId),
                AccessDb.P("@m2", fecha),
                AccessDb.P("@m3", (tipo ?? "").Trim().ToUpperInvariant()),
                AccessDb.P("@m4", (origen ?? "").Trim().ToUpperInvariant()),
                AccessDb.P("@m5", docId),
                AccessDb.P("@m6", (docSerie ?? "").Trim().ToUpperInvariant()),
                AccessDb.P("@m7", docNumero),
                AccessDb.P("@m8", articuloId),
                AccessDb.P("@m9", codigo),
                AccessDb.P("@m10", desc),
                AccessDb.P("@m11", (double)deltaCantidad),
                AccessDb.P("@m12", (double)precio),
                AccessDb.P("@m13", (double)importe),
                AccessDb.P("@m14", (usuario ?? "").Trim())
            );
        }

        // ============================================================
        // Helpers
        // ============================================================

        private long GetIdentity()
        {
            try
            {
                var o = _db.ExecuteScalar("SELECT @@IDENTITY");
                return ToLong(o);
            }
            catch
            {
                var dt = _db.Query("SELECT @@IDENTITY");
                if (dt.Rows.Count == 0) return 0;
                return ToLong(dt.Rows[0][0]);
            }
        }

        private static long ToLong(object o)
        {
            long v;
            long.TryParse(Convert.ToString(o), out v);
            return v;
        }

        private static double ToDouble(object o)
        {
            double v;
            double.TryParse(Convert.ToString(o), out v);
            return v;
        }

        private static decimal ToDec(object o)
        {
            decimal v;
            decimal.TryParse(Convert.ToString(o), out v);
            return v;
        }
    }
}
