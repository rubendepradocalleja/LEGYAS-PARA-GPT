// Recambios/RecambiosPedidosPrintForm.cs (NUEVO)
using System;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;
using iTextSharp.text;
using iTextSharp.text.pdf;
using Legyas.Core;
using LEGYAS.Data;
using LEGYAS.Common;


namespace LEGYAS.Recambios
{
    public partial class RecambiosPedidosPrintForm : LegyasModuleForm
    {
        private DataGridView _gPedidos;
        private DataGridView _gLineas;
        private Button _btnRefrescar;
        private Button _btnPdfNormal;
        private Button _btnPdfCampana;
        private TextBox _txtCampana;

        private DataTable _dtPedidos;

        public RecambiosPedidosPrintForm()
        {
            Text = "Recambios - Imprimir Pedidos (Normal / Campaña)";
            Width = 1200;
            Height = 760;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Load += (s, e) => LoadPedidos();
        }

        protected override void OnEmpresaChanged() => LoadPedidos();

        private static AccessDb OpenDbSmart() => DbSession.IsReady ? DbSession.OpenDb() : AccessDb.OpenMain();

        private void BuildUi()
        {
            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 54, Padding = new Padding(8), AutoScroll = true, WrapContents = false };

            _btnRefrescar = new Button { Text = "Refrescar", Width = 120 };
            _btnRefrescar.Click += (s, e) => LoadPedidos();

            _txtCampana = new TextBox { Width = 240 };
            _txtCampana.SetCueBanner("Nombre campaña (opcional)");

            _btnPdfNormal = new Button { Text = "PDF Normal", Width = 120 };
            _btnPdfNormal.Click += (s, e) => ExportPdf(isCampana: false);

            _btnPdfCampana = new Button { Text = "PDF Campaña", Width = 140 };
            _btnPdfCampana.Click += (s, e) => ExportPdf(isCampana: true);

            top.Controls.Add(_btnRefrescar);
            top.Controls.Add(new Label { Text = "Campaña:", AutoSize = true, Padding = new Padding(10, 10, 0, 0) });
            top.Controls.Add(_txtCampana);
            top.Controls.Add(_btnPdfNormal);
            top.Controls.Add(_btnPdfCampana);

