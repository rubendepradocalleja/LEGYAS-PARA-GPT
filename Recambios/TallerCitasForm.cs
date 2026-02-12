// NUEVO: Taller/TallerCitasForm.cs
using System;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Data;

namespace LEGYAS.Taller
{
    /// <summary>
    /// Cita previa (VBSIR). Circuito:
    /// - Cita -> Crear OT (sin duplicar: usa TallerService.CrearOrden)
    /// </summary>
    public sealed class TallerCitasForm : Form
    {
        private DateTimePicker _dtDesde;
        private DateTimePicker _dtHasta;
        private ComboBox _cboEstado;

        private Button _btnCargar;
        private Button _btnNueva;
        private Button _btnEditar;
        private Button _btnBorrar;
        private Button _btnCrearOT;

        private DataGridView _grid;
        private Label _lblInfo;

        public TallerCitasForm()
        {
            Text = "Taller - Cita previa";
            Width = 1280;
            Height = 720;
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
            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, AutoScroll = true, WrapContents = false, Padding = new Padding(8) };

            _dtDesde = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short };
            _dtHasta = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short };

            _cboEstado = new ComboBox { Width = 150, DropDownStyle = ComboBoxStyle.DropDownList };
            _cboEstado.Items.Add("(Todos)");
            _cboEstado.Items.Add("PENDIENTE");
            _cboEstado.Items.Add("EN_ESPERA");
            _cboEstado.Items.Add("EN_TALLER");
            _cboEstado.Items.Add("FINALIZADA");
            _cboEstado.Items.Add("ANULADA");
            _cboEstado.SelectedIndex = 0;

            _btnCargar = new Button { Text = "Cargar", Width = 90 };
            _btnCargar.Click += (s, e) => LoadData();

            _btnNueva = new Button { Text = "Nueva", Width = 90 };
            _btnNueva.Click += (s, e) => EditCita(0);

            _btnEditar = new Button { Text = "Editar", Width = 90 };
            _btnEditar.Click += (s, e) => EditSelected();

            _btnBorrar = new Button { Text = "Borrar", Width = 90 };
            _btnBorrar.Click += (s, e) => DeleteSelected();

            _btnCrearOT = new Button { Text = "Crear OT desde cita", Width = 160 };
            _btnCrearOT.Click += (s, e) => CreateOtFromSelected();

            top.Controls.Add(new Label { Text = "Desde:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            top.Controls.Add(_dtDesde);
            top.Controls.Add(new Label { Text = "Hasta:", AutoSize = true, Padding = new Padding(8, 8, 0, 0) });
            top.Controls.Add(_dtHasta);
            top.Controls.Add(new Label { Text = "Estado:", AutoSize = true, Padding = new Padding(8, 8, 0, 0) });
            top.Controls.Add(_cboEstado);

            top.Controls.Add(_btnCargar);
            top.Controls.Add(_btnNueva);
            top.Controls.Add(_btnEditar);
            top.Controls.Add(_btnBorrar);
            top.Controls.Add(_btnCrearOT);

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

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 28 };
            _lblInfo = new Label { Dock = DockStyle.Fill, TextAlign = System.Drawing.ContentAlignment.MiddleLeft };
            bottom.Controls.Add(_lblInfo);

            Controls.Add(_grid);
            Controls.Add(bottom);
            Controls.Add(top);
        }

        private void Preset()
        {
            var today = DateTime.Today;
            _dtDesde.Value = new DateTime(today.Year, today.Month, 1);
            _dtHasta.Value = today.AddMonths(1);
        }

        private void LoadData()
        {
            if (AppState.EmpresaId <= 0)
            {
                _grid.DataSource = null;
                _lblInfo.Text = "Empresa no seleccionada.";
                return;
            }

            using (var db = OpenDbSmart())
            {
                TallerCitasBootstrap.Ensure(db);

                var d1 = _dtDesde.Value.Date;
                var d2 = _dtHasta.Value.Date.AddDays(1).AddSeconds(-1);

                var dt = db.Query(
                    "SELECT Id, Fecha, Hora, Estado, ClienteNombre, Telefono, VehiculoMatricula, VehiculoModelo, Km, OrdenId, Observ " +
                    "FROM TL_Citas WHERE EmpresaId=? AND Fecha>=? AND Fecha<=? " +
                    "ORDER BY Fecha, Hora, Id",
                    AccessDb.P("@e", AppState.EmpresaId),
                    AccessDb.P("@d1", d1),
                    AccessDb.P("@d2", d2)
                );

                var st = (_cboEstado.SelectedIndex <= 0) ? "" : (Convert.ToString(_cboEstado.SelectedItem) ?? "");
                if (!string.IsNullOrWhiteSpace(st))
                {
                    var filtered = dt.Clone();
                    foreach (DataRow r in dt.Rows)
                    {
                        var s = (Convert.ToString(r["Estado"]) ?? "").Trim().ToUpperInvariant();
                        if (s == st.Trim().ToUpperInvariant()) filtered.ImportRow(r);
                    }
                    dt = filtered;
                }

                _grid.DataSource = dt;
                _lblInfo.Text = $"Citas: {dt.Rows.Count}";
            }
        }

        private long SelectedId()
        {
            try
            {
                if (_grid.CurrentRow == null) return 0;
                var drv = _grid.CurrentRow.DataBoundItem as DataRowView;
                if (drv == null) return 0;
                return Convert.ToInt64(drv["Id"]);
            }
            catch { return 0; }
        }

        private void EditSelected()
        {
            var id = SelectedId();
            if (id <= 0) return;
            EditCita(id);
        }

        private void DeleteSelected()
        {
            var id = SelectedId();
            if (id <= 0) return;

            if (MessageBox.Show(this, "¿Borrar la cita seleccionada?", "Cita", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            using (var db = OpenDbSmart())
            {
                TallerCitasBootstrap.Ensure(db);
                db.ExecuteNonQuery("DELETE FROM TL_Citas WHERE Id=?", AccessDb.P("@p1", id));
            }

            LoadData();
        }

        private void CreateOtFromSelected()
        {
            var id = SelectedId();
            if (id <= 0) return;

            using (var db = OpenDbSmart())
            {
                TallerCitasBootstrap.Ensure(db);

                var dt = db.Query("SELECT * FROM TL_Citas WHERE Id=?", AccessDb.P("@p1", id));
                if (dt.Rows.Count == 0) return;

                var c = dt.Rows[0];

                var ordenId = c["OrdenId"] == DBNull.Value ? 0L : Convert.ToInt64(c["OrdenId"]);
                if (ordenId > 0)
                {
                    MessageBox.Show(this, "Esta cita ya tiene OT vinculada.", "Crear OT", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var cliente = Convert.ToString(c["ClienteNombre"]) ?? "";
                var nif = Convert.ToString(c["ClienteNif"]) ?? "";
                var mat = Convert.ToString(c["VehiculoMatricula"]) ?? "";
                var mod = Convert.ToString(c["VehiculoModelo"]) ?? "";
                long km = 0; try { km = Convert.ToInt64(c["Km"]); } catch { km = 0; }
                var obs = Convert.ToString(c["Observ"]) ?? "";

                var usuario = !string.IsNullOrWhiteSpace(AppState.UsuarioLogin) ? AppState.UsuarioLogin : Environment.UserName;

                string otKey;
                var newOtId = TallerService.CrearOrden(
                    db,
                    AppState.EmpresaId,
                    "A",
                    DateTime.Today,
                    cliente,
                    nif,
                    mat,
                    mod,
                    km,
                    obs,
                    usuario,
                    out otKey
                );

                if (newOtId > 0)
                {
                    db.ExecuteNonQuery(
                        "UPDATE TL_Citas SET OrdenId=?, Estado=?, UpdatedAt=? WHERE Id=?",
                        AccessDb.P("@o", newOtId),
                        AccessDb.P("@st", "EN_TALLER"),
                        AccessDb.P("@u", DateTime.Now),
                        AccessDb.P("@id", id)
                    );

                    MessageBox.Show(this, "OT creada: " + otKey, "Crear OT", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }

            LoadData();
        }

        private void EditCita(long citaId)
        {
            using (var f = new TallerCitaEditDialog(citaId))
            {
                f.ShowDialog(this);
            }
            LoadData();
        }
    }

    internal sealed class TallerCitaEditDialog : Form
    {
        private long _id;

        private DateTimePicker _dtFecha;
        private TextBox _txtHora;
        private ComboBox _cboEstado;

        private TextBox _txtCliente;
        private TextBox _txtNif;
        private TextBox _txtTel;

        private TextBox _txtMat;
        private TextBox _txtModelo;
        private NumericUpDown _numKm;
        private TextBox _txtObs;

        private Button _btnGuardar;
        private Button _btnCancelar;

        public TallerCitaEditDialog(long citaId)
        {
            _id = citaId;

            Text = _id > 0 ? "Editar cita" : "Nueva cita";
            Width = 720;
            Height = 520;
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
            var p = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 11, Padding = new Padding(14) };
            p.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
            p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            _dtFecha = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 140 };
            _txtHora = new TextBox { Width = 80, Text = "09:00" };

            _cboEstado = new ComboBox { Width = 160, DropDownStyle = ComboBoxStyle.DropDownList };
            _cboEstado.Items.AddRange(new object[] { "PENDIENTE", "EN_ESPERA", "EN_TALLER", "FINALIZADA", "ANULADA" });
            _cboEstado.SelectedIndex = 0;

            _txtCliente = new TextBox { Width = 360 };
            _txtNif = new TextBox { Width = 160 };
            _txtTel = new TextBox { Width = 160 };

            _txtMat = new TextBox { Width = 120 };
            _txtModelo = new TextBox { Width = 260 };
            _numKm = new NumericUpDown { Width = 120, Minimum = 0, Maximum = 2000000, Value = 0 };

            _txtObs = new TextBox { Multiline = true, Height = 90, ScrollBars = ScrollBars.Vertical };

            Add(p, 0, "Fecha:", _dtFecha);
            Add(p, 1, "Hora:", _txtHora);
            Add(p, 2, "Estado:", _cboEstado);
            Add(p, 3, "Cliente:", _txtCliente);
            Add(p, 4, "NIF:", _txtNif);
            Add(p, 5, "Teléfono:", _txtTel);
            Add(p, 6, "Matrícula:", _txtMat);
            Add(p, 7, "Modelo:", _txtModelo);
            Add(p, 8, "Km:", _numKm);
            Add(p, 9, "Observaciones:", _txtObs);

            var bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 52, Padding = new Padding(14) };
            _btnGuardar = new Button { Text = "Guardar", Width = 120 };
            _btnGuardar.Click += (s, e) => Save();
            _btnCancelar = new Button { Text = "Cancelar", Width = 120 };
            _btnCancelar.Click += (s, e) => Close();
            bar.Controls.Add(_btnGuardar);
            bar.Controls.Add(_btnCancelar);

            Controls.Add(bar);
            Controls.Add(p);
        }

        private void Add(TableLayoutPanel p, int row, string label, Control ctrl)
        {
            p.RowStyles.Add(new RowStyle(SizeType.Absolute, row == 9 ? 110 : 34));
            var lbl = new Label { Text = label, AutoSize = true, Padding = new Padding(0, 8, 0, 0) };
            p.Controls.Add(lbl, 0, row);
            p.Controls.Add(ctrl, 1, row);
        }

        private void LoadData()
        {
            if (AppState.EmpresaId <= 0) return;

            if (_id <= 0)
            {
                _dtFecha.Value = DateTime.Today;
                return;
            }

            using (var db = OpenDbSmart())
            {
                TallerCitasBootstrap.Ensure(db);
                var dt = db.Query("SELECT * FROM TL_Citas WHERE Id=?", AccessDb.P("@p1", _id));
                if (dt.Rows.Count == 0) return;
                var r = dt.Rows[0];

                try { if (r["Fecha"] != DBNull.Value) _dtFecha.Value = Convert.ToDateTime(r["Fecha"]); } catch { }
                _txtHora.Text = Convert.ToString(r["Hora"]) ?? "";
                var st = (Convert.ToString(r["Estado"]) ?? "PENDIENTE").Trim().ToUpperInvariant();
                if (_cboEstado.Items.Contains(st)) _cboEstado.SelectedItem = st;

                _txtCliente.Text = Convert.ToString(r["ClienteNombre"]) ?? "";
                _txtNif.Text = Convert.ToString(r["ClienteNif"]) ?? "";
                _txtTel.Text = Convert.ToString(r["Telefono"]) ?? "";

                _txtMat.Text = Convert.ToString(r["VehiculoMatricula"]) ?? "";
                _txtModelo.Text = Convert.ToString(r["VehiculoModelo"]) ?? "";
                try { _numKm.Value = Convert.ToDecimal(r["Km"]); } catch { _numKm.Value = 0; }

                _txtObs.Text = Convert.ToString(r["Observ"]) ?? "";
            }
        }

        private void Save()
        {
            if (AppState.EmpresaId <= 0)
            {
                MessageBox.Show(this, "Selecciona una empresa.", "Cita", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var db = OpenDbSmart())
            {
                TallerCitasBootstrap.Ensure(db);

                var now = DateTime.Now;

                if (_id <= 0)
                {
                    db.ExecuteNonQuery(
                        "INSERT INTO TL_Citas (EmpresaId, Fecha, Hora, ClienteNombre, ClienteNif, Telefono, VehiculoMatricula, VehiculoModelo, Km, Observ, Estado, OrdenId, CreatedAt, UpdatedAt) " +
                        "VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?)",
                        AccessDb.P("@e", AppState.EmpresaId),
                        AccessDb.P("@f", _dtFecha.Value.Date),
                        AccessDb.P("@h", (_txtHora.Text ?? "").Trim()),
                        AccessDb.P("@c", (_txtCliente.Text ?? "").Trim()),
                        AccessDb.P("@n", (_txtNif.Text ?? "").Trim()),
                        AccessDb.P("@t", (_txtTel.Text ?? "").Trim()),
                        AccessDb.P("@m", (_txtMat.Text ?? "").Trim()),
                        AccessDb.P("@mo", (_txtModelo.Text ?? "").Trim()),
                        AccessDb.P("@km", (long)_numKm.Value),
                        AccessDb.P("@o", _txtObs.Text ?? ""),
                        AccessDb.P("@st", Convert.ToString(_cboEstado.SelectedItem) ?? "PENDIENTE"),
                        AccessDb.P("@ot", 0L),
                        AccessDb.P("@cr", now),
                        AccessDb.P("@up", now)
                    );
                }
                else
                {
                    db.ExecuteNonQuery(
                        "UPDATE TL_Citas SET Fecha=?, Hora=?, ClienteNombre=?, ClienteNif=?, Telefono=?, VehiculoMatricula=?, VehiculoModelo=?, Km=?, Observ=?, Estado=?, UpdatedAt=? WHERE Id=?",
                        AccessDb.P("@f", _dtFecha.Value.Date),
                        AccessDb.P("@h", (_txtHora.Text ?? "").Trim()),
                        AccessDb.P("@c", (_txtCliente.Text ?? "").Trim()),
                        AccessDb.P("@n", (_txtNif.Text ?? "").Trim()),
                        AccessDb.P("@t", (_txtTel.Text ?? "").Trim()),
                        AccessDb.P("@m", (_txtMat.Text ?? "").Trim()),
                        AccessDb.P("@mo", (_txtModelo.Text ?? "").Trim()),
                        AccessDb.P("@km", (long)_numKm.Value),
                        AccessDb.P("@o", _txtObs.Text ?? ""),
                        AccessDb.P("@st", Convert.ToString(_cboEstado.SelectedItem) ?? "PENDIENTE"),
                        AccessDb.P("@up", now),
                        AccessDb.P("@id", _id)
                    );
                }
            }

            Close();
        }
    }
}
