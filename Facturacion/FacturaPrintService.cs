// Archivo: Facturacion/FacturaPrintService.cs  (REEMPLAZAR ENTERO)
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using iTextSharp.text;
using iTextSharp.text.pdf;
using LEGYAS.Config;
using LEGYAS.Data;

namespace LEGYAS.Facturacion
{
    public static class FacturaPrintService
    {
        private sealed class EmpresaPrintInfo
        {
            public string Nombre;
            public string Cif;
            public string Direccion;
            public string CP;
            public string Poblacion;
            public string Provincia;
            public string Telefono;
            public string Email;
            public string Web;
            public string LogoPath;

            public string Footer1;
            public string Footer2;
            public string NotaLegal;

            public string Iban;
            public string Bic;
        }

        public static void ExportFacturaPdf(AccessDb db, int empresaId, long facturaId, string filePath)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            if (empresaId <= 0) throw new InvalidOperationException("Empresa no seleccionada.");
            if (facturaId <= 0) throw new ArgumentException("facturaId inválido.", nameof(facturaId));

            // Asegurar esquema facturación
            try { FacturacionBootstrap.Ensure(db); } catch { }

            var emp = LoadEmpresaInfo(db, empresaId);
            var f = Factura.LoadFromDb(db, facturaId);
            var extra = LoadFacturaExtra(db, facturaId);

            Directory.CreateDirectory(Path.GetDirectoryName(filePath) ?? ".");

