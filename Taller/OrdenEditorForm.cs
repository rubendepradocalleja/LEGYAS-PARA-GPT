using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using LEGYAS.Data;
using LEGYAS.UI;

namespace LEGYAS.Taller
{
    internal partial class OrdenEditorForm : Form
    {
        private readonly AccessDb _db;
        private readonly OrdenRepository _repo;

        private long _ordenId;
        private bool _isNew;

        private TextBox txtNumero;
        private DateTimePicker dtEntrada;
        private DateTimePicker dtSalida;
        private CheckBox chkSalida;
        private ComboBox cmbEstado;

        private TextBox txtCliente;
        private Button btnSelCliente;
        private long? _clienteId;

        private TextBox txtVehiculo;
        private Button btnSelVehiculo;
        private long? _vehiculoId;

        private NumericUpDown numKm;
        private TextBox txtObs;

        private TabControl tabs;
        private DataGridView gridTrabajos;
        private DataGridView gridPiezas;

        private Label lblTotMO;
        private Label lblTotPiezas;
        private Label lblTotTotal;

        private Button btnGuardar;
        private Button btnCerrar;
        private Button btnFacturar;
        private Button btnSalir;

        private DataTable _dtTrabajos;
        private DataTable _dtPiezas;

        public static void OpenNew(IWin32Window owner)
        {
            var dbPath = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(dbPath)) return;

            using (var db = new AccessDb(dbPath))
            {
                TallerBootstrap.EnsureTables(db);
                using (var f = new OrdenEditorForm(db, 0, true))
                    f.ShowDialog(owner);
            }
        }

        public static void OpenEdit(IWin32Window owner, long ordenId)
        {
            var dbPath = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(dbPath)) return;

