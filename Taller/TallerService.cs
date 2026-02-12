// Archivo: Taller/TallerService.cs
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Globalization;
using System.Linq;
using LEGYAS.Data;
using LEGYAS.Recambios;

namespace LEGYAS.Taller
{
    public static class TallerService
    {
        public static long CrearOrden(
            AccessDb db, int empresaId, string serie, DateTime fechaApertura,
            string cliente, string nif, string matricula, string modelo, long km,
            string observ, string usuario, out string otKey)
        {
            TallerBootstrap.Ensure(db);

            serie = string.IsNullOrWhiteSpace(serie) ? "A" : serie.Trim().ToUpperInvariant();
            long numero = GetNextNumero(db, empresaId, "OT", serie);

            db.Execute(
                "INSERT INTO TL_Ordenes (EmpresaId, Serie, Numero, FechaApertura, FechaCierre, Estado, ClienteNombre, ClienteNif, VehiculoMatricula, VehiculoModelo, Km, Obs, TotalMO, TotalMAT, Total, Usuario) " +
                "VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?)",
                AccessDb.P("@p1", empresaId),
                AccessDb.P("@p2", serie),
                AccessDb.P("@p3", numero),
                AccessDb.P("@p4", fechaApertura),
                AccessDb.P("@p5", DBNull.Value),
                AccessDb.P("@p6", "ABIERTA"),
                AccessDb.P("@p7", (cliente ?? "").Trim()),
                AccessDb.P("@p8", (nif ?? "").Trim()),
                AccessDb.P("@p9", (matricula ?? "").Trim()),
                AccessDb.P("@p10", (modelo ?? "").Trim()),
                AccessDb.P("@p11", km),
                AccessDb.P("@p12", (observ ?? "").Trim()),
                AccessDb.P("@p13", 0d),
                AccessDb.P("@p14", 0d),
                AccessDb.P("@p15", 0d),
                AccessDb.P("@p16", (usuario ?? "").Trim())
            );

            long otId = 0;
            try
            {
                var idDt = db.Query("SELECT @@IDENTITY AS NewId");
                if (idDt.Rows.Count > 0) otId = ToLong(idDt.Rows[0]["NewId"]);
            }
            catch { }

            otKey = "OT " + serie + "-" + numero;
            return otId;
        }

        public static DataRow GetOrden(AccessDb db, long ordenId)
        {
            TallerBootstrap.Ensure(db);
            var dt = db.Query("SELECT * FROM TL_Ordenes WHERE Id=?", AccessDb.P("@p1", ordenId));
            return dt.Rows.Count > 0 ? dt.Rows[0] : null;
        }

        public static DataTable GetOrdenes(AccessDb db, int empresaId, DateTime desde, DateTime hasta, string estado)
        {
            TallerBootstrap.Ensure(db);

            var dt = db.Query(
                "SELECT Id, FechaApertura, Serie, Numero, Estado, ClienteNombre, VehiculoMatricula, VehiculoModelo, Total " +
                "FROM TL_Ordenes WHERE EmpresaId=? AND FechaApertura>=? AND FechaApertura<=? " +
                "ORDER BY FechaApertura DESC, Id DESC",
                AccessDb.P("@p1", empresaId),
                AccessDb.P("@p2", desde),
                AccessDb.P("@p3", hasta)
            );

            if (!string.IsNullOrWhiteSpace(estado) && !estado.Equals("(Todos)", StringComparison.OrdinalIgnoreCase))
            {
                var outDt = dt.Clone();
                foreach (DataRow r in dt.Rows)
                {
                    var s = Convert.ToString(r["Estado"]) ?? "";
                    if (s.Equals(estado, StringComparison.OrdinalIgnoreCase))
                        outDt.ImportRow(r);
                }
                return outDt;
            }

            return dt;
        }

        public static DataTable GetLineas(AccessDb db, long ordenId)
        {
            TallerBootstrap.Ensure(db);
            return db.Query(
                "SELECT Id, Fecha, TipoLinea, Referencia, Concepto, Cantidad, Precio, Importe " +
                "FROM TL_Lineas WHERE OrdenId=? ORDER BY Id",
                AccessDb.P("@p1", ordenId)
            );
        }

