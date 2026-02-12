// Archivo: Taller/TallerOrdenForm.cs
using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using LEGYAS.Data;
using LEGYAS.Recambios;

namespace LEGYAS.Taller
{
    public partial class TallerOrdenForm : Form
    {
        private TextBox _txtSerie;
        private Label _lblNumero;

        private DateTimePicker _dtApertura;
        private TextBox _txtCliente;
        private TextBox _txtNif;

        private TextBox _txtMatricula;
        private TextBox _txtModelo;
        private NumericUpDown _numKm;

        private TextBox _txtObs;

        private DataGridView _grid;
        private DataTable _dtLines;

        private Label _lblTotal;
        private CheckBox _chkDescontarStock;

        private Button _btnAdd;
        private Button _btnDel;
        private Button _btnBuscarArticulo;
        private Button _btnGuardar;
        private Button _btnFacturar;
        private Button _btnCerrar;

        private long _ordenId;

        private int EmpresaIdSafe => (AppState.EmpresaId > 0) ? AppState.EmpresaId : 0;

        public TallerOrdenForm()
        {
            Text = "Taller - Orden (OT)";
            Width = 1240;
            Height = 760;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            InitNew();
        }

        public TallerOrdenForm(long ordenId) : this()
        {
            _ordenId = ordenId;
            if (_ordenId > 0) LoadOrden(_ordenId);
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
                Height = 160,
                ColumnCount = 8,
                RowCount = 4
            };
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            _txtSerie = new TextBox { Width = 70, Text = "A" };
            _lblNumero = new Label { AutoSize = true, Text = "OT (auto)", Padding = new Padding(6, 6, 0, 0) };

            _dtApertura = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 120 };
            _txtCliente = new TextBox { Width = 260 };
            _txtNif = new TextBox { Width = 140 };

            _txtMatricula = new TextBox { Width = 120 };
            _txtModelo = new TextBox { Width = 220 };
            _numKm = new NumericUpDown { Width = 120, Minimum = 0, Maximum = 2000000, Value = 0 };

            _txtObs = new TextBox { Width = 700 };

            Add(top, 0, 0, "Serie:", _txtSerie);
            Add(top, 2, 0, "Número:", _lblNumero);
            Add(top, 4, 0, "Apertura:", _dtApertura);

            Add(top, 0, 1, "Cliente:", _txtCliente, 3);
            Add(top, 4, 1, "NIF:", _txtNif);

            Add(top, 0, 2, "Matrícula:", _txtMatricula);
            Add(top, 2, 2, "Modelo:", _txtModelo, 3);
            Add(top, 6, 2, "Km:", _numKm);

