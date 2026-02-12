using LEGYAS.Config;
using LEGYAS.Data;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;

namespace LEGYAS.Facturacion
{
    public sealed class FacturasService
    {
        private readonly AccessDb _db;

        // cache nombres de tablas (por si en tu DB real están como ...Lineas o ...Lineas)
        private string _tblLineas;
        private string _tblAlbaranLineas;
        private string _tblAlbaranes;

        public FacturasService(AccessDb db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            FacturacionBootstrap.Ensure(_db);
        }

        // -------------------------
        // CARGA
        // -------------------------
        public DataTable LoadFactura(long id)
        {
            return _db.Query("SELECT * FROM FAC_Facturas WHERE Id=?", AccessDb.P("@p1", id));
        }

        public DataTable LoadLineas(long facturaId)
        {
            var t = GetLineasTable();
            return _db.Query($"SELECT * FROM {t} WHERE FacturaId=? ORDER BY Orden, Id", AccessDb.P("@p1", facturaId));
        }

        // ✅ NECESARIO (lo usa FacturacionService)
        // -> columnas alineadas con FacturacionService.SaveBorrador()
        public DataTable BuildLineasTable()
        {
            var dt = new DataTable();

            dt.Columns.Add("Id", typeof(long));
            dt.Columns.Add("ArticuloId", typeof(long));
            dt.Columns.Add("Concepto", typeof(string));
            dt.Columns.Add("Cantidad", typeof(decimal));
            dt.Columns.Add("Precio", typeof(decimal));
            dt.Columns.Add("DtoPct", typeof(decimal));
            dt.Columns.Add("IvaPct", typeof(decimal));

            return dt;
        }