        public static void SaveLineas(AccessDb db, int empresaId, long ordenId, DataTable lineas, string usuario)
        {
            TallerBootstrap.Ensure(db);

            db.Execute("DELETE FROM TL_Lineas WHERE OrdenId=?", AccessDb.P("@p1", ordenId));

            decimal totalMO = 0m, totalMAT = 0m;

            foreach (DataRow r in lineas.Rows)
            {
                var tipo = (Convert.ToString(r["TipoLinea"]) ?? "").Trim().ToUpperInvariant();
                if (tipo.Length == 0) tipo = "MO";

                var rf = lineas.Columns.Contains("Referencia") ? (Convert.ToString(r["Referencia"]) ?? "").Trim() : "";
                var con = (Convert.ToString(r["Concepto"]) ?? "").Trim();

                var cant = ToDec(r["Cantidad"]);
                var pre = ToDec(r["Precio"]);
                var imp = cant * pre;

                db.Execute(
                    "INSERT INTO TL_Lineas (EmpresaId, OrdenId, Fecha, TipoLinea, Referencia, Concepto, Cantidad, Precio, Importe, Usuario) " +
                    "VALUES (?,?,?,?,?,?,?,?,?,?)",
                    AccessDb.P("@p1", empresaId),
                    AccessDb.P("@p2", ordenId),
                    AccessDb.P("@p3", DateTime.Today),
                    AccessDb.P("@p4", tipo),
                    AccessDb.P("@p5", rf),
                    AccessDb.P("@p6", con),
                    AccessDb.P("@p7", (double)cant),
                    AccessDb.P("@p8", (double)pre),
                    AccessDb.P("@p9", (double)imp),
                    AccessDb.P("@p10", usuario ?? "")
                );

                if (tipo == "MO") totalMO += imp;
                else totalMAT += imp;
            }

            var total = totalMO + totalMAT;

            db.Execute(
                "UPDATE TL_Ordenes SET TotalMO=?, TotalMAT=?, Total=? WHERE Id=?",
                AccessDb.P("@p1", (double)totalMO),
                AccessDb.P("@p2", (double)totalMAT),
                AccessDb.P("@p3", (double)total),
                AccessDb.P("@p4", ordenId)
            );
        }

