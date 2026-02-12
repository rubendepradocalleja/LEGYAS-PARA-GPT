// Archivo: Taller/TallerFacturasListForm.cs (REEMPLAZAR ENTERO)
using System;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Data;
using LEGYAS.Facturacion;

namespace LEGYAS.Taller
{
    /// <summary>
    /// Listado de facturas del taller (circuito real: FAC_Facturas) filtradas por OrdenTallerId.
    /// Sustituye cualquier dependencia de tablas "TL_Facturas" legacy.
    /// </summary>
    public partial class TallerFacturasListForm : Form
    {
        private DateTimePicker _dtDesde;
        private DateTimePicker _dtHasta;
        private TextBox _txtBuscar;
        private Button _btnCargar;
        private Button _btnAbrir;
        private DataGridView _grid;
        private Label _lblInfo;

        public TallerFacturasListForm()
        {
            Text = "Taller - Facturas";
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
            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, Padding = new Padding(10), AutoScroll = true, WrapContents = false };

            top.Controls.Add(new Label { Text = "Desde:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            _dtDesde = new DateTimePicker { Width = 140, Format = DateTimePickerFormat.Short };
            top.Controls.Add(_dtDesde);

            top.Controls.Add(new Label { Text = "Hasta:", AutoSize = true, Padding = new Padding(10, 8, 0, 0) });
            _dtHasta = new DateTimePicker { Width = 140, Format = DateTimePickerFormat.Short };
            top.Controls.Add(_dtHasta);

            top.Controls.Add(new Label { Text = "Buscar:", AutoSize = true, Padding = new Padding(10, 8, 0, 0) });
            _txtBuscar = new TextBox { Width = 260 };
            top.Controls.Add(_txtBuscar);

            _btnCargar = new Button { Text = "Cargar", Width = 90 };
            _btnCargar.Click += (s, e) => LoadData();
            top.Controls.Add(_btnCargar);

            _btnAbrir = new Button { Text = "Abrir factura", Width = 120 };
            _btnAbrir.Click += (s, e) => OpenSelected();
            top.Controls.Add(_btnAbrir);

            Controls.Add(top);

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect
            };
            _grid.CellDoubleClick += (s, e) => OpenSelected();
            Controls.Add(_grid);

            _lblInfo = new Label { Dock = DockStyle.Bottom, Height = 24, Padding = new Padding(10, 4, 10, 0) };
            Controls.Add(_lblInfo);
        }

        private void Preset()
        {
            _dtHasta.Value = DateTime.Today;
            _dtDesde.Value = DateTime.Today.AddMonths(-3);
        }

        private void LoadData()
        {
            if (AppState.EmpresaId <= 0)
            {
                _grid.DataSource = null;
                _lblInfo.Text = "Selecciona empresa.";
                return;
            }

            var desde = _dtDesde.Value.Date;
            var hasta = _dtHasta.Value.Date.AddDays(1).AddSeconds(-1);
            var q = (_txtBuscar.Text ?? "").Trim();

            var sql = @"
SELECT 
    Id,
    Fecha,
    Serie,
    Numero,
    Cliente,
    Total,
    Estado,
    OrdenTallerId,
    Tipo
FROM FAC_Facturas
WHERE EmpresaId=? AND OrdenTallerId>0 AND Fecha>=? AND Fecha<=?
";

            if (!string.IsNullOrWhiteSpace(q))
            {
                sql += " AND (Cliente LIKE ? OR Ref LIKE ? OR CStr(Numero) LIKE ?) ";
            }

            sql += " ORDER BY Fecha DESC, Numero DESC";

            try
            {
                using (var db = OpenDbSmart())
                {
                    DataTable dt;
                    if (string.IsNullOrWhiteSpace(q))
                    {
                        dt = db.Query(sql,
                            AccessDb.P("@e", AppState.EmpresaId),
                            AccessDb.P("@d1", desde),
                            AccessDb.P("@d2", hasta));
                    }
                    else
                    {
                        var like = "%" + q.Replace("'", "''") + "%";
                        dt = db.Query(sql,
                            AccessDb.P("@e", AppState.EmpresaId),
                            AccessDb.P("@d1", desde),
                            AccessDb.P("@d2", hasta),
                            AccessDb.P("@p1", like),
                            AccessDb.P("@p2", like),
                            AccessDb.P("@p3", like));
                    }

                    _grid.DataSource = dt;
                    _lblInfo.Text = $"Facturas: {dt.Rows.Count}";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Taller - Facturas", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OpenSelected()
        {
            if (_grid.CurrentRow == null) return;
            var r = _grid.CurrentRow.DataBoundItem as DataRowView;
            if (r == null) return;

            long id = 0;
            try { id = Convert.ToInt64(r["Id"]); } catch { }
            if (id <= 0) return;

            try
            {
                using (var f = new FacturaEditorForm(id))
                {
                    f.ShowDialog(this);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Abrir factura", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
