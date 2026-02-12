// Archivo: Contabilidad/DiarioComprobacionForm.cs
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using LEGYAS.Data;
using LEGYAS.Utils;

namespace LEGYAS.Contabilidad
{
    public partial class DiarioComprobacionForm : Form
    {
        private DateTimePicker _dtDesde;
        private DateTimePicker _dtHasta;
        private ComboBox _cboOrigen;
        private CheckBox _chkSoloPendientes;

        private Button _btnBuscar;
        private Button _btnGenerar;
        private Button _btnContSel;
        private Button _btnContTodo;
        private Button _btnAutoPeriodo;
        private Button _btnExcel;
        private Button _btnPdf;
        private Button _btnCerrar;

        private DataGridView _grid;
        private Label _lblInfo;

        private int EmpresaIdSafe => (AppState.EmpresaId > 0) ? AppState.EmpresaId : 0;

        public DiarioComprobacionForm()
        {
            Text = "Contabilidad - Diario de comprobación (Pre-asientos)";
            Width = 1250;
            Height = 720;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Preset();
            Buscar();
        }

        private static AccessDb OpenDbSmart()
        {
            if (DbSession.IsReady) return DbSession.OpenDb();
            return AccessDb.OpenMain();
        }

        private void BuildUi()
        {
            var top = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 52,
                AutoScroll = true,
                WrapContents = false
            };

            _dtDesde = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short };
            _dtHasta = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short };

            _cboOrigen = new ComboBox { Width = 200, DropDownStyle = ComboBoxStyle.DropDownList };
            _chkSoloPendientes = new CheckBox { Text = "Solo pendientes", AutoSize = true, Checked = true, Padding = new Padding(10, 10, 0, 0) };

            _btnBuscar = new Button { Text = "Buscar", Width = 90 };
            _btnBuscar.Click += (s, e) => Buscar();

            _btnGenerar = new Button { Text = "Generar pre-asientos", Width = 160 };
            _btnGenerar.Click += (s, e) => GenerarPreAsientosPeriodo();