        public static long FacturarOrden(
            AccessDb db, int empresaId, long ordenId, string serieFactura, DateTime fechaFactura,
            bool descontarStockMateriales, string usuario,
            out string facKey, out long preAsientoId)
        {
            TallerBootstrap.Ensure(db);

            facKey = "";
            preAsientoId = 0;

            var orden = GetOrden(db, ordenId);
            if (orden == null) throw new InvalidOperationException("OT no encontrada.");

            // Ya facturada -> devolver última
            var estado = Convert.ToString(orden["Estado"]) ?? "";
            if (estado.Equals("FACTURADA", StringComparison.OrdinalIgnoreCase))
            {
                var dt = db.Query("SELECT TOP 1 Id, Serie, Numero FROM TL_Facturas WHERE OrdenId=? ORDER BY Id DESC",
                    AccessDb.P("@p1", ordenId));
                if (dt.Rows.Count > 0)
                {
                    facKey = "FAC " + (Convert.ToString(dt.Rows[0]["Serie"]) ?? "A") + "-" + (Convert.ToString(dt.Rows[0]["Numero"]) ?? "");
                    preAsientoId = GetPreAsientoId(db, empresaId, ToLong(dt.Rows[0]["Id"]));
                    return ToLong(dt.Rows[0]["Id"]);
                }
            }

            serieFactura = string.IsNullOrWhiteSpace(serieFactura) ? "A" : serieFactura.Trim().ToUpperInvariant();
            long numFac = GetNextNumero(db, empresaId, "FACT", serieFactura);

            var cliente = Convert.ToString(orden["ClienteNombre"]) ?? "";
            var nif = Convert.ToString(orden["ClienteNif"]) ?? "";
            var obs = Convert.ToString(orden["Obs"]) ?? "";
            var total = ToDec(orden["Total"]);

            db.Execute(
                "INSERT INTO TL_Facturas (EmpresaId, Serie, Numero, Fecha, OrdenId, ClienteNombre, ClienteNif, Total, Obs, Usuario) " +
                "VALUES (?,?,?,?,?,?,?,?,?,?)",
                AccessDb.P("@p1", empresaId),
                AccessDb.P("@p2", serieFactura),
                AccessDb.P("@p3", numFac),
                AccessDb.P("@p4", fechaFactura),
                AccessDb.P("@p5", ordenId),
                AccessDb.P("@p6", cliente),
                AccessDb.P("@p7", nif),
                AccessDb.P("@p8", (double)total),
                AccessDb.P("@p9", obs),
                AccessDb.P("@p10", usuario ?? "")
            );

            long facId = 0;
            try
            {
                var idDt = db.Query("SELECT @@IDENTITY AS NewId");
                if (idDt.Rows.Count > 0) facId = ToLong(idDt.Rows[0]["NewId"]);
            }
            catch { }

            // Copiar líneas
            var lines = GetLineas(db, ordenId);
            foreach (DataRow r in lines.Rows)
            {
                var tipo = (Convert.ToString(r["TipoLinea"]) ?? "MO").Trim().ToUpperInvariant();
                var rf = (Convert.ToString(r["Referencia"]) ?? "").Trim();
                var con = (Convert.ToString(r["Concepto"]) ?? "").Trim();
                var ca = ToDec(r["Cantidad"]);
                var pr = ToDec(r["Precio"]);
                var im = ToDec(r["Importe"]);

                db.Execute(
                    "INSERT INTO TL_FacturaLineas (EmpresaId, FacturaId, TipoLinea, Referencia, Concepto, Cantidad, Precio, Importe) " +
                    "VALUES (?,?,?,?,?,?,?,?)",
                    AccessDb.P("@p1", empresaId),
                    AccessDb.P("@p2", facId),
                    AccessDb.P("@p3", tipo),
                    AccessDb.P("@p4", rf),
                    AccessDb.P("@p5", con),
                    AccessDb.P("@p6", (double)ca),
                    AccessDb.P("@p7", (double)pr),
                    AccessDb.P("@p8", (double)im)
                );

                // Stock materiales
                if (descontarStockMateriales && tipo == "MAT" && !string.IsNullOrWhiteSpace(rf))
                {
                    try { RecambiosStockBridge.ApplyStockForTaller(db, empresaId, "VENTA", rf, con, ca, pr); } catch { }
                }
            }

            facKey = "FAC " + serieFactura + "-" + numFac;

            // Cerrar OT
            db.Execute(
                "UPDATE TL_Ordenes SET Estado=?, FechaCierre=? WHERE Id=?",
                AccessDb.P("@p1", "FACTURADA"),
                AccessDb.P("@p2", fechaFactura),
                AccessDb.P("@p3", ordenId)
            );

            preAsientoId = EnsurePreAsientoForFactura(db, empresaId, facId, fechaFactura, total, facKey, usuario);
            return facId;
        }

        public static DataTable GetFacturas(AccessDb db, int empresaId, DateTime desde, DateTime hasta, string serie)
        {
            TallerBootstrap.Ensure(db);

            var dt = db.Query(
                "SELECT Id, Fecha, Serie, Numero, OrdenId, ClienteNombre, Total " +
                "FROM TL_Facturas WHERE EmpresaId=? AND Fecha>=? AND Fecha<=? ORDER BY Fecha DESC, Id DESC",
                AccessDb.P("@p1", empresaId),
                AccessDb.P("@p2", desde),
                AccessDb.P("@p3", hasta)
            );

            if (!string.IsNullOrWhiteSpace(serie))
            {
                var outDt = dt.Clone();
                foreach (DataRow r in dt.Rows)
                {
                    var s = Convert.ToString(r["Serie"]) ?? "";
                    if (s.Equals(serie, StringComparison.OrdinalIgnoreCase))
                        outDt.ImportRow(r);
                }
                return outDt;
            }

            return dt;
        }

        public static DataRow GetFactura(AccessDb db, long facturaId)
        {
            TallerBootstrap.Ensure(db);
            var dt = db.Query("SELECT * FROM TL_Facturas WHERE Id=?", AccessDb.P("@p1", facturaId));
            return dt.Rows.Count > 0 ? dt.Rows[0] : null;
        }

