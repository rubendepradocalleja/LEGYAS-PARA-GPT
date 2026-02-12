using System;
using System.Data;
using System.Globalization;
using System.IO;
using iTextSharp.text;
using iTextSharp.text.pdf;

namespace LEGYAS.Utils
{
    public static class PdfExport
    {
        public static void ExportDataTableToPdf(DataTable dt, string filePath, string titulo)
        {
            if (dt == null) throw new ArgumentNullException(nameof(dt));

            using (var fs = new FileStream(filePath, FileMode.Create))
            using (var doc = new Document(PageSize.A4.Rotate(), 20, 20, 20, 20))
            {
                PdfWriter.GetInstance(doc, fs);
                doc.Open();

                var fontTitle = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14);
                var fontHeader = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9);
                var fontCell = FontFactory.GetFont(FontFactory.HELVETICA, 9);

                if (!string.IsNullOrWhiteSpace(titulo))
                {
                    var p = new Paragraph(titulo, fontTitle) { SpacingAfter = 10f };
                    doc.Add(p);
                }

                var table = new PdfPTable(dt.Columns.Count) { WidthPercentage = 100f };

                for (int c = 0; c < dt.Columns.Count; c++)
                {
                    var cell = new PdfPCell(new Phrase(dt.Columns[c].ColumnName, fontHeader))
                    {
                        BackgroundColor = BaseColor.LIGHT_GRAY,
                        Padding = 5f
                    };
                    table.AddCell(cell);
                }

                foreach (DataRow row in dt.Rows)
                    for (int c = 0; c < dt.Columns.Count; c++)
                        table.AddCell(new PdfPCell(new Phrase(Convert.ToString(row[c], CultureInfo.CurrentCulture), fontCell)) { Padding = 4f });

                doc.Add(table);
                doc.Close();
            }
        }
    }
}