        // ✅ COMPAT: usado por FacturacionService
        // - soporta Qty/Cantidad según BD
        // - si no hay Ids -> modo "replace": borra y reinserta para evitar duplicados
        public void SaveLineas(long facturaId, DataTable lineas)
        {
            if (facturaId <= 0) return;
            if (lineas == null) return;

            EnsureMutableOrThrow(facturaId);

            var t = GetLineasTable();
            var cols = GetTableColumns(t);

            string colCantidad = cols.Contains("Cantidad") ? "Cantidad" : (cols.Contains("Qty") ? "Qty" : "Cantidad");
            bool hasDto = cols.Contains("DtoPct");
            bool hasTotalLinea = cols.Contains("TotalLinea");

            bool hasIdCol = lineas.Columns.Contains("Id");
            bool anyId = false;

            if (hasIdCol)
            {
                foreach (DataRow rr in lineas.Rows)
                {
                    if (rr == null || rr.RowState == DataRowState.Deleted) continue;
                    long id = ReadLong(rr, "Id", 0);
                    if (id > 0) { anyId = true; break; }
                }
            }

            // Si no hay ids, consideramos que es una "sustitución completa"
            if (!anyId)
            {
                try
                {
                    _db.ExecuteNonQuery($"DELETE FROM {t} WHERE FacturaId=?", AccessDb.P("@p1", facturaId));
                }
                catch { }

                int orden = 1;
                foreach (DataRow r in lineas.Rows)
                {
                    if (r == null || r.RowState == DataRowState.Deleted) continue;

                    long articuloId = ReadLong(r, "ArticuloId", 0);
                    string concepto = ReadStr(r, "Concepto", "");
                    decimal cantidad = ReadDecPrefer(r, "Cantidad", "Qty", 0m);
                    decimal precio = ReadDec(r, "Precio", 0m);
                    decimal dtoPct = ReadDec(r, "DtoPct", 0m);
                    decimal ivaPct = ReadDec(r, "IvaPct", 0m);

                    var bruto = precio * cantidad;
                    var dto = bruto * (dtoPct / 100m);
                    var neto = bruto - dto;
                    var iva = Math.Round(neto * (ivaPct / 100m), 2);
                    var totalLinea = neto + iva;

                    string sqlCols = $"FacturaId, Orden, ArticuloId, Concepto, {colCantidad}, Precio, IvaPct";
                    string sqlVals = "?,?,?,?,?,?,?";

                    var pars = new List<OleDbParameter>
                    {
                        AccessDb.P("@p1", facturaId),
                        AccessDb.P("@p2", orden++),
                        AccessDb.P("@p3", articuloId),
                        AccessDb.P("@p4", concepto ?? ""),
                        AccessDb.P("@p5", (double)cantidad),
                        AccessDb.P("@p6", precio),
                        AccessDb.P("@p7", (double)ivaPct),
                    };

                    if (hasDto)
                    {
                        sqlCols += ", DtoPct";
                        sqlVals += ",?";
                        pars.Add(AccessDb.P("@p8", (double)dtoPct));
                    }
                    if (hasTotalLinea)
                    {
                        sqlCols += ", TotalLinea";
                        sqlVals += ",?";
                        pars.Add(AccessDb.P("@p9", totalLinea));
                    }

                    _db.ExecuteNonQuery($"INSERT INTO {t} ({sqlCols}) VALUES ({sqlVals})", pars.ToArray());
                }

                RecalcFactura(facturaId);
                return;
            }

            // Modo update/insert por Id
            int autoOrden = 1;

            foreach (DataRow r in lineas.Rows)
            {
                if (r == null || r.RowState == DataRowState.Deleted) continue;

                int orden = ReadInt(r, "Orden", 0);
                if (orden <= 0) orden = autoOrden++;

                long articuloId = ReadLong(r, "ArticuloId", 0);
                string concepto = ReadStr(r, "Concepto", "");
                decimal cantidad = ReadDecPrefer(r, "Cantidad", "Qty", 0m);
                decimal precio = ReadDec(r, "Precio", 0m);
                decimal dtoPct = ReadDec(r, "DtoPct", 0m);
                decimal ivaPct = ReadDec(r, "IvaPct", 0m);

                var bruto = precio * cantidad;
                var dto = bruto * (dtoPct / 100m);
                var neto = bruto - dto;
                var iva = Math.Round(neto * (ivaPct / 100m), 2);
                var totalLinea = neto + iva;

                long id = ReadLong(r, "Id", 0);

                if (id > 0)
                {
                    string sql = $"UPDATE {t} SET Orden=?, ArticuloId=?, Concepto=?, {colCantidad}=?, Precio=?, IvaPct=?";
                    if (hasDto) sql += ", DtoPct=?";
                    if (hasTotalLinea) sql += ", TotalLinea=?";
                    sql += " WHERE Id=?";

                    var p = new List<OleDbParameter>
                    {
                        AccessDb.P("@p1", orden),
                        AccessDb.P("@p2", articuloId),
                        AccessDb.P("@p3", concepto ?? ""),
                        AccessDb.P("@p4", (double)cantidad),
                        AccessDb.P("@p5", precio),
                        AccessDb.P("@p6", (double)ivaPct),
                    };

                    if (hasDto) p.Add(AccessDb.P("@p7", (double)dtoPct));
                    if (hasTotalLinea) p.Add(AccessDb.P("@p8", totalLinea));
                    p.Add(AccessDb.P("@p9", id));

                    _db.ExecuteNonQuery(sql, p.ToArray());
                }
                else
                {
                    string sqlCols = $"FacturaId, Orden, ArticuloId, Concepto, {colCantidad}, Precio, IvaPct";
                    string sqlVals = "?,?,?,?,?,?,?";

                    var pars = new List<OleDbParameter>
                    {
                        AccessDb.P("@p1", facturaId),
                        AccessDb.P("@p2", orden),
                        AccessDb.P("@p3", articuloId),
                        AccessDb.P("@p4", concepto ?? ""),
                        AccessDb.P("@p5", (double)cantidad),
                        AccessDb.P("@p6", precio),
                        AccessDb.P("@p7", (double)ivaPct),
                    };

                    if (hasDto)
                    {
                        sqlCols += ", DtoPct";
                        sqlVals += ",?";
                        pars.Add(AccessDb.P("@p8", (double)dtoPct));
                    }
                    if (hasTotalLinea)
                    {
                        sqlCols += ", TotalLinea";
                        sqlVals += ",?";
                        pars.Add(AccessDb.P("@p9", totalLinea));
                    }

                    _db.ExecuteNonQuery($"INSERT INTO {t} ({sqlCols}) VALUES ({sqlVals})", pars.ToArray());
                }
            }

            RecalcFactura(facturaId);
        }

        // -------------------------
        // EDICIÓN CABECERA
        // -------------------------
        public void UpdateCabecera(long facturaId, DateTime fecha, string serie, string refText, string cliente, string obs)
        {
            EnsureMutableOrThrow(facturaId);

            // Observaciones canonical
            try
            {
                _db.ExecuteNonQuery(
                    "UPDATE FAC_Facturas SET Fecha=?, Serie=?, Ref=?, Cliente=?, Observaciones=? WHERE Id=?",
                    AccessDb.P("@p1", fecha),
                    AccessDb.P("@p2", serie ?? "F"),
                    AccessDb.P("@p3", refText ?? ""),
                    AccessDb.P("@p4", cliente ?? ""),
                    AccessDb.P("@p5", obs ?? ""),
                    AccessDb.P("@p6", facturaId)
                );
            }
            catch
            {
                // fallback ultra-compat
                _db.ExecuteNonQuery(
                    "UPDATE FAC_Facturas SET Fecha=?, Serie=?, Ref=?, Cliente=?, Obs=? WHERE Id=?",
                    AccessDb.P("@p1", fecha),
                    AccessDb.P("@p2", serie ?? "F"),
                    AccessDb.P("@p3", refText ?? ""),
                    AccessDb.P("@p4", cliente ?? ""),
                    AccessDb.P("@p5", obs ?? ""),
                    AccessDb.P("@p6", facturaId)
                );
            }

            // best-effort para BDs que tengan Obs además de Observaciones
            try
            {
                _db.ExecuteNonQuery(
                    "UPDATE FAC_Facturas SET Obs=? WHERE Id=?",
                    AccessDb.P("@p1", obs ?? ""),
                    AccessDb.P("@p2", facturaId)
                );
            }
            catch { }
        }

