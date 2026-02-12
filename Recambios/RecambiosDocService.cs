// Archivo: Recambios/RecambiosDocService.cs
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Globalization;
using System.Linq;
using LEGYAS.Data;

namespace LEGYAS.Recambios
{
    /// <summary>
    /// Documento + movimientos + stock + pre-asiento (cierre de circuito "real").
    /// </summary>
    public static class RecambiosDocService
    {
        public static long CrearDocumentoConLineas(
            AccessDb db,
            int empresaId,
            string tipoDoc,
            string serie,
            DateTime fecha,
            string terceroNombre,
            string terceroNif,
            string observ,
            string usuario,
            DataTable lineas, // columnas: Referencia, Descripcion, Cantidad, Precio, Importe(optional)
            out string docKey,
            out long preAsientoId)
        {
            RecambiosDocBootstrap.Ensure(db);

            docKey = "";
            preAsientoId = 0;

            if (lineas == null || lineas.Rows.Count == 0)
                throw new InvalidOperationException("No hay líneas.");

            var numero = GetNextNumero(db, empresaId, tipoDoc, serie);

            long docId = InsertDocumento(db, empresaId, tipoDoc, serie, numero, fecha, terceroNombre, terceroNif, observ, usuario);

            decimal total = 0m;

            foreach (DataRow r in lineas.Rows)
            {
                var referencia = (Convert.ToString(r["Referencia"]) ?? "").Trim();
                if (referencia.Length == 0) continue;

                var desc = (lineas.Columns.Contains("Descripcion") ? (Convert.ToString(r["Descripcion"]) ?? "") : "").Trim();

                var cantidad = ToDec(r["Cantidad"]);
                if (cantidad == 0m) continue;

                var precio = ToDec(r["Precio"]);
                var importe = (lineas.Columns.Contains("Importe") && r["Importe"] != DBNull.Value) ? ToDec(r["Importe"]) : (cantidad * precio);

                InsertMovimiento(db, empresaId, docId, fecha, tipoDoc, referencia, desc, cantidad, precio, importe, usuario);
                ApplyStock(db, empresaId, tipoDoc, referencia, desc, cantidad, precio);

                total += importe;
            }

            db.Execute(
                "UPDATE RC_Documentos SET Total=? WHERE Id=?",
                AccessDb.P("@p1", (double)total),
                AccessDb.P("@p2", docId));

            docKey = $"{(tipoDoc ?? "VENTA").Trim().ToUpperInvariant()} {(string.IsNullOrWhiteSpace(serie) ? "A" : serie.Trim().ToUpperInvariant())}-{numero}";

            preAsientoId = EnsurePreAsientoForDocumento(db, empresaId, docId, fecha, total, docKey, usuario);

            return docId;
        }

        public static DataTable GetDocumentos(AccessDb db, int empresaId, DateTime desde, DateTime hasta, string tipoDoc, string serie)
        {
            RecambiosDocBootstrap.Ensure(db);

            var dt = db.Query(
                "SELECT Id, Fecha, TipoDoc, Serie, Numero, TerceroNombre, TerceroNif, Total, Observ, Usuario " +
                "FROM RC_Documentos WHERE EmpresaId=? AND Fecha>=? AND Fecha<=? ORDER BY Fecha DESC, Id DESC",
                AccessDb.P("@p1", empresaId),
                AccessDb.P("@p2", desde),
                AccessDb.P("@p3", hasta));

            if (!string.IsNullOrWhiteSpace(tipoDoc))
                dt = FilterEquals(dt, "TipoDoc", tipoDoc.Trim());

            if (!string.IsNullOrWhiteSpace(serie))
                dt = FilterEquals(dt, "Serie", serie.Trim());

            if (!dt.Columns.Contains("PreAsientoId"))
                dt.Columns.Add("PreAsientoId", typeof(long));

            foreach (DataRow r in dt.Rows)
            {
                var docId = ToLong(r["Id"]);
                r["PreAsientoId"] = GetPreAsientoId(db, empresaId, docId);
            }

            return dt;
        }

        public static DataTable GetLineas(AccessDb db, long documentoId)
        {
            RecambiosDocBootstrap.Ensure(db);

            return db.Query(
                "SELECT Referencia, Descripcion, Cantidad, Precio, Importe FROM RC_Movimientos WHERE DocumentoId=? ORDER BY Id",
                AccessDb.P("@p1", documentoId));
        }

