// REEMPLAZAR ENTERO
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Windows.Forms;
using LEGYAS.Core;
using LEGYAS.Data;
using LEGYAS.Facturacion;
using LEGYAS.Security;
using LEGYAS.Tools.Export;

namespace LEGYAS.Taller
{
    public sealed class TallerServicioGruaVbsirForm : LegyasModuleForm
    {
        private SplitContainer _split;
        private DataGridView _gList;
        private DataGridView _gCargos;

        private DateTimePicker _dtDesde, _dtHasta;
        private ComboBox _cmbEstado;
        private TextBox _txtBuscar;

        private Button _btnCargar, _btnNuevo, _btnGuardar, _btnBorrar, _btnDuplicar;
        private Button _btnCargoAdd, _btnCargoEdit, _btnCargoDel;
        private Button _btnAutoFact, _btnEmitir, _btnAnular;
        private Button _btnPdf, _btnCsv;

        private DateTimePicker _dtFecha;
        private TextBox _txtCliente, _txtMatricula, _txtOrigen, _txtDestino, _txtObs, _txtRef;
        private Label _lblFactura, _lblTotal;

        private long _currentId;
        private DataTable _dtList;
        private DataTable _dtCargos;

        public TallerServicioGruaVbsirForm()
        {
            Text = "Taller - Servicio Grúa (VBSIR)";
            Width = 1400;
            Height = 820;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Preset();
            EnsureSchema();
            LoadList();
        }

        protected override void OnEmpresaChanged()
        {
            try { LoadList(); } catch { }
        }

        private int EmpresaIdSafe => EmpresaId > 0 ? EmpresaId : (AppState.EmpresaId > 0 ? AppState.EmpresaId : 0);

        private static AccessDb OpenDbSmart() => DbSession.IsReady ? DbSession.OpenDb() : AccessDb.OpenMain();

        private void EnsureSchema()
        {
            using (var db = OpenDbSmart())
                TallerVbsirParityBootstrap.Ensure(db);
        }

        private void BuildUi()
        {
            var top = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 48,
                WrapContents = false,
                AutoScroll = true,
                Padding = new Padding(8)
            };

            _dtDesde = new DateTimePicker { Width = 130, Format = DateTimePickerFormat.Short };
            _dtHasta = new DateTimePicker { Width = 130, Format = DateTimePickerFormat.Short };

            _cmbEstado = new ComboBox { Width = 140, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbEstado.Items.AddRange(new object[] { "(Todos)", "ABIERTA", "FACTURADA", "ANULADA" });
            _cmbEstado.SelectedIndex = 0;

            _txtBuscar = new TextBox { Width = 240 };

            _btnCargar = new Button { Text = "Cargar", Width = 90 };
            _btnCargar.Click += (s, e) => LoadList();

            _btnNuevo = new Button { Text = "Nuevo", Width = 90 };
            _btnNuevo.Click += (s, e) => NewServicio();

            _btnGuardar = new Button { Text = "Guardar", Width = 90 };
            _btnGuardar.Click += (s, e) => SaveServicio();

            _btnBorrar = new Button { Text = "Borrar", Width = 90 };
            _btnBorrar.Click += (s, e) => DeleteServicio();

            _btnDuplicar = new Button { Text = "Duplicar", Width = 90 };
            _btnDuplicar.Click += (s, e) => DuplicateServicio();

            _btnPdf = new Button { Text = "PDF", Width = 70 };
            _btnPdf.Click += (s, e) => ExportPdf();

            _btnCsv = new Button { Text = "CSV", Width = 70 };
            _btnCsv.Click += (s, e) => ExportCsv();

            top.Controls.Add(new Label { Text = "Desde:", AutoSize = true, Padding = new Padding(0, 10, 0, 0) });
            top.Controls.Add(_dtDesde);
            top.Controls.Add(new Label { Text = "Hasta:", AutoSize = true, Padding = new Padding(10, 10, 0, 0) });
            top.Controls.Add(_dtHasta);
            top.Controls.Add(new Label { Text = "Estado:", AutoSize = true, Padding = new Padding(10, 10, 0, 0) });
            top.Controls.Add(_cmbEstado);
            top.Controls.Add(new Label { Text = "Buscar:", AutoSize = true, Padding = new Padding(10, 10, 0, 0) });
            top.Controls.Add(_txtBuscar);

            top.Controls.Add(_btnCargar);
            top.Controls.Add(_btnNuevo);
            top.Controls.Add(_btnGuardar);
            top.Controls.Add(_btnBorrar);
            top.Controls.Add(_btnDuplicar);
            top.Controls.Add(_btnPdf);
            top.Controls.Add(_btnCsv);

            Controls.Add(top);

            _split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical, SplitterDistance = 520, SplitterWidth = 6 };
            Controls.Add(_split);

