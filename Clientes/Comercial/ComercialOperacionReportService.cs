using iTextSharp.text;
using iTextSharp.text.pdf;
using LEGYAS.Comercial;
using LEGYAS.Data;
using System;
using System.Data;
using System.Data.OleDb;
using System.Diagnostics;
using System.Globalization;
using System.IO;

namespace LEGYAS.Clientes.Comercial
{
    /// <summary>
    /// Documentos comerciales 1:1 (estilo VBSIR) sin duplicar circuito:
    /// - Documento por transacción (propuesta/venta)
    /// - Ficha contable de la operación (preasiento/asiento si existe)
    /// </summary>
    public static class ComercialOperacionReportService
    {
        public static string EmitirDocumentoOperacionPdf(long operacionId, int empresaId)
        {
            using (var db = AccessDb.OpenMain())
            {
                // Aseguramos esquema comercial (V_Operaciones/V_OperacionLineas dependen de ComercialBootstrap)
                ComercialBootstrap.Ensure(db);

                var cab = GetOperacionCabecera(db, operacionId, empresaId);
                if (cab == null) throw new InvalidOperationException("No existe la operación o no pertenece a la empresa.");

                var lineas = GetOperacionLineas(db, operacionId, empresaId);

                var facturaId = ToLong(cab["FacturaId"]);
                var isPropuesta = facturaId <= 0;

                DataRow fac = null;
                if (!isPropuesta)
                    fac = GetFacturaCabecera(db, facturaId, empresaId);

                var outPath = BuildOutPath(isPropuesta ? "PropuestaOperacion" : "VentaVehiculo", operacionId);
                CreatePdfDocumento(outPath, cab, lineas, fac, empresaId);

                ShellOpen(outPath);
                return outPath;
            }
        }

        public static string EmitirFichaContableOperacionPdf(long operacionId, int empresaId)
        {
            using (var db = AccessDb.OpenMain())
            {
                ComercialBootstrap.Ensure(db);

                var cab = GetOperacionCabecera(db, operacionId, empresaId);
                if (cab == null) throw new InvalidOperationException("No existe la operación o no pertenece a la empresa.");

                var facturaId = ToLong(cab["FacturaId"]);
                if (facturaId <= 0)
                    throw new InvalidOperationException("La operación no está facturada. No hay ficha contable (aún).");

                var fac = GetFacturaCabecera(db, facturaId, empresaId);
                if (fac == null) throw new InvalidOperationException("No se encuentra la factura asociada.");

                var preAsientoId = ToLong(TryGet(fac, "PreAsientoId"));
                var asientoId = ToLong(TryGet(fac, "AsientoId"));

                var dtPre = preAsientoId > 0 ? TryGetPreAsiento(db, preAsientoId, empresaId) : null;
                var dtPreLin = preAsientoId > 0 ? TryGetPreAsientoLineas(db, preAsientoId) : null;

                DataTable dtAs = null, dtAsLin = null;
                if (asientoId > 0)
                {
                    // OJO: esto lee CT_* en SAMOA.MDB (circuito oficial)
                    try
                    {
                        using (var cn = DbHelper.OpenConnection("SAMOA.MDB"))
                        {
                            dtAs = TryQuery(cn, "SELECT * FROM CT_ASIENTOS WHERE Id = ?", new OleDbParameter("p1", OleDbType.Integer) { Value = (int)asientoId });
                            dtAsLin = TryQuery(cn, "SELECT * FROM CT_APUNTES WHERE AsientoId = ? ORDER BY Id", new OleDbParameter("p1", OleDbType.Integer) { Value = (int)asientoId });
                        }
                    }
                    catch
                    {
                        // Si SAMOA/CT_* varía, igualmente generamos ficha con lo que haya (preasiento).
                    }
                }

                var outPath = BuildOutPath("FichaContableOperacion", operacionId);
                CreatePdfFichaContable(outPath, cab, fac, dtPre, dtPreLin, dtAs, dtAsLin, empresaId);

                ShellOpen(outPath);
                return outPath;
            }
        }