        // -------------------------
        // CRUD
        // -------------------------
        public long CreateBorrador(int empresaId, DateTime fecha, string serie, string cliente, string obs, long albaranId, string tipo = null, string formaPago = null)
        {
            if (empresaId <= 0) throw new InvalidOperationException("EmpresaId inválida.");

            // Insert cabecera (compatible: Observaciones / Obs)
            try
            {
                _db.ExecuteNonQuery(
                    "INSERT INTO FAC_Facturas (EmpresaId, Fecha, Serie, Numero, Cliente, Estado, Ref, Observaciones, Base, Iva, Total, AlbaranId) " +
                    "VALUES (?,?,?,?,?,?,?,?,?,?,?,?)",
                    AccessDb.P("@p1", empresaId),
                    AccessDb.P("@p2", fecha),
                    AccessDb.P("@p3", serie ?? "F"),
                    AccessDb.P("@p4", 0),                 // numeración la asigna Emitir()
                    AccessDb.P("@p5", cliente ?? ""),
                    AccessDb.P("@p6", "BORRADOR"),
                    AccessDb.P("@p7", ""),
                    AccessDb.P("@p8", obs ?? ""),
                    AccessDb.P("@p9", 0m),
                    AccessDb.P("@p10", 0m),
                    AccessDb.P("@p11", 0m),
                    AccessDb.P("@p12", albaranId)
                );
            }
            catch
            {
                _db.ExecuteNonQuery(
                    "INSERT INTO FAC_Facturas (EmpresaId, Fecha, Serie, Numero, Cliente, Estado, Ref, Obs, Base, Iva, Total, AlbaranId) " +
                    "VALUES (?,?,?,?,?,?,?,?,?,?,?,?)",
                    AccessDb.P("@p1", empresaId),
                    AccessDb.P("@p2", fecha),
                    AccessDb.P("@p3", serie ?? "F"),
                    AccessDb.P("@p4", 0),
                    AccessDb.P("@p5", cliente ?? ""),
                    AccessDb.P("@p6", "BORRADOR"),
                    AccessDb.P("@p7", ""),
                    AccessDb.P("@p8", obs ?? ""),
                    AccessDb.P("@p9", 0m),
                    AccessDb.P("@p10", 0m),
                    AccessDb.P("@p11", 0m),
                    AccessDb.P("@p12", albaranId)
                );
            }

            var id = ToLong(_db.ExecuteScalar("SELECT @@IDENTITY"), 0);

            // Best-effort: Tipo / FormaPago si existen
            if (id > 0)
            {
                try
                {
                    _db.ExecuteNonQuery(
                        "UPDATE FAC_Facturas SET Tipo=?, FormaPago=? WHERE Id=?",
                        AccessDb.P("@t", tipo ?? ""),
                        AccessDb.P("@f", formaPago ?? ""),
                        AccessDb.P("@id", id)
                    );
                }
                catch { }
            }

            return id;
        }



        public void AddLinea(long facturaId, int orden, long articuloId, string concepto, decimal qty, decimal precio, decimal ivaPct)
        {
            EnsureMutableOrThrow(facturaId);

            var t = GetLineasTable();
            var cols = GetTableColumns(t);

            string colCantidad = cols.Contains("Cantidad") ? "Cantidad" : (cols.Contains("Qty") ? "Qty" : "Cantidad");
            bool hasDto = cols.Contains("DtoPct");
            bool hasTotalLinea = cols.Contains("TotalLinea");

            decimal dtoPct = 0m;

            var bruto = precio * qty;
            var dto = bruto * (dtoPct / 100m);
            var neto = bruto - dto;
            var iva = Math.Round(neto * (ivaPct / 100m), 2);
            var totalLinea = neto + iva;

            string sqlCols = $"FacturaId, Orden, ArticuloId, Concepto, {colCantidad}, Precio, IvaPct";
            string sqlVals = "?,?,?,?,?,?,?";

            var pars = new List<OleDbParameter>
            {
                AccessDb.P("@p1", facturaId),
                AccessDb.P("@p2", orden),
                AccessDb.P("@p3", articuloId),
                AccessDb.P("@p4", concepto ?? ""),
                AccessDb.P("@p5", (double)qty),
                AccessDb.P("@p6", precio),
                AccessDb.P("@p7", (double)ivaPct)
            };

            if (hasDto)
            {
                sqlCols += ", DtoPct";
                sqlVals += ",?";
                pars.Add(AccessDb.P("@p8", (double)dtoPct));
            }
            if (hasTotalLinea)
            {
                sqlCols += ", TotalLinea";
                sqlVals += ",?";
                pars.Add(AccessDb.P("@p9", totalLinea));
            }

            _db.ExecuteNonQuery($"INSERT INTO {t} ({sqlCols}) VALUES ({sqlVals})", pars.ToArray());
            RecalcFactura(facturaId);
        }