        public static DataTable GetFacturaLineas(AccessDb db, long facturaId)
        {
            TallerBootstrap.Ensure(db);
            return db.Query(
                "SELECT TipoLinea, Referencia, Concepto, Cantidad, Precio, Importe FROM TL_FacturaLineas WHERE FacturaId=? ORDER BY Id",
                AccessDb.P("@p1", facturaId)
            );
        }

        private static long GetNextNumero(AccessDb db, int empresaId, string tipoDoc, string serie)
        {
            tipoDoc = (tipoDoc ?? "OT").Trim().ToUpperInvariant();
            serie = string.IsNullOrWhiteSpace(serie) ? "A" : serie.Trim().ToUpperInvariant();

            var dt = db.Query(
                "SELECT Id, UltimoNumero FROM TL_Series WHERE EmpresaId=? AND TipoDoc=? AND Serie=?",
                AccessDb.P("@p1", empresaId),
                AccessDb.P("@p2", tipoDoc),
                AccessDb.P("@p3", serie)
            );

            long id = 0;
            long last = 0;

            if (dt.Rows.Count == 0)
            {
                db.Execute(
                    "INSERT INTO TL_Series (EmpresaId, TipoDoc, Serie, UltimoNumero) VALUES (?,?,?,?)",
                    AccessDb.P("@i1", empresaId),
                    AccessDb.P("@i2", tipoDoc),
                    AccessDb.P("@i3", serie),
                    AccessDb.P("@i4", 0L)
                );

                try
                {
                    var idDt = db.Query("SELECT @@IDENTITY AS NewId");
                    if (idDt.Rows.Count > 0) id = ToLong(idDt.Rows[0]["NewId"]);
                }
                catch { }

                last = 0;
            }
            else
            {
                id = ToLong(dt.Rows[0]["Id"]);
                last = ToLong(dt.Rows[0]["UltimoNumero"]);
            }

            var next = last + 1;

            db.Execute(
                "UPDATE TL_Series SET UltimoNumero=? WHERE Id=?",
                AccessDb.P("@u1", next),
                AccessDb.P("@u2", id)
            );

            return next;
        }

        private static long EnsurePreAsientoForFactura(AccessDb db, int empresaId, long facturaId, DateTime fecha, decimal importe, string facKey, string usuario)
        {
            var existing = db.Query(
                "SELECT PreAsientoId FROM TL_FacPreAsientoMap WHERE EmpresaId=? AND FacturaId=?",
                AccessDb.P("@p1", empresaId),
                AccessDb.P("@p2", facturaId)
            );

            if (existing.Rows.Count > 0)
                return ToLong(existing.Rows[0]["PreAsientoId"]);

            var preTable = RecambiosIntrospection.FindFirstExistingTable(db, "C_PreAsientos", "CT_PREASIENTOS", "C_PREASIENTOS");
            if (string.IsNullOrWhiteSpace(preTable)) return 0;

            var meta = db.Query("SELECT * FROM " + RecambiosIntrospection.Bracket(preTable) + " WHERE 1=0");

            var colEmpresa = RecambiosIntrospection.FindColumn(meta, "EmpresaId", "EMPRESAID");
            var colFecha = RecambiosIntrospection.FindColumn(meta, "Fecha", "FECHA", "FechaDoc", "FechaDocumento");
            var colOrigen = RecambiosIntrospection.FindColumn(meta, "Origen", "ORIGEN");
            var colOrigenId = RecambiosIntrospection.FindColumn(meta, "OrigenId", "ORIGENID");
            var colImporte = RecambiosIntrospection.FindColumn(meta, "Importe", "IMPORTE", "Total", "TOTAL");
            var colEstado = RecambiosIntrospection.FindColumn(meta, "Estado", "ESTADO");
            var colDesc = RecambiosIntrospection.FindColumn(meta, "Descripcion", "DESCRIPCION", "Concepto", "CONCEPTO");
            var colUsuario = RecambiosIntrospection.FindColumn(meta, "Usuario", "USUARIO", "User", "USER");

            var cols = new List<string>();
            var ps = new List<OleDbParameter>();

            if (!string.IsNullOrWhiteSpace(colEmpresa)) { cols.Add(colEmpresa); ps.Add(AccessDb.P("@p1", empresaId)); }
            if (!string.IsNullOrWhiteSpace(colFecha)) { cols.Add(colFecha); ps.Add(AccessDb.P("@p2", fecha)); }
            if (!string.IsNullOrWhiteSpace(colOrigen)) { cols.Add(colOrigen); ps.Add(AccessDb.P("@p3", "TALLER")); }
            if (!string.IsNullOrWhiteSpace(colOrigenId)) { cols.Add(colOrigenId); ps.Add(AccessDb.P("@p4", facturaId)); }
            if (!string.IsNullOrWhiteSpace(colImporte)) { cols.Add(colImporte); ps.Add(AccessDb.P("@p5", (double)importe)); }
            if (!string.IsNullOrWhiteSpace(colEstado)) { cols.Add(colEstado); ps.Add(AccessDb.P("@p6", "PENDIENTE")); }
            if (!string.IsNullOrWhiteSpace(colDesc)) { cols.Add(colDesc); ps.Add(AccessDb.P("@p7", "Taller - " + (facKey ?? ""))); }
            if (!string.IsNullOrWhiteSpace(colUsuario)) { cols.Add(colUsuario); ps.Add(AccessDb.P("@p8", usuario ?? "")); }

            if (cols.Count == 0) return 0;

            var colList = string.Join(",", cols.Select(RecambiosIntrospection.Bracket));
            var qList = string.Join(",", cols.Select(_ => "?"));

            db.Execute(
                "INSERT INTO " + RecambiosIntrospection.Bracket(preTable) + " (" + colList + ") VALUES (" + qList + ")",
                ps.ToArray()
            );

            long preId = 0;
            try
            {
                var idDt = db.Query("SELECT @@IDENTITY AS NewId");
                if (idDt.Rows.Count > 0) preId = ToLong(idDt.Rows[0]["NewId"]);
            }
            catch { }

            db.Execute(
                "INSERT INTO TL_FacPreAsientoMap (EmpresaId, FacturaId, PreAsientoId) VALUES (?,?,?)",
                AccessDb.P("@m1", empresaId),
                AccessDb.P("@m2", facturaId),
                AccessDb.P("@m3", preId)
            );

            return preId;
        }