            _gList = MakeGrid(true);
            _gList.SelectionChanged += (s, e) => LoadSelected();
            _split.Panel1.Controls.Add(_gList);

            var right = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };
            _split.Panel2.Controls.Add(right);

            var form = new TableLayoutPanel { Dock = DockStyle.Top, Height = 180, ColumnCount = 4, RowCount = 4, AutoSize = false };
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

            _dtFecha = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 140 };
            _txtCliente = new TextBox { Width = 260 };
            _txtMatricula = new TextBox { Width = 140 };
            _txtOrigen = new TextBox { Width = 260 };
            _txtDestino = new TextBox { Width = 260 };
            _txtRef = new TextBox { Width = 180 };
            _txtObs = new TextBox { Multiline = true, Height = 60, ScrollBars = ScrollBars.Vertical };

            _lblFactura = new Label { AutoSize = true, Text = "Factura: -" };
            _lblTotal = new Label { AutoSize = true, Font = new System.Drawing.Font(System.Drawing.SystemFonts.MessageBoxFont.FontFamily, 11f, System.Drawing.FontStyle.Bold), Text = "Total: 0,00" };

            form.Controls.Add(new Label { Text = "Fecha:", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, 0);
            form.Controls.Add(_dtFecha, 1, 0);
            form.Controls.Add(new Label { Text = "Matrícula:", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 2, 0);
            form.Controls.Add(_txtMatricula, 3, 0);

            form.Controls.Add(new Label { Text = "Cliente:", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, 1);
            form.Controls.Add(_txtCliente, 1, 1);
            form.Controls.Add(new Label { Text = "Ref:", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 2, 1);
            form.Controls.Add(_txtRef, 3, 1);

            form.Controls.Add(new Label { Text = "Origen:", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, 2);
            form.Controls.Add(_txtOrigen, 1, 2);
            form.Controls.Add(new Label { Text = "Destino:", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 2, 2);
            form.Controls.Add(_txtDestino, 3, 2);

            form.Controls.Add(new Label { Text = "Obs:", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, 3);
            form.Controls.Add(_txtObs, 1, 3);
            form.SetColumnSpan(_txtObs, 3);

            right.Controls.Add(form);

            var pnlInfo = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 34, AutoScroll = true, WrapContents = false };
            pnlInfo.Controls.Add(_lblFactura);
            pnlInfo.Controls.Add(new Label { Text = "   ", AutoSize = true });
            pnlInfo.Controls.Add(_lblTotal);
            right.Controls.Add(pnlInfo);

            var cargoTop = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, AutoScroll = true, WrapContents = false };

            _btnCargoAdd = new Button { Text = "Añadir cargo", Width = 120 };
            _btnCargoEdit = new Button { Text = "Editar cargo", Width = 120 };
            _btnCargoDel = new Button { Text = "Borrar cargo", Width = 120 };

            _btnCargoAdd.Click += (s, e) => CargoAdd();
            _btnCargoEdit.Click += (s, e) => CargoEdit();
            _btnCargoDel.Click += (s, e) => CargoDelete();

            _btnAutoFact = new Button { Text = "AutoFact (borrador)", Width = 160 };
            _btnEmitir = new Button { Text = "Emitir factura", Width = 120 };
            _btnAnular = new Button { Text = "Anular factura", Width = 120 };

            _btnAutoFact.Click += (s, e) => AutoFact(emitir: false);
            _btnEmitir.Click += (s, e) => AutoFact(emitir: true);
            _btnAnular.Click += (s, e) => AnularFactura();

            cargoTop.Controls.Add(_btnCargoAdd);
            cargoTop.Controls.Add(_btnCargoEdit);
            cargoTop.Controls.Add(_btnCargoDel);
            cargoTop.Controls.Add(new Label { Text = "     ", AutoSize = true });
            cargoTop.Controls.Add(_btnAutoFact);
            cargoTop.Controls.Add(_btnEmitir);
            cargoTop.Controls.Add(_btnAnular);

            right.Controls.Add(cargoTop);

            _gCargos = MakeGrid(true);
            right.Controls.Add(_gCargos);
        }

        private void Preset()
        {
            _dtHasta.Value = DateTime.Today;
            _dtDesde.Value = DateTime.Today.AddDays(-30);
        }

        private DataGridView MakeGrid(bool readOnly)
        {
            return new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = readOnly,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells
            };
        }

        private void LoadList()
        {
            int emp = EmpresaIdSafe;
            if (emp <= 0)
            {
                MessageBox.Show(this, "Selecciona empresa.", "LEGYAS");
                return;
            }

            using (var db = OpenDbSmart())
            {
                TallerVbsirParityBootstrap.Ensure(db);

                var d1 = _dtDesde.Value.Date;
                var d2 = _dtHasta.Value.Date.AddDays(1).AddSeconds(-1);

                var estado = (_cmbEstado.SelectedItem?.ToString() ?? "(Todos)").Trim();
                var q = (_txtBuscar.Text ?? "").Trim();

                var sql =
                    "SELECT TOP 500 Id, Fecha, Estado, ClienteNombre, VehiculoMatricula, Origen, Destino, Total, FacturaId, FacturaSerie, FacturaNumero " +
                    "FROM TL_ServiciosGrua WHERE EmpresaId=? AND Fecha BETWEEN ? AND ? ";

                var ps = new List<System.Data.OleDb.OleDbParameter>
                {
                    AccessDb.P("@p1", emp),
                    AccessDb.P("@p2", d1),
                    AccessDb.P("@p3", d2)
                };

                if (!string.IsNullOrWhiteSpace(estado) && estado != "(Todos)")
                {
                    sql += " AND Estado=?";
                    ps.Add(AccessDb.P("@p4", estado));
                }

                if (!string.IsNullOrWhiteSpace(q))
                {
                    sql += " AND (ClienteNombre LIKE ? OR VehiculoMatricula LIKE ? OR Origen LIKE ? OR Destino LIKE ? OR Ref LIKE ?)";
                    var like = "%" + q.Replace("'", "''") + "%";
                    ps.Add(AccessDb.P("@q1", like));
                    ps.Add(AccessDb.P("@q2", like));
                    ps.Add(AccessDb.P("@q3", like));
                    ps.Add(AccessDb.P("@q4", like));
                    ps.Add(AccessDb.P("@q5", like));
                }

                sql += " ORDER BY Fecha DESC, Id DESC";

                _dtList = db.Query(sql, ps.ToArray());
                _gList.DataSource = _dtList;
            }

            if (_dtList.Rows.Count > 0)
            {
                _gList.ClearSelection();
                _gList.Rows[0].Selected = true;
                LoadSelected();
            }
            else
            {
                _currentId = 0;
                _gCargos.DataSource = null;
                _lblFactura.Text = "Factura: -";
                _lblTotal.Text = "Total: 0,00";
            }
        }

        private long GetSelectedId()
        {
            if (_gList.CurrentRow == null) return 0;
            var drv = _gList.CurrentRow.DataBoundItem as DataRowView;
            if (drv == null) return 0;
            return ToLong(drv.Row["Id"], 0);
        }

        private void LoadSelected()
        {
            var id = GetSelectedId();
            if (id <= 0) return;

            _currentId = id;

            using (var db = OpenDbSmart())
            {
                var cab = db.Query("SELECT * FROM TL_ServiciosGrua WHERE Id=?", AccessDb.P("@p1", id));
                if (cab.Rows.Count == 0) return;
                var r = cab.Rows[0];

                _dtFecha.Value = ToDate(r["Fecha"], DateTime.Today);
                _txtCliente.Text = ToStr(r, "ClienteNombre");
                _txtMatricula.Text = ToStr(r, "VehiculoMatricula");
                _txtOrigen.Text = ToStr(r, "Origen");
                _txtDestino.Text = ToStr(r, "Destino");
                _txtObs.Text = ToStr(r, "Observaciones");
                _txtRef.Text = ToStr(r, "Ref");

                var fid = ToLong(r["FacturaId"], 0);
                var fser = ToStr(r, "FacturaSerie");
                var fnum = ToLong(r["FacturaNumero"], 0);
                _lblFactura.Text = fid > 0 ? $"Factura: {fser}-{fnum} (ID={fid})" : "Factura: -";

                var total = ToDec(r["Total"], 0m);
                _lblTotal.Text = "Total: " + total.ToString("0.00");

                LoadCargos(db, id);
            }
        }

        private void LoadCargos(AccessDb db, long gruaId)
        {
            _dtCargos = db.Query(
                "SELECT Id, Concepto, Cantidad, Precio, DtoPct, IvaPct, Importe FROM TL_ServiciosGruaCargos WHERE GruaId=? ORDER BY Orden, Id",
                AccessDb.P("@p1", gruaId)
            );
            _gCargos.DataSource = _dtCargos;
        }

        private void NewServicio()
        {
            _currentId = 0;
            _dtFecha.Value = DateTime.Today;
            _txtCliente.Text = "";
            _txtMatricula.Text = "";
            _txtOrigen.Text = "";
            _txtDestino.Text = "";
            _txtObs.Text = "";
            _txtRef.Text = "";
            _lblFactura.Text = "Factura: -";
            _lblTotal.Text = "Total: 0,00";
            _gCargos.DataSource = null;
        }

        private void SaveServicio()
        {
            int emp = EmpresaIdSafe;
            if (emp <= 0) { MessageBox.Show(this, "Empresa no seleccionada."); return; }

            using (var db = OpenDbSmart())
            {
                TallerVbsirParityBootstrap.Ensure(db);

                if (_currentId <= 0)
                {
                    db.ExecuteNonQuery(
                        "INSERT INTO TL_ServiciosGrua (EmpresaId, Fecha, ClienteNombre, VehiculoMatricula, Origen, Destino, Estado, Total, Observaciones, Ref) " +
                        "VALUES (?,?,?,?,?,?,?,?,?,?)",
                        AccessDb.P("@e", emp),
                        AccessDb.P("@f", _dtFecha.Value.Date),
                        AccessDb.P("@c", (_txtCliente.Text ?? "").Trim()),
                        AccessDb.P("@m", (_txtMatricula.Text ?? "").Trim()),
                        AccessDb.P("@o", (_txtOrigen.Text ?? "").Trim()),
                        AccessDb.P("@d", (_txtDestino.Text ?? "").Trim()),
                        AccessDb.P("@s", "ABIERTA"),
                        AccessDb.P("@t", 0m),
                        AccessDb.P("@ob", (_txtObs.Text ?? "").Trim()),
                        AccessDb.P("@r", (_txtRef.Text ?? "").Trim())
                    );
                    _currentId = ToLong(db.ExecuteScalar("SELECT @@IDENTITY"), 0);
                }
                else
                {
                    db.ExecuteNonQuery(
                        "UPDATE TL_ServiciosGrua SET Fecha=?, ClienteNombre=?, VehiculoMatricula=?, Origen=?, Destino=?, Observaciones=?, Ref=? WHERE Id=?",
                        AccessDb.P("@f", _dtFecha.Value.Date),
                        AccessDb.P("@c", (_txtCliente.Text ?? "").Trim()),
                        AccessDb.P("@m", (_txtMatricula.Text ?? "").Trim()),
                        AccessDb.P("@o", (_txtOrigen.Text ?? "").Trim()),
                        AccessDb.P("@d", (_txtDestino.Text ?? "").Trim()),
                        AccessDb.P("@ob", (_txtObs.Text ?? "").Trim()),
                        AccessDb.P("@r", (_txtRef.Text ?? "").Trim()),
                        AccessDb.P("@id", _currentId)
                    );
                }

                RecalcTotal(db, _currentId);
            }

            LoadList();
            SelectIdInList(_currentId);
            LoadSelected();
        }

        private void RecalcTotal(AccessDb db, long gruaId)
        {
            var dt = db.Query("SELECT SUM(Importe) AS Total FROM TL_ServiciosGruaCargos WHERE GruaId=?", AccessDb.P("@p1", gruaId));
            decimal total = 0m;
            if (dt.Rows.Count > 0)
                total = ToDec(dt.Rows[0]["Total"], 0m);

            db.ExecuteNonQuery("UPDATE TL_ServiciosGrua SET Total=? WHERE Id=?", AccessDb.P("@t", total), AccessDb.P("@id", gruaId));
        }

        private void DeleteServicio()
        {
            if (_currentId <= 0) return;

            if (MessageBox.Show(this, "¿Borrar servicio grúa y cargos?", "LEGYAS", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            using (var db = OpenDbSmart())
            {
                db.ExecuteNonQuery("DELETE FROM TL_ServiciosGruaCargos WHERE GruaId=?", AccessDb.P("@p1", _currentId));
                db.ExecuteNonQuery("DELETE FROM TL_ServiciosGrua WHERE Id=?", AccessDb.P("@p1", _currentId));
            }

            LoadList();
        }

        private void CargoAdd()
        {
            if (_currentId <= 0)
            {
                SaveServicio();
                if (_currentId <= 0) return;
            }

            var dlg = new CargoDialog();
            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            using (var db = OpenDbSmart())
            {
                int emp = EmpresaIdSafe;
                db.ExecuteNonQuery(
                    "INSERT INTO TL_ServiciosGruaCargos (EmpresaId, GruaId, Orden, Concepto, Cantidad, Precio, DtoPct, IvaPct, Importe, CreatedAt) " +
                    "VALUES (?,?,?,?,?,?,?,?,?,?)",
                    AccessDb.P("@e", emp),
                    AccessDb.P("@g", _currentId),
                    AccessDb.P("@o", 0),
                    AccessDb.P("@c", dlg.Concepto),
                    AccessDb.P("@q", dlg.Cantidad),
                    AccessDb.P("@p", dlg.Precio),
                    AccessDb.P("@d", dlg.DtoPct),
                    AccessDb.P("@i", dlg.IvaPct),
                    AccessDb.P("@im", dlg.Importe),
                    AccessDb.P("@t", DateTime.Now)
                );

                RecalcTotal(db, _currentId);
                LoadCargos(db, _currentId);
            }

            LoadSelected();
        }

        private DataRow CurrentCargoRowOrNull()
        {
            if (_gCargos.CurrentRow == null) return null;
            var drv = _gCargos.CurrentRow.DataBoundItem as DataRowView;
            return drv != null ? drv.Row : null;
        }

        private void CargoEdit()
        {
            var r = CurrentCargoRowOrNull();
            if (r == null) return;

            var dlg = new CargoDialog
            {
                Concepto = ToStr(r, "Concepto"),
                Cantidad = ToDec(r["Cantidad"], 1m),
                Precio = ToDec(r["Precio"], 0m),
                DtoPct = ToDec(r["DtoPct"], 0m),
                IvaPct = ToDec(r["IvaPct"], 21m)
            };
            dlg.Recalc();

            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            var id = ToLong(r["Id"], 0);
            if (id <= 0) return;

            using (var db = OpenDbSmart())
            {
                db.ExecuteNonQuery(
                    "UPDATE TL_ServiciosGruaCargos SET Concepto=?, Cantidad=?, Precio=?, DtoPct=?, IvaPct=?, Importe=? WHERE Id=?",
                    AccessDb.P("@c", dlg.Concepto),
                    AccessDb.P("@q", dlg.Cantidad),
                    AccessDb.P("@p", dlg.Precio),
                    AccessDb.P("@d", dlg.DtoPct),
                    AccessDb.P("@i", dlg.IvaPct),
                    AccessDb.P("@im", dlg.Importe),
                    AccessDb.P("@id", id)
                );
                RecalcTotal(db, _currentId);
                LoadCargos(db, _currentId);
            }

            LoadSelected();
        }

        private void CargoDelete()
        {
            var r = CurrentCargoRowOrNull();
            if (r == null) return;

            var id = ToLong(r["Id"], 0);
            if (id <= 0) return;

            if (MessageBox.Show(this, "¿Borrar cargo seleccionado?", "LEGYAS", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            using (var db = OpenDbSmart())
            {
                db.ExecuteNonQuery("DELETE FROM TL_ServiciosGruaCargos WHERE Id=?", AccessDb.P("@p1", id));
                RecalcTotal(db, _currentId);
                LoadCargos(db, _currentId);
            }

            LoadSelected();
        }

        private void AutoFact(bool emitir)
        {
            if (_currentId <= 0) { MessageBox.Show(this, "Selecciona/crea un servicio."); return; }

            using (var db = OpenDbSmart())
            {
                TallerVbsirParityBootstrap.Ensure(db);

                var cab = db.Query("SELECT * FROM TL_ServiciosGrua WHERE Id=?", AccessDb.P("@p1", _currentId));
                if (cab.Rows.Count == 0) return;
                var gr = cab.Rows[0];

                var cliente = SafeStr(gr, "ClienteNombre");
                var obs = BuildObsFromGrua(gr);

                var facturaId = ToLong(gr["FacturaId"], 0);
                var fsvc = new FacturasService(db);

                if (facturaId <= 0)
                {
                    facturaId = fsvc.CreateBorrador(EmpresaIdSafe, ToDate(gr["Fecha"], DateTime.Today), "F", cliente, obs, 0, "GRUA", "");
                    db.ExecuteNonQuery("UPDATE TL_ServiciosGrua SET FacturaId=? WHERE Id=?", AccessDb.P("@f", facturaId), AccessDb.P("@id", _currentId));
                }
                // ✅ NO UpdateCabecera con parametro 'tipo' (tu error). Si existe, respetamos la cabecera.

                var lineas = fsvc.BuildLineasTable();
                var cargos = db.Query(
                    "SELECT Concepto, Cantidad, Precio, DtoPct, IvaPct FROM TL_ServiciosGruaCargos WHERE GruaId=? ORDER BY Orden, Id",
                    AccessDb.P("@p1", _currentId)
                );

                foreach (DataRow r in cargos.Rows)
                {
                    var nr = lineas.NewRow();
                    nr["Id"] = 0L;
                    nr["ArticuloId"] = 0L;
                    nr["Concepto"] = (r["Concepto"] == DBNull.Value ? "" : r["Concepto"].ToString());
                    nr["Cantidad"] = ToDec(r["Cantidad"], 1m);
                    nr["Precio"] = ToDec(r["Precio"], 0m);
                    nr["DtoPct"] = ToDec(r["DtoPct"], 0m);
                    nr["IvaPct"] = ToDec(r["IvaPct"], 21m);
                    lineas.Rows.Add(nr);
                }

                fsvc.SaveLineas(facturaId, lineas);
                fsvc.RecalcFactura(facturaId);

                if (emitir)
                    fsvc.Emitir(EmpresaIdSafe, facturaId);

                // Actualizar resumen factura en grúa
                try
                {
                    var cabF = fsvc.LoadFactura(facturaId);
                    if (cabF.Rows.Count > 0)
                    {
                        var rf = cabF.Rows[0];
                        db.ExecuteNonQuery(
                            "UPDATE TL_ServiciosGrua SET Estado=?, FacturaSerie=?, FacturaNumero=?, FechaFactura=? WHERE Id=?",
                            AccessDb.P("@s", emitir ? "FACTURADA" : "ABIERTA"),
                            AccessDb.P("@ser", SafeStr(rf, "Serie")),
                            AccessDb.P("@num", SafeLong(rf, "Numero")),
                            AccessDb.P("@ff", SafeDate(rf, "Fecha")),
                            AccessDb.P("@id", _currentId)
                        );
                    }
                }
                catch { }
            }

            LoadList();
            SelectIdInList(_currentId);
            LoadSelected();
        }

        private void AnularFactura()
        {
            if (_currentId <= 0) return;

            using (var db = OpenDbSmart())
            {
                var cab = db.Query("SELECT * FROM TL_ServiciosGrua WHERE Id=?", AccessDb.P("@p1", _currentId));
                if (cab.Rows.Count == 0) return;
                var r = cab.Rows[0];

                var facturaId = ToLong(r["FacturaId"], 0);
                if (facturaId <= 0) { MessageBox.Show(this, "No hay factura asociada."); return; }

                var motivo = Prompt("Motivo anulación:", "Anular factura", "ANULACIÓN GRÚA");
                if (motivo == null) return;

                var fsvc = new FacturasService(db);
                fsvc.Anular(EmpresaIdSafe, facturaId, motivo, "");

                db.ExecuteNonQuery(
                    "UPDATE TL_ServiciosGrua SET Estado=?, FechaAnulacion=?, MotivoAnulacion=?, UsuarioAnulacion=? WHERE Id=?",
                    AccessDb.P("@s", "ANULADA"),
                    AccessDb.P("@f", DateTime.Now),
                    AccessDb.P("@m", motivo),
                    AccessDb.P("@u", ""),
                    AccessDb.P("@id", _currentId)
                );
            }

            LoadList();
            SelectIdInList(_currentId);
            LoadSelected();
        }

        private void DuplicateServicio()
        {
            if (_currentId <= 0) return;

            using (var db = OpenDbSmart())
            {
                var cab = db.Query("SELECT * FROM TL_ServiciosGrua WHERE Id=?", AccessDb.P("@p1", _currentId));
                if (cab.Rows.Count == 0) return;
                var r = cab.Rows[0];

                db.ExecuteNonQuery(
                    "INSERT INTO TL_ServiciosGrua (EmpresaId, Fecha, ClienteNombre, VehiculoMatricula, Origen, Destino, Estado, Total, Observaciones, Ref, FacturaId, FacturaSerie, FacturaNumero, FechaFactura) " +
                    "VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?)",
                    AccessDb.P("@e", EmpresaIdSafe),
                    AccessDb.P("@f", ToDate(r["Fecha"], DateTime.Today)),
                    AccessDb.P("@c", ToStr(r, "ClienteNombre")),
                    AccessDb.P("@m", ToStr(r, "VehiculoMatricula")),
                    AccessDb.P("@o", ToStr(r, "Origen")),
                    AccessDb.P("@d", ToStr(r, "Destino")),
                    AccessDb.P("@s", "ABIERTA"),
                    AccessDb.P("@t", 0m),
                    AccessDb.P("@ob", ToStr(r, "Observaciones")),
                    AccessDb.P("@ref", ToStr(r, "Ref")),
                    AccessDb.P("@fid", 0),
                    AccessDb.P("@fs", ""),
                    AccessDb.P("@fn", 0),
                    AccessDb.P("@ff", DBNull.Value)
                );

                var newId = ToLong(db.ExecuteScalar("SELECT @@IDENTITY"), 0);

                var cargos = db.Query("SELECT Concepto, Cantidad, Precio, DtoPct, IvaPct, Importe FROM TL_ServiciosGruaCargos WHERE GruaId=?", AccessDb.P("@p1", _currentId));
                foreach (DataRow cr in cargos.Rows)
                {
                    db.ExecuteNonQuery(
                        "INSERT INTO TL_ServiciosGruaCargos (EmpresaId, GruaId, Orden, Concepto, Cantidad, Precio, DtoPct, IvaPct, Importe, CreatedAt) " +
                        "VALUES (?,?,?,?,?,?,?,?,?,?)",
                        AccessDb.P("@e", EmpresaIdSafe),
                        AccessDb.P("@g", newId),
                        AccessDb.P("@o", 0),
                        AccessDb.P("@c", ToStr(cr, "Concepto")),
                        AccessDb.P("@q", ToDec(cr["Cantidad"], 1m)),
                        AccessDb.P("@p", ToDec(cr["Precio"], 0m)),
                        AccessDb.P("@d", ToDec(cr["DtoPct"], 0m)),
                        AccessDb.P("@i", ToDec(cr["IvaPct"], 21m)),
                        AccessDb.P("@im", ToDec(cr["Importe"], 0m)),
                        AccessDb.P("@t", DateTime.Now)
                    );
                }

                RecalcTotal(db, newId);
                _currentId = newId;
            }

            LoadList();
            SelectIdInList(_currentId);
            LoadSelected();
        }

        private void ExportPdf()
        {
            if (_gCargos == null || _gCargos.Rows.Count == 0)
            {
                MessageBox.Show(this, "No hay cargos.", "LEGYAS");
                return;
            }
            ExportUi.ExportGridToPdf(this, _gCargos, "Servicio Grúa", "grua_cargos", "GRUA.CARGOS", "Cargos / líneas");
        }

        private void ExportCsv()
        {
            if (_gCargos == null || _gCargos.Rows.Count == 0)
            {
                MessageBox.Show(this, "No hay cargos.", "LEGYAS");
                return;
            }
            ExportUi.ExportGridToCsv(this, _gCargos, "grua_cargos", "GRUA.CARGOS");
        }

        private void SelectIdInList(long id)
        {
            if (id <= 0 || _gList.Rows.Count == 0) return;
            for (int i = 0; i < _gList.Rows.Count; i++)
            {
                var drv = _gList.Rows[i].DataBoundItem as DataRowView;
                if (drv == null) continue;
                if (ToLong(drv.Row["Id"], 0) == id)
                {
                    _gList.ClearSelection();
                    _gList.Rows[i].Selected = true;
                    _gList.CurrentCell = _gList.Rows[i].Cells[0];
                    return;
                }
            }
        }

        // ---- helpers
        private static long ToLong(object v, long def) { try { return (v == null || v == DBNull.Value) ? def : Convert.ToInt64(v); } catch { return def; } }
        private static decimal ToDec(object v, decimal def) { try { return (v == null || v == DBNull.Value) ? def : Convert.ToDecimal(v); } catch { return def; } }
        private static DateTime ToDate(object v, DateTime def) { try { return (v == null || v == DBNull.Value) ? def : Convert.ToDateTime(v); } catch { return def; } }

        private static string ToStr(DataRow r, string col)
        {
            try
            {
                if (r == null || !r.Table.Columns.Contains(col)) return "";
                var v = r[col];
                return v == null || v == DBNull.Value ? "" : v.ToString();
            }
            catch { return ""; }
        }

        private static string SafeStr(DataRow r, string col) => ToStr(r, col);
        private static long SafeLong(DataRow r, string col) => (r != null && r.Table.Columns.Contains(col)) ? ToLong(r[col], 0) : 0;
        private static DateTime SafeDate(DataRow r, string col) => (r != null && r.Table.Columns.Contains(col)) ? ToDate(r[col], DateTime.Today) : DateTime.Today;

        private static string BuildObsFromGrua(DataRow r)
        {
            var mat = ToStr(r, "VehiculoMatricula");
            var o = ToStr(r, "Origen");
            var d = ToStr(r, "Destino");
            var refCode = ToStr(r, "Ref");
            var baseObs = ToStr(r, "Observaciones");

            var s = $"SERVICIO GRÚA (ID={ToLong(r["Id"], 0)}) Matricula={mat} Origen={o} Destino={d} Ref={refCode}";
            if (!string.IsNullOrWhiteSpace(baseObs))
                s += "\n" + baseObs;
            return s;
        }

        private static string Prompt(string text, string caption, string defaultValue)
        {
            using (var f = new Form())
            {
                f.Text = caption ?? "LEGYAS";
                f.Width = 520;
                f.Height = 160;
                f.StartPosition = FormStartPosition.CenterParent;

                var lbl = new Label { Left = 12, Top = 12, Width = 480, Text = text ?? "" };
                var tb = new TextBox { Left = 12, Top = 40, Width = 480, Text = defaultValue ?? "" };
                var ok = new Button { Text = "OK", Left = 312, Width = 80, Top = 74, DialogResult = DialogResult.OK };
                var cancel = new Button { Text = "Cancelar", Left = 412, Width = 80, Top = 74, DialogResult = DialogResult.Cancel };

                f.Controls.Add(lbl);
                f.Controls.Add(tb);
                f.Controls.Add(ok);
                f.Controls.Add(cancel);
                f.AcceptButton = ok;
                f.CancelButton = cancel;

                return f.ShowDialog() == DialogResult.OK ? (tb.Text ?? "").Trim() : null;
            }
        }

        // ---- Cargo dialog (igual que antes pero compacto)
        private sealed class CargoDialog : Form
        {
            private TextBox _concepto;
            private NumericUpDown _cantidad, _precio, _dto, _iva;
            private Label _lblImp;

            public string Concepto { get; set; } = "";
            public decimal Cantidad { get; set; } = 1m;
            public decimal Precio { get; set; } = 0m;
            public decimal DtoPct { get; set; } = 0m;
            public decimal IvaPct { get; set; } = 21m;
            public decimal Importe { get; private set; } = 0m;

            public CargoDialog()
            {
                Text = "Cargo";
                Width = 560;
                Height = 260;
                StartPosition = FormStartPosition.CenterParent;

                var lay = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 2, RowCount = 6 };
                lay.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
                lay.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

                _concepto = new TextBox { Width = 360 };
                _cantidad = new NumericUpDown { DecimalPlaces = 2, Maximum = 999999, Minimum = 0, Width = 140 };
                _precio = new NumericUpDown { DecimalPlaces = 2, Maximum = 999999, Minimum = 0, Width = 140 };
                _dto = new NumericUpDown { DecimalPlaces = 2, Maximum = 100, Minimum = 0, Width = 140 };
                _iva = new NumericUpDown { DecimalPlaces = 2, Maximum = 100, Minimum = 0, Width = 140 };
                _lblImp = new Label { AutoSize = true, Text = "Importe: 0,00", Font = new System.Drawing.Font(System.Drawing.SystemFonts.MessageBoxFont.FontFamily, 10.5f, System.Drawing.FontStyle.Bold) };

                _cantidad.ValueChanged += (s, e) => Recalc();
                _precio.ValueChanged += (s, e) => Recalc();
                _dto.ValueChanged += (s, e) => Recalc();
                _iva.ValueChanged += (s, e) => Recalc();

                lay.Controls.Add(new Label { Text = "Concepto:", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, 0);
                lay.Controls.Add(_concepto, 1, 0);

                lay.Controls.Add(new Label { Text = "Cantidad:", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, 1);
                lay.Controls.Add(_cantidad, 1, 1);

                lay.Controls.Add(new Label { Text = "Precio:", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, 2);
                lay.Controls.Add(_precio, 1, 2);

                lay.Controls.Add(new Label { Text = "Dto %:", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, 3);
                lay.Controls.Add(_dto, 1, 3);

                lay.Controls.Add(new Label { Text = "IVA %:", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, 4);
                lay.Controls.Add(_iva, 1, 4);

                lay.Controls.Add(_lblImp, 1, 5);

                var btns = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 42, FlowDirection = FlowDirection.RightToLeft };
                var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Width = 90 };
                var cancel = new Button { Text = "Cancelar", DialogResult = DialogResult.Cancel, Width = 90 };
                btns.Controls.Add(ok);
                btns.Controls.Add(cancel);

                Controls.Add(btns);
                Controls.Add(lay);

                AcceptButton = ok;
                CancelButton = cancel;

                Load += (s, e) =>
                {
                    _concepto.Text = Concepto ?? "";
                    _cantidad.Value = Cantidad;
                    _precio.Value = Precio;
                    _dto.Value = DtoPct;
                    _iva.Value = IvaPct;
                    Recalc();
                };

                FormClosing += (s, e) =>
                {
                    if (DialogResult != DialogResult.OK) return;
                    Concepto = (_concepto.Text ?? "").Trim();
                    Cantidad = _cantidad.Value;
                    Precio = _precio.Value;
                    DtoPct = _dto.Value;
                    IvaPct = _iva.Value;
                    Recalc();

                    if (string.IsNullOrWhiteSpace(Concepto))
                    {
                        MessageBox.Show(this, "Concepto obligatorio.");
                        e.Cancel = true;
                    }
                };
            }

            public void Recalc()
            {
                var q = _cantidad.Value;
                var p = _precio.Value;
                var dto = _dto.Value / 100m;
                var baseImp = q * p;
                baseImp = baseImp * (1m - dto);
                Importe = Math.Round(baseImp, 2);
                _lblImp.Text = "Importe: " + Importe.ToString("0.00");
            }
        }
    }
}
