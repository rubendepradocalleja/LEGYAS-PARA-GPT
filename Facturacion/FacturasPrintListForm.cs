// Archivo: Facturacion/FacturasPrintListForm.cs  (NUEVO)
using System;
using System.Data;
using System.IO;
using System.Windows.Forms;
using LEGYAS.Data;

namespace LEGYAS.Facturacion
{
    public partial class FacturasPrintListForm : Form
    {
        private readonly int _empresaId;
        private readonly string _tipo;
        private readonly string _formaPago;
        private readonly bool _soloEmitidas;

        private DateTimePicker _dtDesde, _dtHasta;
        private TextBox _txtBuscar;
        private Button _btnCargar, _btnAbrir, _btnImprimirSel, _btnImprimirLote;
        private DataGridView _grid;
        private Label _lbl;

        public FacturasPrintListForm(int empresaId, string tipo = null, string formaPago = null, bool soloEmitidas = true)
        {
            _empresaId = empresaId;
            _tipo = string.IsNullOrWhiteSpace(tipo) ? null : tipo.Trim();
            _formaPago = string.IsNullOrWhiteSpace(formaPago) ? null : formaPago.Trim();
            _soloEmitidas = soloEmitidas;

            Text = "Imprimir facturas";
            Width = 1150;
            Height = 720;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Preset();
            LoadData();
        }

        private static AccessDb OpenDbSmart() => DbSession.IsReady ? DbSession.OpenDb() : AccessDb.OpenMain();

        private void BuildUi()
        {
            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, AutoScroll = true, WrapContents = false };

            _dtDesde = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short };
            _dtHasta = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short };
            _txtBuscar = new TextBox { Width = 240 };

            _btnCargar = new Button { Text = "Cargar", Width = 90 };
            _btnCargar.Click += (s, e) => LoadData();

            _btnAbrir = new Button { Text = "Abrir", Width = 90 };
            _btnAbrir.Click += (s, e) => OpenSelected();

            _btnImprimirSel = new Button { Text = "Imprimir seleccionada", Width = 160 };
            _btnImprimirSel.Click += (s, e) => PrintSelected();

            _btnImprimirLote = new Button { Text = "Imprimir lote", Width = 120 };
            _btnImprimirLote.Click += (s, e) => PrintBatch();

            top.Controls.Add(new Label { Text = "Desde:", AutoSize = true, Padding = new Padding(6, 10, 0, 0) });
            top.Controls.Add(_dtDesde);
            top.Controls.Add(new Label { Text = "Hasta:", AutoSize = true, Padding = new Padding(6, 10, 0, 0) });
            top.Controls.Add(_dtHasta);
            top.Controls.Add(new Label { Text = "Buscar:", AutoSize = true, Padding = new Padding(10, 10, 0, 0) });
            top.Controls.Add(_txtBuscar);

            top.Controls.Add(_btnCargar);
            top.Controls.Add(_btnAbrir);
            top.Controls.Add(_btnImprimirSel);
            top.Controls.Add(_btnImprimirLote);

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells
            };
            _grid.CellDoubleClick += (s, e) => OpenSelected();

            _lbl = new Label { Dock = DockStyle.Bottom, Height = 22, Padding = new Padding(10, 0, 10, 0) };

            Controls.Add(_grid);
            Controls.Add(_lbl);
            Controls.Add(top);
        }

        private void Preset()
        {
            _dtHasta.Value = DateTime.Today;
            _dtDesde.Value = DateTime.Today.AddDays(-30);
        }

        private void LoadData()
        {
            if (_empresaId <= 0)
            {
                MessageBox.Show("Selecciona una empresa primero.", "Facturas", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var db = OpenDbSmart())
            {
                FacturacionBootstrap.Ensure(db);

                var where = $"EmpresaId={_empresaId} AND Fecha BETWEEN ? AND ?";
                var p1 = AccessDb.P("@p1", _dtDesde.Value.Date);
                var p2 = AccessDb.P("@p2", _dtHasta.Value.Date.AddDays(1).AddSeconds(-1));

                if (_soloEmitidas) where += " AND Estado='EMITIDA'";

                if (!string.IsNullOrWhiteSpace(_tipo))
                    where += " AND Tipo='" + _tipo.Replace("'", "''") + "'";
                if (!string.IsNullOrWhiteSpace(_formaPago))
                    where += " AND FormaPago='" + _formaPago.Replace("'", "''") + "'";

                var q = (_txtBuscar.Text ?? "").Trim();
                if (!string.IsNullOrWhiteSpace(q))
                {
                    var s = q.Replace("'", "''");
                    where += $" AND (Cliente LIKE '*{s}*' OR Serie LIKE '*{s}*' OR Ref LIKE '*{s}*')";
                }

                var dt = db.Query(
                    "SELECT Id, Fecha, Serie, Numero, Cliente, Estado, Tipo, FormaPago, Total " +
                    "FROM FAC_Facturas WHERE " + where + " ORDER BY Fecha DESC, Id DESC",
                    p1, p2
                );

                _grid.DataSource = dt;
                _lbl.Text = $"Registros: {dt.Rows.Count}";
            }
        }

        private long CurrentId()
        {
            try
            {
                if (_grid.CurrentRow?.DataBoundItem is DataRowView drv)
                    return Convert.ToInt64(drv["Id"]);
            }
            catch { }
            return 0;
        }

        private void OpenSelected()
        {
            var id = CurrentId();
            if (id <= 0) return;

            using (var f = new FacturaEditorForm(id))
                f.ShowDialog(this);

            LoadData();
        }

        private void PrintSelected()
        {
            var id = CurrentId();
            if (id <= 0) return;

            using (var sfd = new SaveFileDialog
            {
                Filter = "PDF|*.pdf",
                FileName = $"Factura_{id}.pdf"
            })
            {
                if (sfd.ShowDialog(this) != DialogResult.OK) return;

                using (var db = OpenDbSmart())
                {
                    FacturaPrintService.ExportFacturaPdf(db, _empresaId, id, sfd.FileName);
                }

                FacturaPrintService.TryOpen(sfd.FileName);
            }
        }

        private void PrintBatch()
        {
            if (_grid.SelectedRows == null || _grid.SelectedRows.Count == 0)
            {
                MessageBox.Show("Selecciona una o varias facturas.", "Imprimir", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var fbd = new FolderBrowserDialog { Description = "Carpeta destino para PDFs" })
            {
                if (fbd.ShowDialog(this) != DialogResult.OK) return;

                using (var db = OpenDbSmart())
                {
                    foreach (DataGridViewRow row in _grid.SelectedRows)
                    {
                        if (!(row.DataBoundItem is DataRowView drv)) continue;
                        long id = Convert.ToInt64(drv["Id"]);
                        var serie = Convert.ToString(drv["Serie"]) ?? "";
                        var num = Convert.ToString(drv["Numero"]) ?? "";
                        var file = Path.Combine(fbd.SelectedPath, $"Factura_{serie}_{num}_{id}.pdf");

                        try { FacturaPrintService.ExportFacturaPdf(db, _empresaId, id, file); }
                        catch { }
                    }
                }

                MessageBox.Show("PDFs generados.", "Imprimir", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
    }
}