        public void DeleteLinea(long lineaId, long facturaId)
        {
            EnsureMutableOrThrow(facturaId);

            var t = GetLineasTable();
            _db.ExecuteNonQuery($"DELETE FROM {t} WHERE Id=?", AccessDb.P("@p1", lineaId));
            RecalcFactura(facturaId);
        }

        public void RecalcFactura(long facturaId)
        {
            var t = GetLineasTable();
            var cols = GetTableColumns(t);

            string colCantidad = cols.Contains("Cantidad") ? "Cantidad" : (cols.Contains("Qty") ? "Qty" : "Cantidad");
            bool hasDto = cols.Contains("DtoPct");

            string sql = $"SELECT {colCantidad} AS CANT, Precio, IvaPct" + (hasDto ? ", DtoPct" : "") + $" FROM {t} WHERE FacturaId=?";
            var dt = _db.Query(sql, AccessDb.P("@p1", facturaId));

            decimal baseImp = 0m;
            decimal iva = 0m;

            foreach (DataRow r in dt.Rows)
            {
                var cant = ToDec(r["CANT"], 0m);
                var precio = ToDec(r["Precio"], 0m);
                var ivaPct = ToDec(r["IvaPct"], 0m);
                var dtoPct = hasDto ? ToDec(r["DtoPct"], 0m) : 0m;

                var bruto = precio * cant;
                var dto = bruto * (dtoPct / 100m);
                var neto = bruto - dto;

                baseImp += neto;
                iva += Math.Round(neto * (ivaPct / 100m), 2);
            }

            var total = baseImp + iva;

            _db.ExecuteNonQuery(
                "UPDATE FAC_Facturas SET Base=?, Iva=?, Total=? WHERE Id=?",
                AccessDb.P("@p1", baseImp),
                AccessDb.P("@p2", iva),
                AccessDb.P("@p3", total),
                AccessDb.P("@p4", facturaId)
            );
        }

