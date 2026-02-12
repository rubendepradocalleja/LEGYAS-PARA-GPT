// Archivo: Contabilidad/LibrosIvaForm.cs
using System;
using System.Data;
using System.Linq;
using System.Windows.Forms;
using LEGYAS.Data;
using LEGYAS.Utils;

namespace LEGYAS.Contabilidad
{
    public partial class LibrosIvaForm : Form
    {
        private TabControl _tabs;
        private DataGridView _gridEmitidas;
        private DataGridView _gridRecibidas;

        private DateTimePicker _dtDesde;
        private DateTimePicker _dtHasta;
        private Button _btnCargar;
        private Button _btnExcel;
        private Button _btnPdf;

        public LibrosIvaForm()
        {
            Text = "Contabilidad - Libros IVA (emitidas/recibidas)";
            Width = 1200;
            Height = 700;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Preset();
            LoadData();
        }

        private static AccessDb OpenDbSmart()
        {
            if (DbSession.IsReady) return DbSession.OpenDb();
            return AccessDb.OpenMain();
        }

        private void BuildUi()
        {
            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, AutoScroll = true, WrapContents = false };

            _dtDesde = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short };
            _dtHasta = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short };

            _btnCargar = new Button { Text = "Cargar", Width = 100 };
            _btnCargar.Click += (s, e) => LoadData();

            _btnExcel = new Button { Text = "Excel", Width = 80 };
            _btnExcel.Click += (s, e) => ExportExcel();

            _btnPdf = new Button { Text = "PDF", Width = 80 };
            _btnPdf.Click += (s, e) => ExportPdf();

            top.Controls.Add(new Label { Text = "Desde:", AutoSize = true, Padding = new Padding(6, 10, 0, 0) });
            top.Controls.Add(_dtDesde);
            top.Controls.Add(new Label { Text = "Hasta:", AutoSize = true, Padding = new Padding(6, 10, 0, 0) });
            top.Controls.Add(_dtHasta);
            top.Controls.Add(_btnCargar);
            top.Controls.Add(_btnExcel);
            top.Controls.Add(_btnPdf);

            _tabs = new TabControl { Dock = DockStyle.Fill };

            _gridEmitidas = MakeGrid();
            _gridRecibidas = MakeGrid();

            var tab1 = new TabPage("Emitidas");
            var tab2 = new TabPage("Recibidas");

            tab1.Controls.Add(_gridEmitidas);
            tab2.Controls.Add(_gridRecibidas);

            _tabs.TabPages.Add(tab1);
            _tabs.TabPages.Add(tab2);

            Controls.Add(_tabs);
            Controls.Add(top);
        }

        private DataGridView MakeGrid()
        {
            return new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells
            };
        }

        private void Preset()
        {
            var today = DateTime.Today;
            _dtHasta.Value = today;
            _dtDesde.Value = new DateTime(today.Year, today.Month, 1);
        }

        private void LoadData()
        {
            try
            {
                var d1 = _dtDesde.Value.Date;
                var d2 = _dtHasta.Value.Date.AddDays(1).AddSeconds(-1);

                using (var db = OpenDbSmart())
                {
                    // Emitidas
                    _gridEmitidas.DataSource = TryLoadEmitidas(db, d1, d2);

                    // Recibidas (best-effort)
                    _gridRecibidas.DataSource = TryLoadRecibidas(db, d1, d2);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Libros IVA", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // REEMPLAZAR SOLO TryLoadEmitidas(...)
        private DataTable TryLoadEmitidas(AccessDb db, DateTime d1, DateTime d2)
        {
            try
            {
                // ✅ circuito único
                LEGYAS.Facturacion.FacturacionBootstrap.Ensure(db);
                LEGYAS.Contabilidad.TrazabilidadContableBootstrap.Ensure(db);

                // Normalizamos columnas esperadas por el grid/export
                return db.Query(
                    "SELECT Fecha AS FECHA, Serie AS SERIE, Numero AS NUMERO, '' AS NIF, Cliente AS NOMBRE, " +
                    "Base AS BASE_IMPONIBLE, NULL AS IVA_PCT, Iva AS IVA_IMPORTE, Total AS TOTAL " +
                    "FROM FAC_Facturas WHERE Fecha>=? AND Fecha<=? ORDER BY Fecha, Serie, Numero",
                    AccessDb.P("@p1", d1),
                    AccessDb.P("@p2", d2)
                );
            }
            catch { }

            // fallback best-effort
            try { return db.Query("SELECT TOP 200 * FROM FAC_Facturas ORDER BY Id DESC"); } catch { }

            var dt = new DataTable();
            dt.Columns.Add("INFO");
            dt.Rows.Add("No se pudo cargar FAC_Facturas (emitidas).");
            return dt;
        }

        private DataTable TryLoadRecibidas(AccessDb db, DateTime d1, DateTime d2)
        {
            var table = FindRecibidasTable(db);
            if (string.IsNullOrWhiteSpace(table))
            {
                var dt = new DataTable();
                dt.Columns.Add("INFO");
                dt.Rows.Add("No se encontró tabla de facturas recibidas (best-effort).");
                return dt;
            }

            // Intento columnas típicas
            try
            {
                return db.Query(
                    $"SELECT FECHA, SERIE, NUMERO, NIF, NOMBRE, BASE_IMPONIBLE, IVA_PCT, IVA_IMPORTE, TOTAL FROM {table} " +
                    "WHERE FECHA>=? AND FECHA<=? ORDER BY FECHA, SERIE, NUMERO",
                    AccessDb.P("@p1", d1),
                    AccessDb.P("@p2", d2));
            }
            catch { }

            try
            {
                return db.Query($"SELECT * FROM {table} ORDER BY Id DESC");
            }
            catch
            {
                var dt = new DataTable();
                dt.Columns.Add("INFO");
                dt.Rows.Add("Tabla recibidas encontrada pero no se pudo leer: " + table);
                return dt;
            }
        }

        private static string FindRecibidasTable(AccessDb db)
        {
            try
            {
                var schema = db.GetSchema("Tables");
                if (schema == null || !schema.Columns.Contains("TABLE_NAME")) return null;

                var names = schema.Rows.Cast<DataRow>()
                    .Select(r => Convert.ToString(r["TABLE_NAME"]) ?? "")
                    .Where(s => s.Length > 0)
                    .ToList();

                // Candidatas típicas (ajusta si la tuya tiene nombre concreto)
                var candidates = names
                    .Where(n =>
                        n.IndexOf("RECIB", StringComparison.OrdinalIgnoreCase) >= 0 &&
                        n.IndexOf("FACT", StringComparison.OrdinalIgnoreCase) >= 0)
                    .ToList();

                if (candidates.Count > 0) return candidates[0];

                // fallback: alguna tabla que contenga "IVA" y "RECIB"
                candidates = names
                    .Where(n =>
                        n.IndexOf("RECIB", StringComparison.OrdinalIgnoreCase) >= 0 &&
                        n.IndexOf("IVA", StringComparison.OrdinalIgnoreCase) >= 0)
                    .ToList();

                return candidates.Count > 0 ? candidates[0] : null;
            }
            catch { return null; }
        }

        private void ExportExcel()
        {
            try
            {
                var grid = (_tabs.SelectedIndex == 0) ? _gridEmitidas : _gridRecibidas;
                var dt = grid.DataSource as DataTable;
                if (dt == null || dt.Rows.Count == 0) return;

                using (var sfd = new SaveFileDialog { Filter = "Excel|*.xlsx", FileName = "Libro_IVA.xlsx" })
                {
                    if (sfd.ShowDialog(this) == DialogResult.OK)
                        ExcelExport.ExportDataTableToXlsx(dt, sfd.FileName, _tabs.SelectedTab.Text);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Export Excel", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportPdf()
        {
            try
            {
                var grid = (_tabs.SelectedIndex == 0) ? _gridEmitidas : _gridRecibidas;
                var dt = grid.DataSource as DataTable;
                if (dt == null || dt.Rows.Count == 0) return;

                using (var sfd = new SaveFileDialog { Filter = "PDF|*.pdf", FileName = "Libro_IVA.pdf" })
                {
                    if (sfd.ShowDialog(this) == DialogResult.OK)
                        PdfExport.ExportDataTableToPdf(dt, sfd.FileName, "Libro IVA - " + _tabs.SelectedTab.Text);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Export PDF", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
