// Archivo: Recibos/ReciboPrintService.cs  (NUEVO)
using System;
using System.Data;
using System.Globalization;
using System.IO;
using iTextSharp.text;
using iTextSharp.text.pdf;
using LEGYAS.Config;
using LEGYAS.Data;

namespace LEGYAS.Recibos
{
    public static class ReciboPrintService
    {
        private sealed class EmpresaPrintInfo
        {
            public string Nombre = "";
            public string Cif = "";
            public string Direccion = "";
            public string CP = "";
            public string Poblacion = "";
            public string Provincia = "";
        }

        public static void ExportRecibosPdf(AccessDb db, long[] reciboIds, string filePath)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            if (reciboIds == null || reciboIds.Length == 0) throw new ArgumentException("No hay recibos seleccionados.");
            if (string.IsNullOrWhiteSpace(filePath)) throw new ArgumentNullException(nameof(filePath));

            var empresaId = TryEmpresaIdFromRecibo(db, reciboIds[0]);
            var emp = LoadEmpresaInfo(db, empresaId);

            using (var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.Read))
            using (var doc = new Document(PageSize.A4, 36, 36, 36, 36))
            {
                var writer = PdfWriter.GetInstance(doc, fs);
                writer.CloseStream = true;

                doc.Open();

                var fontTitle = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14);
                var fontH = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10);
                var fontN = FontFactory.GetFont(FontFactory.HELVETICA, 10);

                foreach (var id in reciboIds)
                {
                    var r = LoadReciboRow(db, id);
                    if (r == null) continue;

                    if (doc.PageNumber > 0)
                        doc.NewPage();

                    doc.Add(new Paragraph(emp.Nombre, fontTitle));
                    doc.Add(new Paragraph($"{emp.Direccion}  {emp.CP} {emp.Poblacion} ({emp.Provincia})", fontN));
                    doc.Add(new Paragraph($"CIF: {emp.Cif}", fontN));
                    doc.Add(Chunk.NEWLINE);

                    var serie = GetStr(r, "Serie", "");
                    var numero = GetLong(r, "Numero", 0);
                    var cliente = GetStr(r, "Cliente", "");
                    var concepto = GetStr(r, "Concepto", "");
                    var banco = GetStr(r, "Banco", "");
                    var importe = GetDec(r, "Importe", 0m);
                    var fecEm = GetDate(r, "FechaEmision", DateTime.Today);
                    var fecVc = GetDate(r, "FechaVencimiento", DateTime.Today);
                    var estado = GetStr(r, "Estado", "");

                    doc.Add(new Paragraph($"RECIBO {serie}-{numero:000000}", fontH));
                    doc.Add(new Paragraph($"Fecha emisión: {fecEm:dd/MM/yyyy}    Vencimiento: {fecVc:dd/MM/yyyy}", fontN));
                    doc.Add(new Paragraph($"Estado: {estado}", fontN));
                    doc.Add(Chunk.NEWLINE);

                    var t = new PdfPTable(2) { WidthPercentage = 100f };
                    t.SetWidths(new float[] { 25f, 75f });

                    AddRow(t, "Cliente", cliente, fontH, fontN);
                    AddRow(t, "Concepto", concepto, fontH, fontN);
                    AddRow(t, "Banco", banco, fontH, fontN);
                    AddRow(t, "Importe", importe.ToString("N2", CultureInfo.GetCultureInfo("es-ES")) + " €", fontH, fontN);

                    doc.Add(t);
                }

                doc.Close();
            }
        }

        private static void AddRow(PdfPTable t, string k, string v, Font fk, Font fv)
        {
            var c1 = new PdfPCell(new Phrase(k + ":", fk)) { Border = Rectangle.NO_BORDER, PaddingBottom = 6f };
            var c2 = new PdfPCell(new Phrase(v ?? "", fv)) { Border = Rectangle.NO_BORDER, PaddingBottom = 6f };
            t.AddCell(c1);
            t.AddCell(c2);
        }

        private static DataRow LoadReciboRow(AccessDb db, long id)
        {
            var dt = db.Query("SELECT * FROM REC_Recibos WHERE Id=?", AccessDb.P("@p1", id));
            if (dt.Rows.Count == 0) return null;
            return dt.Rows[0];
        }

        private static int TryEmpresaIdFromRecibo(AccessDb db, long reciboId)
        {
            try
            {
                var dt = db.Query("SELECT EmpresaId FROM REC_Recibos WHERE Id=?", AccessDb.P("@p1", reciboId));
                if (dt.Rows.Count == 0) return 1;
                return (int)GetLong(dt.Rows[0], "EmpresaId", 1);
            }
            catch { return 1; }
        }

        private static EmpresaPrintInfo LoadEmpresaInfo(AccessDb db, int empresaId)
        {
            var emp = new EmpresaPrintInfo();
            try
            {
                var ps = new ParametrosService(db);
                ps.Ensure();

                emp.Nombre = ps.GetString(empresaId, "EMPRESA_NOMBRE", "Empresa");
                emp.Cif = ps.GetString(empresaId, "EMPRESA_CIF", "");
                emp.Direccion = ps.GetString(empresaId, "EMPRESA_DIRECCION", "");
                emp.CP = ps.GetString(empresaId, "EMPRESA_CP", "");
                emp.Poblacion = ps.GetString(empresaId, "EMPRESA_POBLACION", "");
                emp.Provincia = ps.GetString(empresaId, "EMPRESA_PROVINCIA", "");
            }
            catch { }
            return emp;
        }

        private static string GetStr(DataRow r, string col, string def)
        {
            try
            {
                if (r.Table.Columns.Contains(col) && r[col] != DBNull.Value)
                {
                    var s = Convert.ToString(r[col]) ?? "";
                    return string.IsNullOrWhiteSpace(s) ? def : s;
                }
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

        private static DateTime GetDate(DataRow r, string col, DateTime def)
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
    }
}