        // ------------------------- QUERIES -------------------------

        private static DataRow GetOperacionCabecera(object db, long operacionId, int empresaId)
        {
            // JOIN obligatorio con V_Vehiculos para obtener matrícula/marca/modelo.
            // JOIN opcional con CLIENTES si existe (compatibilidad instalaciones sin CLIENTES).
            var hasClientes = AccessDbAdo.TableExists(db, "CLIENTES");

            string sql;
            if (hasClientes)
            {
                sql = @"
SELECT
    o.*,
    v.Matricula AS VehiculoMatricula,
    v.Marca AS VehiculoMarca,
    v.Modelo AS VehiculoModelo,
    c.NOMBRE AS ClienteNombre,
    c.CIF AS ClienteCif,
    c.DIRECCION AS ClienteDireccion
FROM (V_Operaciones AS o
      LEFT JOIN V_Vehiculos AS v ON v.Id=o.VehiculoId)
      LEFT JOIN CLIENTES AS c ON c.ID=o.ClienteId AND c.EMPRESA_ID=o.EmpresaId
WHERE o.Id=? AND o.EmpresaId=?";
            }
            else
            {
                sql = @"
SELECT
    o.*,
    v.Matricula AS VehiculoMatricula,
    v.Marca AS VehiculoMarca,
    v.Modelo AS VehiculoModelo,
    NULL AS ClienteNombre,
    NULL AS ClienteCif,
    NULL AS ClienteDireccion
FROM V_Operaciones AS o
LEFT JOIN V_Vehiculos AS v ON v.Id=o.VehiculoId
WHERE o.Id=? AND o.EmpresaId=?";
            }

            var dt = AccessDbAdo.Query(db,
                sql,
                AccessDbAdo.P("p1", OleDbType.Integer, (int)operacionId),
                AccessDbAdo.P("p2", OleDbType.Integer, empresaId));

            return dt.Rows.Count > 0 ? dt.Rows[0] : null;
        }


        private static DataTable GetOperacionLineas(object db, long operacionId, int empresaId)
        {
            // Nota: V_OperacionLineas ya añade EmpresaId en ComercialBootstrap
            return AccessDbAdo.Query(db,
                "SELECT * FROM V_OperacionLineas WHERE OperacionId = ? AND EmpresaId = ? ORDER BY Id",
                AccessDbAdo.P("p1", OleDbType.Integer, (int)operacionId),
                AccessDbAdo.P("p2", OleDbType.Integer, empresaId));
        }

        private static DataRow GetFacturaCabecera(object db, long facturaId, int empresaId)
        {
            var dt = AccessDbAdo.Query(db,
                "SELECT * FROM FAC_Facturas WHERE Id = ? AND EmpresaId = ?",
                AccessDbAdo.P("p1", OleDbType.Integer, (int)facturaId),
                AccessDbAdo.P("p2", OleDbType.Integer, empresaId));

            return dt.Rows.Count > 0 ? dt.Rows[0] : null;
        }

        private static DataTable TryGetPreAsiento(object db, long preAsientoId, int empresaId)
        {
            try
            {
                return AccessDbAdo.Query(db,
                    "SELECT * FROM C_PreAsientos WHERE Id = ? AND EmpresaId = ?",
                    AccessDbAdo.P("p1", OleDbType.Integer, (int)preAsientoId),
                    AccessDbAdo.P("p2", OleDbType.Integer, empresaId));
            }
            catch { return null; }
        }

        private static DataTable TryGetPreAsientoLineas(object db, long preAsientoId)
        {
            try
            {
                return AccessDbAdo.Query(db,
                    "SELECT * FROM C_PreAsientoLineas WHERE PreAsientoId = ? ORDER BY Id",
                    AccessDbAdo.P("p1", OleDbType.Integer, (int)preAsientoId));
            }
            catch { return null; }
        }

