// Archivo: Recibos/RecibosRemesasWizardForm.cs
using System;
using System.Data;
using System.IO;
using System.Windows.Forms;
using LEGYAS.Common;
using LEGYAS.Data;
using LEGYAS.Forms;

namespace LEGYAS.Recibos
{
    public partial class RecibosRemesasWizardForm : Form
    {
        private DataGridView _grid;
        private DataGridView _issues;
        private DateTimePicker _dtDesde, _dtHasta;
        private CheckBox _chkSoloDomiciliados;
        private Button _btnCargar, _btnValidar, _btnGenerar, _btnParametros, _btnCerrar;
        private Label _lblResumen;

        public RecibosRemesasWizardForm()
        {
            Text = "Recibos - Remesas SEPA (pain.008) - Wizard";
            Width = 1280;
            Height = 820;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Load += delegate { LoadData(); };
        }

        private static AccessDb OpenDbSmart()
        {
            return DbSession.IsReady ? DbSession.OpenDb() : AccessDb.OpenMain();
        }

        private int EmpresaId { get { return AppState.EmpresaId; } }

        private void BuildUi()
        {
            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(8), WrapContents = false, AutoScroll = true };

            _dtDesde = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddMonths(-1) };
            _dtHasta = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short, Value = DateTime.Today };
            _chkSoloDomiciliados = new CheckBox { Text = "Solo domiciliados", Checked = true, AutoSize = true };

            _btnCargar = new Button { Text = "Cargar" };
            _btnValidar = new Button { Text = "Validar" };
            _btnGenerar = new Button { Text = "Generar SEPA + Registrar Remesa" };
            _btnParametros = new Button { Text = "Parámetros SEPA" };
            _btnCerrar = new Button { Text = "Cerrar" };
            _lblResumen = new Label { AutoSize = true, Padding = new Padding(10, 10, 0, 0) };

            _btnCargar.Click += delegate { LoadData(); };
            _btnValidar.Click += delegate { ValidateSelection(); };
            _btnGenerar.Click += delegate { GenerateAndRegister(); };
            _btnParametros.Click += delegate
            {
                try { new ParametrosForm(EmpresaId).ShowDialog(this); }
                catch (Exception ex) { MessageBox.Show(ex.Message, "Parámetros", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            };
            _btnCerrar.Click += delegate { Close(); };

            top.Controls.Add(new Label { Text = "Desde:", AutoSize = true, Padding = new Padding(0, 10, 0, 0) });
            top.Controls.Add(_dtDesde);
            top.Controls.Add(new Label { Text = "Hasta:", AutoSize = true, Padding = new Padding(0, 10, 0, 0) });
            top.Controls.Add(_dtHasta);
            top.Controls.Add(_chkSoloDomiciliados);

            top.Controls.Add(_btnCargar);
            top.Controls.Add(_btnValidar);
            top.Controls.Add(_btnParametros);
            top.Controls.Add(_btnGenerar);
            top.Controls.Add(_btnCerrar);
            top.Controls.Add(_lblResumen);

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect
            };

            _issues = new DataGridView
            {
                Dock = DockStyle.Bottom,
                Height = 220,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells
            };

            var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 520 };
            split.Panel1.Controls.Add(_grid);
            split.Panel2.Controls.Add(_issues);

            Controls.Add(split);
            Controls.Add(top);
        }

        private void LoadData()
        {
            if (EmpresaId <= 0)
            {
                MessageBox.Show("Selecciona una empresa antes.", "Remesas", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                using (var db = OpenDbSmart())
                {
                    var dt = db.Query(
                        "SELECT Id, EmpresaId, FechaVencimiento, Cliente, Importe, Estado, Domiciliado, BancoId, MandatoId, RemesaId " +
                        "FROM REC_Recibos " +
                        "WHERE EmpresaId=? AND FechaVencimiento>=? AND FechaVencimiento<=? " +
                        "AND (Estado='PENDIENTE' OR Estado='EMITIDO') " +
                        "AND (RemesaId IS NULL OR RemesaId=0) " +
                        "ORDER BY FechaVencimiento ASC, Id ASC",
                        AccessDb.P("@p1", EmpresaId),
                        AccessDb.P("@p2", _dtDesde.Value.Date),
                        AccessDb.P("@p3", _dtHasta.Value.Date)
                    );

                    if (!dt.Columns.Contains("Sel"))
                    {
                        dt.Columns.Add("Sel", typeof(bool));
                        foreach (DataRow r in dt.Rows)
                        {
                            bool domic = false;
                            try { domic = Convert.ToBoolean(r["Domiciliado"]); } catch { }
                            r["Sel"] = domic;
                        }
                    }

                    _grid.DataSource = dt;

                    if (_grid.Columns["Sel"] != null)
                    {
                        _grid.Columns["Sel"].ReadOnly = false;
                        _grid.Columns["Sel"].DisplayIndex = 0;
                        _grid.Columns["Sel"].Width = 50;
                    }

                    if (_grid.Columns["Id"] != null) _grid.Columns["Id"].ReadOnly = true;
                    if (_grid.Columns["EmpresaId"] != null) _grid.Columns["EmpresaId"].ReadOnly = true;
                    if (_grid.Columns["RemesaId"] != null) _grid.Columns["RemesaId"].ReadOnly = true;

                    _issues.DataSource = null;
                    _lblResumen.Text = "Recibos cargados: " + dt.Rows.Count;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Carga", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private DataTable GetSelection()
        {
            var src = _grid.DataSource as DataTable;
            if (src == null) return null;

            var dt = src.Clone();

            foreach (DataRow r in src.Rows)
            {
                bool sel = false;
                try { sel = r["Sel"] != DBNull.Value && Convert.ToBoolean(r["Sel"]); } catch { }
                if (!sel) continue;

                if (_chkSoloDomiciliados.Checked)
                {
                    bool domic = false;
                    try { domic = Convert.ToBoolean(r["Domiciliado"]); } catch { }
                    if (!domic) continue;
                }

                dt.ImportRow(r);
            }

            return dt;
        }

        private static void CountIssues(DataTable issues, out int errors, out int warns)
        {
            errors = 0;
            warns = 0;
            if (issues == null) return;

            foreach (DataRow r in issues.Rows)
            {
                var sev = Convert.ToString(r["Severidad"]) ?? "";
                if (sev.Equals("ERROR", StringComparison.OrdinalIgnoreCase)) errors++;
                else if (sev.Equals("WARN", StringComparison.OrdinalIgnoreCase)) warns++;
            }
        }

        private static bool HasErrors(DataTable issues)
        {
            if (issues == null) return false;
            foreach (DataRow r in issues.Rows)
            {
                var sev = Convert.ToString(r["Severidad"]) ?? "";
                if (sev.Equals("ERROR", StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        private void ValidateSelection()
        {
            var dtSel = GetSelection();
            if (dtSel == null) return;

            if (dtSel.Rows.Count == 0)
            {
                MessageBox.Show("No hay recibos seleccionados.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                using (var db = OpenDbSmart())
                {
                    var issues = RecibosValidacionesService.ValidarParaRemesa(db, EmpresaId, dtSel);
                    _issues.DataSource = issues;

                    int errors, warns;
                    CountIssues(issues, out errors, out warns);

                    _lblResumen.Text = "Seleccionados: " + dtSel.Rows.Count + " | Errors: " + errors + " | Warn: " + warns;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Validación", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void GenerateAndRegister()
        {
            var dtSel = GetSelection();
            if (dtSel == null) return;

            if (dtSel.Rows.Count == 0)
            {
                MessageBox.Show("No hay recibos seleccionados.", "SEPA", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                using (var db = OpenDbSmart())
                {
                    var issues = RecibosValidacionesService.ValidarParaRemesa(db, EmpresaId, dtSel);
                    _issues.DataSource = issues;

                    if (HasErrors(issues))
                    {
                        MessageBox.Show("Hay errores. Corrige antes de generar la remesa.", "SEPA", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    string msgId, pmtId;
                    decimal total;
                    int count;

                    var builder = new SepaPain008Builder(db);
                    string xml;

                    try
                    {
                        xml = builder.BuildPain008Xml(EmpresaId, dtSel, out msgId, out pmtId, out total, out count);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(
                            "No se pudo generar el XML SEPA.\n\n" + ex.Message +
                            "\n\nRevisa Parámetros SEPA (botón 'Parámetros SEPA').",
                            "SEPA",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error
                        );
                        return;
                    }

                    var sfd = new SaveFileDialog();
                    sfd.Filter = "SEPA XML (*.xml)|*.xml";
                    sfd.FileName = "SEPA_" + DateTime.Today.ToString("yyyyMMdd") + "_" + count + "_recibos.xml";
                    if (sfd.ShowDialog(this) != DialogResult.OK) return;

                    File.WriteAllText(sfd.FileName, xml);

                    var reg = new RecibosRemesasPain008Service(db);
                    long remesaId = reg.RegisterRemesa(
                        EmpresaId,
                        "Remesa " + DateTime.Today.ToString("yyyy-MM-dd"),
                        "SEPA_CORE",
                        msgId,
                        pmtId,
                        total,
                        count,
                        sfd.FileName,
                        dtSel
                    );

                    MessageBox.Show("Remesa generada y registrada. Id=" + remesaId, "SEPA", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadData();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "SEPA", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
