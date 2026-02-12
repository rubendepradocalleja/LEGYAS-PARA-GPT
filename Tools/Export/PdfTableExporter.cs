using System;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Text;

namespace LEGYAS.Tools.Export
{
    public sealed class PdfExportOptions
    {
        public bool Landscape { get; set; } = true;
        public float Margin { get; set; } = 36f; // 0.5 inch
        public CultureInfo Culture { get; set; } = CultureInfo.GetCultureInfo("es-ES");
    }

    public static class PdfTableExporter
    {
        public static void Export(DataTable dt, ReportLayout layout, string filePath, PdfExportOptions opt = null)
        {
            if (dt == null) throw new ArgumentNullException(nameof(dt));
            if (layout == null) throw new ArgumentNullException(nameof(layout));
            if (string.IsNullOrWhiteSpace(filePath)) throw new ArgumentException("filePath vacío.");

            opt = opt ?? new PdfExportOptions();

            // A4 points: 595x842
            float pageW = opt.Landscape ? 842f : 595f;
            float pageH = opt.Landscape ? 595f : 842f;

            float m = opt.Margin;
            float usableW = pageW - 2 * m;
            float usableH = pageH - 2 * m;

            // Columnas
            var cols = layout.Columns.Where(c => dt.Columns.Contains(c.Name)).ToList();
            if (cols.Count == 0)
            {
                cols = dt.Columns.Cast<DataColumn>()
                    .Select(c => new ReportColumn { Name = c.ColumnName, Header = c.ColumnName, WidthWeight = 1f })
                    .ToList();
            }

            float sumW = cols.Sum(c => c.WidthWeight <= 0 ? 1f : c.WidthWeight);
            var colW = cols.Select(c => usableW * ((c.WidthWeight <= 0 ? 1f : c.WidthWeight) / sumW)).ToArray();

            // Tipografía / layout
            float titleSize = 14f;
            float subSize = 10f;
            float headSize = 9f;
            float bodySize = 9f;
            float lineH = 12f;

            float headerBlockH = 44f;
            float tableHeadH = 18f;

            int rowsPerPage = (int)Math.Floor((usableH - headerBlockH - tableHeadH - 20f) / lineH);
            if (rowsPerPage < 5) rowsPerPage = 5;

            int totalRows = dt.Rows.Count;
            int pagesCount = (int)Math.Ceiling(totalRows / (double)rowsPerPage);
            if (pagesCount < 1) pagesCount = 1;

            // -----------------------------------------------------------------
            // PDF objects plan (para Parent/Kids perfecto):
            //  1: Font Regular (Helvetica)
            //  2: Font Bold (Helvetica-Bold)
            //  3..(3+pagesCount*2-1): [Content, Page] por cada página
            //  pagesObj = 3 + pagesCount*2
            //  catalogObj = pagesObj + 1
            // -----------------------------------------------------------------
            var w = new PdfSimpleWriter();

            int fontRegularObj = w.AddObject("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>");       // obj 1
            int fontBoldObj = w.AddObject("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold >>");    // obj 2

            int pagesObjNum = 3 + pagesCount * 2;

            // Crear páginas
            for (int p = 0; p < pagesCount; p++)
            {
                int start = p * rowsPerPage;
                int end = Math.Min(totalRows, start + rowsPerPage);

                var sb = new StringBuilder();
                sb.Append("q\n");

                float yTop = pageH - m;

                DrawText(sb, bold: true, titleSize, m, yTop - 18f, layout.Title ?? "");
                if (!string.IsNullOrWhiteSpace(layout.Subtitle))
                    DrawText(sb, bold: false, subSize, m, yTop - 34f, layout.Subtitle ?? "");

                DrawTextRight(sb, bold: false, 8f, pageW - m, yTop - 18f, $"Página {p + 1}/{pagesCount}");

                float y = yTop - headerBlockH;

                // header lines
                DrawLine(sb, m, y, pageW - m, y);
                DrawLine(sb, m, y - tableHeadH, pageW - m, y - tableHeadH);

                // header cells
                float cx = m;
                for (int i = 0; i < cols.Count; i++)
                {
                    DrawLine(sb, cx, y, cx, y - tableHeadH);
                    var h = cols[i].Header ?? cols[i].Name;
                    DrawTextClipped(sb, bold: true, headSize, cx + 2f, y - 13f, h, colW[i] - 4f);
                    cx += colW[i];
                }
                DrawLine(sb, cx, y, cx, y - tableHeadH);

                // body
                float rowY = y - tableHeadH;
                for (int r = start; r < end; r++)
                {
                    var dr = dt.Rows[r];
                    float rowTop = rowY - (r - start) * lineH;
                    float rowBot = rowTop - lineH;

                    DrawLine(sb, m, rowBot, pageW - m, rowBot);

                    float cellX = m;
                    for (int c = 0; c < cols.Count; c++)
                    {
                        DrawLine(sb, cellX, rowTop, cellX, rowBot);

                        var col = cols[c];
                        var s = FormatCell(dr[col.Name], col.Format, opt.Culture);

                        if (col.Align == CellAlign.Right)
                            DrawTextRightClipped(sb, bold: false, bodySize, cellX + colW[c] - 2f, rowBot + 3f, s, colW[c] - 4f);
                        else if (col.Align == CellAlign.Center)
                            DrawTextCenterClipped(sb, bold: false, bodySize, cellX + (colW[c] / 2f), rowBot + 3f, s, colW[c] - 4f);
                        else
                            DrawTextClipped(sb, bold: false, bodySize, cellX + 2f, rowBot + 3f, s, colW[c] - 4f);

                        cellX += colW[c];
                    }
                    DrawLine(sb, cellX, rowTop, cellX, rowBot);
                }

                sb.Append("Q\n");
                var content = sb.ToString();

                // Content object
                int contentObj = w.AddObject($"<< /Length {Encoding.ASCII.GetByteCount(content)} >>\nstream\n{content}endstream");

                // Page object (Parent correcto)
                int pageObj = w.AddObject(
                    $"<< /Type /Page /Parent {pagesObjNum} 0 R /MediaBox [0 0 {pageW} {pageH}] " +
                    $"/Resources << /Font << /F1 {fontRegularObj} 0 R /F2 {fontBoldObj} 0 R >> >> " +
                    $"/Contents {contentObj} 0 R >>"
                );
            }

            // Pages object (Kids correctos)
            var firstPageObj = 4; // (obj3=content1, obj4=page1)
            var kids = string.Join(" ", Enumerable.Range(0, pagesCount).Select(i => $"{(firstPageObj + i * 2)} 0 R"));
            int pagesObj = w.AddObject($"<< /Type /Pages /Count {pagesCount} /Kids [ {kids} ] >>");

            // Catalog
            int catalogObj = w.AddObject($"<< /Type /Catalog /Pages {pagesObj} 0 R >>");

            w.Save(filePath, catalogObj);
        }

