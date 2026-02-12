// Archivo: Facturacion/FacturacionService.cs  (REEMPLAZAR ENTERO)
using System;
using System.Data;
using System.Collections.Generic;
using System.Data.OleDb;
using LEGYAS.Data;

namespace LEGYAS.Facturacion
{
    public sealed class FacturacionService : IDisposable
    {
        private readonly AccessDb _db;
        private readonly bool _ownsDb;

        private int _empresaId;
        private long _facturaId;

        // =========================
        // DTO compatible (para RectificarFacturaForm)
        // =========================
        public sealed class FacturaData
        {
            public long Id { get; set; }
            public int EmpresaId { get; set; }
            public string Serie { get; set; } = "";
            public long Numero { get; set; }
            public DateTime Fecha { get; set; }
            public string Estado { get; set; } = "";
            public string ClienteNombre { get; set; } = "";
            public string Nif { get; set; } = "";
            public decimal Total { get; set; }

            public string NumeroTexto => $"{Serie}-{Numero:000000}";

            public bool Inmutable
            {
                get
                {
                    var e = (Estado ?? "").Trim().ToUpperInvariant();
                    return e == "EMITIDA" || e == "CONTABILIZADA";
                }
            }
        }

        // =========================
        // Constructores (compatibilidad)
        // =========================
        public FacturacionService(AccessDb db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            _ownsDb = false;
        }

        public FacturacionService(int empresaId)
        {
            _db = DbSession.OpenDb();
            _ownsDb = true;
            _empresaId = empresaId;
        }

        public FacturacionService(long facturaId)
        {
            _db = DbSession.OpenDb();
            _ownsDb = true;
            _facturaId = facturaId;
            _empresaId = TryEmpresaIdFromFactura(_db, facturaId);
        }

        public void Dispose()
        {
            if (_ownsDb)
            {
                try { _db.Dispose(); } catch { }
            }
        }

        // =========================
        // LoadFactura
        // =========================
        public FacturaData LoadFactura(long facturaId)
        {
            try { FacturacionBootstrap.Ensure(_db); } catch { }

            var dt = _db.Query("SELECT * FROM FAC_Facturas WHERE Id=?", AccessDb.P("@p1", facturaId));
            if (dt.Rows.Count == 0) return null;

            var r = dt.Rows[0];
            return new FacturaData
            {
                Id = SafeLong(r, "Id"),
                EmpresaId = (int)SafeLong(r, "EmpresaId"),
                Serie = SafeStr(r, "Serie"),
                Numero = SafeLong(r, "Numero"),
                Fecha = SafeDate(r, "Fecha", DateTime.Today),
                Estado = SafeStr(r, "Estado"),
                ClienteNombre = SafeStr(r, "Cliente"),
                Nif = SafeStr(r, "ClienteNif"),
                Total = SafeDec(r, "Total")
            };
        }

        public DataTable LoadFacturaTable(long facturaId)
        {
            return _db.Query("SELECT * FROM FAC_Facturas WHERE Id=?", AccessDb.P("@p1", facturaId));
        }

        public DataTable LoadLineas(long facturaId)
        {
            return _db.Query("SELECT * FROM FAC_FacturaLineas WHERE FacturaId=? ORDER BY Orden, Id", AccessDb.P("@p1", facturaId));
        }

        // =========================
        // GetFacturasListado (COMPAT)
        // =========================

        // ✅ FIX CS1501: llamada con 4 args (int, DateTime, DateTime, string)
        // (el string suele ser Tipo; si no coincide con tipo conocido, lo usamos como búsqueda)
        public DataTable GetFacturasListado(int empresaId, DateTime desde, DateTime hasta, string tipoOrSearch)
        {
            var s = (tipoOrSearch ?? "").Trim();
            var tNorm = NormalizeTipoLoose(s);

            if (IsKnownTipo(tNorm))
                return GetFacturasListado(empresaId, (DateTime?)desde, (DateTime?)hasta, tNorm, formaPago: null, estado: null, search: null);

            return GetFacturasListado(empresaId, (DateTime?)desde, (DateTime?)hasta, tipo: null, formaPago: null, estado: null, search: s);
        }