        // -------------------------
        // EMITIR (circuito final)
        // -------------------------
        public void Emitir(int empresaId, long facturaId)
        {
            var cab = LoadFactura(facturaId);
            if (cab.Rows.Count == 0) throw new InvalidOperationException("Factura no existe.");

            var r0 = cab.Rows[0];
            var estado = GetStr(r0, "Estado", "");
            if (estado == "EMITIDA") return;

            // si está bloqueada/inmutable, no se permite re-emisión
            if (ToBool(r0, "INMUTABLE", false))
                throw new InvalidOperationException("Factura INMUTABLE: no se puede reemitir ni modificar.");

            string serie = GetStr(r0, "Serie", "F");
            long numero = GetLong(r0, "Numero", 0);

            // 1) Numeración
            if (numero <= 0)
            {
                var dt = _db.Query($"SELECT MAX(Numero) AS MaxNum FROM FAC_Facturas WHERE EmpresaId={empresaId} AND Serie='{serie.Replace("'", "''")}'");
                long max = 0;
                if (dt.Rows.Count > 0 && dt.Columns.Contains("MaxNum") && dt.Rows[0]["MaxNum"] != DBNull.Value)
                    max = Convert.ToInt64(dt.Rows[0]["MaxNum"]);
                numero = max + 1;

                _db.ExecuteNonQuery("UPDATE FAC_Facturas SET Numero=? WHERE Id=?",
                    AccessDb.P("@p1", numero),
                    AccessDb.P("@p2", facturaId));
            }

            // 2) Cierre SIF (si está activo por empresa) -> RF/HASH/QR + INMUTABLE
            SifCircuitService.TryAplicarEnEmision(_db, empresaId, facturaId);

            // 3) Estado EMITIDA
            _db.ExecuteNonQuery("UPDATE FAC_Facturas SET Estado=? WHERE Id=?",
                AccessDb.P("@p1", "EMITIDA"),
                AccessDb.P("@p2", facturaId));

            // 🔗 Cierre contable: preasiento (si no existe)
            try
            {
                LEGYAS.Contabilidad.IntegracionContableService.EnsurePreAsientoFactura(_db, empresaId, facturaId);
            }
            catch { }

            // 🔗 Cierre recibos: generar recibos plan desde factura
            try
            {
                var ps = new ParametrosService(_db);
                ps.Ensure();

                var crear = ps.GetBool(empresaId, "RECIBO_CREAR_AUTOMATICO", true);
                if (crear)
                {
                    var emitir = ps.GetBool(empresaId, "RECIBO_EMITIR_AUTOMATICO", false);
                    var rs = new LEGYAS.Recibos.RecibosService(_db);
                    rs.EnsureRecibosPlanDesdeFactura(empresaId, facturaId, emitir);
                }
            }
            catch (Exception ex)
            {
                try
                {
                    var u = !string.IsNullOrWhiteSpace(AppState.UsuarioLogin)
                        ? AppState.UsuarioLogin
                        : (AppState.UsuarioNombre ?? Environment.UserName);
                    LEGYAS.Services.AuditoriaService.Log(empresaId, u ?? "", "FACTURACION", "POST_EMITIR_RECIBOS_PLAN", ex.Message, "FAC_FACTURA", facturaId);
                }
                catch { }
            }
            // 🔗 Cierre fiscal: auto-encolar SII/TBAI
            try
            {
                FiscalAutoEnqueueService.TryEnqueueOnFacturaEmitida(_db, empresaId, facturaId);
            }
            catch (Exception ex)
            {
                try
                {
                    var u = !string.IsNullOrWhiteSpace(AppState.UsuarioLogin)
                        ? AppState.UsuarioLogin
                        : (AppState.UsuarioNombre ?? Environment.UserName);
                    LEGYAS.Services.AuditoriaService.Log(empresaId, u ?? "", "FISCAL", "AUTO_ENQUEUE_EX", ex.Message, "FAC_FACTURA", facturaId);
                }
                catch { }
            }
            // Tras emitir la factura, intentar crear recibo automáticamente (cierre rápido del crédito)
            try
            {
                LEGYAS.Recibos.RecibosCircuitService.TryCrearReciboDesdeFactura(_db, empresaId, facturaId, "");
            }
            catch (Exception ex)
            {
                try
                {
                    var u = !string.IsNullOrWhiteSpace(AppState.UsuarioLogin)
                        ? AppState.UsuarioLogin
                        : (AppState.UsuarioNombre ?? Environment.UserName);
                    LEGYAS.Services.AuditoriaService.Log(empresaId, u ?? "", "RECIBOS", "POST_EMITIR_AUTORECIBO", ex.Message, "FAC_FACTURA", facturaId);
                }
                catch { }
            }
        }
        // -------------------------
        // ANULAR (mantiene factura para trazabilidad; no borra)
        // - Marca Estado=ANULADA
        // - Guarda Fecha/Motivo/Usuario si existen columnas
        // - Anula recibos asociados (pendientes/impagados) (no toca cobrados)
        // - Si TicketBAI está activo, encola ANULACION (no duplica)
        // -------------------------
        public void Anular(int empresaId, long facturaId, string motivo = null, string usuario = null)
        {
            if (empresaId <= 0) throw new InvalidOperationException("Empresa no seleccionada.");
            if (facturaId <= 0) return;

            var cab = LoadFactura(facturaId);
            if (cab.Rows.Count == 0) throw new InvalidOperationException("Factura no existe.");

            var r0 = cab.Rows[0];
            var estado = GetStr(r0, "Estado", "").Trim().ToUpperInvariant();

            if (estado == "ANULADA") return;

            if (estado == "RECTIFICADA")
                throw new InvalidOperationException("Factura RECTIFICADA: la anulación debe hacerse vía abono/rectificativa.");

            var cols = GetTableColumns("FAC_Facturas");
            var now = DateTime.Now;

            try
            {
                if (cols.Contains("FechaAnulacion") || cols.Contains("MotivoAnulacion") || cols.Contains("UsuarioAnulacion"))
                {
                    _db.ExecuteNonQuery(
                        "UPDATE FAC_Facturas SET Estado=?, FechaAnulacion=?, MotivoAnulacion=?, UsuarioAnulacion=? WHERE Id=?",
                        AccessDb.P("@p1", "ANULADA"),
                        AccessDb.P("@p2", cols.Contains("FechaAnulacion") ? (object)now : DBNull.Value),
                        AccessDb.P("@p3", cols.Contains("MotivoAnulacion") ? (object)((motivo ?? "").Trim()) : DBNull.Value),
                        AccessDb.P("@p4", cols.Contains("UsuarioAnulacion") ? (object)((usuario ?? "").Trim()) : DBNull.Value),
                        AccessDb.P("@p5", facturaId)
                    );
                }
                else
                {
                    _db.ExecuteNonQuery(
                        "UPDATE FAC_Facturas SET Estado=? WHERE Id=?",
                        AccessDb.P("@p1", "ANULADA"),
                        AccessDb.P("@p2", facturaId)
                    );
                }
            }
            catch
            {
                _db.ExecuteNonQuery(
                    "UPDATE FAC_Facturas SET Estado=? WHERE Id=?",
                    AccessDb.P("@p1", "ANULADA"),
                    AccessDb.P("@p2", facturaId)
                );
            }

            try
            {
                var rs = new LEGYAS.Recibos.RecibosService(_db);
                rs.AnularRecibosDeFactura(empresaId, facturaId);
            }
            catch { }

            try
            {
                var cfg = new FiscalConfigService().GetOrCreate(empresaId);
                if (cfg != null && cfg.TbaiActivo)
                {
                    TicketBaiService.EnqueueAnulacion(empresaId, facturaId);
                }
            }
            catch { }
        }


        // -------------------------
        // FACTURAR DESDE ALBARÁN
        // -------------------------
        public long CreateFromAlbaran(int empresaId, long albaranId)
        {
            return CreateFromAlbaran(empresaId, albaranId, emitirFactura: false);
        }

        public long CreateFromAlbaran(int empresaId, long albaranId, bool emitirFactura)
        {
            var th = GetAlbaranesTable();

            var albaran = _db.Query($"SELECT * FROM {th} WHERE Id=?", AccessDb.P("@p1", albaranId));
            if (albaran.Rows.Count == 0) throw new InvalidOperationException("Albarán no existe.");

            var a0 = albaran.Rows[0];

            // Evitar doble facturación si la columna existe
            try
            {
                var facIdPrev = GetLong(a0, "FacturaId", 0);
                if (facIdPrev > 0)
                    throw new InvalidOperationException("El albarán ya está facturado (FacturaId=" + facIdPrev + ").");
            }
            catch { /* si no existe columna, no rompemos */ }

            // Cliente: en ALB_Albaranes es ClienteNombre
            var cliente = GetStr(a0, "ClienteNombre", "");
            if (string.IsNullOrWhiteSpace(cliente))
                cliente = GetStr(a0, "Cliente", "");

            var obs = "Factura desde albarán #" + albaranId;

            // Crea borrador factura (serie “F” por defecto)
            var facId = CreateBorrador(empresaId, DateTime.Today, "F", cliente, obs, albaranId, tipo: "RECAMBIOS", formaPago: "CONTADO");

            // Copiar líneas
            try
            {
                var tl = GetAlbaranLineasTable();
                var lin = _db.Query($"SELECT * FROM {tl} WHERE AlbaranId=? ORDER BY Orden, Id", AccessDb.P("@p1", albaranId));

                int orden = 1;
                foreach (DataRow r in lin.Rows)
                {
                    var artId = GetLong(r, "ArticuloId", 0);
                    var concepto = GetStr(r, "Concepto", "");
                    var qty = DecPrefer(r, "Cantidad", "Qty", 0m);
                    var precio = ToDec(r["Precio"], 0m);
                    var ivaPct = GetDec(r, "IvaPct", 0m);

                    AddLinea(facId, orden++, artId, concepto, qty, precio, ivaPct);
                }
            }
            catch { }

            // Marcar albarán como facturado si el circuito lo soporta
            try
            {
                _db.ExecuteNonQuery(
                    $"UPDATE {th} SET FacturaId=?, Facturada=TRUE, FechaFacturacion=? WHERE Id=?",
                    AccessDb.P("@f1", facId),
                    AccessDb.P("@f2", DateTime.Now),
                    AccessDb.P("@f3", albaranId)
                );
            }
            catch
            {
                // Si no existen esas columnas, al menos intentamos FacturaId
                try
                {
                    _db.ExecuteNonQuery(
                        $"UPDATE {th} SET FacturaId=? WHERE Id=?",
                        AccessDb.P("@f1", facId),
                        AccessDb.P("@f2", albaranId)
                    );
                }
                catch { }
            }

            if (emitirFactura)
                Emitir(empresaId, facId);

            return facId;
        }


        // -------------------------
        // RESOLUCIÓN DE TABLAS (robusto)
        // -------------------------
        private string GetLineasTable()
        {
            if (!string.IsNullOrWhiteSpace(_tblLineas)) return _tblLineas;

            if (TrySelectTop1("FAC_FacturaLineas")) { _tblLineas = "FAC_FacturaLineas"; return _tblLineas; }
            if (TrySelectTop1("FAC_FacturasLineas")) { _tblLineas = "FAC_FacturasLineas"; return _tblLineas; }

            _tblLineas = "FAC_FacturaLineas";
            return _tblLineas;
        }

        private string GetAlbaranLineasTable()
        {
            if (!string.IsNullOrWhiteSpace(_tblAlbaranLineas)) return _tblAlbaranLineas;

            // Circuito real de LEGYAS
            if (TrySelectTop1("ALB_AlbaranLineas")) { _tblAlbaranLineas = "ALB_AlbaranLineas"; return _tblAlbaranLineas; }
            if (TrySelectTop1("ALB_AlbaranesLineas")) { _tblAlbaranLineas = "ALB_AlbaranesLineas"; return _tblAlbaranLineas; }

            // Compatibilidades antiguas
            if (TrySelectTop1("FAC_AlbaranLineas")) { _tblAlbaranLineas = "FAC_AlbaranLineas"; return _tblAlbaranLineas; }
            if (TrySelectTop1("FAC_AlbaranesLineas")) { _tblAlbaranLineas = "FAC_AlbaranesLineas"; return _tblAlbaranLineas; }

            if (TrySelectTop1("RC_AlbaranLineas")) { _tblAlbaranLineas = "RC_AlbaranLineas"; return _tblAlbaranLineas; }
            if (TrySelectTop1("RC_AlbaranesLineas")) { _tblAlbaranLineas = "RC_AlbaranesLineas"; return _tblAlbaranLineas; }

            _tblAlbaranLineas = "ALB_AlbaranLineas";
            return _tblAlbaranLineas;
        }


        private bool TrySelectTop1(string table)
        {
            try
            {
                _db.ExecuteScalar("SELECT TOP 1 * FROM " + table);
                return true;
            }
            catch { return false; }
        }
        private string GetAlbaranesTable()
        {
            if (!string.IsNullOrWhiteSpace(_tblAlbaranes)) return _tblAlbaranes;

            // Circuito real de LEGYAS
            if (TrySelectTop1("ALB_Albaranes")) { _tblAlbaranes = "ALB_Albaranes"; return _tblAlbaranes; }

            // Compatibilidades antiguas (por si hay DBs legacy)
            if (TrySelectTop1("FAC_Albaranes")) { _tblAlbaranes = "FAC_Albaranes"; return _tblAlbaranes; }
            if (TrySelectTop1("RC_Albaranes")) { _tblAlbaranes = "RC_Albaranes"; return _tblAlbaranes; }

            // Default
            _tblAlbaranes = "ALB_Albaranes";
            return _tblAlbaranes;
        }


        // -------------------------
        // MUTABILIDAD (SIF)
        // -------------------------
        private void EnsureMutableOrThrow(long facturaId)
        {
            try
            {
                var dt = _db.Query("SELECT TOP 1 INMUTABLE FROM FAC_Facturas WHERE Id=?", AccessDb.P("@p1", facturaId));
                if (dt.Rows.Count > 0 && dt.Columns.Contains("INMUTABLE"))
                {
                    var v = dt.Rows[0]["INMUTABLE"];
                    bool inm = false;

                    if (v is bool b) inm = b;
                    else if (v != null && v != DBNull.Value)
                    {
                        var s = Convert.ToString(v) ?? "";
                        if (s == "1") inm = true;
                        else if (s == "0") inm = false;
                        else if (bool.TryParse(s, out var bb)) inm = bb;
                        else if (int.TryParse(s, out var ii)) inm = (ii != 0);
                    }

                    if (inm) throw new InvalidOperationException("Factura INMUTABLE: no se puede modificar.");
                }
            }
            catch (InvalidOperationException) { throw; }
            catch { }
        }

        private HashSet<string> GetTableColumns(string table)
        {
            var hs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                var dt = _db.Query("SELECT TOP 1 * FROM " + table);
                foreach (DataColumn c in dt.Columns) hs.Add(c.ColumnName);
            }
            catch { }
            return hs;
        }

