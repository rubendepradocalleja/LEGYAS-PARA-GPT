// REEMPLAZAR ENTERO
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Linq;
using System.Windows.Forms;
using LEGYAS.Core;
using LEGYAS.Data;
using LEGYAS.Facturacion;
using LEGYAS.Security;

namespace LEGYAS.Taller
{
    public sealed class TallerGarantiasProcesosVbsirForm : LegyasModuleForm
    {
        private SplitContainer _split;
        private DataGridView _gList, _gHist, _gFact;

        private DateTimePicker _dtDesde, _dtHasta;
        private ComboBox _cmbEstado;
        private TextBox _txtBuscar;

        private Button _btnCargar, _btnNueva, _btnEditar, _btnBorrar;
        private Button _btnIncidente, _btnConvertirOrg, _btnSolicitud, _btnExportEpgc;
        private Button _btnHistRefresh, _btnHistClear;
        private Button _btnAbrirFactura, _btnRectificar;

        private long _garantiaId;
        private DataTable _dtList;

        public TallerGarantiasProcesosVbsirForm()
        {
            Text = "Taller - Proceso Garantías (VBSIR)";
            Width = 1450;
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
            {
                TallerVbsirParityBootstrap.Ensure(db);
            }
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

            _cmbEstado = new ComboBox { Width = 170, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbEstado.Items.AddRange(new object[] { "(Todos)", "ABIERTA", "SOLICITADA", "EN_TRAMITE", "CERRADA", "DEPURADA" });
            _cmbEstado.SelectedIndex = 0;

            _txtBuscar = new TextBox { Width = 260 };

            _btnCargar = new Button { Text = "Cargar", Width = 90 };
            _btnCargar.Click += (s, e) => LoadList();

            _btnNueva = new Button { Text = "Nueva", Width = 90 };
            _btnNueva.Click += (s, e) => NuevaGarantia();

            _btnEditar = new Button { Text = "Editar", Width = 90 };
            _btnEditar.Click += (s, e) => EditarGarantia();

            _btnBorrar = new Button { Text = "Borrar", Width = 90 };
            _btnBorrar.Click += (s, e) => BorrarGarantia();

            top.Controls.Add(new Label { Text = "Desde:", AutoSize = true, Padding = new Padding(0, 10, 0, 0) });
            top.Controls.Add(_dtDesde);
            top.Controls.Add(new Label { Text = "Hasta:", AutoSize = true, Padding = new Padding(10, 10, 0, 0) });
            top.Controls.Add(_dtHasta);
            top.Controls.Add(new Label { Text = "Estado:", AutoSize = true, Padding = new Padding(10, 10, 0, 0) });
            top.Controls.Add(_cmbEstado);
            top.Controls.Add(new Label { Text = "Buscar:", AutoSize = true, Padding = new Padding(10, 10, 0, 0) });
            top.Controls.Add(_txtBuscar);
            top.Controls.Add(_btnCargar);
            top.Controls.Add(_btnNueva);
            top.Controls.Add(_btnEditar);
            top.Controls.Add(_btnBorrar);

            Controls.Add(top);

            _split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterDistance = 620,
                SplitterWidth = 6
            };
            Controls.Add(_split);

            _gList = MakeGrid(true);
            _gList.SelectionChanged += (s, e) => LoadSelected();
            _split.Panel1.Controls.Add(_gList);

            var tabs = new TabControl { Dock = DockStyle.Fill };
            _split.Panel2.Controls.Add(tabs);

            // --- PROCESOS
            var tpProc = new TabPage("Procesos");
            tabs.TabPages.Add(tpProc);

            var pnlProc = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 110,
                AutoScroll = true,
                WrapContents = true,
                Padding = new Padding(10)
            };
            tpProc.Controls.Add(pnlProc);

            _btnIncidente = new Button { Text = "Asignar Incidente", Width = 170, Height = 38 };
            _btnConvertirOrg = new Button { Text = "Convertir a O.R.G.", Width = 170, Height = 38 };
            _btnSolicitud = new Button { Text = "Solicitud Garantía", Width = 170, Height = 38 };
            _btnExportEpgc = new Button { Text = "Exportar E.P.G.C.", Width = 170, Height = 38 };