            using (var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write))
            using (var doc = new Document(PageSize.A4, 28, 28, 24, 26))
            {
                PdfWriter writer = PdfWriter.GetInstance(doc, fs);
                doc.Open();

                var fontTitle = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14);
                var fontH = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9);
                var font = FontFactory.GetFont(FontFactory.HELVETICA, 9);
                var fontSmall = FontFactory.GetFont(FontFactory.HELVETICA, 8);

                // ===== CABECERA (empresa + caja factura) =====
                var header = new PdfPTable(2) { WidthPercentage = 100f, SpacingAfter = 6f };
                header.SetWidths(new float[] { 62f, 38f });

                header.AddCell(MakeEmpresaCell(emp, fontTitle, font, fontSmall));
                header.AddCell(MakeFacturaBoxCell(f, extra, fontH, font, fontSmall));

                doc.Add(header);

                // ===== CAJA CLIENTE =====
                doc.Add(MakeClienteBox(f, fontH, font, fontSmall));

                // ===== TABLA LÍNEAS =====
                doc.Add(new Paragraph(" ", fontSmall));
                doc.Add(MakeLineasTable(f, fontH, fontSmall));

                // ===== TOTALES + DESGLOSE IVA =====
                doc.Add(new Paragraph(" ", fontSmall));
                doc.Add(MakeTotalesArea(f, fontH, font, fontSmall));

                // ===== OBSERVACIONES =====
                if (!string.IsNullOrWhiteSpace(f.Observaciones))
                {
                    doc.Add(new Paragraph(" ", fontSmall));
                    doc.Add(MakeObservacionesBox(f.Observaciones, fontH, fontSmall));
                }

                // ===== PIE (IBAN/Notas + QR/Hash) =====
                doc.Add(new Paragraph(" ", fontSmall));
                doc.Add(MakeFooter(emp, extra, writer, fontSmall));

                doc.Close();
            }
        }

        public static void TryOpen(string filePath)
        {
            try
            {
                if (!File.Exists(filePath)) return;
                Process.Start(new ProcessStartInfo { FileName = filePath, UseShellExecute = true });
            }
            catch { }
        }

        // =========================
        // Layout helpers (estilo VBSIR)
        // =========================

        private static PdfPCell MakeEmpresaCell(EmpresaPrintInfo emp, Font fontTitle, Font font, Font fontSmall)
        {
            var t = new PdfPTable(1) { WidthPercentage = 100f };
            t.DefaultCell.Border = Rectangle.NO_BORDER;

            // Logo (opcional)
            if (!string.IsNullOrWhiteSpace(emp.LogoPath) && File.Exists(emp.LogoPath))
            {
                try
                {
                    var img = Image.GetInstance(emp.LogoPath);
                    img.ScaleToFit(140f, 60f);
                    var cImg = new PdfPCell(img) { Border = Rectangle.NO_BORDER, PaddingBottom = 4f };
                    t.AddCell(cImg);
                }
                catch { }
            }

            t.AddCell(NoBorder(new Phrase((emp.Nombre ?? "").Trim(), fontTitle)));

            if (!string.IsNullOrWhiteSpace(emp.Cif))
                t.AddCell(NoBorder(new Phrase("CIF/NIF: " + emp.Cif.Trim(), font)));

            var dirLines = BuildEmpresaDireccionLines(emp);
            foreach (var s in dirLines)
                t.AddCell(NoBorder(new Phrase(s, font)));

            var contact = BuildEmpresaContactoLine(emp);
            if (!string.IsNullOrWhiteSpace(contact))
                t.AddCell(NoBorder(new Phrase(contact, fontSmall)));

            var outer = new PdfPCell(t)
            {
                Border = Rectangle.NO_BORDER,
                Padding = 2f
            };
            return outer;
        }

        private static PdfPCell MakeFacturaBoxCell(Factura f, Dictionary<string, string> extra, Font fontH, Font font, Font fontSmall)
        {
            var box = new PdfPTable(2) { WidthPercentage = 100f };
            box.SetWidths(new float[] { 45f, 55f });

            AddKV(box, "DOCUMENTO", "FACTURA", fontH, font);
            AddKV(box, "SERIE", (f.Serie ?? "F").Trim(), fontH, font);
            AddKV(box, "NÚMERO", f.Numero.ToString(CultureInfo.CurrentCulture), fontH, font);
            AddKV(box, "FECHA", f.Fecha.ToString("dd/MM/yyyy"), fontH, font);
            AddKV(box, "ESTADO", (f.Estado ?? "").Trim(), fontH, font);

            if (!string.IsNullOrWhiteSpace(f.Ref))
                AddKV(box, "REF", f.Ref.Trim(), fontH, font);

            // TicketBAI / SIF (si existe)
            var tbaiId = GetExtra(extra, "TBAI_ID");
            if (!string.IsNullOrWhiteSpace(tbaiId))
                AddKV(box, "TBAI ID", tbaiId, fontH, fontSmall);

            var hash = GetExtra(extra, "EMITIDA_HASH");
            if (!string.IsNullOrWhiteSpace(hash))
                AddKV(box, "HUELLA", TrimMiddle(hash, 42), fontH, fontSmall);

            var outer = new PdfPCell(box)
            {
                Border = Rectangle.BOX,
                BorderWidth = 1f,
                Padding = 6f
            };
            return outer;
        }

        private static IElement MakeClienteBox(Factura f, Font fontH, Font font, Font fontSmall)
        {
            var t = new PdfPTable(1) { WidthPercentage = 100f };

            var title = new PdfPCell(new Phrase("CLIENTE", fontH))
            {
                BackgroundColor = BaseColor.LIGHT_GRAY,
                Border = Rectangle.BOX,
                Padding = 5f
            };
            t.AddCell(title);

            var body = new PdfPTable(2) { WidthPercentage = 100f };
            body.SetWidths(new float[] { 15f, 85f });

            AddRow(body, "Nombre", (f.ClienteNombre ?? f.Cliente ?? "").Trim(), fontH, font);
            if (!string.IsNullOrWhiteSpace(f.ClienteNif)) AddRow(body, "CIF/NIF", f.ClienteNif.Trim(), fontH, font);

            // Si en el futuro guardáis dirección en FAC_Facturas, esto ya imprimirá.
            var dir = (f.ClienteDireccion ?? "").Trim();
            var cp = (f.ClienteCP ?? "").Trim();
            var pob = (f.ClientePoblacion ?? "").Trim();
            var pro = (f.ClienteProvincia ?? "").Trim();

            if (!string.IsNullOrWhiteSpace(dir)) AddRow(body, "Dirección", dir, fontH, font);
            var loc = BuildLocalidadLine(cp, pob, pro);
            if (!string.IsNullOrWhiteSpace(loc)) AddRow(body, "Localidad", loc, fontH, font);

            var bodyCell = new PdfPCell(body) { Border = Rectangle.BOX, Padding = 6f };
            t.AddCell(bodyCell);

            return t;
        }

        private static IElement MakeLineasTable(Factura f, Font fontH, Font fontSmall)
        {
            var tbl = new PdfPTable(7) { WidthPercentage = 100f };
            tbl.SetWidths(new float[] { 9f, 43f, 9f, 11f, 7f, 7f, 14f });

            AddH(tbl, "REF", fontH);
            AddH(tbl, "CONCEPTO", fontH);
            AddH(tbl, "CANT", fontH);
            AddH(tbl, "PRECIO", fontH);
            AddH(tbl, "DTO%", fontH);
            AddH(tbl, "IVA%", fontH);
            AddH(tbl, "IMPORTE", fontH);

            foreach (var ln in f.Lineas)
            {
                if (ln == null) continue;

                var refArt = ln.ArticuloId > 0 ? ln.ArticuloId.ToString(CultureInfo.CurrentCulture) : "";
                var concepto = (ln.Concepto ?? "").Trim();

                var qty = ln.Cantidad;
                var precio = ln.PrecioUnitario;
                var dto = ln.DtoPct;
                var ivaPct = ln.IvaPct;

                var baseLinea = Round2(qty * precio * (1m - (dto / 100m)));

                AddC(tbl, refArt, fontSmall);
                AddC(tbl, concepto, fontSmall);
                AddC(tbl, qty.ToString("0.##", CultureInfo.CurrentCulture), fontSmall, Element.ALIGN_RIGHT);
                AddC(tbl, precio.ToString("0.00", CultureInfo.CurrentCulture), fontSmall, Element.ALIGN_RIGHT);
                AddC(tbl, dto.ToString("0.##", CultureInfo.CurrentCulture), fontSmall, Element.ALIGN_RIGHT);
                AddC(tbl, ivaPct.ToString("0.##", CultureInfo.CurrentCulture), fontSmall, Element.ALIGN_RIGHT);
                AddC(tbl, baseLinea.ToString("0.00", CultureInfo.CurrentCulture), fontSmall, Element.ALIGN_RIGHT);
            }

            return tbl;
        }

        private static IElement MakeTotalesArea(Factura f, Font fontH, Font font, Font fontSmall)
        {
            var outer = new PdfPTable(2) { WidthPercentage = 100f };
            outer.SetWidths(new float[] { 58f, 42f });

            // Desglose IVA (izquierda)
            var ivaTable = new PdfPTable(3) { WidthPercentage = 100f };
            ivaTable.SetWidths(new float[] { 20f, 40f, 40f });

            AddH(ivaTable, "IVA%", fontH);
            AddH(ivaTable, "BASE", fontH);
            AddH(ivaTable, "CUOTA", fontH);

            var desglose = BuildIvaBreakdown(f);
            foreach (var row in desglose)
            {
                AddC(ivaTable, row.IvaPct.ToString("0.##", CultureInfo.CurrentCulture), fontSmall, Element.ALIGN_RIGHT);
                AddC(ivaTable, row.Base.ToString("0.00", CultureInfo.CurrentCulture), fontSmall, Element.ALIGN_RIGHT);
                AddC(ivaTable, row.Cuota.ToString("0.00", CultureInfo.CurrentCulture), fontSmall, Element.ALIGN_RIGHT);
            }

            if (desglose.Count == 0)
            {
                AddC(ivaTable, "—", fontSmall, Element.ALIGN_CENTER);
                AddC(ivaTable, "0.00", fontSmall, Element.ALIGN_RIGHT);
                AddC(ivaTable, "0.00", fontSmall, Element.ALIGN_RIGHT);
            }

            outer.AddCell(new PdfPCell(ivaTable) { Border = Rectangle.BOX, Padding = 6f });

            // Totales (derecha)
            var tot = new PdfPTable(2) { WidthPercentage = 100f };
            tot.SetWidths(new float[] { 55f, 45f });

            AddKV(tot, "BASE", f.Base.ToString("0.00", CultureInfo.CurrentCulture), fontH, font);
            AddKV(tot, "IVA", f.Iva.ToString("0.00", CultureInfo.CurrentCulture), fontH, font);
            AddKV(tot, "TOTAL", f.Total.ToString("0.00", CultureInfo.CurrentCulture), fontH, FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10));

            outer.AddCell(new PdfPCell(tot) { Border = Rectangle.BOX, Padding = 6f });

            return outer;
        }

        private static IElement MakeObservacionesBox(string obs, Font fontH, Font fontSmall)
        {
            var t = new PdfPTable(1) { WidthPercentage = 100f };

            t.AddCell(new PdfPCell(new Phrase("OBSERVACIONES", fontH))
            {
                BackgroundColor = BaseColor.LIGHT_GRAY,
                Border = Rectangle.BOX,
                Padding = 5f
            });

            t.AddCell(new PdfPCell(new Phrase((obs ?? "").Trim(), fontSmall))
            {
                Border = Rectangle.BOX,
                Padding = 6f
            });

            return t;
        }

        private static IElement MakeFooter(EmpresaPrintInfo emp, Dictionary<string, string> extra, PdfWriter writer, Font fontSmall)
        {
            var outer = new PdfPTable(2) { WidthPercentage = 100f };
            outer.SetWidths(new float[] { 70f, 30f });

            // Izquierda: IBAN + notas
            var left = new PdfPTable(1) { WidthPercentage = 100f };
            left.DefaultCell.Border = Rectangle.NO_BORDER;

            if (!string.IsNullOrWhiteSpace(emp.Iban))
                left.AddCell(NoBorder(new Phrase("IBAN: " + emp.Iban.Trim() + (string.IsNullOrWhiteSpace(emp.Bic) ? "" : "   BIC: " + emp.Bic.Trim()), fontSmall)));

            if (!string.IsNullOrWhiteSpace(emp.Footer1))
                left.AddCell(NoBorder(new Phrase(emp.Footer1.Trim(), fontSmall)));
            if (!string.IsNullOrWhiteSpace(emp.Footer2))
                left.AddCell(NoBorder(new Phrase(emp.Footer2.Trim(), fontSmall)));
            if (!string.IsNullOrWhiteSpace(emp.NotaLegal))
                left.AddCell(NoBorder(new Phrase(emp.NotaLegal.Trim(), fontSmall)));

            outer.AddCell(new PdfPCell(left) { Border = Rectangle.NO_BORDER, Padding = 2f });

            // Derecha: QR + hash (si existe)
            var right = new PdfPTable(1) { WidthPercentage = 100f };
            right.DefaultCell.Border = Rectangle.NO_BORDER;

            var qr = GetExtra(extra, "EMITIDA_QR");
            if (string.IsNullOrWhiteSpace(qr)) qr = GetExtra(extra, "TBAI_QR");

            if (!string.IsNullOrWhiteSpace(qr))
            {
                try
                {
                    var bc = new BarcodeQRCode(qr.Trim(), 120, 120, null);
                    var img = bc.GetImage();
                    img.ScaleToFit(90f, 90f);

                    right.AddCell(new PdfPCell(img) { Border = Rectangle.NO_BORDER, HorizontalAlignment = Element.ALIGN_RIGHT, PaddingBottom = 2f });
                }
                catch { }
            }

            var hash = GetExtra(extra, "EMITIDA_HASH");
            if (!string.IsNullOrWhiteSpace(hash))
                right.AddCell(new PdfPCell(new Phrase("Huella: " + TrimMiddle(hash.Trim(), 50), fontSmall))
                {
                    Border = Rectangle.NO_BORDER,
                    HorizontalAlignment = Element.ALIGN_RIGHT
                });

            outer.AddCell(new PdfPCell(right) { Border = Rectangle.NO_BORDER, Padding = 2f });

            return outer;
        }

        // =========================
        // Data helpers
        // =========================

        private static EmpresaPrintInfo LoadEmpresaInfo(AccessDb db, int empresaId)
        {
            var info = new EmpresaPrintInfo();

            // Nombre + CIF vienen del master SAMOA.MDB
            try
            {
                var r = LEGYAS.DbHelper.GetEmpresaById(empresaId);
                if (r != null)
                {
                    info.Nombre = Convert.ToString(r["NOMBRE"]) ?? "";
                    info.Cif = Convert.ToString(r["CIF"]) ?? "";
                }
            }
            catch { }

            // Parámetros (por empresa) para completar el “formato VBSIR”
            try
            {
                var ps = new ParametrosService(db);
                ps.Ensure();

                info.Direccion = ps.GetString(empresaId, "EMPRESA_DIRECCION", "");
                info.CP = ps.GetString(empresaId, "EMPRESA_CP", "");
                info.Poblacion = ps.GetString(empresaId, "EMPRESA_POBLACION", "");
                info.Provincia = ps.GetString(empresaId, "EMPRESA_PROVINCIA", "");
                info.Telefono = ps.GetString(empresaId, "EMPRESA_TELEFONO", "");
                info.Email = ps.GetString(empresaId, "EMPRESA_EMAIL", "");
                info.Web = ps.GetString(empresaId, "EMPRESA_WEB", "");
                info.LogoPath = ps.GetString(empresaId, "EMPRESA_LOGO_PATH", "");

                info.Footer1 = ps.GetString(empresaId, "FACTURA_FOOTER_1", "");
                info.Footer2 = ps.GetString(empresaId, "FACTURA_FOOTER_2", "");
                info.NotaLegal = ps.GetString(empresaId, "FACTURA_NOTA_LEGAL", "");

                // Reutilizamos SEPA creditor si ya lo tenéis
                info.Iban = ps.GetString(empresaId, "SEPA_CREDITOR_IBAN", "");
                info.Bic = ps.GetString(empresaId, "SEPA_CREDITOR_BIC", "");
            }
            catch { }

            if (string.IsNullOrWhiteSpace(info.Nombre))
                info.Nombre = global::LEGYAS.AppState.EmpresaNombre ?? "EMPRESA";

            return info;
        }

        private static Dictionary<string, string> LoadFacturaExtra(AccessDb db, long facturaId)
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            try
            {
                var dt = db.Query("SELECT * FROM FAC_Facturas WHERE Id=" + facturaId);
                if (dt.Rows.Count == 0) return d;
                var r = dt.Rows[0];

                // Campos que pueden existir según esquema
                PutIf(d, "EMITIDA_HASH", r, "EMITIDA_HASH");
                PutIf(d, "EMITIDA_QR", r, "EMITIDA_QR");

                PutIf(d, "TBAI_ID", r, "TBAI_ID");
                PutIf(d, "TBAI_QR", r, "TBAI_QR");

                PutIf(d, "SII_CSV", r, "SII_CSV");
            }
            catch { }

            return d;
        }

        private static void PutIf(Dictionary<string, string> d, string key, DataRow r, string col)
        {
            try
            {
                if (r.Table.Columns.Contains(col) && r[col] != DBNull.Value)
                {
                    var s = Convert.ToString(r[col]) ?? "";
                    if (!string.IsNullOrWhiteSpace(s))
                        d[key] = s;
                }
            }
            catch { }
        }

        private static string GetExtra(Dictionary<string, string> d, string key)
        {
            if (d == null) return "";
            string v;
            return d.TryGetValue(key, out v) ? (v ?? "") : "";
        }

        // =========================
        // Small utils
        // =========================

        private static PdfPCell NoBorder(Phrase p)
        {
            return new PdfPCell(p) { Border = Rectangle.NO_BORDER, Padding = 0f, PaddingBottom = 1.5f };
        }

        private static void AddH(PdfPTable t, string s, Font f)
        {
            t.AddCell(new PdfPCell(new Phrase(s ?? "", f))
            {
                BackgroundColor = BaseColor.LIGHT_GRAY,
                Padding = 5f
            });
        }

        private static void AddC(PdfPTable t, string s, Font f, int align = Element.ALIGN_LEFT)
        {
            t.AddCell(new PdfPCell(new Phrase(s ?? "", f))
            {
                Padding = 4f,
                HorizontalAlignment = align
            });
        }

        private static void AddKV(PdfPTable t, string k, string v, Font fk, Font fv)
        {
            t.AddCell(new PdfPCell(new Phrase(k ?? "", fk))
            {
                BackgroundColor = BaseColor.LIGHT_GRAY,
                Padding = 4f
            });
            t.AddCell(new PdfPCell(new Phrase(v ?? "", fv))
            {
                Padding = 4f
            });
        }

        private static void AddRow(PdfPTable t, string k, string v, Font fk, Font fv)
        {
            t.AddCell(new PdfPCell(new Phrase(k ?? "", fk)) { Border = Rectangle.NO_BORDER, Padding = 2f });
            t.AddCell(new PdfPCell(new Phrase(v ?? "", fv)) { Border = Rectangle.NO_BORDER, Padding = 2f });
        }

        private static List<string> BuildEmpresaDireccionLines(EmpresaPrintInfo emp)
        {
            var list = new List<string>();

            var dir = (emp.Direccion ?? "").Trim();
            if (!string.IsNullOrWhiteSpace(dir)) list.Add(dir);

            var loc = BuildLocalidadLine((emp.CP ?? "").Trim(), (emp.Poblacion ?? "").Trim(), (emp.Provincia ?? "").Trim());
            if (!string.IsNullOrWhiteSpace(loc)) list.Add(loc);

            return list;
        }

        private static string BuildLocalidadLine(string cp, string pob, string prov)
        {
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(cp)) parts.Add(cp);
            if (!string.IsNullOrWhiteSpace(pob)) parts.Add(pob);
            var s = string.Join(" ", parts).Trim();

            if (!string.IsNullOrWhiteSpace(prov))
            {
                if (s.Length > 0) s += " - " + prov.Trim();
                else s = prov.Trim();
            }
            return s;
        }

        private static string BuildEmpresaContactoLine(EmpresaPrintInfo emp)
        {
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(emp.Telefono)) parts.Add("T: " + emp.Telefono.Trim());
            if (!string.IsNullOrWhiteSpace(emp.Email)) parts.Add(emp.Email.Trim());
            if (!string.IsNullOrWhiteSpace(emp.Web)) parts.Add(emp.Web.Trim());
            return string.Join("   ", parts);
        }

        private sealed class IvaRow
        {
            public decimal IvaPct;
            public decimal Base;
            public decimal Cuota;
        }

        private static List<IvaRow> BuildIvaBreakdown(Factura f)
        {
            var map = new SortedDictionary<decimal, IvaRow>();

            foreach (var ln in f.Lineas)
            {
                if (ln == null) continue;

                var iva = ln.IvaPct;
                var baseLinea = Round2(ln.Cantidad * ln.PrecioUnitario * (1m - (ln.DtoPct / 100m)));

                IvaRow row;
                if (!map.TryGetValue(iva, out row))
                {
                    row = new IvaRow { IvaPct = iva, Base = 0m, Cuota = 0m };
                    map.Add(iva, row);
                }

                row.Base += baseLinea;
            }

            var list = new List<IvaRow>();
            foreach (var kv in map)
            {
                var r = kv.Value;
                r.Base = Round2(r.Base);
                r.Cuota = Round2(r.Base * (r.IvaPct / 100m));
                list.Add(r);
            }
            return list;
        }

        private static decimal Round2(decimal v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);

        private static string TrimMiddle(string s, int maxLen)
        {
            if (string.IsNullOrWhiteSpace(s)) return "";
            s = s.Trim();
            if (s.Length <= maxLen) return s;

            int keep = Math.Max(6, (maxLen - 3) / 2);
            return s.Substring(0, keep) + "..." + s.Substring(s.Length - keep);
        }
    }
}