        public static DataTable GetSeries(AccessDb db, int empresaId)
        {
            RecambiosDocBootstrap.Ensure(db);
            return db.Query("SELECT Id, TipoDoc, Serie, UltimoNumero FROM RC_Series WHERE EmpresaId=? ORDER BY TipoDoc, Serie",
                AccessDb.P("@p1", empresaId));
        }

        public static void UpdateSeriesRow(AccessDb db, long id, string tipoDoc, string serie, long ultimoNumero)
        {
            RecambiosDocBootstrap.Ensure(db);

            db.Execute(
                "UPDATE RC_Series SET TipoDoc=?, Serie=?, UltimoNumero=? WHERE Id=?",
                AccessDb.P("@p1", tipoDoc ?? ""),
                AccessDb.P("@p2", serie ?? ""),
                AccessDb.P("@p3", ultimoNumero),
                AccessDb.P("@p4", id));
        }

        private static long GetNextNumero(AccessDb db, int empresaId, string tipoDoc, string serie)
        {
            tipoDoc = (tipoDoc ?? "VENTA").Trim().ToUpperInvariant();
            serie = (string.IsNullOrWhiteSpace(serie) ? "A" : serie.Trim().ToUpperInvariant());

            var dt = db.Query(
                "SELECT Id, UltimoNumero FROM RC_Series WHERE EmpresaId=? AND TipoDoc=? AND Serie=?",
                AccessDb.P("@p1", empresaId),
                AccessDb.P("@p2", tipoDoc),
                AccessDb.P("@p3", serie));

            long id = 0;
            long last = 0;

            if (dt.Rows.Count == 0)
            {
                db.Execute(
                    "INSERT INTO RC_Series (EmpresaId, TipoDoc, Serie, UltimoNumero) VALUES (?,?,?,?)",
                    AccessDb.P("@i1", empresaId),
                    AccessDb.P("@i2", tipoDoc),
                    AccessDb.P("@i3", serie),
                    AccessDb.P("@i4", 0L));

                var idDt = db.Query("SELECT @@IDENTITY AS NewId");
                if (idDt.Rows.Count > 0) id = ToLong(idDt.Rows[0]["NewId"]);
                last = 0;
            }
            else
            {
                id = ToLong(dt.Rows[0]["Id"]);
                last = ToLong(dt.Rows[0]["UltimoNumero"]);
            }

            var next = last + 1;

            db.Execute(
                "UPDATE RC_Series SET UltimoNumero=? WHERE Id=?",
                AccessDb.P("@u1", next),
                AccessDb.P("@u2", id));

            return next;
        }

        private static long InsertDocumento(AccessDb db, int empresaId, string tipoDoc, string serie, long numero, DateTime fecha, string terceroNombre, string terceroNif, string observ, string usuario)
        {
            db.Execute(
                "INSERT INTO RC_Documentos (EmpresaId, TipoDoc, Serie, Numero, Fecha, TerceroNombre, TerceroNif, Total, Observ, Usuario) " +
                "VALUES (?,?,?,?,?,?,?,?,?,?)",
                AccessDb.P("@p1", empresaId),
                AccessDb.P("@p2", (tipoDoc ?? "VENTA").Trim().ToUpperInvariant()),
                AccessDb.P("@p3", (string.IsNullOrWhiteSpace(serie) ? "A" : serie.Trim().ToUpperInvariant())),
                AccessDb.P("@p4", numero),
                AccessDb.P("@p5", fecha),
                AccessDb.P("@p6", (terceroNombre ?? "").Trim()),
                AccessDb.P("@p7", (terceroNif ?? "").Trim()),
                AccessDb.P("@p8", 0d),
                AccessDb.P("@p9", (observ ?? "").Trim()),
                AccessDb.P("@p10", (usuario ?? "").Trim())
            );

            var idDt = db.Query("SELECT @@IDENTITY AS NewId");
            if (idDt.Rows.Count == 0) throw new InvalidOperationException("No se pudo obtener Id del documento.");
            return ToLong(idDt.Rows[0]["NewId"]);
        }