            using (var db = new AccessDb(dbPath))
            {
                TallerBootstrap.EnsureTables(db);
                using (var f = new OrdenEditorForm(db, ordenId, false))
                    f.ShowDialog(owner);
            }
        }

        private OrdenEditorForm(AccessDb db, long ordenId, bool isNew)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            _repo = new OrdenRepository(_db);

            _ordenId = ordenId;
            _isNew = isNew;

            Text = isNew ? "Nueva Orden" : "Editar Orden";
            Width = 1200;
            Height = 780;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            LoadData();
        }

        private void BuildUi()
        {
            var top = new Panel { Dock = DockStyle.Top, Height = 200, Padding = new Padding(12, 12, 12, 0) };
            var mid = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 0, 12, 0) };
            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 74, Padding = new Padding(12, 8, 12, 12) };

            Controls.Add(mid);
            Controls.Add(bottom);
            Controls.Add(top);

            var tbl = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 6,
                RowCount = 5
            };

            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            for (int i = 0; i < 5; i++) tbl.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            top.Controls.Add(tbl);

            txtNumero = new TextBox { ReadOnly = true, BackColor = SystemColors.ControlLightLight };
            dtEntrada = new DateTimePicker { Format = DateTimePickerFormat.Short };
            dtSalida = new DateTimePicker { Format = DateTimePickerFormat.Short, Enabled = false };
            chkSalida = new CheckBox { Text = "Salida", AutoSize = true };
            cmbEstado = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            cmbEstado.Items.AddRange(new object[] { "ABIERTA", "CERRADA", "FACTURADA" });

            txtCliente = new TextBox { ReadOnly = true, BackColor = SystemColors.ControlLightLight };
            btnSelCliente = new Button { Text = "…", Width = 34 };
            txtVehiculo = new TextBox { ReadOnly = true, BackColor = SystemColors.ControlLightLight };
            btnSelVehiculo = new Button { Text = "…", Width = 34 };

            numKm = new NumericUpDown { Minimum = 0, Maximum = 9999999, DecimalPlaces = 0, ThousandsSeparator = true };
            txtObs = new TextBox { Multiline = true, Height = 64, ScrollBars = ScrollBars.Vertical };

            AddRow(tbl, 0, "Número:", txtNumero, "Entrada:", dtEntrada, "Estado:", cmbEstado);
            AddRow(tbl, 1, "Cliente:", WrapWithButton(txtCliente, btnSelCliente), "Vehículo:", WrapWithButton(txtVehiculo, btnSelVehiculo), "", chkSalida);
            AddRow(tbl, 2, "Km:", numKm, "Salida:", dtSalida, "", new Label { Text = "", AutoSize = true });

            tbl.Controls.Add(MakeLabel("Obs:"), 0, 3);
            tbl.Controls.Add(txtObs, 1, 3);
            tbl.SetColumnSpan(txtObs, 5);

            chkSalida.CheckedChanged += (s, e) => dtSalida.Enabled = chkSalida.Checked;
            btnSelCliente.Click += (s, e) => SelectCliente();
            btnSelVehiculo.Click += (s, e) => SelectVehiculo();
            cmbEstado.SelectedIndexChanged += (s, e) => ApplyLockByEstado();

            tabs = new TabControl { Dock = DockStyle.Fill };
            mid.Controls.Add(tabs);

            var tabMO = new TabPage("Trabajos (MO)");
            var tabPz = new TabPage("Piezas");
            tabs.TabPages.Add(tabMO);
            tabs.TabPages.Add(tabPz);

            gridTrabajos = BuildGridTrabajos();
            gridPiezas = BuildGridPiezas();

            tabMO.Controls.Add(gridTrabajos);
            tabPz.Controls.Add(gridPiezas);

            lblTotMO = new Label { AutoSize = true, Text = "MO: 0.00" };
            lblTotPiezas = new Label { AutoSize = true, Text = "Piezas: 0.00" };
            lblTotTotal = new Label { AutoSize = true, Text = "TOTAL: 0.00", Font = new Font(Font.FontFamily, 10f, FontStyle.Bold) };

            var leftInfo = new FlowLayoutPanel { Dock = DockStyle.Left, Width = 520, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };
            leftInfo.Controls.Add(lblTotMO);
            leftInfo.Controls.Add(new Label { Width = 14 });
            leftInfo.Controls.Add(lblTotPiezas);
            leftInfo.Controls.Add(new Label { Width = 14 });
            leftInfo.Controls.Add(lblTotTotal);

            btnGuardar = new Button { Text = "Guardar", Width = 120, Height = 34 };
            btnCerrar = new Button { Text = "Cerrar", Width = 120, Height = 34 };
            btnFacturar = new Button { Text = "Facturada", Width = 140, Height = 34 };
            btnSalir = new Button { Text = "Salir", Width = 100, Height = 34 };

            var rightBtns = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 560, FlowDirection = FlowDirection.RightToLeft, WrapContents = false };
            rightBtns.Controls.Add(btnSalir);
            rightBtns.Controls.Add(btnGuardar);
            rightBtns.Controls.Add(btnFacturar);
            rightBtns.Controls.Add(btnCerrar);

            bottom.Controls.Add(rightBtns);
            bottom.Controls.Add(leftInfo);

            btnGuardar.Click += (s, e) => SaveAll(false);
            btnCerrar.Click += (s, e) => { cmbEstado.SelectedItem = "CERRADA"; SaveAll(false); };
            btnFacturar.Click += (s, e) => { cmbEstado.SelectedItem = "FACTURADA"; SaveAll(false); };
            btnSalir.Click += (s, e) => Close();
        }

        private void LoadData()
        {
            if (_isNew)
            {
                txtNumero.Text = _repo.NextNumero().ToString();
                dtEntrada.Value = DateTime.Today;
                cmbEstado.SelectedItem = "ABIERTA";
                chkSalida.Checked = false;
                dtSalida.Value = DateTime.Today;

                _dtTrabajos = new DataTable();
                EnsureTrabajosSchema(_dtTrabajos);

                _dtPiezas = new DataTable();
                EnsurePiezasSchema(_dtPiezas);

                BindTables();
                RecalcTotals();
                ApplyLockByEstado();
                return;
            }

            var row = _repo.LoadOrden(_ordenId);
            if (row == null)
            {
                MessageBox.Show("No existe la orden.", "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                Close();
                return;
            }

            txtNumero.Text = Convert.ToString(row["Numero"]);
            dtEntrada.Value = SafeDate(row["FechaEntrada"]) ?? DateTime.Today;

            var fs = SafeDate(row["FechaSalida"]);
            if (fs.HasValue)
            {
                chkSalida.Checked = true;
                dtSalida.Value = fs.Value;
            }
            else
            {
                chkSalida.Checked = false;
                dtSalida.Value = DateTime.Today;
            }

            var est = (Convert.ToString(row["Estado"]) ?? "").Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(est)) est = "ABIERTA";
            cmbEstado.SelectedItem = est;

            _clienteId = SafeLong(row["ClienteId"]);
            _vehiculoId = SafeLong(row["VehiculoId"]);
            numKm.Value = SafeDecimal(row["Km"], 0);

            txtObs.Text = Convert.ToString(row["Observaciones"]);

            LoadClienteVehiculoText();

            _dtTrabajos = _repo.LoadTrabajos(_ordenId);
            EnsureTrabajosSchema(_dtTrabajos);

            _dtPiezas = _repo.LoadPiezas(_ordenId);
            EnsurePiezasSchema(_dtPiezas);

            BindTables();
            RecalcTotals();
            ApplyLockByEstado();
        }

        private void BindTables()
        {
            gridTrabajos.DataSource = _dtTrabajos;
            gridPiezas.DataSource = _dtPiezas;
        }

        private void ApplyLockByEstado()
        {
            var est = (cmbEstado.SelectedItem as string) ?? "ABIERTA";
            var locked = string.Equals(est, "FACTURADA", StringComparison.OrdinalIgnoreCase);

            dtEntrada.Enabled = !locked;
            chkSalida.Enabled = !locked;
            dtSalida.Enabled = !locked && chkSalida.Checked;
            btnSelCliente.Enabled = !locked;
            btnSelVehiculo.Enabled = !locked;
            numKm.Enabled = !locked;
            txtObs.ReadOnly = locked;

            gridTrabajos.ReadOnly = locked;
            gridPiezas.ReadOnly = locked;

            btnCerrar.Enabled = !string.Equals(est, "FACTURADA", StringComparison.OrdinalIgnoreCase);
            btnFacturar.Enabled = !string.Equals(est, "FACTURADA", StringComparison.OrdinalIgnoreCase);
        }

        private void SaveAll(bool silent)
        {
            try
            {
                var est = (cmbEstado.SelectedItem as string) ?? "ABIERTA";
                est = est.Trim().ToUpperInvariant();
                if (string.IsNullOrWhiteSpace(est)) est = "ABIERTA";

                if (_clienteId == null)
                {
                    MessageBox.Show("Selecciona un cliente.", "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (_vehiculoId == null)
                {
                    MessageBox.Show("Selecciona un vehículo.", "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                long numero;
                if (!long.TryParse(txtNumero.Text, out numero) || numero <= 0)
                {
                    numero = _repo.NextNumero();
                    txtNumero.Text = numero.ToString();
                }

                var fechaEntrada = dtEntrada.Value.Date;
                DateTime? fechaSalida = chkSalida.Checked ? (DateTime?)dtSalida.Value.Date : null;

                var km = (long?)Convert.ToInt64(numKm.Value);
                var obs = txtObs.Text ?? "";

                NormalizeAndCalc(_dtTrabajos, true);
                NormalizeAndCalc(_dtPiezas, false);

                if (_isNew)
                {
                    _ordenId = _repo.InsertOrden(numero, fechaEntrada, fechaSalida, est, _clienteId, _vehiculoId, km, obs);
                    _isNew = false;
                }
                else
                {
                    _repo.UpdateOrden(_ordenId, fechaEntrada, fechaSalida, est, _clienteId, _vehiculoId, km, obs);
                }

                _repo.SaveLineTrabajos(_dtTrabajos, _ordenId);
                _repo.SaveLinePiezas(_dtPiezas, _ordenId);

                // Circuito: al marcar FACTURADA generamos Movimiento Taller y Pre-Asiento (PENDIENTE)
                if (string.Equals(est, "FACTURADA", StringComparison.OrdinalIgnoreCase))
                {
                    var svc = new TallerMovimientoService(_db);
                    svc.EnsureMovimientoFacturadaFromOrden(_ordenId);
                }

                RecalcTotals();
                ApplyLockByEstado();

                if (!silent)
                    MessageBox.Show("Guardado OK.", "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error guardando:\n\n" + ex, "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void NormalizeAndCalc(DataTable dt, bool isTrabajos)
        {
            if (dt == null) return;

            foreach (DataRow r in dt.Rows)
            {
                if (r.RowState == DataRowState.Deleted) continue;

                if (isTrabajos)
                {
                    var horas = ToDouble(r["Horas"]);
                    var ph = ToDecimal(r["PrecioHora"]);
                    r["Importe"] = (decimal)horas * ph;
                }
                else
                {
                    var cant = ToDouble(r["Cantidad"]);
                    var pr = ToDecimal(r["Precio"]);
                    r["Importe"] = (decimal)cant * pr;
                }
            }
        }

        private void RecalcTotals()
        {
            decimal mo = 0m;
            decimal pz = 0m;

            if (_dtTrabajos != null)
                foreach (DataRow r in _dtTrabajos.Rows)
                    if (r.RowState != DataRowState.Deleted)
                        mo += ToDecimal(r["Importe"]);

            if (_dtPiezas != null)
                foreach (DataRow r in _dtPiezas.Rows)
                    if (r.RowState != DataRowState.Deleted)
                        pz += ToDecimal(r["Importe"]);

            lblTotMO.Text = "MO: " + mo.ToString("0.00");
            lblTotPiezas.Text = "Piezas: " + pz.ToString("0.00");
            lblTotTotal.Text = "TOTAL: " + (mo + pz).ToString("0.00");
        }

        private DataGridView BuildGridTrabajos()
        {
            var g = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = true,
                AllowUserToDeleteRows = true,
                AutoGenerateColumns = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };

            g.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "OperarioId", HeaderText = "OperarioId", Width = 90 });
            g.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Concepto", HeaderText = "Concepto" });
            g.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Horas", HeaderText = "Horas", Width = 80 });
            g.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "PrecioHora", HeaderText = "€/h", Width = 80 });
            g.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Importe", HeaderText = "Importe", Width = 90, ReadOnly = true });

            g.CellEndEdit += (s, e) => { NormalizeAndCalc(_dtTrabajos, true); RecalcTotals(); };
            g.UserDeletedRow += (s, e) => RecalcTotals();
            return g;
        }

        private DataGridView BuildGridPiezas()
        {
            var g = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = true,
                AllowUserToDeleteRows = true,
                AutoGenerateColumns = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };

            g.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "PiezaId", HeaderText = "PiezaId", Width = 80 });
            g.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Descripcion", HeaderText = "Descripción" });
            g.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Cantidad", HeaderText = "Cant.", Width = 80 });
            g.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Precio", HeaderText = "Precio", Width = 80 });
            g.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Importe", HeaderText = "Importe", Width = 90, ReadOnly = true });

            g.CellEndEdit += (s, e) => { NormalizeAndCalc(_dtPiezas, false); RecalcTotals(); };
            g.UserDeletedRow += (s, e) => RecalcTotals();
            return g;
        }

        private void SelectCliente()
        {
            try
            {
                var dt = _db.Query("SELECT Id, Codigo, Nombre, NIF, Telefono FROM T_Clientes ORDER BY Nombre");
                using (var f = new LookupForm("Seleccionar Cliente", dt, "Id", "Nombre"))
                {
                    if (f.ShowDialog(this) == DialogResult.OK)
                    {
                        _clienteId = ToLongNullable(f.SelectedId);
                        txtCliente.Text = f.SelectedText;
                        _vehiculoId = null;
                        txtVehiculo.Text = "";
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error seleccionando cliente:\n\n" + ex, "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SelectVehiculo()
        {
            if (_clienteId == null)
            {
                MessageBox.Show("Selecciona primero un cliente.", "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                var dt = _db.Query(
                    "SELECT Id, Matricula, Marca, Modelo, Bastidor, Km FROM T_Vehiculos WHERE ClienteId = ? ORDER BY Matricula",
                    AccessDb.P("@p1", _clienteId.Value));

                using (var f = new LookupForm("Seleccionar Vehículo", dt, "Id", "Matricula"))
                {
                    if (f.ShowDialog(this) == DialogResult.OK)
                    {
                        _vehiculoId = ToLongNullable(f.SelectedId);
                        txtVehiculo.Text = f.SelectedText;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error seleccionando vehículo:\n\n" + ex, "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadClienteVehiculoText()
        {
            try
            {
                if (_clienteId != null)
                {
                    var dt = _db.Query("SELECT Nombre FROM T_Clientes WHERE Id = ?", AccessDb.P("@p1", _clienteId.Value));
                    if (dt.Rows.Count > 0) txtCliente.Text = Convert.ToString(dt.Rows[0][0]);
                }
                if (_vehiculoId != null)
                {
                    var dt = _db.Query("SELECT Matricula FROM T_Vehiculos WHERE Id = ?", AccessDb.P("@p1", _vehiculoId.Value));
                    if (dt.Rows.Count > 0) txtVehiculo.Text = Convert.ToString(dt.Rows[0][0]);
                }
            }
            catch { }
        }

        private static Control WrapWithButton(Control text, Button btn)
        {
            var p = new Panel { Dock = DockStyle.Fill };
            text.Dock = DockStyle.Fill;
            btn.Dock = DockStyle.Right;
            p.Controls.Add(text);
            p.Controls.Add(btn);
            return p;
        }

        private static void AddRow(TableLayoutPanel tbl, int row, string l1, Control c1, string l2, Control c2, string l3, Control c3)
        {
            tbl.Controls.Add(MakeLabel(l1), 0, row);
            tbl.Controls.Add(c1, 1, row);
            tbl.Controls.Add(MakeLabel(l2), 2, row);
            tbl.Controls.Add(c2, 3, row);
            tbl.Controls.Add(MakeLabel(l3), 4, row);
            tbl.Controls.Add(c3, 5, row);
        }

        private static Label MakeLabel(string t)
        {
            return new Label { Text = t ?? "", AutoSize = true, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(0, 6, 0, 0) };
        }

        private static void EnsureTrabajosSchema(DataTable dt)
        {
            AddCol(dt, "OperarioId", typeof(long));
            AddCol(dt, "Concepto", typeof(string));
            AddCol(dt, "Horas", typeof(double));
            AddCol(dt, "PrecioHora", typeof(decimal));
            AddCol(dt, "Importe", typeof(decimal));
        }

        private static void EnsurePiezasSchema(DataTable dt)
        {
            AddCol(dt, "PiezaId", typeof(long));
            AddCol(dt, "Descripcion", typeof(string));
            AddCol(dt, "Cantidad", typeof(double));
            AddCol(dt, "Precio", typeof(decimal));
            AddCol(dt, "Importe", typeof(decimal));
        }

        private static void AddCol(DataTable dt, string name, Type type)
        {
            if (!dt.Columns.Contains(name))
                dt.Columns.Add(new DataColumn(name, type));
        }

        private static DateTime? SafeDate(object o)
        {
            if (o == null || o == DBNull.Value) return null;
            DateTime d;
            if (DateTime.TryParse(Convert.ToString(o), out d)) return d;
            return null;
        }

        private static long? SafeLong(object o)
        {
            if (o == null || o == DBNull.Value) return null;
            long n;
            if (long.TryParse(Convert.ToString(o), out n)) return n;
            return null;
        }

        private static decimal SafeDecimal(object o, decimal def)
        {
            if (o == null || o == DBNull.Value) return def;
            decimal n;
            if (decimal.TryParse(Convert.ToString(o), out n)) return n;
            return def;
        }

        private static long? ToLongNullable(object o)
        {
            if (o == null || o == DBNull.Value) return null;
            long n;
            if (long.TryParse(Convert.ToString(o), out n)) return n;
            return null;
        }

        private static double ToDouble(object o)
        {
            double n;
            double.TryParse(Convert.ToString(o), out n);
            return n;
        }

        private static decimal ToDecimal(object o)
        {
            decimal n;
            decimal.TryParse(Convert.ToString(o), out n);
            return n;
        }
    }
}