        // Overload usado por IroeService (sin formaPago)
        public DataTable GetFacturasListado(int empresaId, DateTime? desde, DateTime? hasta, string tipo, string estado, string search)
        {
            return GetFacturasListado(empresaId, desde, hasta, tipo, formaPago: null, estado: estado, search: search);
        }

        public DataTable GetFacturasListado(int empresaId, DateTime? desde, DateTime? hasta, string tipo, string formaPago, string estado, string search)
        {
            try { FacturacionBootstrap.Ensure(_db); } catch { }

            var sql = "SELECT * FROM FAC_Facturas WHERE 1=1";
            var ps = new List<OleDbParameter>();
            int p = 1;

            if (empresaId > 0)
            {
                sql += " AND EmpresaId=?";
                ps.Add(AccessDb.P("@p" + (p++), empresaId));
            }

            if (desde.HasValue)
            {
                sql += " AND Fecha>=?";
                ps.Add(AccessDb.P("@p" + (p++), desde.Value.Date));
            }

            if (hasta.HasValue)
            {
                var h = hasta.Value.Date.AddDays(1).AddSeconds(-1);
                sql += " AND Fecha<=?";
                ps.Add(AccessDb.P("@p" + (p++), h));
            }

            if (!string.IsNullOrWhiteSpace(tipo))
            {
                sql += " AND Tipo=?";
                ps.Add(AccessDb.P("@p" + (p++), NormalizeTipoLoose(tipo)));
            }

            if (!string.IsNullOrWhiteSpace(formaPago))
            {
                sql += " AND FormaPago=?";
                ps.Add(AccessDb.P("@p" + (p++), (formaPago ?? "").Trim().ToUpperInvariant()));
            }

            if (!string.IsNullOrWhiteSpace(estado))
            {
                sql += " AND Estado=?";
                ps.Add(AccessDb.P("@p" + (p++), (estado ?? "").Trim().ToUpperInvariant()));
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                sql += " AND (Cliente LIKE ? OR Ref LIKE ?)";
                var like = "%" + search.Trim() + "%";
                ps.Add(AccessDb.P("@p" + (p++), like));
                ps.Add(AccessDb.P("@p" + (p++), like));
            }

            sql += " ORDER BY Fecha DESC, Serie, Numero DESC, Id DESC";
            return _db.Query(sql, ps.ToArray());
        }

        // =========================
        // Emitir (compat)
        // =========================
        public void Emitir(int empresaId, long facturaId)
        {
            var svc = new FacturasService(_db);
            svc.Emitir(empresaId, facturaId);
        }

        public void Emitir(long facturaId)
        {
            var emp = _empresaId > 0 ? _empresaId : TryEmpresaIdFromFactura(_db, facturaId);
            Emitir(emp, facturaId);
        }

        public void Emitir()
        {
            if (_facturaId <= 0) throw new Exception("No hay FacturaId en el servicio.");
            Emitir(_facturaId);
        }

        // =========================
        // SaveBorrador (COMPAT) - FIX CS1061
        // =========================

        public long SaveBorrador(object factura) => SaveBorrador(GetEmpresaIdFromObject(factura), factura, null);
        public long SaveBorrador(object factura, DataTable lineas) => SaveBorrador(GetEmpresaIdFromObject(factura), factura, lineas);
        public long SaveBorrador(int empresaId, object factura) => SaveBorrador(empresaId, factura, null);