        private static string FormatCell(object v, string fmt, CultureInfo ci)
        {
            if (v == null || v == DBNull.Value) return "";
            if (v is DateTime d) return string.IsNullOrWhiteSpace(fmt) ? d.ToString("dd/MM/yyyy", ci) : d.ToString(fmt, ci);
            if (v is bool b) return b ? "Sí" : "No";
            if (v is decimal dec) return string.IsNullOrWhiteSpace(fmt) ? dec.ToString(ci) : dec.ToString(fmt, ci);
            if (v is double dbl) return string.IsNullOrWhiteSpace(fmt) ? dbl.ToString(ci) : dbl.ToString(fmt, ci);
            return Convert.ToString(v, ci) ?? "";
        }

        private static string ClipByApproxWidth(string s, float size, float maxW)
        {
            if (string.IsNullOrEmpty(s)) return "";
            float approx = s.Length * (size * 0.52f);
            if (approx <= maxW) return s;

            int maxChars = Math.Max(1, (int)Math.Floor(maxW / (size * 0.52f)));
            if (maxChars <= 1) return "…";
            if (maxChars >= s.Length) return s;
            return s.Substring(0, Math.Max(1, maxChars - 1)) + "…";
        }

        private static void DrawText(StringBuilder sb, bool bold, float size, float x, float y, string text)
        {
            text = PdfText.Escape(text ?? "");
            sb.Append("BT ");
            sb.Append($"/F{(bold ? 2 : 1)} {size} Tf ");
            sb.Append($"{x:0.##} {y:0.##} Td ({text}) Tj ET\n");
        }

        private static void DrawTextRight(StringBuilder sb, bool bold, float size, float xRight, float y, string text)
        {
            var t = text ?? "";
            float approxW = t.Length * (size * 0.52f);
            DrawText(sb, bold, size, Math.Max(0, xRight - approxW), y, t);
        }

        private static void DrawTextClipped(StringBuilder sb, bool bold, float size, float x, float y, string text, float maxW)
        {
            var t = (text ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
            t = ClipByApproxWidth(t, size, maxW);
            DrawText(sb, bold, size, x, y, t);
        }

        private static void DrawTextRightClipped(StringBuilder sb, bool bold, float size, float xRight, float y, string text, float maxW)
        {
            var t = (text ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
            t = ClipByApproxWidth(t, size, maxW);
            float approxW = t.Length * (size * 0.52f);
            DrawText(sb, bold, size, xRight - approxW, y, t);
        }

        private static void DrawTextCenterClipped(StringBuilder sb, bool bold, float size, float xCenter, float y, string text, float maxW)
        {
            var t = (text ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
            t = ClipByApproxWidth(t, size, maxW);
            float approxW = t.Length * (size * 0.52f);
            DrawText(sb, bold, size, xCenter - approxW / 2f, y, t);
        }

        private static void DrawLine(StringBuilder sb, float x1, float y1, float x2, float y2)
        {
            sb.Append($"{x1:0.##} {y1:0.##} m {x2:0.##} {y2:0.##} l S\n");
        }
    }
}
