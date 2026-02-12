// Archivo: Recambios/RecambiosArticuloPickerForm.cs
using System;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Data;

namespace LEGYAS.Recambios
{
    public partial class RecambiosArticuloPickerForm : Form
    {
        private TextBox _txtFiltro;
        private Button _btnBuscar;
        private Button _btnOk;
        private Button _btnCancel;
        private DataGridView _grid;
        private Label _lblInfo;

        private DataTable _dt;

        private readonly int _empresaIdFilter;

        public long SelectedArticuloId { get; private set; }
        public string SelectedReferencia { get; private set; }
        public string SelectedDescripcion { get; private set; }
        public decimal SelectedPvp { get; private set; }
        public decimal SelectedCoste { get; private set; }
        public decimal SelectedStock { get; private set; }

        public RecambiosArticuloPickerForm() : this(-1)
        {
        }

        public RecambiosArticuloPickerForm(int empresaId)
        {
            _empresaIdFilter = empresaId;

            Text = "Recambios - Buscar artículo";
            Width = 980;
            Height = 620;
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
            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, AutoScroll = true, WrapContents = false };

            _txtFiltro = new TextBox { Width = 320 };
            _txtFiltro.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    ApplyFilter();
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
            };

            _btnBuscar = new Button { Text = "Buscar", Width = 90 };
            _btnBuscar.Click += (s, e) => ApplyFilter();

            _btnOk = new Button { Text = "Aceptar", Width = 100 };
            _btnOk.Click += (s, e) => AcceptCurrent();

            _btnCancel = new Button { Text = "Cancelar", Width = 100 };
            _btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            top.Controls.Add(new Label { Text = "Filtro (ref/desc):", AutoSize = true, Padding = new Padding(6, 10, 0, 0) });
            top.Controls.Add(_txtFiltro);
            top.Controls.Add(_btnBuscar);
            top.Controls.Add(_btnOk);
            top.Controls.Add(_btnCancel);