        private static DataTable TryQuery(OleDbConnection cn, string sql, params OleDbParameter[] ps)
        {
            try
            {
                using (var cmd = new OleDbCommand(sql, cn))
                {
                    if (ps != null && ps.Length > 0) cmd.Parameters.AddRange(ps);
                    using (var da = new OleDbDataAdapter(cmd))
                    {
                        var dt = new DataTable();
                        da.Fill(dt);
                        return dt;
                    }
                }
            }
            catch
            {
                return null;
            }
        }

        // ------------------------- PDF -------------------------

        private static void CreatePdfDocumento(string path, DataRow cab, DataTable lineas, DataRow fac, int empresaId)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));

            using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read))
            using (var doc = new Document(PageSize.A4, 36, 36, 36, 36))
            {
                var writer = PdfWriter.GetInstance(doc, fs);
                doc.Open();

                var fTitle = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14);
                var fH = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10);
                var fN = FontFactory.GetFont(FontFactory.HELVETICA, 10);

                var facturaId = ToLong(cab["FacturaId"]);
                var isPropuesta = facturaId <= 0;

                doc.Add(new Paragraph(isPropuesta ? "PROPUESTA DE OPERACIÓN EN VENTA" : "VENTA DE VEHÍCULO", fTitle));
                doc.Add(new Paragraph($"EmpresaId: {empresaId}", fN));
                doc.Add(new Paragraph(" ", fN));

                var t = new PdfPTable(2) { WidthPercentage = 100 };
                t.SetWidths(new float[] { 30, 70 });

                AddKV(t, "Operación", $"{cab["Id"]}", fH, fN);
                AddKV(t, "Fecha", FormatDate(TryGet(cab, "Fecha")), fH, fN);
                AddKV(t, "Tipo", $"{TryGet(cab, "Tipo")}", fH, fN);
                AddKV(t, "Estado", $"{TryGet(cab, "Estado")}", fH, fN);
                AddKV(t, "Vehículo", $"{TryGet(cab, "VehiculoMatricula")}  {TryGet(cab, "VehiculoMarca")} {TryGet(cab, "VehiculoModelo")}", fH, fN);
                AddKV(t, "ClienteId", $"{TryGet(cab, "ClienteId")}", fH, fN);
                AddKV(t, "Total", FormatMoney(TryGet(cab, "Total")), fH, fN);
                AddKV(t, "Margen", FormatMoney(TryGet(cab, "Margen")), fH, fN);

                if (fac != null)
                {
                    AddKV(t, "Factura", $"{TryGet(fac, "Serie")}-{TryGet(fac, "Numero")}  ({FormatDate(TryGet(fac, "Fecha"))})", fH, fN);
                }

                doc.Add(t);
                doc.Add(new Paragraph(" ", fN));

                doc.Add(new Paragraph("DETALLE / MEJORAS", fH));
                doc.Add(new Paragraph(" ", fN));

                var lt = new PdfPTable(5) { WidthPercentage = 100 };
                lt.SetWidths(new float[] { 12, 20, 36, 16, 16 });
                AddTH(lt, "Tipo", fH);
                AddTH(lt, "Ref", fH);
                AddTH(lt, "Concepto", fH);
                AddTH(lt, "Cantidad", fH);
                AddTH(lt, "Importe", fH);

                foreach (DataRow r in lineas.Rows)
                {
                    AddTD(lt, $"{TryGet(r, "TipoLinea")}", fN);
                    AddTD(lt, $"{TryGet(r, "Referencia")}", fN);
                    AddTD(lt, $"{TryGet(r, "Concepto")}", fN);
                    AddTDRight(lt, $"{TryGet(r, "Cantidad")}", fN);
                    AddTDRight(lt, FormatMoney(TryGet(r, "Importe")), fN);
                }

                doc.Add(lt);

                doc.Add(new Paragraph(" ", fN));
                doc.Add(new Paragraph("Documento generado por LEGYAS (circuito único).", FontFactory.GetFont(FontFactory.HELVETICA_OBLIQUE, 8)));

                doc.Close();
                writer.Close();
            }
        }

        private static void CreatePdfFichaContable(string path, DataRow op, DataRow fac, DataTable dtPre, DataTable dtPreLin, DataTable dtAs, DataTable dtAsLin, int empresaId)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));

            using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read))
            using (var doc = new Document(PageSize.A4, 36, 36, 36, 36))
            {
                var writer = PdfWriter.GetInstance(doc, fs);
                doc.Open();

                var fTitle = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14);
                var fH = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10);
                var fN = FontFactory.GetFont(FontFactory.HELVETICA, 10);

                doc.Add(new Paragraph("FICHA CONTABLE DE OPERACIÓN", fTitle));
                doc.Add(new Paragraph($"EmpresaId: {empresaId}", fN));
                doc.Add(new Paragraph(" ", fN));

                // Resumen operación/factura
                var t = new PdfPTable(2) { WidthPercentage = 100 };
                t.SetWidths(new float[] { 30, 70 });

                AddKV(t, "Operación", $"{op["Id"]}", fH, fN);
                AddKV(t, "Vehículo", $"{TryGet(op, "VehiculoMatricula")}  {TryGet(op, "VehiculoMarca")} {TryGet(op, "VehiculoModelo")}", fH, fN);

                AddKV(t, "FacturaId", $"{TryGet(fac, "Id")}", fH, fN);
                AddKV(t, "Factura", $"{TryGet(fac, "Serie")}-{TryGet(fac, "Numero")}  ({FormatDate(TryGet(fac, "Fecha"))})", fH, fN);
                AddKV(t, "Total factura", FormatMoney(TryGet(fac, "Total")), fH, fN);

                AddKV(t, "PreAsientoId", $"{TryGet(fac, "PreAsientoId")}", fH, fN);
                AddKV(t, "AsientoId", $"{TryGet(fac, "AsientoId")}", fH, fN);

                doc.Add(t);
                doc.Add(new Paragraph(" ", fN));

                // PREASIENTO
                doc.Add(new Paragraph("PRE-ASIENTO (C_*)", fH));
                if (dtPre != null && dtPre.Rows.Count > 0)
                {
                    doc.Add(new Paragraph($"Fecha: {FormatDate(TryGet(dtPre.Rows[0], "Fecha"))}   Concepto: {TryGet(dtPre.Rows[0], "Concepto")}", fN));
                }
                else
                {
                    doc.Add(new Paragraph("No disponible.", fN));
                }

                if (dtPreLin != null && dtPreLin.Rows.Count > 0)
                {
                    doc.Add(new Paragraph(" ", fN));
                    var lt = new PdfPTable(4) { WidthPercentage = 100 };
                    lt.SetWidths(new float[] { 25, 45, 15, 15 });
                    AddTH(lt, "Cuenta", fH);
                    AddTH(lt, "Concepto", fH);
                    AddTH(lt, "Debe", fH);
                    AddTH(lt, "Haber", fH);

                    foreach (DataRow r in dtPreLin.Rows)
                    {
                        AddTD(lt, $"{TryGet(r, "Cuenta")}", fN);
                        AddTD(lt, $"{TryGet(r, "Concepto")}", fN);
                        AddTDRight(lt, FormatMoney(TryGet(r, "Debe")), fN);
                        AddTDRight(lt, FormatMoney(TryGet(r, "Haber")), fN);
                    }
                    doc.Add(lt);
                }

                doc.Add(new Paragraph(" ", fN));

                // ASIENTO (CT_*)
                doc.Add(new Paragraph("ASIENTO OFICIAL (CT_*)", fH));
                if (dtAs != null && dtAs.Rows.Count > 0)
                {
                    doc.Add(new Paragraph($"Fecha: {FormatDate(TryGet(dtAs.Rows[0], "Fecha"))}   Concepto: {TryGet(dtAs.Rows[0], "Concepto")}", fN));
                }
                else
                {
                    doc.Add(new Paragraph("No disponible (o SAMOA/CT_* no accesible).", fN));
                }

                if (dtAsLin != null && dtAsLin.Rows.Count > 0)
                {
                    doc.Add(new Paragraph(" ", fN));
                    var lt = new PdfPTable(4) { WidthPercentage = 100 };
                    lt.SetWidths(new float[] { 25, 45, 15, 15 });
                    AddTH(lt, "Cuenta", fH);
                    AddTH(lt, "Concepto", fH);
                    AddTH(lt, "Debe", fH);
                    AddTH(lt, "Haber", fH);

                    foreach (DataRow r in dtAsLin.Rows)
                    {
                        AddTD(lt, $"{TryGet(r, "Cuenta")}", fN);
                        AddTD(lt, $"{TryGet(r, "Concepto")}", fN);
                        AddTDRight(lt, FormatMoney(TryGet(r, "Debe")), fN);
                        AddTDRight(lt, FormatMoney(TryGet(r, "Haber")), fN);
                    }
                    doc.Add(lt);
                }

                doc.Add(new Paragraph(" ", fN));
                doc.Add(new Paragraph("Documento generado por LEGYAS (circuito único).", FontFactory.GetFont(FontFactory.HELVETICA_OBLIQUE, 8)));

                doc.Close();
                writer.Close();
            }
        }

        private static void AddKV(PdfPTable t, string k, string v, Font fk, Font fv)
        {
            var c1 = new PdfPCell(new Phrase(k, fk)) { Border = Rectangle.NO_BORDER, PaddingBottom = 4 };
            var c2 = new PdfPCell(new Phrase(v ?? "", fv)) { Border = Rectangle.NO_BORDER, PaddingBottom = 4 };
            t.AddCell(c1);
            t.AddCell(c2);
        }

        private static void AddTH(PdfPTable t, string txt, Font f)
        {
            var c = new PdfPCell(new Phrase(txt, f)) { BackgroundColor = new BaseColor(240, 240, 240), Padding = 4 };
            t.AddCell(c);
        }

        private static void AddTD(PdfPTable t, string txt, Font f)
        {
            t.AddCell(new PdfPCell(new Phrase(txt ?? "", f)) { Padding = 4 });
        }

        private static void AddTDRight(PdfPTable t, string txt, Font f)
        {
            t.AddCell(new PdfPCell(new Phrase(txt ?? "", f)) { Padding = 4, HorizontalAlignment = Element.ALIGN_RIGHT });
        }

        // ------------------------- UTILS -------------------------

        private static string BuildOutPath(string prefix, long operacionId)
        {
            var dir = Path.Combine(Path.GetTempPath(), "LEGYAS", "ComercialDocs");
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, $"{prefix}_Op{operacionId}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf");
        }

        private static void ShellOpen(string path)
        {
            try
            {
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }
            catch
            {
                // silencioso: el PDF ya está generado
            }
        }

        private static object TryGet(DataRow r, string col)
        {
            if (r == null) return null;
            if (!r.Table.Columns.Contains(col)) return null;
            return r[col];
        }

        private static long ToLong(object v)
        {
            if (v == null || v == DBNull.Value) return 0;
            if (v is int i) return i;
            if (v is long l) return l;
            long.TryParse(Convert.ToString(v, CultureInfo.InvariantCulture), out var x);
            return x;
        }

        private static string FormatDate(object v)
        {
            if (v == null || v == DBNull.Value) return "";
            if (v is DateTime dt) return dt.ToString("dd/MM/yyyy");
            DateTime.TryParse(Convert.ToString(v), out var x);
            return x == default ? Convert.ToString(v) : x.ToString("dd/MM/yyyy");
        }

        private static string FormatMoney(object v)
        {
            if (v == null || v == DBNull.Value) return "0,00";
            if (v is decimal d) return d.ToString("N2");
            if (v is double db) return db.ToString("N2");
            if (decimal.TryParse(Convert.ToString(v, CultureInfo.InvariantCulture), NumberStyles.Any, CultureInfo.InvariantCulture, out var x))
                return x.ToString("N2");
            if (decimal.TryParse(Convert.ToString(v), NumberStyles.Any, CultureInfo.CurrentCulture, out var y))
                return y.ToString("N2");
            return Convert.ToString(v);
        }
    }
}
