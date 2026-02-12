using System;
using System.Data;
using System.Data.OleDb;
using LEGYAS.Data;
using LEGYAS.Services;

namespace LEGYAS.Facturacion
{
    /// <summary>
    /// Cierre SIF (Veri*Factu / cadena hash):
    /// - RF se guarda en SAMOA.MDB (FC_RF)
    /// - La factura se marca INMUTABLE en la BD principal (FAC_Facturas)
    /// </summary>
    public static class SifCircuitService
    {
        private const string SAMOA = "SAMOA.MDB";

        public static void TryAplicarEnEmision(AccessDb db, int empresaId, long facturaId)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            if (empresaId <= 0) return;
            if (facturaId <= 0) return;

            // Config por empresa (SIF)
            var cfg = new FiscalConfigService().GetOrCreate(empresaId);
            if (cfg == null || !cfg.SifActivo) return;

            // Asegurar tablas SIF en SAMOA
            try { DbHelper.EnsureTablasSIF(); } catch { }

            // Cabecera factura (BD principal)
            var cab = db.Query("SELECT TOP 1 * FROM FAC_Facturas WHERE Id=?", AccessDb.P("@p1", facturaId));
            if (cab.Rows.Count == 0) throw new InvalidOperationException("Factura no existe.");

            var r0 = cab.Rows[0];
            if (ToBool(r0, "INMUTABLE", false)) return; // ya cerrada

            string serie = ToStr(r0, "Serie", "F");
            long numero = ToLong(r0, "Numero", 0);
            DateTime fecha = ToDate(r0, "Fecha", DateTime.Today);

            decimal baseImp = ToDec(r0, "Base", 0m);
            decimal ivaImp = ToDec(r0, "Iva", 0m);
            decimal total = ToDec(r0, "Total", 0m);

            if (numero <= 0)
                throw new InvalidOperationException("No se puede generar SIF: la factura no tiene número.");

            string numeroTexto = $"{serie}{numero}";

            // Datos emisor desde master (SAMOA: EMPRESAS)
            string nifEmisor = "";
            string nombreEmisor = "";
            try
            {
                var emp = DbHelper.GetEmpresaById(empresaId);
                if (emp != null)
                {
                    nifEmisor = Convert.ToString(emp["CIF"] ?? "") ?? "";
                    nombreEmisor = Convert.ToString(emp["NOMBRE"] ?? "") ?? "";
                }
            }
            catch { }

            // Modo: si hay certificado, consideramos VERIFACTU (preparado), si no NO_VERIFACTU.
            string modo = string.IsNullOrWhiteSpace(cfg.SifCertRuta) ? "NO_VERIFACTU" : "VERIFACTU";

            // Generar RF en SAMOA y guardar huella en factura
            using (var cn = DbHelper.OpenConnection(SAMOA))
            {
                using (var tx = cn.BeginTransaction())
                {
                    var sif = new SifService(empresaId, modo);
                    var res = sif.GenerarRfAltaFactura(
                        cn, tx,
                        facturaId,
                        serie,
                        numero,
                        numeroTexto,
                        fecha,
                        baseImp,
                        ivaImp,
                        total,
                        nifEmisor,
                        nombreEmisor
                    );

                    tx.Commit();

                    // Bloqueo (BD principal)
                    db.ExecuteNonQuery(
                        "UPDATE FAC_Facturas SET EMITIDA_RF_ID=?, EMITIDA_HASH=?, EMITIDA_QR=?, INMUTABLE=?, BLOQUEADA_DESDE=? WHERE Id=?",
                        AccessDb.P("@p1", res.RfId),
                        AccessDb.P("@p2", res.HashActual ?? ""),
                        AccessDb.P("@p3", res.QrText ?? ""),
                        AccessDb.P("@p4", true),
                        AccessDb.P("@p5", DateTime.Now),
                        AccessDb.P("@p6", facturaId)
                    );

                    // Log best-effort
                    try { new FiscalLogService().AddInfo(empresaId, "SIF", "RF_ALTA", facturaId, "RF generado y factura bloqueada."); } catch { }
                }
            }
        }

        private static string ToStr(DataRow r, string col, string def)
        {
            try
            {
                if (r.Table.Columns.Contains(col) && r[col] != DBNull.Value)
                    return Convert.ToString(r[col]) ?? def;
            }
            catch { }
            return def;
        }

        private static long ToLong(DataRow r, string col, long def)
        {
            try
            {
                if (r.Table.Columns.Contains(col) && r[col] != DBNull.Value)
                    return Convert.ToInt64(r[col]);
            }
            catch { }
            return def;
        }

        private static decimal ToDec(DataRow r, string col, decimal def)
        {
            try
            {
                if (r.Table.Columns.Contains(col) && r[col] != DBNull.Value)
                    return Convert.ToDecimal(r[col]);
            }
            catch { }
            return def;
        }

        private static DateTime ToDate(DataRow r, string col, DateTime def)
        {
            try
            {
                if (r.Table.Columns.Contains(col) && r[col] != DBNull.Value)
                    return Convert.ToDateTime(r[col]);
            }
            catch { }
            return def;
        }

        private static bool ToBool(DataRow r, string col, bool def)
        {
            try
            {
                if (!r.Table.Columns.Contains(col) || r[col] == DBNull.Value) return def;
                if (r[col] is bool b) return b;
                var s = Convert.ToString(r[col]) ?? "";
                if (s == "0") return false;
                if (s == "1") return true;
                if (bool.TryParse(s, out var bb)) return bb;
                if (int.TryParse(s, out var ii)) return ii != 0;
            }
            catch { }
            return def;
        }
    }
}