            Add(top, 0, 3, "Obs:", _txtObs, 7);

            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(8) };

            _btnAdd = new Button { Text = "+ Línea", Width = 90 };
            _btnAdd.Click += (s, e) => AddLine();

            _btnDel = new Button { Text = "Eliminar línea", Width = 120 };
            _btnDel.Click += (s, e) => RemoveSelectedLine();

            _btnBuscarArticulo = new Button { Text = "Buscar artículo", Width = 120 };
            _btnBuscarArticulo.Click += (s, e) => PickArticuloToCurrentRow();

            _btnGuardar = new Button { Text = "Guardar", Width = 110 };
            _btnGuardar.Click += (s, e) => SaveOrden();

            _btnFacturar = new Button { Text = "Facturar", Width = 110 };
            _btnFacturar.Click += (s, e) => Facturar();

            _chkDescontarStock = new CheckBox { Text = "Descontar stock materiales", AutoSize = true, Checked = false, Padding = new Padding(10, 10, 0, 0) };

            _btnCerrar = new Button { Text = "Cerrar", Width = 110 };
            _btnCerrar.Click += (s, e) => Close();

            bar.Controls.Add(_btnAdd);
            bar.Controls.Add(_btnDel);
            bar.Controls.Add(_btnBuscarArticulo);
            bar.Controls.Add(_btnGuardar);
            bar.Controls.Add(_btnFacturar);
            bar.Controls.Add(_chkDescontarStock);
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
            _dtApertura.Value = DateTime.Today;

            _dtLines = new DataTable();
            _dtLines.Columns.Add("TipoLinea", typeof(string));   // MO / MAT
            _dtLines.Columns.Add("Referencia", typeof(string));
            _dtLines.Columns.Add("Concepto", typeof(string));
            _dtLines.Columns.Add("Cantidad", typeof(decimal));
            _dtLines.Columns.Add("Precio", typeof(decimal));
            _dtLines.Columns.Add("Importe", typeof(decimal));

            _grid.DataSource = _dtLines;

            // TipoLinea como combo
            var cTipo = new DataGridViewComboBoxColumn();
            cTipo.Name = "TipoLinea";
            cTipo.HeaderText = "TipoLinea";
            cTipo.DataPropertyName = "TipoLinea";
            cTipo.Items.Add("MO");
            cTipo.Items.Add("MAT");

            _grid.Columns.Remove("TipoLinea");
            _grid.Columns.Insert(0, cTipo);

            if (_grid.Columns.Contains("Importe"))
                _grid.Columns["Importe"].ReadOnly = true;

            AddLine();
            RecalcTotals();
        }

        private void AddLine()
        {
            var r = _dtLines.NewRow();
            r["TipoLinea"] = "MO";
            r["Referencia"] = "";
            r["Concepto"] = "";
            r["Cantidad"] = 1m;
            r["Precio"] = 0m;
            r["Importe"] = 0m;
            _dtLines.Rows.Add(r);
        }

        private void RemoveSelectedLine()
        {
            if (_grid.CurrentRow == null) return;
            int idx = _grid.CurrentRow.Index;
            if (idx < 0 || idx >= _dtLines.Rows.Count) return;

            _dtLines.Rows.RemoveAt(idx);
            RecalcTotals();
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

        private void PickArticuloToCurrentRow()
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
                        r["TipoLinea"] = "MAT";
                        r["Referencia"] = f.SelectedReferencia;
                        r["Concepto"] = string.IsNullOrWhiteSpace(f.SelectedDescripcion) ? f.SelectedReferencia : f.SelectedDescripcion;

                        if (ToDec(r["Precio"]) == 0m && f.SelectedPvp > 0m) r["Precio"] = f.SelectedPvp;
                        if (ToDec(r["Cantidad"]) == 0m) r["Cantidad"] = 1m;

                        r["Importe"] = ToDec(r["Cantidad"]) * ToDec(r["Precio"]);
                        RecalcTotals();
                    }
                }
            }
            catch { }
        }

        private void SaveOrden()
        {
            try
            {
                var usuario = !string.IsNullOrWhiteSpace(AppState.UsuarioLogin) ? AppState.UsuarioLogin : Environment.UserName;

                // Limpieza líneas vacías
                var clean = _dtLines.Clone();
                foreach (DataRow r in _dtLines.Rows)
                {
                    var con = (Convert.ToString(r["Concepto"]) ?? "").Trim();
                    var rf = (Convert.ToString(r["Referencia"]) ?? "").Trim();
                    if (con.Length == 0 && rf.Length == 0) continue;
                    if (ToDec(r["Cantidad"]) == 0m) continue;
                    clean.ImportRow(r);
                }

                using (var db = OpenDbSmart())
                {
                    if (_ordenId <= 0)
                    {
                        string otKey;
                        _ordenId = TallerService.CrearOrden(
                            db,
                            EmpresaIdSafe,
                            _txtSerie.Text,
                            _dtApertura.Value.Date,
                            _txtCliente.Text,
                            _txtNif.Text,
                            _txtMatricula.Text,
                            _txtModelo.Text,
                            (long)_numKm.Value,
                            _txtObs.Text,
                            usuario,
                            out otKey
                        );

                        _lblNumero.Text = otKey;
                    }

                    TallerService.SaveLineas(db, EmpresaIdSafe, _ordenId, clean, usuario);
                }

                MessageBox.Show(this, "OT guardada OK.", "Taller", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Guardar OT", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadOrden(long ordenId)
        {
            using (var db = OpenDbSmart())
            {
                TallerBootstrap.Ensure(db);

                var r = TallerService.GetOrden(db, ordenId);
                if (r == null) return;

                _txtSerie.Text = Convert.ToString(r["Serie"]) ?? "A";
                _lblNumero.Text = "OT " + _txtSerie.Text + "-" + (Convert.ToString(r["Numero"]) ?? "");

                if (r["FechaApertura"] is DateTime fa) _dtApertura.Value = fa;

                _txtCliente.Text = Convert.ToString(r["ClienteNombre"]) ?? "";
                _txtNif.Text = Convert.ToString(r["ClienteNif"]) ?? "";
                _txtMatricula.Text = Convert.ToString(r["VehiculoMatricula"]) ?? "";
                _txtModelo.Text = Convert.ToString(r["VehiculoModelo"]) ?? "";
                _txtObs.Text = Convert.ToString(r["Observ"]) ?? "";

                try { _numKm.Value = Convert.ToDecimal(r["Km"]); } catch { _numKm.Value = 0; }

                var lines = TallerService.GetLineas(db, ordenId);

                _dtLines.Rows.Clear();
                foreach (DataRow lr in lines.Rows)
                {
                    var nr = _dtLines.NewRow();
                    nr["TipoLinea"] = Convert.ToString(lr["TipoLinea"]) ?? "MO";
                    nr["Referencia"] = Convert.ToString(lr["Referencia"]) ?? "";
                    nr["Concepto"] = Convert.ToString(lr["Concepto"]) ?? "";
                    nr["Cantidad"] = lr["Cantidad"] == DBNull.Value ? 0m : Convert.ToDecimal(lr["Cantidad"]);
                    nr["Precio"] = lr["Precio"] == DBNull.Value ? 0m : Convert.ToDecimal(lr["Precio"]);
                    nr["Importe"] = lr["Importe"] == DBNull.Value ? 0m : Convert.ToDecimal(lr["Importe"]);
                    _dtLines.Rows.Add(nr);
                }

                RecalcTotals();
            }
        }

        private void Facturar()
        {
            try
            {
                if (_ordenId <= 0)
                {
                    MessageBox.Show(this, "Primero guarda la OT.", "Taller", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                SaveOrden();

                var usuario = !string.IsNullOrWhiteSpace(AppState.UsuarioLogin) ? AppState.UsuarioLogin : Environment.UserName;

                using (var db = OpenDbSmart())
                {
                    string facKey;
                    long preId;

                    long facId = TallerService.FacturarOrden(
                        db,
                        EmpresaIdSafe,
                        _ordenId,
                        "A",
                        DateTime.Today,
                        _chkDescontarStock.Checked,
                        usuario,
                        out facKey,
                        out preId
                    );

                    MessageBox.Show(this, "Factura OK: " + facKey + (preId > 0 ? " (PreAsiento " + preId + ")" : ""),
                        "Taller", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    using (var f = new TallerFacturaForm(facId))
                        f.ShowDialog(this);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Facturar", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
