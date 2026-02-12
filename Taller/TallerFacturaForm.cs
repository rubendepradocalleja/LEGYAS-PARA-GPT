// Archivo: Taller/TallerFacturaForm.cs
using System;
using System.Data;
using System.Drawing;
using System.Drawing.Printing;
using System.Globalization;
using System.Windows.Forms;
using LEGYAS.Data;

namespace LEGYAS.Taller
{
    public partial class TallerFacturaForm : Form
    {
        private long _facturaId;
        private Label _lblCab;
        private DataGridView _grid;
        private Label _lblTotal;
        private Button _btnPreview;
        private Button _btnPrint;
        private Button _btnCerrar;

        private DataRow _cab;
        private DataTable _lines;

        public TallerFacturaForm(long facturaId)
        {
            _facturaId = facturaId;

            Text = "Taller - Factura";
            Width = 1100;
            Height = 720;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            LoadData();
        }

        private static AccessDb OpenDbSmart()
        {
            if (DbSession.IsReady) return DbSession.OpenDb();
            return AccessDb.OpenMain();
        }

        private void BuildUi()
        {
            var top = new Panel { Dock = DockStyle.Top, Height = 64 };
            _lblCab = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(10) };
            top.Controls.Add(_lblCab);

            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, Padding = new Padding(8) };

            _btnPreview = new Button { Text = "Vista previa", Width = 110 };
            _btnPreview.Click += (s, e) => Preview();

            _btnPrint = new Button { Text = "Imprimir", Width = 100 };
            _btnPrint.Click += (s, e) => Print();

            _btnCerrar = new Button { Text = "Cerrar", Width = 100 };
            _btnCerrar.Click += (s, e) => Close();