        public long SaveBorrador(int empresaId, object factura, DataTable lineas)
        {
            if (factura == null) throw new ArgumentNullException(nameof(factura));
            try { FacturacionBootstrap.Ensure(_db); } catch { }

            if (empresaId <= 0) empresaId = GetEmpresaIdFromObject(factura);

            var id = GetLongProp(factura, "Id", 0);
            var fecha = GetDateProp(factura, "Fecha", DateTime.Today);
            var serie = GetStrProp(factura, "Serie", "F");
            var cliente = FirstNonEmpty(
                GetStrProp(factura, "Nombre", ""),
                GetStrProp(factura, "ClienteNombre", ""),
                GetStrProp(factura, "Cliente", "")
            );
            var estado = FirstNonEmpty(GetStrProp(factura, "Estado", ""), "BORRADOR");
            var refe = GetStrProp(factura, "Ref", "");
            var obs = GetStrProp(factura, "Observaciones", "");

            var albaranId = GetLongProp(factura, "AlbaranId", 0);
            var ordenId = GetLongProp(factura, "OrdenTallerId", 0);
            var pedidoId = GetLongProp(factura, "PedidoId", 0);

            var tipo = NormalizeTipoLoose(GetStrProp(factura, "Tipo", ""));
            var formaPago = (GetStrProp(factura, "FormaPago", "CONTADO") ?? "CONTADO").Trim().ToUpperInvariant();

            var facturaRect = GetStrProp(factura, "FacturaRectificada", "");
            var esRect = GetBoolProp(factura, "EsRectificativa", false);

            // datos cliente extendidos (si existen como props)
            var clienteId = GetLongProp(factura, "ClienteId", 0);
            var clienteCod = GetStrProp(factura, "ClienteCodigo", "");
            var clienteNif = GetStrProp(factura, "ClienteNif", "");
            var clienteDir = GetStrProp(factura, "ClienteDireccion", "");
            var clienteCP = GetStrProp(factura, "ClienteCP", "");
            var clientePob = GetStrProp(factura, "ClientePoblacion", "");
            var clienteProv = GetStrProp(factura, "ClienteProvincia", "");
            var clientePais = FirstNonEmpty(GetStrProp(factura, "ClientePais", ""), "ES");
            var clienteEmail = GetStrProp(factura, "ClienteEmail", "");
            var clienteTel = GetStrProp(factura, "ClienteTelefono", "");

            if (id <= 0)
            {
                // Insert extendido si existe estructura
                try
                {
                    _db.ExecuteNonQuery(
                        "INSERT INTO FAC_Facturas (EmpresaId, Fecha, Serie, Numero, Cliente, ClienteId, ClienteCodigo, ClienteNif, ClienteDireccion, ClienteCP, ClientePoblacion, ClienteProvincia, ClientePais, ClienteEmail, ClienteTelefono, Estado, Ref, Observaciones, AlbaranId, OrdenTallerId, PedidoId, Tipo, FormaPago, FacturaRectificada, EsRectificativa) " +
                        "VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?)",
                        AccessDb.P("@p1", empresaId),
                        AccessDb.P("@p2", fecha),
                        AccessDb.P("@p3", serie),
                        AccessDb.P("@p4", 0),
                        AccessDb.P("@p5", cliente),
                        AccessDb.P("@p6", clienteId),
                        AccessDb.P("@p7", clienteCod),
                        AccessDb.P("@p8", clienteNif),
                        AccessDb.P("@p9", clienteDir),
                        AccessDb.P("@p10", clienteCP),
                        AccessDb.P("@p11", clientePob),
                        AccessDb.P("@p12", clienteProv),
                        AccessDb.P("@p13", clientePais),
                        AccessDb.P("@p14", clienteEmail),
                        AccessDb.P("@p15", clienteTel),
                        AccessDb.P("@p16", estado),
                        AccessDb.P("@p17", refe),
                        AccessDb.P("@p18", obs),
                        AccessDb.P("@p19", albaranId),
                        AccessDb.P("@p20", ordenId),
                        AccessDb.P("@p21", pedidoId),
                        AccessDb.P("@p22", tipo),
                        AccessDb.P("@p23", formaPago),
                        AccessDb.P("@p24", facturaRect),
                        AccessDb.P("@p25", esRect ? 1 : 0)
                    );
                }
                catch
                {
                    // Fallback mínimo
                    _db.ExecuteNonQuery(
                        "INSERT INTO FAC_Facturas (EmpresaId, Fecha, Serie, Numero, Cliente, Estado, Ref, Observaciones) VALUES (?,?,?,?,?,?,?,?)",
                        AccessDb.P("@p1", empresaId),
                        AccessDb.P("@p2", fecha),
                        AccessDb.P("@p3", serie),
                        AccessDb.P("@p4", 0),
                        AccessDb.P("@p5", cliente),
                        AccessDb.P("@p6", estado),
                        AccessDb.P("@p7", refe),
                        AccessDb.P("@p8", obs)
                    );
                }

                id = GetIdentitySafe();
                TrySetProp(factura, "Id", id);
            }
            else
            {
                // Update extendido si existe estructura
                try
                {
                    _db.ExecuteNonQuery(
                        "UPDATE FAC_Facturas SET EmpresaId=?, Fecha=?, Serie=?, Cliente=?, ClienteId=?, ClienteCodigo=?, ClienteNif=?, ClienteDireccion=?, ClienteCP=?, ClientePoblacion=?, ClienteProvincia=?, ClientePais=?, ClienteEmail=?, ClienteTelefono=?, Estado=?, Ref=?, Observaciones=?, AlbaranId=?, OrdenTallerId=?, PedidoId=?, Tipo=?, FormaPago=?, FacturaRectificada=?, EsRectificativa=? WHERE Id=?",
                        AccessDb.P("@p1", empresaId),
                        AccessDb.P("@p2", fecha),
                        AccessDb.P("@p3", serie),
                        AccessDb.P("@p4", cliente),
                        AccessDb.P("@p5", clienteId),
                        AccessDb.P("@p6", clienteCod),
                        AccessDb.P("@p7", clienteNif),
                        AccessDb.P("@p8", clienteDir),
                        AccessDb.P("@p9", clienteCP),
                        AccessDb.P("@p10", clientePob),
                        AccessDb.P("@p11", clienteProv),
                        AccessDb.P("@p12", clientePais),
                        AccessDb.P("@p13", clienteEmail),
                        AccessDb.P("@p14", clienteTel),
                        AccessDb.P("@p15", estado),
                        AccessDb.P("@p16", refe),
                        AccessDb.P("@p17", obs),
                        AccessDb.P("@p18", albaranId),
                        AccessDb.P("@p19", ordenId),
                        AccessDb.P("@p20", pedidoId),
                        AccessDb.P("@p21", tipo),
                        AccessDb.P("@p22", formaPago),
                        AccessDb.P("@p23", facturaRect),
                        AccessDb.P("@p24", esRect ? 1 : 0),
                        AccessDb.P("@p25", id)
                    );
                }
                catch
                {
                    _db.ExecuteNonQuery(
                        "UPDATE FAC_Facturas SET EmpresaId=?, Fecha=?, Serie=?, Cliente=?, Estado=?, Ref=?, Observaciones=? WHERE Id=?",
                        AccessDb.P("@p1", empresaId),
                        AccessDb.P("@p2", fecha),
                        AccessDb.P("@p3", serie),
                        AccessDb.P("@p4", cliente),
                        AccessDb.P("@p5", estado),
                        AccessDb.P("@p6", refe),
                        AccessDb.P("@p7", obs),
                        AccessDb.P("@p8", id)
                    );
                }
            }

            if (lineas != null)
            {
                var svc = new FacturasService(_db);
                svc.SaveLineas(id, lineas);
            }

            TryRecalcTotales(id);

            _empresaId = empresaId;
            _facturaId = id;
            return id;
        }