_btnContSel = new Button { Text = "Contabilizar selección", Width = 150 };
            _btnContSel.Click += (s, e) => ContabilizarSeleccion();

            _btnContTodo = new Button { Text = "Contabilizar todo (filtro)", Width = 170 };
            _btnContTodo.Click += (s, e) => ContabilizarTodoFiltrado();

            _btnAutoPeriodo = new Button { Text = "Auto-contabilizar periodo", Width = 170 };
            _btnAutoPeriodo.Click += (s, e) => AutoContabilizarPeriodo();

            _btnExcel = new Button { Text = "Excel", Width = 70 };
            _btnExcel.Click += (s, e) => ExportExcel();

            _btnPdf = new Button { Text = "PDF", Width = 70 };
            _btnPdf.Click += (s, e) => ExportPdf();

            _btnCerrar = new Button { Text = "Cerrar", Width = 90 };
            _btnCerrar.Click += (s, e) => Close();

            top.Controls.Add(new Label { Text = "Desde:", AutoSize = true, Padding = new Padding(6, 10, 0, 0) });
            top.Controls.Add(_dtDesde);
            top.Controls.Add(new Label { Text = "Hasta:", AutoSize = true, Padding = new Padding(6, 10, 0, 0) });
            top.Controls.Add(_dtHasta);
            top.Controls.Add(new Label { Text = "Origen:", AutoSize = true, Padding = new Padding(10, 10, 0, 0) });
            top.Controls.Add(_cboOrigen);
            top.Controls.Add(_chkSoloPendientes);

            top.Controls.Add(_btnBuscar);
            top.Controls.Add(_btnGenerar);
            top.Controls.Add(_btnContSel);
            top.Controls.Add(_btnContTodo);
            top.Controls.Add(_btnAutoPeriodo);
            top.Controls.Add(_btnExcel);
            top.Controls.Add(_btnPdf);
            top.Controls.Add(_btnCerrar);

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

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 28 };
            _lblInfo = new Label { Dock = DockStyle.Fill, TextAlign = System.Drawing.ContentAlignment.MiddleLeft };
            bottom.Controls.Add(_lblInfo);

            Controls.Add(_grid);
            Controls.Add(top);
            Controls.Add(bottom);
        }

        private void Preset()
        {
            var today = DateTime.Today;
            _dtHasta.Value = today;
            _dtDesde.Value = new DateTime(today.Year, today.Month, 1);

            _cboOrigen.Items.Clear();
            _cboOrigen.Items.Add("(Todos)");
            _cboOrigen.SelectedIndex = 0;
        }

        private void GenerarPreAsientosPeriodo()
        {
            try
            {
                var empresaId = AppState.EmpresaId > 0 ? AppState.EmpresaId : 0;
                if (empresaId <= 0)
                {
                    MessageBox.Show("Selecciona una empresa.", "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var desde = _dtDesde.Value.Date;
                var hasta = _dtHasta.Value.Date;

                string origen = null;
                try
                {
                    if (_cboOrigen != null && _cboOrigen.SelectedItem != null)
                        origen = Convert.ToString(_cboOrigen.SelectedItem);
                }
                catch { }

                int n = 0;
                using (var db = OpenDbSmart())
                {
                    // asegurar estructura
                    ContabilidadBootstrap.Ensure(db);
                    Facturacion.FacturacionBootstrap.Ensure(db);
                    Recibos.RecibosBootstrap.Ensure(db);
                    Taller.TallerBootstrap.Ensure(db);
                    Recambios.RecambiosBootstrap.Ensure(db);

                    n = LEGYAS.Contabilidad.IntegracionContableService.GeneratePeriodo(db, empresaId, desde, hasta, origen);
                }

                MessageBox.Show($"Pre-asientos generados: {n}", "Integración contable", MessageBoxButtons.OK, MessageBoxIcon.Information);

                Buscar();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Buscar()
        {
            try
            {
                using (var db = OpenDbSmart())
                {
                    IntegracionContableBootstrap.EnsureDefaults(db, EmpresaIdSafe);

                    // Cargamos TODOS los pre-asientos y filtramos en memoria (robusto ante cambios de columnas)
                    DataTable dt;
                    try
                    {
                        dt = db.Query("SELECT * FROM C_PreAsientos ORDER BY Id DESC");
                    }
                    catch
                    {
                        dt = db.Query("SELECT * FROM CT_PREASIENTOS ORDER BY Id DESC"); // fallback por si el nombre cambió
                    }

                    var dv = dt.DefaultView;

                    var dateCol = FindColumn(dt, "Fecha", "FECHA", "FechaDoc", "FechaDocumento");
                    var origenCol = FindColumn(dt, "Origen", "ORIGEN");
                    var estadoCol = FindColumn(dt, "Estado", "ESTADO");

                    var filters = new List<string>();

                    if (!string.IsNullOrWhiteSpace(dateCol))
                    {
                        // Access DataTable usa #fecha# en RowFilter
                        var d1 = _dtDesde.Value.Date;
                        var d2 = _dtHasta.Value.Date.AddDays(1).AddSeconds(-1);
                        filters.Add($"[{dateCol}] >= #{d1:MM/dd/yyyy}# AND [{dateCol}] <= #{d2:MM/dd/yyyy}#");
                    }

                    var origenSel = Convert.ToString(_cboOrigen.SelectedItem) ?? "(Todos)";
                    origenSel = origenSel.Trim();

                    if (origenSel != "(Todos)" && !string.IsNullOrWhiteSpace(origenCol))
                    {
                        // IMPORTANTÍSIMO: en RowFilter hay que escapar comillas simples duplicándolas
                        var safeOrigen = origenSel.ToUpperInvariant().Replace("'", "''");
                        filters.Add($"UCASE([{origenCol}]) = '{safeOrigen}'");
                    }

                    if (_chkSoloPendientes.Checked && !string.IsNullOrWhiteSpace(estadoCol))
                        filters.Add($"UCASE([{estadoCol}]) = 'PENDIENTE'");

                    dv.RowFilter = string.Join(" AND ", filters);

                    // Rellenar orígenes si aún no están (sin AsEnumerable para evitar referencia DataSetExtensions)
                    if (_cboOrigen.Items.Count <= 1 && !string.IsNullOrWhiteSpace(origenCol))
                    {
                        var origins = dt.Rows.Cast<DataRow>()
                            .Select(r => Convert.ToString(r[origenCol]) ?? "")
                            .Select(s => s.Trim())
                            .Where(s => s.Length > 0)
                            .Distinct(StringComparer.OrdinalIgnoreCase)
                            .OrderBy(s => s)
                            .ToList();

                        foreach (var o in origins)
                            _cboOrigen.Items.Add(o);
                    }

                    _grid.DataSource = dv;

                    var impCol = FindColumn(dt, "Importe", "IMPORTE", "Total", "TOTAL");
                    decimal sum = 0m;

                    if (!string.IsNullOrWhiteSpace(impCol))
                    {
                        foreach (DataRowView r in dv)
                            sum += ToDec(r[impCol]);
                    }

                    _lblInfo.Text = $"Registros: {dv.Count} | Total: {sum:N2}";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Diario de comprobación", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ContabilizarSeleccion()
        {
            var rows = GetSelectedRows();
            if (rows.Count == 0) return;

            ContabilizarRows(rows);
        }

        private void ContabilizarTodoFiltrado()
        {
            var rows = GetAllFilteredRows();
            if (rows.Count == 0) return;

            ContabilizarRows(rows);
        }

        private void AutoContabilizarPeriodo()
        {
            try
            {
                HashSet<string> allowed;

                using (var db = OpenDbSmart())
                {
                    IntegracionContableBootstrap.EnsureDefaults(db, EmpresaIdSafe);

                    var cfg = db.Query(
                        "SELECT Origen FROM C_AUTO_ORIGEN WHERE EmpresaId=? AND AutoContabilizar=True",
                        AccessDb.P("@p1", EmpresaIdSafe));

                    allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (DataRow r in cfg.Rows)
                        allowed.Add((Convert.ToString(r["Origen"]) ?? "").Trim());

                    if (allowed.Count == 0)
                    {
                        MessageBox.Show(this, "No hay orígenes marcados para auto-contabilización.",
                            "Auto-contabilizar", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                }

                var rows = GetAllFilteredRows();
                if (rows.Count == 0) return;

                var origenCol = FindColumnFromView("Origen", "ORIGEN");
                if (!string.IsNullOrWhiteSpace(origenCol))
                {
                    var filtered = rows
                        .Where(r =>
                        {
                            var o = (Convert.ToString(r[origenCol]) ?? "").Trim();
                            return o.Length > 0 && allowed.Contains(o);
                        })
                        .ToList();

                    ContabilizarRows(filtered);
                    return;
                }

                // si no hay columna origen, contabiliza todo (mejor que nada)
                ContabilizarRows(rows);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Auto-contabilizar", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ContabilizarRows(List<DataRowView> rows)
        {
            var idCol = FindColumnFromView("Id", "ID");
            if (string.IsNullOrWhiteSpace(idCol))
            {
                MessageBox.Show(this, "No se encuentra columna Id en pre-asientos.", "Contabilizar",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var usuario = !string.IsNullOrWhiteSpace(AppState.UsuarioLogin) ? AppState.UsuarioLogin : Environment.UserName;

            int ok = 0, ko = 0;
            var errors = new List<string>();

            using (var db = OpenDbSmart())
            {
                IntegracionContableBootstrap.EnsureDefaults(db, EmpresaIdSafe);

                foreach (var r in rows)
                {
                    var id = ToLong(r[idCol]);
                    if (id <= 0) continue;

                    if (ContabilizacionFacade.TryContabilizarPreAsiento(db, id, EmpresaIdSafe, usuario, out var err))
                        ok++;
                    else
                    {
                        ko++;
                        if (!string.IsNullOrWhiteSpace(err))
                            errors.Add($"PreAsiento {id}: {err}");
                    }
                }
            }

            Buscar();

            if (ko == 0)
                MessageBox.Show(this, $"Contabilización OK. ({ok})", "Contabilidad", MessageBoxButtons.OK, MessageBoxIcon.Information);
            else
                MessageBox.Show(this, $"OK: {ok} | Fallos: {ko}\n\n" + string.Join("\n", errors.Take(15)),
                    "Contabilización (con fallos)", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private List<DataRowView> GetSelectedRows()
        {
            var list = new List<DataRowView>();
            foreach (DataGridViewRow gr in _grid.SelectedRows)
            {
                var drv = gr.DataBoundItem as DataRowView;
                if (drv != null) list.Add(drv);
            }
            return list;
        }

        private List<DataRowView> GetAllFilteredRows()
        {
            var list = new List<DataRowView>();
            var dv = _grid.DataSource as DataView;
            if (dv == null) return list;

            foreach (DataRowView r in dv)
                list.Add(r);

            return list;
        }

        private void ExportExcel()
        {
            try
            {
                var dv = _grid.DataSource as DataView;
                if (dv == null || dv.Count == 0) return;

                var dt = dv.ToTable();

                using (var sfd = new SaveFileDialog { Filter = "Excel|*.xlsx", FileName = "Diario_Comprobacion.xlsx" })
                {
                    if (sfd.ShowDialog(this) == DialogResult.OK)
                        ExcelExport.ExportDataTableToXlsx(dt, sfd.FileName, "Diario");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Export Excel", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportPdf()
        {
            try
            {
                var dv = _grid.DataSource as DataView;
                if (dv == null || dv.Count == 0) return;

                var dt = dv.ToTable();

                using (var sfd = new SaveFileDialog { Filter = "PDF|*.pdf", FileName = "Diario_Comprobacion.pdf" })
                {
                    if (sfd.ShowDialog(this) == DialogResult.OK)
                        PdfExport.ExportDataTableToPdf(dt, sfd.FileName, "Diario de Comprobación (Pre-asientos)");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Export PDF", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static string FindColumn(DataTable dt, params string[] candidates)
        {
            foreach (var c in candidates)
            {
                if (dt.Columns.Contains(c)) return c;
            }

            // case-insensitive fallback
            foreach (DataColumn col in dt.Columns)
            {
                foreach (var c in candidates)
                {
                    if (string.Equals(col.ColumnName, c, StringComparison.OrdinalIgnoreCase))
                        return col.ColumnName;
                }
            }
            return null;
        }

        private string FindColumnFromView(params string[] candidates)
        {
            var dv = _grid.DataSource as DataView;
            if (dv == null) return null;

            return FindColumn(dv.Table, candidates);
        }

        private static long ToLong(object v)
        {
            if (v == null || v == DBNull.Value) return 0;
            long n;
            return long.TryParse(Convert.ToString(v), out n) ? n : 0;
        }

        private static decimal ToDec(object v)
        {
            if (v == null || v == DBNull.Value) return 0m;
            var s = Convert.ToString(v) ?? "0";
            decimal n;
            return decimal.TryParse(s, NumberStyles.Any, CultureInfo.CurrentCulture, out n)
                ? n
                : (decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out n) ? n : 0m);
        }
    }
}