        // -------------------------
        // HELPERS
        // -------------------------
        private static string GetStr(DataRow r, string col, string def)
        {
            try
            {
                if (r.Table.Columns.Contains(col) && r[col] != DBNull.Value)
                    return Convert.ToString(r[col]) ?? def;
            }
            catch { }
            return def;
        }

        private static long GetLong(DataRow r, string col, long def)
        {
            try
            {
                if (r.Table.Columns.Contains(col) && r[col] != DBNull.Value)
                    return Convert.ToInt64(r[col]);
            }
            catch { }
            return def;
        }

        private static decimal GetDec(DataRow r, string col, decimal def)
        {
            try
            {
                if (r.Table.Columns.Contains(col) && r[col] != DBNull.Value)
                    return Convert.ToDecimal(r[col]);
            }
            catch { }
            return def;
        }

        private static bool ToBool(DataRow r, string col, bool def)
        {
            try
            {
                if (!r.Table.Columns.Contains(col) || r[col] == DBNull.Value) return def;
                var v = r[col];
                if (v is bool b) return b;

                var s = Convert.ToString(v) ?? "";
                if (s == "1") return true;
                if (s == "0") return false;
                if (bool.TryParse(s, out var bb)) return bb;
                if (int.TryParse(s, out var ii)) return ii != 0;
                return def;
            }
            catch { return def; }
        }