        // =========================
        // Rectificativa total (COMPAT) - FIX CS1061
        // =========================

        public long CreateRectificativaTotal(int empresaId, long facturaRectificadaId)
        {
            if (facturaRectificadaId <= 0) throw new ArgumentException("Factura rectificada inválida.");
            try { FacturacionBootstrap.Ensure(_db); } catch { }

            var dtCab = _db.Query("SELECT * FROM FAC_Facturas WHERE Id=?", AccessDb.P("@p1", facturaRectificadaId));
            if (dtCab.Rows.Count == 0) throw new Exception("Factura rectificada no encontrada: " + facturaRectificadaId);

            var r = dtCab.Rows[0];
            var serie = SafeStr(r, "Serie");
            var numero = SafeLong(r, "Numero");
            var cliente = SafeStr(r, "Cliente");
            var formaPago = SafeStr(r, "FormaPago");

            // Creamos cabecera por SQL (sin depender del modelo Factura)
            long newId = 0;
            try
            {
                _db.ExecuteNonQuery(
                    "INSERT INTO FAC_Facturas (EmpresaId, Fecha, Serie, Numero, Cliente, Estado, Observaciones, Tipo, FormaPago, FacturaRectificada, EsRectificativa) " +
                    "VALUES (?,?,?,?,?,?,?,?,?,?,?)",
                    AccessDb.P("@p1", empresaId),
                    AccessDb.P("@p2", DateTime.Today),
                    AccessDb.P("@p3", string.IsNullOrWhiteSpace(serie) ? "R" : serie),
                    AccessDb.P("@p4", 0),
                    AccessDb.P("@p5", cliente),
                    AccessDb.P("@p6", "BORRADOR"),
                    AccessDb.P("@p7", "Rectificativa total de " + string.Format("{0}-{1:000000}", serie, numero)),
                    AccessDb.P("@p8", "RECTIFICATIVA"),
                    AccessDb.P("@p9", formaPago),
                    AccessDb.P("@p10", string.Format("{0}-{1:000000}", serie, numero)),
                    AccessDb.P("@p11", 1)
                );
                newId = GetIdentitySafe();
            }
            catch
            {
                // Fallback mínimo (si la tabla no tiene esas columnas)
                _db.ExecuteNonQuery(
                    "INSERT INTO FAC_Facturas (EmpresaId, Fecha, Serie, Numero, Cliente, Estado, Observaciones) VALUES (?,?,?,?,?,?,?)",
                    AccessDb.P("@p1", empresaId),
                    AccessDb.P("@p2", DateTime.Today),
                    AccessDb.P("@p3", string.IsNullOrWhiteSpace(serie) ? "R" : serie),
                    AccessDb.P("@p4", 0),
                    AccessDb.P("@p5", cliente),
                    AccessDb.P("@p6", "BORRADOR"),
                    AccessDb.P("@p7", "Rectificativa total de " + string.Format("{0}-{1:000000}", serie, numero))
                );
                newId = GetIdentitySafe();
            }

            // Copia líneas en negativo
            var dtLin = _db.Query("SELECT * FROM FAC_FacturaLineas WHERE FacturaId=? ORDER BY Orden, Id", AccessDb.P("@p1", facturaRectificadaId));
            foreach (DataRow lr in dtLin.Rows)
            {
                if (dtLin.Columns.Contains("Cantidad"))
                    lr["Cantidad"] = -Math.Abs(ToDec(lr["Cantidad"]));
                else if (dtLin.Columns.Contains("Importe"))
                    lr["Importe"] = -Math.Abs(ToDec(lr["Importe"]));
            }
            if (dtLin.Columns.Contains("FacturaId"))
            {
                foreach (DataRow lr in dtLin.Rows) lr["FacturaId"] = newId;
            }

            var svc2 = new FacturasService(_db);
            svc2.SaveLineas(newId, dtLin);

            TryRecalcTotales(newId);

            _empresaId = empresaId;
            _facturaId = newId;
            return newId;
        }

