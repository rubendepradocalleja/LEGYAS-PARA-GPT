// Archivo: Recambios/RecambiosFacturacionCircuitService.cs  (NUEVO)
// ✅ SALTO GIGANTE: circuito completo recambios -> albarán -> factura -> recibo -> cobro (+ PDFs)
// Principio clave: NO duplicamos lógica, usamos bridges/servicios ya existentes.
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using LEGYAS.Data;
using LEGYAS.Facturacion;
using LEGYAS.Recibos;

namespace LEGYAS.Recambios
{
    public static class RecambiosFacturacionCircuitService
    {
        /// <summary>
        /// Crea (si no existe) una factura desde una SALIDA de recambios.
        /// Idempotente: si ya existe FacturaId, devuelve la existente.
        /// </summary>
        public static long CrearFacturaDesdeSalida(
            AccessDb db,
            int empresaId,
            long salidaId,
            bool emitirFactura,
            bool crearRecibo,
            bool cobrarSiContado,
            string usuario = null)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            if (empresaId <= 0) throw new InvalidOperationException("EmpresaId inválido.");
            if (salidaId <= 0) throw new ArgumentException("salidaId inválido.", nameof(salidaId));

            // Asegurar esquemas (best-effort)
            try { RecambiosBootstrap.Ensure(db); } catch { }
            try { FacturacionBootstrap.Ensure(db); } catch { }
            try { RecibosCircuitService.Ensure(db); } catch { }

            // 1) Salida -> Albarán (borrador)
            var albaranId = new RecambiosSalidaAlbaranBridge(db).CreateAlbaranFromSalida(empresaId, salidaId, emitirAlbaran: false);

            // 2) Albarán -> Factura (+ Recibo / Cobro)
            var facturaId = CrearFacturaDesdeAlbaran(db, empresaId, albaranId, emitirFactura, crearRecibo, cobrarSiContado, usuario);

            // 3) Link salida->factura (best-effort)
            TryLinkSalidaFactura(db, salidaId, facturaId);

            return facturaId;
        }

        /// <summary>
        /// Crea (si no existe) una factura desde un ALBARÁN.
        /// Idempotente: si el albarán ya tiene FacturaId, lo devuelve.
        /// </summary>
        public static long CrearFacturaDesdeAlbaran(
            AccessDb db,
            int empresaId,
            long albaranId,
            bool emitirFactura,
            bool crearRecibo,
            bool cobrarSiContado,
            string usuario = null)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            if (empresaId <= 0) throw new InvalidOperationException("EmpresaId inválido.");
            if (albaranId <= 0) throw new ArgumentException("albaranId inválido.", nameof(albaranId));

            try { FacturacionBootstrap.Ensure(db); } catch { }
            try { RecibosCircuitService.Ensure(db); } catch { }

            // ¿ya facturado?
            long facturaExistente = TryGetFacturaIdFromAlbaran(db, albaranId);
            if (facturaExistente > 0)
            {
                if (emitirFactura) TryEmitirFactura(db, empresaId, facturaExistente);
                if (crearRecibo) TryCrearReciboYCobrar(db, empresaId, facturaExistente, usuario, cobrarSiContado);
                return facturaExistente;
            }

            // Construimos factura (DTO) desde albarán
            var factura = AlbaranFacturaBridge.BuildFacturaBorradorFromAlbaran(db, empresaId, albaranId);
            factura.AlbaranId = albaranId;

            // Defaults mostrador (VBSIR)
            if (string.IsNullOrWhiteSpace(factura.FormaPago)) factura.FormaPago = "CONTADO";
            if (string.IsNullOrWhiteSpace(factura.Tipo)) factura.Tipo = "RECAMBIOS";

            // Convertimos líneas a DataTable para que FacturacionService las persista
            var fs = new FacturasService(db);
            var dtLin = fs.BuildLineasTable();

            foreach (var ln in factura.Lineas)
            {
                if (ln == null) continue;
                if (ln.Cantidad == 0m) continue;

                var r = dtLin.NewRow();
                r["Id"] = 0L;
                r["ArticuloId"] = ln.ArticuloId;
                r["Concepto"] = ln.Concepto ?? "";
                r["Cantidad"] = ln.Cantidad;
                r["Precio"] = ln.PrecioUnitario;
                r["DtoPct"] = ln.DtoPct;
                r["IvaPct"] = ln.IvaPct;
                dtLin.Rows.Add(r);
            }

