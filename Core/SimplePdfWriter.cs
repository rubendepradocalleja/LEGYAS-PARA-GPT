using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Legyas.Core
{
    public static class SimplePdfWriter
    {
        public static void WriteMonospacePdf(string filePath, string[] lines)
        {
            if (string.IsNullOrWhiteSpace(filePath)) throw new ArgumentNullException(nameof(filePath));
            if (lines == null) lines = new string[0];

            // A4 horizontal: 842 x 595 pt
            const int pageW = 842;
            const int pageH = 595;

            const int marginL = 28;
            const int startY = 565;
            const int lineStep = 12;

            int maxLinesPerPage = (startY - 30) / lineStep; // margen inferior ~30
            if (maxLinesPerPage < 10) maxLinesPerPage = 10;

            var pages = Split(lines, maxLinesPerPage);

            // Encoding Windows-1252 para acentos (Courier Type1 suele aguantar)
            var enc = Encoding.GetEncoding(1252);

            using (var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write))
            {
                // Header PDF
                Write(enc, fs, "%PDF-1.4\n");

                var offsets = new List<long>();
                void Obj(int n, string content)
                {
                    offsets.Add(fs.Position);
                    Write(enc, fs, n.ToString() + " 0 obj\n");
                    Write(enc, fs, content);
                    if (!content.EndsWith("\n")) Write(enc, fs, "\n");
                    Write(enc, fs, "endobj\n");
                }

                // 1 Catalog
                // 2 Pages
                // 3.. pages objects + content objects
                // Font object fixed: we will use /F1 from each page resources (Type1 Courier)
                // We'll create:
                // 3: Font
                // then for each page:
                // page object + content object

                Obj(3, "<< /Type /Font /Subtype /Type1 /BaseFont /Courier >>");

                // Create page + content objects
                var kids = new List<int>();
                int objNum = 4;

                var contentObjNums = new List<int>();

                for (int p = 0; p < pages.Count; p++)
                {
                    int pageObj = objNum++;
                    int contObj = objNum++;

                    kids.Add(pageObj);
                    contentObjNums.Add(contObj);

                    // Page
                    var pageDict =
                        "<< /Type /Page " +
                        "/Parent 2 0 R " +
                        "/MediaBox [0 0 " + pageW + " " + pageH + "] " +
                        "/Resources << /Font << /F1 3 0 R >> >> " +
                        "/Contents " + contObj + " 0 R >>";

                    Obj(pageObj, pageDict);

                    // Content
                    var stream = BuildContentStream(pages[p], marginL, startY, lineStep);
                    var streamBytes = enc.GetBytes(stream);

                    var cont =
                        "<< /Length " + streamBytes.Length + " >>\n" +
                        "stream\n" +
                        stream +
                        "\nendstream";

                    Obj(contObj, cont);
                }

                // Pages object #2
                var kidsRef = new StringBuilder();
                foreach (var k in kids) kidsRef.Append(k).Append(" 0 R ");
                Obj(2, "<< /Type /Pages /Kids [ " + kidsRef.ToString() + "] /Count " + kids.Count + " >>");

                // Catalog #1
                Obj(1, "<< /Type /Catalog /Pages 2 0 R >>");

                // Xref
                long xrefPos = fs.Position;
                Write(enc, fs, "xref\n");
                Write(enc, fs, "0 " + (objNum) + "\n");
                Write(enc, fs, "0000000000 65535 f \n");

                // offsets list: we wrote objs 3, then each page obj+content, then 2, then 1
                // Need map by object number -> offset
                // We'll rebuild mapping: offsets are in order of creation: 3, 4,5, 6,7, ... , 2, 1
                // So build array size objNum
                var offByObj = new long[objNum];
                int idx = 0;
                offByObj[3] = offsets[idx++];

                for (int p = 0; p < kids.Count; p++)
                {
                    offByObj[4 + p * 2] = offsets[idx++];     // page
                    offByObj[5 + p * 2] = offsets[idx++];     // content
                }

                offByObj[2] = offsets[idx++]; // pages
                offByObj[1] = offsets[idx++]; // catalog

                for (int i = 1; i < objNum; i++)
                {
                    var off = offByObj[i];
                    Write(enc, fs, off.ToString("0000000000") + " 00000 n \n");
                }

                // Trailer
                Write(enc, fs, "trailer\n");
                Write(enc, fs, "<< /Size " + objNum + " /Root 1 0 R >>\n");
                Write(enc, fs, "startxref\n");
                Write(enc, fs, xrefPos.ToString() + "\n");
                Write(enc, fs, "%%EOF\n");
            }
        }

        private static string BuildContentStream(string[] pageLines, int marginL, int startY, int lineStep)
        {
            // Texto monoespaciado
            var sb = new StringBuilder();

            sb.Append("BT\n");
            sb.Append("/F1 9 Tf\n");
            sb.Append(lineStep + " TL\n");
            sb.Append(marginL + " " + startY + " Td\n");

            for (int i = 0; i < pageLines.Length; i++)
            {
                var line = EscapePdfText(pageLines[i] ?? "");
                sb.Append("(").Append(line).Append(") Tj\n");
                if (i != pageLines.Length - 1) sb.Append("T*\n");
            }

            sb.Append("ET");
            return sb.ToString();
        }

        private static string EscapePdfText(string s)
        {
            // Escapar \ ( ) y limpiar CR/LF
            s = s.Replace("\r", " ").Replace("\n", " ");
            s = s.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
            return s;
        }

        private static List<string[]> Split(string[] lines, int pageSize)
        {
            var pages = new List<string[]>();
            int i = 0;

            while (i < lines.Length)
            {
                int take = Math.Min(pageSize, lines.Length - i);
                var chunk = new string[take];
                Array.Copy(lines, i, chunk, 0, take);
                pages.Add(chunk);
                i += take;
            }

            if (pages.Count == 0) pages.Add(new string[] { "" });
            return pages;
        }

        private static void Write(Encoding enc, Stream s, string text)
        {
            var b = enc.GetBytes(text);
            s.Write(b, 0, b.Length);
        }
    }
}