            _btnIncidente.Click += (s, e) => AsignarIncidente();
            _btnConvertirOrg.Click += (s, e) => ConvertirORG();
            _btnSolicitud.Click += (s, e) => MarcarSolicitud();
            _btnExportEpgc.Click += (s, e) => ExportEpgc();

            pnlProc.Controls.Add(_btnIncidente);
            pnlProc.Controls.Add(_btnConvertirOrg);
            pnlProc.Controls.Add(_btnSolicitud);
            pnlProc.Controls.Add(_btnExportEpgc);

            var pnlFactBtns = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 46,
                AutoScroll = true,
                WrapContents = false,
                Padding = new Padding(10)
            };

            _btnAbrirFactura = new Button { Text = "Abrir factura", Width = 120 };
            _btnRectificar = new Button { Text = "Rectificar (abono)", Width = 150 };

            _btnAbrirFactura.Click += (s, e) => AbrirFactura();
            _btnRectificar.Click += (s, e) => RectificarFactura();

            pnlFactBtns.Controls.Add(_btnAbrirFactura);
            pnlFactBtns.Controls.Add(_btnRectificar);

            tpProc.Controls.Add(pnlFactBtns);

            _gFact = MakeGrid(true);
            _gFact.Dock = DockStyle.Fill;
            tpProc.Controls.Add(_gFact);

            // --- HISTÓRICO
            var tpHist = new TabPage("Histórico");
            tabs.TabPages.Add(tpHist);

