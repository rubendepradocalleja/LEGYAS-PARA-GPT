// Archivo: Facturacion/FacturaDuplicarForm.cs  (NUEVO)
using System;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Data;

namespace LEGYAS.Facturacion
{
    public sealed class FacturaDuplicarForm : Form
    {
        private readonly int _empresaId;

        private DateTimePicker _dtDesde, _dtHasta;
        private TextBox _txtBuscar, _txtSerieNueva;
        private CheckBox _chkLineas, _chkEmitir;
        private Button _btnCargar, _btnDuplicar, _btnAbrir;
        private DataGridView _grid;

        public FacturaDuplicarForm(int empresaId)
        {
            _empresaId = empresaId;

            Text = "Duplicación de facturas";
            Width = 1100;
            Height = 700;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Preset();
            LoadData();
        }

        private static AccessDb OpenDbSmart() => DbSession.IsReady ? DbSession.OpenDb() : AccessDb.OpenMain();

        private void BuildUi()
        {
            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 52, AutoScroll = true, WrapContents = false };

            _dtDesde = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short };
            _dtHasta = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short };
            _txtBuscar = new TextBox { Width = 220 };

            _txtSerieNueva = new TextBox { Width = 60, Text = "" };
            _chkLineas = new CheckBox { Text = "Duplicar líneas", Checked = true, AutoSize = true, Padding = new Padding(6, 10, 0, 0) };
            _chkEmitir = new CheckBox { Text = "Emitir al duplicar", Checked = false, AutoSize = true, Padding = new Padding(6, 10, 0, 0) };

            _btnCargar = new Button { Text = "Cargar", Width = 90 };
            _btnCargar.Click += (s, e) => LoadData();

            _btnAbrir = new Button { Text = "Abrir", Width = 90 };
            _btnAbrir.Click += (s, e) => OpenSelected();

            _btnDuplicar = new Button { Text = "Duplicar", Width = 110 };
            _btnDuplicar.Click += (s, e) => DoDuplicar();

            top.Controls.Add(new Label { Text = "Desde:", AutoSize = true, Padding = new Padding(6, 10, 0, 0) });
            top.Controls.Add(_dtDesde);
            top.Controls.Add(new Label { Text = "Hasta:", AutoSize = true, Padding = new Padding(6, 10, 0, 0) });
            top.Controls.Add(_dtHasta);
            top.Controls.Add(new Label { Text = "Buscar:", AutoSize = true, Padding = new Padding(10, 10, 0, 0) });
            top.Controls.Add(_txtBuscar);

            top.Controls.Add(new Label { Text = "Serie nueva:", AutoSize = true, Padding = new Padding(10, 10, 0, 0) });
            top.Controls.Add(_txtSerieNueva);
            top.Controls.Add(_chkLineas);
            top.Controls.Add(_chkEmitir);

            top.Controls.Add(_btnCargar);
            top.Controls.Add(_btnAbrir);
            top.Controls.Add(_btnDuplicar);

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells
            };
            _grid.CellDoubleClick += (s, e) => OpenSelected();

            Controls.Add(_grid);
            Controls.Add(top);
        }

        private void Preset()
        {
            _dtHasta.Value = DateTime.Today;
            _dtDesde.Value = DateTime.Today.AddDays(-60);
        }

        private void LoadData()
        {
            if (_empresaId <= 0)
            {
                MessageBox.Show("Selecciona una empresa primero.", "Duplicar", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var db = OpenDbSmart())
            {
                FacturacionBootstrap.Ensure(db);

                var where = $"EmpresaId={_empresaId} AND Fecha BETWEEN ? AND ?";
                var p1 = AccessDb.P("@p1", _dtDesde.Value.Date);
                var p2 = AccessDb.P("@p2", _dtHasta.Value.Date.AddDays(1).AddSeconds(-1));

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

        private void DoDuplicar()
        {
            var id = CurrentId();
            if (id <= 0) return;

            var serieNueva = (_txtSerieNueva.Text ?? "").Trim();

            try
            {
                using (var db = OpenDbSmart())
                {
                    var svc = new FacturasService(db);
                    var newId = svc.DuplicarFactura(_empresaId, id,
                        nuevaSerie: string.IsNullOrWhiteSpace(serieNueva) ? null : serieNueva,
                        duplicarLineas: _chkLineas.Checked,
                        emitir: _chkEmitir.Checked
                    );

                    MessageBox.Show($"Duplicada OK. Nueva factura Id={newId}", "Duplicar",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);

                    using (var f = new FacturaEditorForm(newId))
                        f.ShowDialog(this);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Duplicar", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            LoadData();
        }
    }
}