        public long CreateRectificativaTotal(long facturaRectificadaId)
        {
            var emp = _empresaId > 0 ? _empresaId : TryEmpresaIdFromFactura(_db, facturaRectificadaId);
            return CreateRectificativaTotal(emp, facturaRectificadaId);
        }

        public long CreateRectificativaTotal()
        {
            if (_facturaId <= 0) throw new Exception("No hay FacturaId en el servicio.");
            return CreateRectificativaTotal(_facturaId);
        }

        public long CrearRectificativaTotal(int empresaId, long facturaRectificadaId) => CreateRectificativaTotal(empresaId, facturaRectificadaId);
        public long CrearRectificativaTotal(long facturaRectificadaId) => CreateRectificativaTotal(facturaRectificadaId);
        public long CrearRectificativaTotal() => CreateRectificativaTotal();

        // =========================
        // Totales / Identity
        // =========================

        private void TryRecalcTotales(long facturaId)
        {
            try
            {
                var dt = _db.Query(
                    "SELECT " +
                    "SUM(NZ(Cantidad,0)*NZ(Precio,0)*(1-NZ(DtoPct,0)/100)) AS BaseCalc, " +
                    "SUM(NZ(Cantidad,0)*NZ(Precio,0)*(1-NZ(DtoPct,0)/100)*(NZ(IvaPct,0)/100)) AS IvaCalc " +
                    "FROM FAC_FacturaLineas WHERE FacturaId=?",
                    AccessDb.P("@p1", facturaId)
                );

                decimal b = 0m, i = 0m;
                if (dt.Rows.Count > 0)
                {
                    b = SafeDec(dt.Rows[0], "BaseCalc");
                    i = SafeDec(dt.Rows[0], "IvaCalc");
                }

                var t = b + i;

                try
                {
                    _db.ExecuteNonQuery(
                        "UPDATE FAC_Facturas SET Base=?, Iva=?, Total=? WHERE Id=?",
                        AccessDb.P("@p1", b),
                        AccessDb.P("@p2", i),
                        AccessDb.P("@p3", t),
                        AccessDb.P("@p4", facturaId)
                    );
                }
                catch { }
            }
            catch { }
        }