            var pnlHist = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 46,
                AutoScroll = true,
                WrapContents = false,
                Padding = new Padding(10)
            };
            _btnHistRefresh = new Button { Text = "Refrescar", Width = 110 };
            _btnHistClear = new Button { Text = "Borrar histórico", Width = 140 };

            _btnHistRefresh.Click += (s, e) => LoadHistorico();
            _btnHistClear.Click += (s, e) => ClearHistorico();

            pnlHist.Controls.Add(_btnHistRefresh);
            pnlHist.Controls.Add(_btnHistClear);

            tpHist.Controls.Add(pnlHist);

            _gHist = MakeGrid(true);
            _gHist.Dock = DockStyle.Fill;
            tpHist.Controls.Add(_gHist);
        }

        private void Preset()
        {
            _dtHasta.Value = DateTime.Today;
            _dtDesde.Value = DateTime.Today.AddDays(-90);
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
                    "SELECT TOP 600 Id, Fecha, Estado, OrdenId, ClienteNombre, VehiculoMatricula, Descripcion, IncidenteCodigo, FechaSolicitud, FacturaId, ImporteAbono " +
                    "FROM TL_Garantias WHERE EmpresaId=? AND Fecha BETWEEN ? AND ? ";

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
                    sql += " AND (ClienteNombre LIKE ? OR VehiculoMatricula LIKE ? OR Descripcion LIKE ? OR IncidenteCodigo LIKE ?)";
                    var like = "%" + q.Replace("'", "''") + "%";
                    ps.Add(AccessDb.P("@q1", like));
                    ps.Add(AccessDb.P("@q2", like));
                    ps.Add(AccessDb.P("@q3", like));
                    ps.Add(AccessDb.P("@q4", like));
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
                _garantiaId = 0;
                _gHist.DataSource = null;
                _gFact.DataSource = null;
            }
        }

        private long SelectedId()
        {
            if (_gList.CurrentRow == null) return 0;
            var drv = _gList.CurrentRow.DataBoundItem as DataRowView;
            if (drv == null) return 0;
            return ToLong(drv.Row["Id"], 0);
        }

        private void LoadSelected()
        {
            _garantiaId = SelectedId();
            LoadHistorico();
            LoadFacturas();
        }

        private void NuevaGarantia()
        {
            int emp = EmpresaIdSafe;
            if (emp <= 0) return;

            using (var db = OpenDbSmart())
            {
                db.ExecuteNonQuery(
                    "INSERT INTO TL_Garantias (EmpresaId, Fecha, OrdenId, ClienteNombre, VehiculoMatricula, Descripcion, Estado, Observaciones) VALUES (?,?,?,?,?,?,?,?)",
                    AccessDb.P("@e", emp),
                    AccessDb.P("@f", DateTime.Today),
                    AccessDb.P("@o", 0),
                    AccessDb.P("@c", ""),
                    AccessDb.P("@m", ""),
                    AccessDb.P("@d", ""),
                    AccessDb.P("@s", "ABIERTA"),
                    AccessDb.P("@ob", "")
                );

                var id = ToLong(db.ExecuteScalar("SELECT @@IDENTITY"), 0);
                Log(db, emp, id, "ALTA", "Alta nueva garantía");
            }

            LoadList();
        }

        private void EditarGarantia()
        {
            var id = SelectedId();
            if (id <= 0) return;

            using (var db = OpenDbSmart())
            {
                var dt = db.Query("SELECT * FROM TL_Garantias WHERE Id=?", AccessDb.P("@p1", id));
                if (dt.Rows.Count == 0) return;

                var row = dt.Rows[0];

                using (var f = LEGYAS.UI.GenericRowEditForm.CreateEdit("TL_Garantias", row, null, DbSession.CurrentConnectionString))
                {
                    if (f.ShowDialog(this) == DialogResult.OK)
                    {
                        Log(db, EmpresaIdSafe, id, "EDITAR", "Edición garantía");
                        LoadList();
                        SelectRow(id);
                    }
                }
            }
        }

        private void BorrarGarantia()
        {
            var id = SelectedId();
            if (id <= 0) return;

            if (MessageBox.Show(this, "¿Borrar garantía?", "LEGYAS", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            using (var db = OpenDbSmart())
            {
                Log(db, EmpresaIdSafe, id, "BORRAR", "Borrado garantía");
                db.ExecuteNonQuery("DELETE FROM TL_Garantias WHERE Id=?", AccessDb.P("@p1", id));
            }

            LoadList();
        }

        private void AsignarIncidente()
        {
            if (_garantiaId <= 0) return;

            var cod = Prompt("Código incidente:", "Incidente", "");
            if (cod == null) return;

            var desc = Prompt("Descripción incidente:", "Incidente", "");
            if (desc == null) desc = "";

            using (var db = OpenDbSmart())
            {
                db.ExecuteNonQuery(
                    "UPDATE TL_Garantias SET IncidenteCodigo=?, IncidenteDescripcion=? WHERE Id=?",
                    AccessDb.P("@c", cod),
                    AccessDb.P("@d", desc),
                    AccessDb.P("@id", _garantiaId)
                );
                Log(db, EmpresaIdSafe, _garantiaId, "INCIDENTE", "Incidente " + cod);
            }

            LoadList();
            SelectRow(_garantiaId);
        }

        private void ConvertirORG()
        {
            if (_garantiaId <= 0) return;

            using (var db = OpenDbSmart())
            {
                var dt = db.Query("SELECT * FROM TL_Garantias WHERE Id=?", AccessDb.P("@p1", _garantiaId));
                if (dt.Rows.Count == 0) return;
                var g = dt.Rows[0];

                var ordenId = ToLong(g["OrdenId"], 0);

                if (ordenId <= 0)
                {
                    string cliente = SafeStr(g, "ClienteNombre");
                    string matricula = SafeStr(g, "VehiculoMatricula");

                    if (string.IsNullOrWhiteSpace(cliente)) cliente = Prompt("Cliente:", "Crear OT garantía", "");
                    if (cliente == null) return;
                    if (string.IsNullOrWhiteSpace(matricula)) matricula = Prompt("Matrícula:", "Crear OT garantía", "");
                    if (matricula == null) return;

                    string otKey;
                    ordenId = TallerService.CrearOrden(
                        db, EmpresaIdSafe, "G", DateTime.Today,
                        cliente, "", matricula, "", 0,
                        "OT creada desde Garantía ID=" + _garantiaId,
                        usuario: "", out otKey
                    );

                    try { db.ExecuteNonQuery("UPDATE TL_Ordenes SET TipoOrden='GARANTIA' WHERE Id=?", AccessDb.P("@p1", ordenId)); } catch { }
                    Log(db, EmpresaIdSafe, _garantiaId, "ORG", "Creada OT garantía (Id=" + ordenId + ")");
                }
                else
                {
                    Log(db, EmpresaIdSafe, _garantiaId, "ORG", "Garantía ya vinculada a OT (Id=" + ordenId + ")");
                }

                db.ExecuteNonQuery(
                    "UPDATE TL_Garantias SET OrdenId=?, Estado=? WHERE Id=?",
                    AccessDb.P("@o", ordenId),
                    AccessDb.P("@s", "EN_TRAMITE"),
                    AccessDb.P("@id", _garantiaId)
                );
            }

            LoadList();
            SelectRow(_garantiaId);
        }

        private void MarcarSolicitud()
        {
            if (_garantiaId <= 0) return;

            using (var db = OpenDbSmart())
            {
                db.ExecuteNonQuery(
                    "UPDATE TL_Garantias SET Estado=?, FechaSolicitud=? WHERE Id=?",
                    AccessDb.P("@s", "SOLICITADA"),
                    AccessDb.P("@f", DateTime.Now),
                    AccessDb.P("@id", _garantiaId)
                );
                Log(db, EmpresaIdSafe, _garantiaId, "SOLICITUD", "Solicitud garantía");
            }

            LoadList();
            SelectRow(_garantiaId);
        }

        private void ExportEpgc()
        {
            if (_garantiaId <= 0) return;

            using (var db = OpenDbSmart())
            {
                var dt = db.Query("SELECT * FROM TL_Garantias WHERE Id=?", AccessDb.P("@p1", _garantiaId));
                if (dt.Rows.Count == 0) return;

                var g = dt.Rows[0];

                var outDt = new DataTable("EPGC");
                outDt.Columns.Add("GarantiaId");
                outDt.Columns.Add("Fecha");
                outDt.Columns.Add("OrdenId");
                outDt.Columns.Add("Cliente");
                outDt.Columns.Add("Matricula");
                outDt.Columns.Add("Descripcion");
                outDt.Columns.Add("IncidenteCodigo");
                outDt.Columns.Add("Estado");

                var nr = outDt.NewRow();
                nr["GarantiaId"] = _garantiaId.ToString();
                nr["Fecha"] = SafeDate(g, "Fecha").ToString("yyyy-MM-dd");
                nr["OrdenId"] = SafeLong(g, "OrdenId").ToString();
                nr["Cliente"] = SafeStr(g, "ClienteNombre");
                nr["Matricula"] = SafeStr(g, "VehiculoMatricula");
                nr["Descripcion"] = SafeStr(g, "Descripcion");
                nr["IncidenteCodigo"] = SafeStr(g, "IncidenteCodigo");
                nr["Estado"] = SafeStr(g, "Estado");
                outDt.Rows.Add(nr);

                using (var sfd = new SaveFileDialog())
                {
                    sfd.Filter = "CSV (*.csv)|*.csv";
                    sfd.FileName = "EPGC_" + _garantiaId + ".csv";
                    if (sfd.ShowDialog(this) != DialogResult.OK) return;

                    LEGYAS.Tools.Export.CsvExporter.Export(outDt, sfd.FileName);
                    Log(db, EmpresaIdSafe, _garantiaId, "EPGC", "Export EPGC: " + sfd.FileName);
                    MessageBox.Show(this, "Exportado: " + sfd.FileName, "LEGYAS");
                }
            }
        }

        private void LoadHistorico()
        {
            if (_garantiaId <= 0) { _gHist.DataSource = null; return; }

            using (var db = OpenDbSmart())
            {
                var dt = db.Query(
                    "SELECT TOP 500 Fecha, Accion, Usuario, Detalle FROM TL_GarantiasHistorico WHERE GarantiaId=? ORDER BY Id DESC",
                    AccessDb.P("@p1", _garantiaId)
                );
                _gHist.DataSource = dt;
            }
        }

        private void ClearHistorico()
        {
            if (_garantiaId <= 0) return;

            if (MessageBox.Show(this, "¿Borrar histórico de esta garantía?", "LEGYAS", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            using (var db = OpenDbSmart())
            {
                db.ExecuteNonQuery("DELETE FROM TL_GarantiasHistorico WHERE GarantiaId=?", AccessDb.P("@p1", _garantiaId));
                Log(db, EmpresaIdSafe, _garantiaId, "HIST_CLEAR", "Borrado histórico");
            }

            LoadHistorico();
        }

        private void LoadFacturas()
        {
            if (_garantiaId <= 0) { _gFact.DataSource = null; return; }

            using (var db = OpenDbSmart())
            {
                var gdt = db.Query("SELECT OrdenId, FacturaId FROM TL_Garantias WHERE Id=?", AccessDb.P("@p1", _garantiaId));
                if (gdt.Rows.Count == 0) { _gFact.DataSource = null; return; }

                var ordenId = ToLong(gdt.Rows[0]["OrdenId"], 0);
                var fid = ToLong(gdt.Rows[0]["FacturaId"], 0);

                DataTable dt;
                if (fid > 0)
                {
                    dt = db.Query("SELECT Id, Fecha, Serie, Numero, Estado, Cliente, Total FROM FAC_Facturas WHERE Id=?", AccessDb.P("@p1", fid));
                }
                else if (ordenId > 0)
                {
                    try
                    {
                        dt = db.Query(
                            "SELECT TOP 100 Id, Fecha, Serie, Numero, Estado, Cliente, Total FROM FAC_Facturas WHERE OrdenTallerId=? ORDER BY Fecha DESC, Id DESC",
                            AccessDb.P("@p1", ordenId)
                        );
                    }
                    catch
                    {
                        dt = db.Query("SELECT TOP 0 Id, Fecha, Serie, Numero, Estado, Cliente, Total FROM FAC_Facturas");
                    }
                }
                else
                {
                    dt = db.Query("SELECT TOP 0 Id, Fecha, Serie, Numero, Estado, Cliente, Total FROM FAC_Facturas");
                }

                _gFact.DataSource = dt;
            }
        }

        private long SelectedFacturaId()
        {
            if (_gFact.CurrentRow == null) return 0;
            var drv = _gFact.CurrentRow.DataBoundItem as DataRowView;
            if (drv == null) return 0;
            return ToLong(drv.Row["Id"], 0);
        }

        private void AbrirFactura()
        {
            var fid = SelectedFacturaId();
            if (fid <= 0) { MessageBox.Show(this, "Selecciona factura."); return; }
            using (var f = new FacturaEditorForm(fid))
                f.ShowDialog(this);
        }

        private void RectificarFactura()
        {
            var fid = SelectedFacturaId();
            if (fid <= 0) { MessageBox.Show(this, "Selecciona factura."); return; }
            using (var f = new RectificarFacturaForm(fid))
                f.ShowDialog(this);
        }

        private void Log(AccessDb db, int emp, long garantiaId, string accion, string detalle)
        {
            try
            {
                db.ExecuteNonQuery(
                    "INSERT INTO TL_GarantiasHistorico (EmpresaId, GarantiaId, Fecha, Accion, Usuario, Detalle) VALUES (?,?,?,?,?,?)",
                    AccessDb.P("@e", emp),
                    AccessDb.P("@g", garantiaId),
                    AccessDb.P("@f", DateTime.Now),
                    AccessDb.P("@a", accion ?? ""),
                    AccessDb.P("@u", ""),
                    AccessDb.P("@d", detalle ?? "")
                );
            }
            catch { }
        }

        private void SelectRow(long id)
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

        private static long ToLong(object v, long def)
        {
            try { return (v == null || v == DBNull.Value) ? def : Convert.ToInt64(v); }
            catch { return def; }
        }

        private static string SafeStr(DataRow r, string col)
        {
            try { return r.Table.Columns.Contains(col) ? (r[col] == DBNull.Value ? "" : Convert.ToString(r[col])) : ""; }
            catch { return ""; }
        }

        private static long SafeLong(DataRow r, string col)
        {
            try { return r.Table.Columns.Contains(col) ? ToLong(r[col], 0) : 0; }
            catch { return 0; }
        }

        private static DateTime SafeDate(DataRow r, string col)
        {
            try { return r.Table.Columns.Contains(col) ? Convert.ToDateTime(r[col]) : DateTime.Today; }
            catch { return DateTime.Today; }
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
    }
}