        private static decimal DecPrefer(DataRow r, string colA, string colB, decimal def)
        {
            try
            {
                if (r.Table.Columns.Contains(colA) && r[colA] != DBNull.Value)
                    return Convert.ToDecimal(r[colA]);
            }
            catch { }

            try
            {
                if (r.Table.Columns.Contains(colB) && r[colB] != DBNull.Value)
                    return Convert.ToDecimal(r[colB]);
            }
            catch { }

            return def;
        }

        private static int ReadInt(DataRow r, string col, int def)
        {
            try { return (r.Table.Columns.Contains(col) && r[col] != DBNull.Value) ? Convert.ToInt32(r[col]) : def; }
            catch { return def; }
        }

        private static long ReadLong(DataRow r, string col, long def)
        {
            try { return (r.Table.Columns.Contains(col) && r[col] != DBNull.Value) ? Convert.ToInt64(r[col]) : def; }
            catch { return def; }
        }

        private static decimal ReadDec(DataRow r, string col, decimal def)
        {
            try { return (r.Table.Columns.Contains(col) && r[col] != DBNull.Value) ? Convert.ToDecimal(r[col]) : def; }
            catch { return def; }
        }

        private static decimal ReadDecPrefer(DataRow r, string colA, string colB, decimal def)
        {
            var a = ReadDec(r, colA, decimal.MinValue);
            if (a != decimal.MinValue) return a;
            return ReadDec(r, colB, def);
        }

