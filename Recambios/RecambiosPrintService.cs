// Archivo: Recambios/RecambiosPrintService.cs
using System;
using System.Data;
using System.Drawing;
using System.Drawing.Printing;
using System.Globalization;
using System.Windows.Forms;
using LEGYAS.Data;

namespace LEGYAS.Recambios
{
    public static class RecambiosPrintService
    {
        public static void PreviewDocumento(IWin32Window owner, long documentoId, string titulo = null)
        {
            var data = Load(documentoId);
            if (data == null) return;

            var st = new PrintState(data, titulo ?? "Recambios - Documento");
            using (var dlg = new PrintPreviewDialog())
            {
                dlg.Document = st.Doc;
                dlg.Width = 1200;
                dlg.Height = 800;
                dlg.ShowDialog(owner);
            }
        }

        public static void PrintDocumento(IWin32Window owner, long documentoId, string titulo = null)
        {
            var data = Load(documentoId);
            if (data == null) return;

            var st = new PrintState(data, titulo ?? "Recambios - Documento");
            using (var dlg = new PrintDialog())
            {
                dlg.Document = st.Doc;
                dlg.UseEXDialog = true;
                if (dlg.ShowDialog(owner) == DialogResult.OK)
                    st.Doc.Print();
            }
        }

        private static DocumentoData Load(long documentoId)
        {
            try
            {
                using (var db = OpenDbSmart())
                {
                    RecambiosDocBootstrap.Ensure(db);

                    var cab = db.Query("SELECT * FROM RC_Documentos WHERE Id=?", AccessDb.P("@p1", documentoId));
                    if (cab.Rows.Count == 0)
                    {
                        MessageBox.Show("Documento no encontrado.", "Imprimir", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return null;
                    }

                    var lines = db.Query(
                        "SELECT Referencia, Descripcion, Cantidad, Precio, Importe FROM RC_Movimientos WHERE DocumentoId=? ORDER BY Id",
                        AccessDb.P("@p1", documentoId)
                    );

                    return new DocumentoData { Cab = cab.Rows[0], Lineas = lines };
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Imprimir", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }
        }

        private static AccessDb OpenDbSmart()
        {
            if (DbSession.IsReady) return DbSession.OpenDb();
            return AccessDb.OpenMain();
        }

        private sealed class DocumentoData
        {
            public DataRow Cab;
            public DataTable Lineas;
        }

        private sealed class PrintState
        {
            private readonly DocumentoData _data;
            private readonly string _title;
            private int _lineIndex;

            public PrintDocument Doc { get; private set; }

            public PrintState(DocumentoData data, string title)
            {
                _data = data;
                _title = title;

                Doc = new PrintDocument();
                Doc.DocumentName = _title;
                Doc.PrintPage += PrintPage;
                _lineIndex = 0;
            }

            private void PrintPage(object sender, PrintPageEventArgs e)
            {
                var g = e.Graphics;
                var bounds = e.MarginBounds;

                using (var fontTitle = new Font("Segoe UI", 12f, FontStyle.Bold))
                using (var font = new Font("Segoe UI", 9f, FontStyle.Regular))
                using (var fontBold = new Font("Segoe UI", 9f, FontStyle.Bold))
                {
                    float y = bounds.Top;

                    g.DrawString(_title, fontTitle, Brushes.Black, bounds.Left, y);
                    y += fontTitle.GetHeight(g) + 6;

                    var tipo = Safe(_data.Cab, "TipoDoc");
                    var serie = Safe(_data.Cab, "Serie");
                    var num = Safe(_data.Cab, "Numero");
                    var fecha = SafeDate(_data.Cab, "Fecha");

                    var tercero = Safe(_data.Cab, "TerceroNombre");
                    var nif = Safe(_data.Cab, "TerceroNif");
                    var obs = Safe(_data.Cab, "Observ");
                    var total = SafeDec(_data.Cab, "Total");

                    g.DrawString("Documento: " + tipo + " " + serie + "-" + num, fontBold, Brushes.Black, bounds.Left, y); y += font.GetHeight(g) + 2;
                    g.DrawString("Fecha: " + fecha.ToString("dd/MM/yyyy"), font, Brushes.Black, bounds.Left, y); y += font.GetHeight(g) + 2;
                    if (!string.IsNullOrWhiteSpace(tercero)) { g.DrawString("Tercero: " + tercero, font, Brushes.Black, bounds.Left, y); y += font.GetHeight(g) + 2; }
                    if (!string.IsNullOrWhiteSpace(nif)) { g.DrawString("NIF: " + nif, font, Brushes.Black, bounds.Left, y); y += font.GetHeight(g) + 2; }
                    if (!string.IsNullOrWhiteSpace(obs)) { g.DrawString("Obs: " + obs, font, Brushes.Black, bounds.Left, y); y += font.GetHeight(g) + 4; }

                    y += 4;
                    g.DrawLine(Pens.Black, bounds.Left, y, bounds.Right, y);
                    y += 6;

                    float xRef = bounds.Left;
                    float xDesc = bounds.Left + 110;
                    float xCant = bounds.Right - 210;
                    float xPre = bounds.Right - 140;
                    float xImp = bounds.Right - 70;

                    g.DrawString("Ref", fontBold, Brushes.Black, xRef, y);
                    g.DrawString("Descripción", fontBold, Brushes.Black, xDesc, y);
                    g.DrawString("Cant", fontBold, Brushes.Black, xCant, y);
                    g.DrawString("Precio", fontBold, Brushes.Black, xPre, y);
                    g.DrawString("Importe", fontBold, Brushes.Black, xImp, y);
                    y += font.GetHeight(g) + 4;

                    g.DrawLine(Pens.Black, bounds.Left, y, bounds.Right, y);
                    y += 6;

                    while (_lineIndex < _data.Lineas.Rows.Count)
                    {
                        var r = _data.Lineas.Rows[_lineIndex];

                        var rf = Convert.ToString(r["Referencia"]) ?? "";
                        var ds = Convert.ToString(r["Descripcion"]) ?? "";
                        var ca = ToDec(r["Cantidad"]);
                        var pr = ToDec(r["Precio"]);
                        var im = ToDec(r["Importe"]);

                        if (y > bounds.Bottom - 80)
                        {
                            e.HasMorePages = true;
                            return;
                        }

                        g.DrawString(rf, font, Brushes.Black, xRef, y);
                        g.DrawString(TrimTo(ds, 60), font, Brushes.Black, xDesc, y);

                        g.DrawString(ca.ToString("N2"), font, Brushes.Black, xCant, y);
                        g.DrawString(pr.ToString("N2"), font, Brushes.Black, xPre, y);
                        g.DrawString(im.ToString("N2"), font, Brushes.Black, xImp, y);

                        y += font.GetHeight(g) + 2;
                        _lineIndex++;
                    }

                    y += 8;
                    g.DrawLine(Pens.Black, bounds.Left, y, bounds.Right, y);
                    y += 6;

                    g.DrawString("TOTAL:", fontBold, Brushes.Black, bounds.Right - 160, y);
                    g.DrawString(total.ToString("N2"), fontBold, Brushes.Black, bounds.Right - 70, y);

                    e.HasMorePages = false;
                    _lineIndex = 0;
                }
            }
        }

        private static string TrimTo(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = s.Replace("\r", " ").Replace("\n", " ").Trim();
            return s.Length <= max ? s : (s.Substring(0, max - 1) + "…");
        }

        private static string Safe(DataRow r, string col)
        {
            try { return r.Table.Columns.Contains(col) ? (Convert.ToString(r[col]) ?? "") : ""; }
            catch { return ""; }
        }

        private static DateTime SafeDate(DataRow r, string col)
        {
            try
            {
                if (!r.Table.Columns.Contains(col)) return DateTime.Today;
                if (r[col] is DateTime dt) return dt;
                DateTime x;
                return DateTime.TryParse(Convert.ToString(r[col]), out x) ? x : DateTime.Today;
            }
            catch { return DateTime.Today; }
        }

        private static decimal SafeDec(DataRow r, string col)
        {
            try { return r.Table.Columns.Contains(col) ? ToDec(r[col]) : 0m; }
            catch { return 0m; }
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
                return decimal.TryParse(Convert.ToString(v), NumberStyles.Any, CultureInfo.CurrentCulture, out n)
                    ? n
                    : (decimal.TryParse(Convert.ToString(v), NumberStyles.Any, CultureInfo.InvariantCulture, out n) ? n : 0m);
            }
            catch { return 0m; }
        }
    }
}