            long facturaId;
            using (var facSvc = new FacturacionService(db))
            {
                facturaId = facSvc.SaveBorrador(empresaId, factura, dtLin);
            }

            // Link albarán->factura
            try { AlbaranFacturaBridge.MarkAlbaranFacturado(db, albaranId, facturaId); } catch { }

            if (emitirFactura) TryEmitirFactura(db, empresaId, facturaId);
            if (crearRecibo) TryCrearReciboYCobrar(db, empresaId, facturaId, usuario, cobrarSiContado);

            return facturaId;
        }

        /// <summary>
        /// Export rápido: Factura + Recibo(s) a PDF (en TEMP) y abrir.
        /// </summary>
        public static void ExportarPdfFacturaYRecibo(AccessDb db, int empresaId, long facturaId)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            if (empresaId <= 0 || facturaId <= 0) return;

            try
            {
                var dir = Path.Combine(Path.GetTempPath(), "LEGYAS");
                Directory.CreateDirectory(dir);

                var facPdf = Path.Combine(dir, $"FACTURA_{empresaId}_{facturaId}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf");
                FacturaPrintService.ExportFacturaPdf(db, empresaId, facturaId, facPdf);
                FacturaPrintService.TryOpen(facPdf);
            }
            catch { }

            try
            {
                var recIds = GetRecibosIds(db, empresaId, facturaId);
                if (recIds.Length == 0) return;

                var dir = Path.Combine(Path.GetTempPath(), "LEGYAS");
                Directory.CreateDirectory(dir);

                var recPdf = Path.Combine(dir, $"RECIBOS_{empresaId}_{facturaId}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf");
                ReciboPrintService.ExportRecibosPdf(db, recIds, recPdf);
                FacturaPrintService.TryOpen(recPdf);
            }
            catch { }
        }

        // =========================================================
        // Helpers
        // =========================================================

        private static void TryEmitirFactura(AccessDb db, int empresaId, long facturaId)
        {
            try
            {
                var fs = new FacturasService(db);
                fs.Emitir(empresaId, facturaId);
            }
            catch { }
        }

        private static void TryCrearReciboYCobrar(AccessDb db, int empresaId, long facturaId, string usuario, bool cobrarSiContado)
        {
            try { RecibosCircuitService.TryCrearReciboDesdeFactura(db, empresaId, facturaId, usuario ?? ""); } catch { }

            if (!cobrarSiContado) return;

            // Si es contado, marcamos COBRADO los recibos asociados (best-effort)
            try
            {
                var ids = GetRecibosIds(db, empresaId, facturaId);
                if (ids.Length == 0) return;

                var svc = new RecibosService(db);
                foreach (var id in ids)
                    svc.CobrarRecibo(id, DateTime.Today);
            }
            catch { }
        }

        private static long TryGetFacturaIdFromAlbaran(AccessDb db, long albaranId)
        {
            try
            {
                var o = db.ExecuteScalar("SELECT FacturaId FROM ALB_Albaranes WHERE Id=?", AccessDb.P("@p1", albaranId));
                if (o == null || o == DBNull.Value) return 0;
                long n = 0; long.TryParse(Convert.ToString(o), out n);
                return n;
            }
            catch
            {
                return 0;
            }
        }

        private static long[] GetRecibosIds(AccessDb db, int empresaId, long facturaId)
        {
            try
            {
                var dt = db.Query(
                    "SELECT Id FROM REC_Recibos WHERE EmpresaId=? AND FacturaId=? ORDER BY Id",
                    AccessDb.P("@p1", empresaId),
                    AccessDb.P("@p2", facturaId)
                );

                var list = new List<long>();
                foreach (DataRow r in dt.Rows)
                {
                    if (r[0] == DBNull.Value) continue;
                    long id;
                    if (long.TryParse(Convert.ToString(r[0]), out id) && id > 0) list.Add(id);
                }
                return list.ToArray();
            }
            catch
            {
                return Array.Empty<long>();
            }
        }

        private static void TryLinkSalidaFactura(AccessDb db, long salidaId, long facturaId)
        {
            if (salidaId <= 0 || facturaId <= 0) return;

            // Best-effort: no falla si ya existe
            try { db.ExecuteNonQuery("ALTER TABLE R_Salidas ADD COLUMN FacturaId LONG"); } catch { }
            try
            {
                db.ExecuteNonQuery("UPDATE R_Salidas SET FacturaId=? WHERE Id=?",
                    AccessDb.P("@p1", facturaId),
                    AccessDb.P("@p2", salidaId));
            }
            catch { }
        }
    }
}