        private static void InsertMovimiento(AccessDb db, int empresaId, long docId, DateTime fecha, string tipoMov, string referencia, string descripcion, decimal cantidad, decimal precio, decimal importe, string usuario)
        {
            db.Execute(
                "INSERT INTO RC_Movimientos (EmpresaId, DocumentoId, Fecha, TipoMov, Referencia, Descripcion, Cantidad, Precio, Importe, Usuario) " +
                "VALUES (?,?,?,?,?,?,?,?,?,?)",
                AccessDb.P("@p1", empresaId),
                AccessDb.P("@p2", docId),
                AccessDb.P("@p3", fecha),
                AccessDb.P("@p4", (tipoMov ?? "VENTA").Trim().ToUpperInvariant()),
                AccessDb.P("@p5", referencia ?? ""),
                AccessDb.P("@p6", descripcion ?? ""),
                AccessDb.P("@p7", (double)cantidad),
                AccessDb.P("@p8", (double)precio),
                AccessDb.P("@p9", (double)importe),
                AccessDb.P("@p10", usuario ?? "")
            );
        }

        static void ApplyStock(AccessDb db, int empresaId, string tipoMov, string referencia, string descripcion, decimal cantidad, decimal precio)
        {
            // En vez de tocar RC_Articulos o stocks paralelos:
            // => impactamos SIEMPRE en el circuito único del almacén real (R_*).
            // Esto cierra la duplicidad del stock.

            var t = (tipoMov ?? "").Trim().ToUpperInvariant();
            var sign = +1m;

            if (t.Contains("VENT") || t.Contains("SAL")) sign = -1m;
            if (t.Contains("DEV")) sign = +1m;
            if (t.Contains("ENT")) sign = +1m;

            var delta = cantidad * sign;

            var repo = new RecambiosRepository(db);

            // tipo/origen para el ledger
            var origen = "DOC";
            var tipo = (t.Contains("VENT") ? "VENTA" :
                       t.Contains("SAL") ? "SALIDA" :
                       t.Contains("ENT") ? "ENTRADA" :
                       t.Contains("DEV") ? "DEVOL" : "DOC");

            repo.AddStockByReferencia(
                empresaId,
                referencia,
                descripcion,
                delta,
                tipo,
                origen,
                DateTime.Now,
                "" /* usuario: si quieres, pásalo desde el caller */,
                precioCoste: precio,
                precioVenta: precio
            );
        }


        private static string FindArticulosRealTable(AccessDb db)
        {
            var candidates = new[] { "RC_Articulos", "R_Articulos", "RECAMBIOS_ARTICULOS", "ARTICULOS_RECAMBIOS" };
            foreach (var t in candidates)
            {
                if (!RecambiosIntrospection.TableExists(db, t)) continue;
                try
                {
                    var meta = db.Query($"SELECT * FROM {RecambiosIntrospection.Bracket(t)} WHERE 1=0");
                    var refCol = RecambiosIntrospection.FindColumn(meta, "Referencia", "REFERENCIA", "Codigo", "CODIGO", "Ref", "REF");
                    var stockCol = RecambiosIntrospection.FindColumn(meta, "Stock", "STOCK", "Existencias", "EXISTENCIAS", "Cantidad", "CANTIDAD");
                    if (!string.IsNullOrWhiteSpace(refCol) && !string.IsNullOrWhiteSpace(stockCol))
                        return t;
                }
                catch { }
            }
            return "RC_Articulos";
        }

