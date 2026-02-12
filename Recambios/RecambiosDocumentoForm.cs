// Archivo: Recambios/RecambiosDocumentoForm.cs
using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using LEGYAS.Data;

namespace LEGYAS.Recambios
{
    public partial class RecambiosDocumentoForm : Form
    {
        private ComboBox _cboTipo;
        private TextBox _txtSerie;
        private Label _lblNumero;

        private DateTimePicker _dtFecha;

        private TextBox _txtTercero;
        private TextBox _txtNif;
        private TextBox _txtObs;

        private DataGridView _grid;
        private DataTable _dtLines;

        private Label _lblTotal;

        private Button _btnAdd;
        private Button _btnDel;
        private Button _btnGuardar;
        private Button _btnCerrar;

        private Button _btnBuscarArticulo;
        private Button _btnPreview;
        private Button _btnPrint;

        private bool _readOnly;
        private long _docId;

        private int EmpresaIdSafe => (AppState.EmpresaId > 0) ? AppState.EmpresaId : 0;

        public RecambiosDocumentoForm()
        {
            Text = "Recambios - Documento";
            Width = 1100;
            Height = 720;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            InitNew();
        }

        public RecambiosDocumentoForm(long documentoId, bool readOnly)
            : this()
        {
            _docId = documentoId;
            _readOnly = readOnly;

            if (_docId > 0) LoadDocumento(_docId);
            SetReadOnly(_readOnly);
        }

        private static AccessDb OpenDbSmart()
        {
            if (DbSession.IsReady) return DbSession.OpenDb();
            return AccessDb.OpenMain();
        }

        private void BuildUi()
        {
            var top = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 140,
                ColumnCount = 6,
                RowCount = 4
            };
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            _cboTipo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 170 };
            _cboTipo.Items.AddRange(new object[] { "VENTA", "ENTRADA", "SALIDA", "DEVOLUCION", "ENTCEN", "SALCEN", "SALINT" });
            _cboTipo.SelectedIndex = 0;

            _txtSerie = new TextBox { Width = 60, Text = "A" };
            _lblNumero = new Label { AutoSize = true, Text = "Nº (auto)", Padding = new Padding(6, 6, 0, 0) };