            var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 320 };
            _gPedidos = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, SelectionMode = DataGridViewSelectionMode.FullRowSelect };
            _gLineas = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, SelectionMode = DataGridViewSelectionMode.FullRowSelect };

            _gPedidos.SelectionChanged += (s, e) => LoadLineasPedidoSel();

            split.Panel1.Controls.Add(_gPedidos);
            split.Panel2.Controls.Add(_gLineas);

            Controls.Add(split);
            Controls.Add(top);
        }

        private void LoadPedidos()
        {
            if (EmpresaId <= 0) return;
            try { RecambiosVbsirParityBootstrap.Ensure(); } catch { }

            using (var db = OpenDbSmart())
            {
                _dtPedidos = db.Query(
                    "SELECT TOP 2000 Id, Fecha, ProveedorId, ProveedorNombre, Ref, Campana, Estado, Total " +
                    "FROM R_PedidosCompra WHERE EmpresaId=? ORDER BY Fecha DESC, Id DESC",
                    AccessDb.P("@e", EmpresaId)
                );
                _gPedidos.DataSource = _dtPedidos;
            }

            LoadLineasPedidoSel();
        }

        private long PedidoSelId()
        {
            try
            {
                if (_gPedidos.CurrentRow == null) return 0;
                return Convert.ToInt64(_gPedidos.CurrentRow.Cells["Id"].Value);
            }
            catch { return 0; }
        }

        private void LoadLineasPedidoSel()
        {
            long pedidoId = PedidoSelId();
            if (pedidoId <= 0)
            {
                _gLineas.DataSource = null;
                return;
            }

            using (var db = OpenDbSmart())
            {
                var dt = db.Query(
                    "SELECT Orden, Referencia, Descripcion, Cantidad, Precio, Importe " +
                    "FROM R_PedidosCompraLineas WHERE EmpresaId=? AND PedidoId=? ORDER BY Orden, Id",
                    AccessDb.P("@e", EmpresaId),
                    AccessDb.P("@p", pedidoId)
                );
                _gLineas.DataSource = dt;
            }
        }

        private void ExportPdf(bool isCampana)
        {
            long pedidoId = PedidoSelId();
            if (pedidoId <= 0) return;

            string camp = (_txtCampana.Text ?? "").Trim();

            using (var db = OpenDbSmart())
            {
                var cab = db.Query("SELECT TOP 1 Fecha, ProveedorNombre, Ref, Campana, Total FROM R_PedidosCompra WHERE EmpresaId=? AND Id=?",
                    AccessDb.P("@e", EmpresaId), AccessDb.P("@id", pedidoId));

                var lin = db.Query("SELECT Orden, Referencia, Descripcion, Cantidad, Precio, Importe FROM R_PedidosCompraLineas WHERE EmpresaId=? AND PedidoId=? ORDER BY Orden, Id",
                    AccessDb.P("@e", EmpresaId), AccessDb.P("@id", pedidoId));

                if (cab.Rows.Count == 0)
                {
                    MessageBox.Show(this, "Pedido no encontrado.", "PDF", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                // Guardar campaña en cabecera si procede
                if (isCampana && !string.IsNullOrWhiteSpace(camp))
                {
                    try
                    {
                        db.ExecuteNonQuery("UPDATE R_PedidosCompra SET Campana=? WHERE EmpresaId=? AND Id=?",
                            AccessDb.P("@c", camp),
                            AccessDb.P("@e", EmpresaId),
                            AccessDb.P("@id", pedidoId));
                    }
                    catch { }
                }

                var outDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "LEGYAS_PDF");
                Directory.CreateDirectory(outDir);

                var file = Path.Combine(outDir, $"Pedido_{pedidoId}_{(isCampana ? "CAMPANA" : "NORMAL")}.pdf");

                CreatePdf(file, pedidoId, cab.Rows[0], lin, isCampana, camp);

                try { Process.Start(new ProcessStartInfo { FileName = file, UseShellExecute = true }); } catch { }
            }
        }

        private static void CreatePdf(string file, long pedidoId, DataRow cab, DataTable lin, bool isCampana, string campana)
        {
            using (var fs = new FileStream(file, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                var doc = new Document(PageSize.A4, 36, 36, 36, 36);
                PdfWriter.GetInstance(doc, fs);
                doc.Open();

                var title = new Paragraph($"PEDIDO {(isCampana ? "CAMPAÑA" : "NORMAL")}  (ID {pedidoId})")
                {
                    Alignment = Element.ALIGN_LEFT,
                    SpacingAfter = 10f
                };
                doc.Add(title);

                DateTime fecha = cab["Fecha"] == DBNull.Value ? DateTime.Today : Convert.ToDateTime(cab["Fecha"]);
                string prov = Convert.ToString(cab["ProveedorNombre"]) ?? "";
                string refp = Convert.ToString(cab["Ref"]) ?? "";

                doc.Add(new Paragraph($"Fecha: {fecha:yyyy-MM-dd}"));
                doc.Add(new Paragraph($"Proveedor: {prov}"));
                doc.Add(new Paragraph($"Ref: {refp}"));

                if (isCampana)
                {
                    string c = !string.IsNullOrWhiteSpace(campana) ? campana : (Convert.ToString(cab["Campana"]) ?? "");
                    if (!string.IsNullOrWhiteSpace(c)) doc.Add(new Paragraph($"Campaña: {c}"));
                }

                doc.Add(new Paragraph(" "));

                var table = new PdfPTable(6) { WidthPercentage = 100 };
                table.SetWidths(new float[] { 1.1f, 2.2f, 5.0f, 1.4f, 1.6f, 1.8f });

                AddH(table, "Ord");
                AddH(table, "Ref");
                AddH(table, "Descripción");
                AddH(table, "Cant");
                AddH(table, "Precio");
                AddH(table, "Importe");

                decimal total = 0m;

                foreach (DataRow r in lin.Rows)
                {
                    AddC(table, Convert.ToString(r["Orden"]) ?? "");
                    AddC(table, Convert.ToString(r["Referencia"]) ?? "");
                    AddC(table, Convert.ToString(r["Descripcion"]) ?? "");
                    AddC(table, Convert.ToString(r["Cantidad"]) ?? "");
                    AddC(table, Convert.ToString(r["Precio"]) ?? "");
                    AddC(table, Convert.ToString(r["Importe"]) ?? "");

                    try { total += Convert.ToDecimal(r["Importe"] == DBNull.Value ? 0m : r["Importe"]); } catch { }
                }

                doc.Add(table);
                doc.Add(new Paragraph(" "));
                doc.Add(new Paragraph("TOTAL: " + total.ToString("0.00")));

                doc.Close();
            }
        }

        private static void AddH(PdfPTable t, string s)
        {
            var c = new PdfPCell(new Phrase(s)) { BackgroundColor = BaseColor.LIGHT_GRAY };
            t.AddCell(c);
        }
        private static void AddC(PdfPTable t, string s) => t.AddCell(new Phrase(s ?? ""));
    }
}