        private static long EnsurePreAsientoForDocumento(AccessDb db, int empresaId, long documentoId, DateTime fecha, decimal importe, string docKey, string usuario)
        {
            var existing = db.Query(
                "SELECT PreAsientoId FROM RC_DocPreAsientoMap WHERE EmpresaId=? AND DocumentoId=?",
                AccessDb.P("@p1", empresaId),
                AccessDb.P("@p2", documentoId));

            if (existing.Rows.Count > 0)
            {
                var preExisting = ToLong(existing.Rows[0]["PreAsientoId"]);

                // Asegurar líneas contables (reutiliza lógica del circuito Recambios)
                try
                {
                    if (preExisting > 0)
                    {
                        var psCfg = new LEGYAS.Config.ParametrosService(db);
                        psCfg.Ensure();

                        // tipoDoc clasifica (VENTA/ENTRADA/DEVOL/INVENT...)
                        LEGYAS.Recambios.RecambiosContableSyncService.InsertLineasRecambios(
                            db, empresaId, psCfg, preExisting,
                            docKey ?? "", importe,
                            "Recambios - " + (docKey ?? "")
                        );
                    }
                }
                catch { }

                // Trazabilidad directa en el origen (si existe columna)
                try
                {
                    db.ExecuteNonQuery(
                        "UPDATE RC_Documentos SET PreAsientoId=? WHERE Id=? AND EmpresaId=?",
                        AccessDb.P("@t1", preExisting),
                        AccessDb.P("@t2", documentoId),
                        AccessDb.P("@t3", empresaId)
                    );
                }
                catch { }

                return preExisting;
            }


            var preTable = RecambiosIntrospection.FindFirstExistingTable(db, "C_PreAsientos", "CT_PREASIENTOS", "C_PREASIENTOS");
            if (string.IsNullOrWhiteSpace(preTable))
                return 0;

            var meta = db.Query($"SELECT * FROM {RecambiosIntrospection.Bracket(preTable)} WHERE 1=0");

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
            if (!string.IsNullOrWhiteSpace(colOrigen)) { cols.Add(colOrigen); ps.Add(AccessDb.P("@p3", "RECAMBIOS")); }
            if (!string.IsNullOrWhiteSpace(colOrigenId)) { cols.Add(colOrigenId); ps.Add(AccessDb.P("@p4", documentoId)); }
            if (!string.IsNullOrWhiteSpace(colImporte)) { cols.Add(colImporte); ps.Add(AccessDb.P("@p5", (double)importe)); }
            if (!string.IsNullOrWhiteSpace(colEstado)) { cols.Add(colEstado); ps.Add(AccessDb.P("@p6", "PENDIENTE")); }
            if (!string.IsNullOrWhiteSpace(colDesc)) { cols.Add(colDesc); ps.Add(AccessDb.P("@p7", "Recambios - " + (docKey ?? ""))); }
            if (!string.IsNullOrWhiteSpace(colUsuario)) { cols.Add(colUsuario); ps.Add(AccessDb.P("@p8", usuario ?? "")); }

            if (cols.Count == 0) return 0;

            var colList = string.Join(",", cols.Select(RecambiosIntrospection.Bracket));
            var qList = string.Join(",", cols.Select(_ => "?"));

            db.Execute($"INSERT INTO {RecambiosIntrospection.Bracket(preTable)} ({colList}) VALUES ({qList})", ps.ToArray());

            long preId = 0;
            try
            {
                var idDt = db.Query("SELECT @@IDENTITY AS NewId");
                if (idDt.Rows.Count > 0) preId = ToLong(idDt.Rows[0]["NewId"]);
            }
            catch { preId = 0; }
            // ✅ Cierre de circuito: líneas contables (sin duplicar lógica)
            try
            {
                if (preId > 0)
                {
                    var psCfg = new LEGYAS.Config.ParametrosService(db);
                    psCfg.Ensure();

                    LEGYAS.Recambios.RecambiosContableSyncService.InsertLineasRecambios(
                        db, empresaId, psCfg, preId,
                        docKey ?? "", importe,
                        "Recambios - " + (docKey ?? "")
                    );
                }
            }
            catch { }

            // ✅ Trazabilidad directa (si existe columna)
            try
            {
                db.ExecuteNonQuery(
                    "UPDATE RC_Documentos SET PreAsientoId=? WHERE Id=? AND EmpresaId=?",
                    AccessDb.P("@t1", preId),
                    AccessDb.P("@t2", documentoId),
                    AccessDb.P("@t3", empresaId)
                );
            }
            catch { }

            db.Execute(
                "INSERT INTO RC_DocPreAsientoMap (EmpresaId, DocumentoId, PreAsientoId) VALUES (?,?,?)",
                AccessDb.P("@m1", empresaId),
                AccessDb.P("@m2", documentoId),
                AccessDb.P("@m3", preId));

            return preId;
        }

        private static long GetPreAsientoId(AccessDb db, int empresaId, long documentoId)
        {
            try
            {
                var dt = db.Query(
                    "SELECT PreAsientoId FROM RC_DocPreAsientoMap WHERE EmpresaId=? AND DocumentoId=?",
                    AccessDb.P("@p1", empresaId),
                    AccessDb.P("@p2", documentoId));

                return dt.Rows.Count > 0 ? ToLong(dt.Rows[0]["PreAsientoId"]) : 0;
            }
            catch { return 0; }
        }

        private static DataTable FilterEquals(DataTable dt, string col, string value)
        {
            var outDt = dt.Clone();
            foreach (DataRow r in dt.Rows)
            {
                var s = (Convert.ToString(r[col]) ?? "").Trim();
                if (s.Equals(value, StringComparison.OrdinalIgnoreCase))
                    outDt.ImportRow(r);
            }
            return outDt;
        }

        private static decimal ToDec(object v)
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

        private static long ToLong(object v)
        {
            if (v == null || v == DBNull.Value) return 0;
            long n;
            return long.TryParse(Convert.ToString(v), out n) ? n : 0;
        }
    }
}