            _dtFecha = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 120 };

            _txtTercero = new TextBox { Width = 260 };
            _txtNif = new TextBox { Width = 140 };
            _txtObs = new TextBox { Width = 600 };

            Add(top, 0, 0, "Tipo:", _cboTipo);
            Add(top, 2, 0, "Serie:", _txtSerie);
            Add(top, 4, 0, "Número:", _lblNumero);

            Add(top, 0, 1, "Fecha:", _dtFecha);
            Add(top, 2, 1, "Tercero:", _txtTercero, 4);

            Add(top, 0, 2, "NIF:", _txtNif);
            Add(top, 2, 2, "Obs:", _txtObs, 4);

            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(8) };

            _btnBuscarArticulo = new Button { Text = "Buscar artículo", Width = 120 };
            _btnBuscarArticulo.Click += (s, e) => BuscarArticuloEnLineaActual();
            bar.Controls.Add(_btnBuscarArticulo);

            _btnPreview = new Button { Text = "Vista previa", Width = 110 };
            _btnPreview.Click += (s, e) => { if (_docId > 0) RecambiosPrintService.PreviewDocumento(this, _docId, "Recambios - " + Text); };
            bar.Controls.Add(_btnPreview);

            _btnPrint = new Button { Text = "Imprimir", Width = 90 };
            _btnPrint.Click += (s, e) => { if (_docId > 0) RecambiosPrintService.PrintDocumento(this, _docId, "Recambios - " + Text); };
            bar.Controls.Add(_btnPrint);

            _btnAdd = new Button { Text = "+ Línea", Width = 90 };
            _btnAdd.Click += (s, e) => AddLine();

            _btnDel = new Button { Text = "Eliminar línea", Width = 120 };
            _btnDel.Click += (s, e) => RemoveSelectedLine();

            _btnGuardar = new Button { Text = "Guardar", Width = 120 };
            _btnGuardar.Click += (s, e) => Guardar();

            _btnCerrar = new Button { Text = "Cerrar", Width = 120 };
            _btnCerrar.Click += (s, e) => Close();

            bar.Controls.Add(_btnAdd);
            bar.Controls.Add(_btnDel);
            bar.Controls.Add(_btnGuardar);
            bar.Controls.Add(_btnCerrar);

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = true,
                SelectionMode = DataGridViewSelectionMode.CellSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells
            };

            _grid.CellEndEdit += (s, e) => RecalcRow(e.RowIndex);
            _grid.RowsRemoved += (s, e) => RecalcTotals();

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 34 };
            _lblTotal = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight, Padding = new Padding(0, 0, 12, 0) };
            bottom.Controls.Add(_lblTotal);

            Controls.Add(_grid);
            Controls.Add(bottom);
            Controls.Add(bar);
            Controls.Add(top);
        }

        private void Add(TableLayoutPanel p, int col, int row, string label, Control ctrl, int span = 1)
        {
            var lbl = new Label { Text = label, AutoSize = true, Padding = new Padding(6, 8, 0, 0) };
            p.Controls.Add(lbl, col, row);
            p.Controls.Add(ctrl, col + 1, row);
            if (span > 1) p.SetColumnSpan(ctrl, span);
        }

        private void InitNew()
        {
            _dtFecha.Value = DateTime.Today;

            _dtLines = new DataTable();
            _dtLines.Columns.Add("Referencia", typeof(string));
            _dtLines.Columns.Add("Descripcion", typeof(string));
            _dtLines.Columns.Add("Cantidad", typeof(decimal));
            _dtLines.Columns.Add("Precio", typeof(decimal));
            _dtLines.Columns.Add("Importe", typeof(decimal));

            _grid.DataSource = _dtLines;

            if (_grid.Columns.Contains("Importe"))
                _grid.Columns["Importe"].ReadOnly = true;

            AddLine();
            RecalcTotals();
        }

        private void SetReadOnly(bool ro)
        {
            _readOnly = ro;
            _cboTipo.Enabled = !ro;
            _txtSerie.ReadOnly = ro;
            _dtFecha.Enabled = !ro;
            _txtTercero.ReadOnly = ro;
            _txtNif.ReadOnly = ro;
            _txtObs.ReadOnly = ro;

            _grid.ReadOnly = ro;
            if (_grid.Columns.Contains("Importe")) _grid.Columns["Importe"].ReadOnly = true;

            _btnAdd.Enabled = !ro;
            _btnDel.Enabled = !ro;
            _btnGuardar.Enabled = !ro;
        }

        private void AddLine()
        {
            var r = _dtLines.NewRow();
            r["Referencia"] = "";
            r["Descripcion"] = "";
            r["Cantidad"] = 1m;
            r["Precio"] = 0m;
            r["Importe"] = 0m;
            _dtLines.Rows.Add(r);
        }

        private void RemoveSelectedLine()
        {
            if (_grid.CurrentRow == null) return;
            if (_grid.CurrentRow.Index < 0) return;

            if (_grid.CurrentRow.Index < _dtLines.Rows.Count)
            {
                _dtLines.Rows.RemoveAt(_grid.CurrentRow.Index);
                RecalcTotals();
            }
        }

        private void RecalcRow(int rowIndex)
        {
            try
            {
                if (rowIndex < 0 || rowIndex >= _dtLines.Rows.Count) return;
                var r = _dtLines.Rows[rowIndex];

                var cant = ToDec(r["Cantidad"]);
                var pre = ToDec(r["Precio"]);
                r["Importe"] = cant * pre;

                RecalcTotals();
            }
            catch { }
        }

        private void RecalcTotals()
        {
            decimal total = 0m;
            foreach (DataRow r in _dtLines.Rows)
                total += ToDec(r["Importe"]);

            _lblTotal.Text = "TOTAL: " + total.ToString("N2");
        }

        private void Guardar()
        {
            try
            {
                if (_readOnly) return;

                var clean = _dtLines.Clone();
                foreach (DataRow r in _dtLines.Rows)
                {
                    var rf = (Convert.ToString(r["Referencia"]) ?? "").Trim();
                    if (rf.Length == 0) continue;
                    if (ToDec(r["Cantidad"]) == 0m) continue;
                    clean.ImportRow(r);
                }

                if (clean.Rows.Count == 0)
                {
                    MessageBox.Show(this, "No hay líneas válidas.", "Documento", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var tipo = (Convert.ToString(_cboTipo.SelectedItem) ?? "VENTA").Trim().ToUpperInvariant();
                var serie = (_txtSerie.Text ?? "A").Trim().ToUpperInvariant();
                if (serie.Length == 0) serie = "A";

                var usuario = !string.IsNullOrWhiteSpace(AppState.UsuarioLogin) ? AppState.UsuarioLogin : Environment.UserName;

                using (var db = OpenDbSmart())
                {
                    string docKey;
                    long preId;

                    var docId = RecambiosDocService.CrearDocumentoConLineas(
                        db,
                        EmpresaIdSafe,
                        tipo,
                        serie,
                        _dtFecha.Value.Date,
                        _txtTercero.Text,
                        _txtNif.Text,
                        _txtObs.Text,
                        usuario,
                        clean,
                        out docKey,
                        out preId);

                    _docId = docId;
                    _lblNumero.Text = docKey + (preId > 0 ? $" | PreAsiento: {preId}" : "");

                    MessageBox.Show(this, "Guardado OK: " + docKey + (preId > 0 ? $" (PreAsiento {preId})" : ""),
                        "Recambios", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    SetReadOnly(true);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Guardar documento", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadDocumento(long documentoId)
        {
            try
            {
                using (var db = OpenDbSmart())
                {
                    RecambiosDocBootstrap.Ensure(db);

                    var cab = db.Query("SELECT * FROM RC_Documentos WHERE Id=?", AccessDb.P("@p1", documentoId));
                    if (cab.Rows.Count == 0) return;

                    var r = cab.Rows[0];

                    var tipo = Convert.ToString(r["TipoDoc"]) ?? "VENTA";
                    var serie = Convert.ToString(r["Serie"]) ?? "A";
                    var numero = Convert.ToString(r["Numero"]) ?? "";
                    var fecha = r["Fecha"] is DateTime dt ? dt : DateTime.Today;

                    _cboTipo.SelectedItem = tipo;
                    _txtSerie.Text = serie;
                    _dtFecha.Value = fecha;

                    _txtTercero.Text = Convert.ToString(r["TerceroNombre"]) ?? "";
                    _txtNif.Text = Convert.ToString(r["TerceroNif"]) ?? "";
                    _txtObs.Text = Convert.ToString(r["Observ"]) ?? "";

                    _lblNumero.Text = $"{tipo} {serie}-{numero}";

                    var lines = RecambiosDocService.GetLineas(db, documentoId);

                    _dtLines.Rows.Clear();
                    foreach (DataRow lr in lines.Rows)
                    {
                        var nr = _dtLines.NewRow();
                        nr["Referencia"] = Convert.ToString(lr["Referencia"]) ?? "";
                        nr["Descripcion"] = Convert.ToString(lr["Descripcion"]) ?? "";
                        nr["Cantidad"] = lr["Cantidad"] == DBNull.Value ? 0m : Convert.ToDecimal(lr["Cantidad"]);
                        nr["Precio"] = lr["Precio"] == DBNull.Value ? 0m : Convert.ToDecimal(lr["Precio"]);
                        nr["Importe"] = lr["Importe"] == DBNull.Value ? 0m : Convert.ToDecimal(lr["Importe"]);
                        _dtLines.Rows.Add(nr);
                    }

                    RecalcTotals();
                }
            }
            catch { }
        }
        private void BuscarArticuloEnLineaActual()
        {
            try
            {
                if (_grid.CurrentRow == null) return;
                int i = _grid.CurrentRow.Index;
                if (i < 0 || i >= _dtLines.Rows.Count) return;

                using (var f = new RecambiosArticuloPickerForm())
                {
                    if (f.ShowDialog(this) == DialogResult.OK)
                    {
                        var r = _dtLines.Rows[i];
                        r["Referencia"] = f.SelectedReferencia;
                        r["Descripcion"] = string.IsNullOrWhiteSpace(f.SelectedDescripcion) ? f.SelectedReferencia : f.SelectedDescripcion;

                        // si no hay precio, mete PVP
                        decimal precio = 0m;
                        try { precio = Convert.ToDecimal(r["Precio"]); } catch { precio = 0m; }
                        if (precio == 0m && f.SelectedPvp > 0m) r["Precio"] = f.SelectedPvp;

                        // recalcula (usa tu método existente)
                        RecalcRow(i);
                    }
                }
            }
            catch { }
        }

        private static decimal ToDec(object v)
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
    }
}