            _lblInfo = new Label { Dock = DockStyle.Bottom, Height = 24, Padding = new Padding(8, 4, 0, 0), Text = "" };

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells
            };

            _grid.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex >= 0) AcceptCurrent();
            };

            _grid.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    AcceptCurrent();
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
                else if (e.KeyCode == Keys.Escape)
                {
                    DialogResult = DialogResult.Cancel;
                    Close();
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
            };

            Controls.Add(_grid);
            Controls.Add(_lblInfo);
            Controls.Add(top);
        }

        private void LoadData()
        {
            using (var db = OpenDbSmart())
            {
                // Tabla artículos “introspected” (puede ser R_Articulos o legacy)
                var artTable = RecambiosSchema.FindArticulosTable(db);
                if (string.IsNullOrWhiteSpace(artTable))
                {
                    _dt = new DataTable();
                    _dt.Columns.Add("INFO", typeof(string));
                    _dt.Rows.Add("No se pudo resolver la tabla de artículos.");
                    _grid.DataSource = _dt;
                    _lblInfo.Text = "Sin datos";
                    return;
                }

                DataTable raw = null;
                try { raw = db.Query("SELECT * FROM " + RecambiosIntrospection.Bracket(artTable)); } catch { raw = null; }

                if (raw == null)
                {
                    _dt = new DataTable();
                    _dt.Columns.Add("INFO", typeof(string));
                    _dt.Rows.Add("No se pudo leer tabla de artículos.");
                    _grid.DataSource = _dt;
                    _lblInfo.Text = "Sin datos";
                    return;
                }

                var idCol = RecambiosIntrospection.FindColumn(raw, "Id", "ID", "ArticuloId", "ARTICULOID");
                var empCol = RecambiosIntrospection.FindColumn(raw, "EmpresaId", "EMPRESA_ID", "Empresa", "EMPRESA");

                var refCol = RecambiosIntrospection.FindColumn(raw, "Referencia", "REFERENCIA", "Codigo", "CODIGO", "Ref", "REF");
                var descCol = RecambiosIntrospection.FindColumn(raw, "Descripcion", "DESCRIPCION", "Nombre", "NOMBRE");
                var stockCol = RecambiosIntrospection.FindColumn(raw, "Stock", "STOCK", "Existencias", "EXISTENCIAS", "Cantidad", "CANTIDAD");
                var costeCol = RecambiosIntrospection.FindColumn(raw, "CosteMedio", "COSTEMEDIO", "Coste", "COSTE", "Costo", "COSTO", "PrecioCoste", "PRECIOCOSTE");
                var pvpCol = RecambiosIntrospection.FindColumn(raw, "Pvp", "PVP", "PrecioVenta", "PRECIOVENTA", "Precio", "PRECIO");

                _dt = new DataTable();
                _dt.Columns.Add("ArticuloId", typeof(long));
                _dt.Columns.Add("Referencia", typeof(string));
                _dt.Columns.Add("Descripcion", typeof(string));
                _dt.Columns.Add("Stock", typeof(decimal));
                _dt.Columns.Add("Coste", typeof(decimal));
                _dt.Columns.Add("Pvp", typeof(decimal));

                foreach (DataRow r in raw.Rows)
                {
                    // Filtro por empresa si existe columna (best-effort)
                    if (_empresaIdFilter > 0 && !string.IsNullOrWhiteSpace(empCol))
                    {
                        try
                        {
                            var emp = Convert.ToInt32(r[empCol]);
                            if (emp != _empresaIdFilter) continue;
                        }
                        catch { /* si no parsea, no filtramos */ }
                    }

                    long id = 0;
                    try
                    {
                        if (!string.IsNullOrWhiteSpace(idCol))
                            id = Convert.ToInt64(r[idCol]);
                    }
                    catch { id = 0; }

                    var rf = !string.IsNullOrWhiteSpace(refCol) ? (Convert.ToString(r[refCol]) ?? "") : "";
                    rf = rf.Trim();
                    if (rf.Length == 0) continue;

                    var ds = !string.IsNullOrWhiteSpace(descCol) ? (Convert.ToString(r[descCol]) ?? "") : "";

                    var st = !string.IsNullOrWhiteSpace(stockCol) ? ToDec(r[stockCol]) : 0m;
                    var co = !string.IsNullOrWhiteSpace(costeCol) ? ToDec(r[costeCol]) : 0m;
                    var pv = !string.IsNullOrWhiteSpace(pvpCol) ? ToDec(r[pvpCol]) : 0m;

                    _dt.Rows.Add(id, rf, ds, st, co, pv);
                }

                _grid.DataSource = _dt;

                // Ocultar ArticuloId (pero disponible para selección)
                try
                {
                    if (_grid.Columns.Contains("ArticuloId"))
                    {
                        _grid.Columns["ArticuloId"].Visible = false;
                        _grid.Columns["ArticuloId"].ReadOnly = true;
                    }
                }
                catch { }

                _lblInfo.Text = "Artículos: " + _dt.Rows.Count;
            }

            ApplyFilter();
        }

        private void ApplyFilter()
        {
            if (_dt == null) return;

            var f = (_txtFiltro.Text ?? "").Trim();
            if (f.Length == 0)
            {
                _grid.DataSource = _dt;
                _lblInfo.Text = "Artículos: " + _dt.Rows.Count;
                return;
            }

            var outDt = _dt.Clone();
            foreach (DataRow r in _dt.Rows)
            {
                var rf = Convert.ToString(r["Referencia"]) ?? "";
                var ds = Convert.ToString(r["Descripcion"]) ?? "";

                if (rf.IndexOf(f, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    ds.IndexOf(f, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    outDt.ImportRow(r);
                }
            }

            _grid.DataSource = outDt;
            _lblInfo.Text = "Filtrados: " + outDt.Rows.Count;
        }

        private void AcceptCurrent()
        {
            if (_grid.CurrentRow == null) return;
            var drv = _grid.CurrentRow.DataBoundItem as DataRowView;
            if (drv == null) return;

            SelectedArticuloId = 0;
            try { SelectedArticuloId = Convert.ToInt64(drv["ArticuloId"]); } catch { SelectedArticuloId = 0; }

            SelectedReferencia = Convert.ToString(drv["Referencia"]) ?? "";
            SelectedDescripcion = Convert.ToString(drv["Descripcion"]) ?? "";
            SelectedStock = ToDec(drv["Stock"]);
            SelectedCoste = ToDec(drv["Coste"]);
            SelectedPvp = ToDec(drv["Pvp"]);

            DialogResult = DialogResult.OK;
            Close();
        }

        private static decimal ToDec(object v)
        {
            try
            {
                if (v == null || v == DBNull.Value) return 0m;
                if (v is decimal d) return d;
                if (v is double db) return (decimal)db;
                if (v is float f) return (decimal)f;
                return Convert.ToDecimal(v);
            }
            catch { return 0m; }
        }
    }
}