        private long GetIdentitySafe()
        {
            try
            {
                var dt = _db.Query("SELECT @@IDENTITY AS ID");
                if (dt.Rows.Count > 0) return Convert.ToInt64(dt.Rows[0][0]);
            }
            catch { }

            try
            {
                var dt = _db.Query("SELECT MAX(Id) FROM FAC_Facturas");
                if (dt.Rows.Count > 0) return Convert.ToInt64(dt.Rows[0][0]);
            }
            catch { }

            return 0;
        }

        // =========================
        // Helpers (DB)
        // =========================

        private static int TryEmpresaIdFromFactura(AccessDb db, long facturaId)
        {
            try
            {
                var dt = db.Query("SELECT EmpresaId FROM FAC_Facturas WHERE Id=?", AccessDb.P("@p1", facturaId));
                if (dt.Rows.Count == 0) return 0;
                return Convert.ToInt32(dt.Rows[0][0]);
            }
            catch { return 0; }
        }

        private static string SafeStr(DataRow r, string col)
        {
            try
            {
                if (r.Table.Columns.Contains(col) && r[col] != DBNull.Value)
                    return Convert.ToString(r[col]) ?? "";
            }
            catch { }
            return "";
        }

        private static long SafeLong(DataRow r, string col)
        {
            try
            {
                if (r.Table.Columns.Contains(col) && r[col] != DBNull.Value)
                    return Convert.ToInt64(r[col]);
            }
            catch { }
            return 0;
        }

        private static decimal SafeDec(DataRow r, string col, decimal def = 0m)
        {
            try
            {
                if (r.Table.Columns.Contains(col) && r[col] != DBNull.Value)
                    return Convert.ToDecimal(r[col]);
            }
            catch { }
            return def;
        }