        private static long GetPreAsientoId(AccessDb db, int empresaId, long facturaId)
        {
            try
            {
                var dt = db.Query(
                    "SELECT PreAsientoId FROM TL_FacPreAsientoMap WHERE EmpresaId=? AND FacturaId=?",
                    AccessDb.P("@p1", empresaId),
                    AccessDb.P("@p2", facturaId)
                );
                return dt.Rows.Count > 0 ? ToLong(dt.Rows[0]["PreAsientoId"]) : 0;
            }
            catch { return 0; }
        }

        private static decimal ToDec(object v)
        {
            try
            {
                if (v == null || v == DBNull.Value) return 0m;
                if (v is decimal d) return d;
                if (v is double db) return (decimal)db;
                if (v is float f) return (decimal)f;

                var s = Convert.ToString(v) ?? "0";
                decimal n;
                if (decimal.TryParse(s, NumberStyles.Any, CultureInfo.CurrentCulture, out n)) return n;
                if (decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out n)) return n;
                return 0m;
            }
            catch { return 0m; }
        }

        private static long ToLong(object v)
        {
            if (v == null || v == DBNull.Value) return 0;
            long n;
            return long.TryParse(Convert.ToString(v), out n) ? n : 0;
        }
    }

    // Bridge mínimo para stock desde Taller
    internal static class RecambiosStockBridge
    {
        public static void ApplyStockForTaller(AccessDb db, int empresaId, string tipoMov, string referencia, string descripcion, decimal cantidad, decimal precio)
        {
            var t = (tipoMov ?? "").Trim().ToUpperInvariant();
            var sign = +1m;
            if (t.Contains("VENT") || t.Contains("SAL")) sign = -1m;
            if (t.Contains("DEV")) sign = +1m;
            if (t.Contains("ENT")) sign = +1m;

            string artTable = null;
            try { artTable = RecambiosSchema.FindArticulosTable(db); } catch { artTable = null; }
            if (string.IsNullOrWhiteSpace(artTable)) artTable = "RC_Articulos";

            var meta = db.Query("SELECT * FROM " + RecambiosIntrospection.Bracket(artTable) + " WHERE 1=0");

            var idCol = RecambiosIntrospection.FindColumn(meta, "Id", "ID");
            var refCol = RecambiosIntrospection.FindColumn(meta, "Referencia", "REFERENCIA", "Codigo", "CODIGO", "Ref", "REF");
            var descCol = RecambiosIntrospection.FindColumn(meta, "Descripcion", "DESCRIPCION", "Nombre", "NOMBRE");
            var stockCol = RecambiosIntrospection.FindColumn(meta, "Stock", "STOCK", "Existencias", "EXISTENCIAS", "Cantidad", "CANTIDAD");
            var costeCol = RecambiosIntrospection.FindColumn(meta, "CosteMedio", "COSTEMEDIO", "Coste", "COSTE", "Costo", "COSTO");
            var pvpCol = RecambiosIntrospection.FindColumn(meta, "Pvp", "PVP", "PrecioVenta", "PRECIOVENTA", "Precio", "PRECIO");
            var empCol = RecambiosIntrospection.FindColumn(meta, "EmpresaId", "EMPRESAID");

            if (string.IsNullOrWhiteSpace(refCol) || string.IsNullOrWhiteSpace(stockCol)) return;

            DataTable art;
            if (!string.IsNullOrWhiteSpace(empCol))
            {
                art = db.Query(
                    "SELECT * FROM " + RecambiosIntrospection.Bracket(artTable) +
                    " WHERE " + RecambiosIntrospection.Bracket(empCol) + "=? AND " + RecambiosIntrospection.Bracket(refCol) + "=?",
                    AccessDb.P("@p1", empresaId),
                    AccessDb.P("@p2", referencia)
                );
            }
            else
            {
                art = db.Query(
                    "SELECT * FROM " + RecambiosIntrospection.Bracket(artTable) +
                    " WHERE " + RecambiosIntrospection.Bracket(refCol) + "=?",
                    AccessDb.P("@p1", referencia)
                );
            }

            if (art.Rows.Count == 0) return;

            var row = art.Rows[0];
            long id = !string.IsNullOrWhiteSpace(idCol) ? ToLong(row[idCol]) : 0;
            var stock = ToDec(row[stockCol]);
            var newStock = stock + (cantidad * sign);

            if (id <= 0 || string.IsNullOrWhiteSpace(idCol)) return;

            var updCols = new List<string>();
            var updPs = new List<OleDbParameter>();

            updCols.Add(RecambiosIntrospection.Bracket(stockCol) + "=?");
            updPs.Add(AccessDb.P("@u1", (double)newStock));

            if (t.Contains("ENT") && !string.IsNullOrWhiteSpace(costeCol))
            {
                updCols.Add(RecambiosIntrospection.Bracket(costeCol) + "=?");
                updPs.Add(AccessDb.P("@u2", (double)precio));
            }

            if ((t.Contains("VENT") || t.Contains("SAL")) && !string.IsNullOrWhiteSpace(pvpCol))
            {
                updCols.Add(RecambiosIntrospection.Bracket(pvpCol) + "=?");
                updPs.Add(AccessDb.P("@u3", (double)precio));
            }

            if (!string.IsNullOrWhiteSpace(descCol) && !string.IsNullOrWhiteSpace(descripcion))
            {
                updCols.Add(RecambiosIntrospection.Bracket(descCol) + "=?");
                updPs.Add(AccessDb.P("@u4", descripcion));
            }

            updPs.Add(AccessDb.P("@id", id));

            db.Execute(
                "UPDATE " + RecambiosIntrospection.Bracket(artTable) +
                " SET " + string.Join(",", updCols) +
                " WHERE " + RecambiosIntrospection.Bracket(idCol) + "=?",
                updPs.ToArray()
            );
        }

        private static decimal ToDec(object v)
        {
            try
            {
                if (v == null || v == DBNull.Value) return 0m;
                if (v is decimal d) return d;
                if (v is double db) return (decimal)db;
                if (v is float f) return (decimal)f;
                decimal n;
                return decimal.TryParse(Convert.ToString(v), out n) ? n : 0m;
            }
            catch { return 0m; }
        }

        private static long ToLong(object v)
        {
            if (v == null || v == DBNull.Value) return 0;
            long n;
            return long.TryParse(Convert.ToString(v), out n) ? n : 0;
        }
    }
}