            bar.Controls.Add(_btnPreview);
            bar.Controls.Add(_btnPrint);
            bar.Controls.Add(_btnCerrar);

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells
            };

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 34 };
            _lblTotal = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight, Padding = new Padding(0, 0, 12, 0) };
            bottom.Controls.Add(_lblTotal);

            Controls.Add(_grid);
            Controls.Add(bottom);
            Controls.Add(bar);
            Controls.Add(top);
        }

        private void LoadData()
        {
            using (var db = OpenDbSmart())
            {
                TallerBootstrap.Ensure(db);

                _cab = TallerService.GetFactura(db, _facturaId);
                _lines = TallerService.GetFacturaLineas(db, _facturaId);

                _grid.DataSource = _lines;

                var serie = Convert.ToString(_cab["Serie"]) ?? "A";
                var num = Convert.ToString(_cab["Numero"]) ?? "";
                var fecha = (_cab["Fecha"] is DateTime d) ? d : DateTime.Today;
                var cli = Convert.ToString(_cab["ClienteNombre"]) ?? "";
                var tot = ToDec(_cab["Total"]);

                _lblCab.Text = "FAC " + serie + "-" + num + "  |  " + fecha.ToString("dd/MM/yyyy") + "  |  " + cli;
                _lblTotal.Text = "TOTAL: " + tot.ToString("N2");
            }
        }

        private void Preview()
        {
            var st = new PrintState(_cab, _lines);
            using (var dlg = new PrintPreviewDialog())
            {
                dlg.Document = st.Doc;
                dlg.Width = 1200;
                dlg.Height = 800;
                dlg.ShowDialog(this);
            }
        }

        private void Print()
        {
            var st = new PrintState(_cab, _lines);
            using (var dlg = new PrintDialog())
            {
                dlg.Document = st.Doc;
                dlg.UseEXDialog = true;
                if (dlg.ShowDialog(this) == DialogResult.OK)
                    st.Doc.Print();
            }
        }

        private sealed class PrintState
        {
            private readonly DataRow _cab;
            private readonly DataTable _lines;
            private int _idx;

            public PrintDocument Doc { get; private set; }

            public PrintState(DataRow cab, DataTable lines)
            {
                _cab = cab;
                _lines = lines;
                _idx = 0;

                Doc = new PrintDocument();
                Doc.DocumentName = "Taller - Factura";
                Doc.PrintPage += PrintPage;
            }

            private void PrintPage(object sender, PrintPageEventArgs e)
            {
                var g = e.Graphics;
                var b = e.MarginBounds;

                using (var fontTitle = new Font("Segoe UI", 12f, FontStyle.Bold))
                using (var font = new Font("Segoe UI", 9f, FontStyle.Regular))
                using (var fontBold = new Font("Segoe UI", 9f, FontStyle.Bold))
                {
                    float y = b.Top;

                    g.DrawString("Taller - Factura", fontTitle, Brushes.Black, b.Left, y);
                    y += fontTitle.GetHeight(g) + 6;

                    var serie = Convert.ToString(_cab["Serie"]) ?? "A";
                    var num = Convert.ToString(_cab["Numero"]) ?? "";
                    var fecha = (_cab["Fecha"] is DateTime d) ? d : DateTime.Today;
                    var cli = Convert.ToString(_cab["ClienteNombre"]) ?? "";
                    var nif = Convert.ToString(_cab["ClienteNif"]) ?? "";
                    var total = ToDec(_cab["Total"]);

                    g.DrawString("Factura: " + serie + "-" + num, fontBold, Brushes.Black, b.Left, y); y += font.GetHeight(g) + 2;
                    g.DrawString("Fecha: " + fecha.ToString("dd/MM/yyyy"), font, Brushes.Black, b.Left, y); y += font.GetHeight(g) + 2;
                    if (!string.IsNullOrWhiteSpace(cli)) { g.DrawString("Cliente: " + cli, font, Brushes.Black, b.Left, y); y += font.GetHeight(g) + 2; }
                    if (!string.IsNullOrWhiteSpace(nif)) { g.DrawString("NIF: " + nif, font, Brushes.Black, b.Left, y); y += font.GetHeight(g) + 4; }

                    y += 4;
                    g.DrawLine(Pens.Black, b.Left, y, b.Right, y);
                    y += 6;

                    float xTipo = b.Left;
                    float xDesc = b.Left + 60;
                    float xCant = b.Right - 210;
                    float xPre = b.Right - 140;
                    float xImp = b.Right - 70;

                    g.DrawString("Tipo", fontBold, Brushes.Black, xTipo, y);
                    g.DrawString("Concepto", fontBold, Brushes.Black, xDesc, y);
                    g.DrawString("Cant", fontBold, Brushes.Black, xCant, y);
                    g.DrawString("Precio", fontBold, Brushes.Black, xPre, y);
                    g.DrawString("Importe", fontBold, Brushes.Black, xImp, y);
                    y += font.GetHeight(g) + 4;

                    g.DrawLine(Pens.Black, b.Left, y, b.Right, y);
                    y += 6;

                    while (_idx < _lines.Rows.Count)
                    {
                        var r = _lines.Rows[_idx];
                        var tipo = Convert.ToString(r["TipoLinea"]) ?? "";
                        var con = Convert.ToString(r["Concepto"]) ?? "";
                        var ca = ToDec(r["Cantidad"]);
                        var pr = ToDec(r["Precio"]);
                        var im = ToDec(r["Importe"]);

                        if (y > b.Bottom - 80)
                        {
                            e.HasMorePages = true;
                            return;
                        }

                        g.DrawString(tipo, font, Brushes.Black, xTipo, y);
                        g.DrawString(TrimTo(con, 70), font, Brushes.Black, xDesc, y);
                        g.DrawString(ca.ToString("N2"), font, Brushes.Black, xCant, y);
                        g.DrawString(pr.ToString("N2"), font, Brushes.Black, xPre, y);
                        g.DrawString(im.ToString("N2"), font, Brushes.Black, xImp, y);

                        y += font.GetHeight(g) + 2;
                        _idx++;
                    }

                    y += 8;
                    g.DrawLine(Pens.Black, b.Left, y, b.Right, y);
                    y += 6;

                    g.DrawString("TOTAL:", fontBold, Brushes.Black, b.Right - 160, y);
                    g.DrawString(total.ToString("N2"), fontBold, Brushes.Black, b.Right - 70, y);

                    e.HasMorePages = false;
                    _idx = 0;
                }
            }

            private static string TrimTo(string s, int max)
            {
                if (string.IsNullOrEmpty(s)) return "";
                s = s.Replace("\r", " ").Replace("\n", " ").Trim();
                return s.Length <= max ? s : (s.Substring(0, max - 1) + "…");
            }
        }

        private static decimal ToDec(object v)
        {
            try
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
            catch { return 0m; }
        }
    }
}