        private static DateTime SafeDate(DataRow r, string col, DateTime def)
        {
            try
            {
                if (r.Table.Columns.Contains(col) && r[col] != DBNull.Value)
                {
                    if (DateTime.TryParse(Convert.ToString(r[col]), out var d)) return d;
                }
            }
            catch { }
            return def;
        }

        // =========================
        // Helpers (reflection / object)
        // =========================
        private static int GetEmpresaIdFromObject(object o)
        {
            var v = GetLongProp(o, "EmpresaId", 0);
            return v <= 0 ? 0 : (int)v;
        }

        private static long GetLongProp(object o, string prop, long def)
        {
            try
            {
                if (o == null) return def;
                var pi = o.GetType().GetProperty(prop);
                if (pi == null) return def;
                var v = pi.GetValue(o, null);
                if (v == null) return def;
                return Convert.ToInt64(v);
            }
            catch { return def; }
        }

        private static bool GetBoolProp(object o, string prop, bool def)
        {
            try
            {
                if (o == null) return def;
                var pi = o.GetType().GetProperty(prop);
                if (pi == null) return def;
                var v = pi.GetValue(o, null);
                if (v == null) return def;
                return Convert.ToBoolean(v);
            }
            catch { return def; }
        }

        private static DateTime GetDateProp(object o, string prop, DateTime def)
        {
            try
            {
                if (o == null) return def;
                var pi = o.GetType().GetProperty(prop);
                if (pi == null) return def;
                var v = pi.GetValue(o, null);
                if (v == null) return def;
                if (v is DateTime d) return d;
                DateTime.TryParse(Convert.ToString(v), out d);
                return d == default(DateTime) ? def : d;
            }
            catch { return def; }
        }

        private static string GetStrProp(object o, string prop, string def)
        {
            try
            {
                if (o == null) return def;
                var pi = o.GetType().GetProperty(prop);
                if (pi == null) return def;
                var v = pi.GetValue(o, null);
                var s = Convert.ToString(v) ?? "";
                return string.IsNullOrWhiteSpace(s) ? def : s;
            }
            catch { return def; }
        }

        private static void TrySetProp(object o, string prop, object value)
        {
            try
            {
                if (o == null) return;
                var pi = o.GetType().GetProperty(prop);
                if (pi == null || !pi.CanWrite) return;
                pi.SetValue(o, value, null);
            }
            catch { }
        }

        private static string FirstNonEmpty(params string[] xs)
        {
            foreach (var x in xs)
            {
                if (!string.IsNullOrWhiteSpace(x)) return x;
            }
            return "";
        }

        private static decimal ToDec(object v)
        {
            try
            {
                if (v == null || v == DBNull.Value) return 0m;
                return Convert.ToDecimal(v);
            }
            catch { return 0m; }
        }

        private static bool IsKnownTipo(string t)
        {
            t = (t ?? "").Trim().ToUpperInvariant();
            return t == "EXTERNA" || t == "INTERNA" || t == "SEGURO" || t == "GARANTIA" ||
                   t == "EXPRESS" || t == "RECAMBIOS" || t == "TALLER" || t == "RECTIFICATIVA" || t == "COMERCIAL";
        }

        private static string NormalizeTipoLoose(string tipo)
        {
            var t = (tipo ?? "").Trim().ToUpperInvariant();
            t = t.Replace("Í", "I").Replace("Á", "A").Replace("É", "E").Replace("Ó", "O").Replace("Ú", "U");
            t = t.Replace(" ", "").Replace("_", "");

            if (t.Contains("SEGU")) return "SEGURO";
            if (t.Contains("GAR")) return "GARANTIA";
            if (t.Contains("EXP")) return "EXPRESS";
            if (t == "EXTERNA" || t == "INTERNA" || t == "RECAMBIOS" || t == "TALLER" || t == "RECTIFICATIVA" || t == "COMERCIAL")
                return t;

            return t;
        }
    }
}