        private static string ReadStr(DataRow r, string col, string def)
        {
            try { return (r.Table.Columns.Contains(col) && r[col] != DBNull.Value) ? (Convert.ToString(r[col]) ?? def) : def; }
            catch { return def; }
        }

        private static long ToLong(object v, long def)
        {
            try { return (v == null || v == DBNull.Value) ? def : Convert.ToInt64(v); }
            catch { return def; }
        }

        private static decimal ToDec(object v, decimal def)
        {
            try { return (v == null || v == DBNull.Value) ? def : Convert.ToDecimal(v); }
            catch { return def; }
        }
        public long DuplicarFactura(int empresaId, long facturaId, string nuevaSerie = null, bool duplicarLineas = true, bool emitir = false)
        {
            if (empresaId <= 0) throw new InvalidOperationException("Empresa no seleccionada.");
            if (facturaId <= 0) throw new ArgumentException("facturaId inválido.");

            var cab = LoadFactura(facturaId);
            if (cab.Rows.Count == 0) throw new InvalidOperationException("Factura no encontrada.");

            var r0 = cab.Rows[0];

            var serie = string.IsNullOrWhiteSpace(nuevaSerie) ? (GetStr(r0, "Serie", "F")) : nuevaSerie.Trim();
            var cliente = GetStr(r0, "Cliente", "");
            var tipo = cab.Columns.Contains("Tipo") ? GetStr(r0, "Tipo", "EXTERNA") : "EXTERNA";
            var fp = cab.Columns.Contains("FormaPago") ? GetStr(r0, "FormaPago", "CONTADO") : "CONTADO";

            var obs = $"Duplicada de {GetStr(r0, "Serie", "")}-{GetLong(r0, "Numero", 0)} (Id {facturaId})";

            // No enlazamos a albarán para evitar duplicaciones involuntarias
            var newId = CreateBorrador(empresaId, DateTime.Today, serie, cliente, obs, 0, tipo, fp);

            if (duplicarLineas)
            {
                var lin = LoadLineas(facturaId);
                int orden = 1;
                foreach (DataRow lr in lin.Rows)
                {
                    var artId = GetLong(lr, "ArticuloId", 0);
                    var concepto = GetStr(lr, "Concepto", "");
                    var qty = DecPrefer(lr, "Cantidad", "Qty", 0m);
                    var precio = ToDec(lr["Precio"], 0m);
                    var ivaPct = GetDec(lr, "IvaPct", 0m);

                    AddLinea(newId, orden++, artId, concepto, qty, precio, ivaPct);
                }
            }

            if (emitir)
                Emitir(empresaId, newId);

            return newId;
        }
    }
}
