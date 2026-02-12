using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using LEGYAS.Data;
using LEGYAS.Utils;

namespace LEGYAS.Reports
{
    public sealed class ReportRunnerForm : Form
    {
        private readonly ReportDefinition _def;

        private Panel _paramsPanel;
        private Button _btnRun;
        private Button _btnXlsx;
        private Button _btnPdf;
        private Label _lblInfo;
        private DataGridView _grid;

        private DataTable _last;

        private readonly Dictionary<string, Control> _paramControls = new Dictionary<string, Control>(StringComparer.OrdinalIgnoreCase);

        public ReportRunnerForm(ReportDefinition def)
        {
            _def = def ?? throw new ArgumentNullException(nameof(def));

            Text = "Informe · " + (_def.Title ?? _def.Key ?? "");
            Width = 1250;
            Height = 800;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Load += (s, e) => { BuildParams(); Run(); };
        }

        private void BuildUi()
        {
            _paramsPanel = new Panel { Dock = DockStyle.Top, Height = 88, Padding = new Padding(10), AutoScroll = true };

            _btnRun = new Button { Text = "Ejecutar", Width = 120, Height = 30 };
            _btnRun.Click += (s, e) => Run();

            _btnXlsx = new Button { Text = "Export XLSX", Width = 120, Height = 30, Enabled = false };
            _btnXlsx.Click += (s, e) => ExportXlsx();

            _btnPdf = new Button { Text = "Export PDF", Width = 120, Height = 30, Enabled = false };
            _btnPdf.Click += (s, e) => ExportPdf();

            _lblInfo = new Label
            {
                Dock = DockStyle.Top,
                Height = 22,
                Padding = new Padding(10, 0, 10, 0),
                ForeColor = Color.DimGray
            };

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = true,
                Name = "reportGrid"
            };

            var topRow = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 36, Padding = new Padding(10, 4, 10, 4) };
            topRow.Controls.Add(_btnRun);
            topRow.Controls.Add(_btnXlsx);
            topRow.Controls.Add(_btnPdf);

            Controls.Add(_grid);
            Controls.Add(_lblInfo);
            Controls.Add(_paramsPanel);
            Controls.Add(topRow);
        }

        private void BuildParams()
        {
            _paramsPanel.Controls.Clear();
            _paramControls.Clear();

            var flow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                WrapContents = false
            };

            foreach (var p in _def.Params)
            {
                if (p == null || string.IsNullOrWhiteSpace(p.Name)) continue;

                var lab = new Label { Text = (p.Label ?? p.Name) + ":", AutoSize = true, Padding = new Padding(0, 8, 6, 0) };
                flow.Controls.Add(lab);

                Control c;

                switch (p.Type)
                {
                    case ReportParamType.Date:
                        var dt = new DateTimePicker { Width = 130, Format = DateTimePickerFormat.Short };
                        dt.Value = ParseDateDefault(p.Default);
                        c = dt;
                        break;

                    case ReportParamType.Int:
                        var ni = new NumericUpDown { Width = 120, Minimum = -999999999, Maximum = 999999999, DecimalPlaces = 0 };
                        ni.Value = ParseDecimalDefault(p.Default, 0);
                        c = ni;
                        break;

                    case ReportParamType.Decimal:
                        var nd = new NumericUpDown { Width = 120, Minimum = -999999999, Maximum = 999999999, DecimalPlaces = 2 };
                        nd.Value = ParseDecimalDefault(p.Default, 0);
                        c = nd;
                        break;

                    case ReportParamType.Bool:
                        var chk = new CheckBox { Width = 18, Checked = ParseBoolDefault(p.Default) };
                        c = chk;
                        break;

                    default:
                        var tb = new TextBox { Width = 220, Text = p.Default ?? "" };
                        c = tb;
                        break;
                }

                c.Name = "p_" + p.Name;
                _paramControls[p.Name] = c;
                flow.Controls.Add(c);

                flow.Controls.Add(new Label { Width = 18 }); // separador
            }

            _paramsPanel.Controls.Add(flow);
        }

        private void Run()
        {
            try
            {
                int empresaId = AppState.EmpresaId;
                if (empresaId <= 0)
                {
                    MessageBox.Show(this, "Selecciona una empresa primero.", "Informes", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                // Valores de parámetros (sirven para SQL y para DataProvider)
                var values = new object[_def.Params.Count];
                var ps = new List<System.Data.OleDb.OleDbParameter>();

                for (int i = 0; i < _def.Params.Count; i++)
                {
                    var p = _def.Params[i];
                    object val;

                    if (p.Type == ReportParamType.Int &&
                        string.Equals(p.Default, "AUTO", StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(p.Name, "EmpresaId", StringComparison.OrdinalIgnoreCase))
                    {
                        val = empresaId;
                    }
                    else
                    {
                        val = ReadValue(p);
                    }

                    values[i] = val;
                    ps.Add(AccessDb.P("@" + p.Name, val ?? DBNull.Value));
                }

                DataTable dt;

                var path = AppDb.ResolveMainDbPath();
                using (var db = new AccessDb(path))
                {
                    try
                    {
                        LEGYAS.Facturacion.FacturacionBootstrap.Ensure(db);
                        LEGYAS.Contabilidad.ContabilidadBootstrap.Ensure(db);
                        LEGYAS.Contabilidad.TrazabilidadContableBootstrap.Ensure(db);
                        DbHelper.EnsureTablasContabilidad();
                    }
                    catch { }
                    if (_def.DataProvider != null)
                    {
                        dt = _def.DataProvider(db, values);
                    }
                    else
                    {
                        var sql = _def.Sql ?? "";
                        if (string.IsNullOrWhiteSpace(sql))
                        {
                            MessageBox.Show(this, "Este informe no tiene SQL ni DataProvider.", "Informes", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            return;
                        }

                        dt = db.Query(sql, ps.ToArray());
                    }
                }

                _last = dt;
                _grid.DataSource = dt;

                var rows = (dt != null) ? dt.Rows.Count : 0;
                _lblInfo.Text = $"{_def.Module} · {_def.Title}  |  Filas: {rows}";

                _btnXlsx.Enabled = rows > 0;
                _btnPdf.Enabled = rows > 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this,
                    "No se pudo ejecutar el informe.\n\n" + ex.Message,
                    "Informes",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void ExportXlsx()
        {
            try
            {
                if (_last == null || _last.Rows.Count == 0) return;

                using (var sfd = new SaveFileDialog())
                {
                    sfd.Filter = "Excel (*.xlsx)|*.xlsx";
                    sfd.FileName = SafeFileName((_def.Title ?? _def.Key ?? "informe") + ".xlsx");
                    if (sfd.ShowDialog(this) != DialogResult.OK) return;

                    ExcelExport.ExportDataTableToXlsx(_last, sfd.FileName, sheetName: "Informe");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this,
                    "No se pudo exportar a XLSX.\n\n" + ex.Message,
                    "Exportar",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void ExportPdf()
        {
            try
            {
                if (_last == null || _last.Rows.Count == 0) return;

                using (var sfd = new SaveFileDialog())
                {
                    sfd.Filter = "PDF (*.pdf)|*.pdf";
                    sfd.FileName = SafeFileName((_def.Title ?? _def.Key ?? "informe") + ".pdf");
                    if (sfd.ShowDialog(this) != DialogResult.OK) return;

                    PdfExport.ExportDataTableToPdf(_last, sfd.FileName, _def.Title ?? _def.Key);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this,
                    "No se pudo exportar a PDF.\n\n" + ex.Message,
                    "Exportar",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private static string SafeFileName(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "informe";
            foreach (var c in Path.GetInvalidFileNameChars())
                s = s.Replace(c, '_');
            return s;
        }

        private object ReadValue(ReportParamDef p)
        {
            if (p == null) return null;

            Control c;
            if (!_paramControls.TryGetValue(p.Name, out c)) return null;

            switch (p.Type)
            {
                case ReportParamType.Date:
                    return ((DateTimePicker)c).Value.Date;

                case ReportParamType.Int:
                    return Convert.ToInt32(((NumericUpDown)c).Value);

                case ReportParamType.Decimal:
                    return Convert.ToDecimal(((NumericUpDown)c).Value);

                case ReportParamType.Bool:
                    return ((CheckBox)c).Checked;

                default:
                    return ((TextBox)c).Text;
            }
        }

        // Defaults tipo "TODAY-30", "TODAY+60", "TODAY"
        private static DateTime ParseDateDefault(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return DateTime.Today;

            s = s.Trim().ToUpperInvariant();
            if (s == "TODAY") return DateTime.Today;

            if (s.StartsWith("TODAY", StringComparison.OrdinalIgnoreCase))
            {
                var rest = s.Substring(5).Trim();
                if (rest.StartsWith("+") || rest.StartsWith("-"))
                {
                    int n;
                    if (int.TryParse(rest, out n))
                        return DateTime.Today.AddDays(n);
                }
            }

            DateTime d;
            if (DateTime.TryParse(s, CultureInfo.GetCultureInfo("es-ES"), DateTimeStyles.None, out d))
                return d.Date;

            return DateTime.Today;
        }

        private static decimal ParseDecimalDefault(string s, decimal fallback)
        {
            if (string.IsNullOrWhiteSpace(s)) return fallback;
            decimal d;
            if (decimal.TryParse(s, NumberStyles.Any, CultureInfo.GetCultureInfo("es-ES"), out d)) return d;
            return fallback;
        }

        private static bool ParseBoolDefault(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return false;
            s = s.Trim().ToLowerInvariant();
            return s == "1" || s == "true" || s == "si" || s == "sí" || s == "yes";
        }
    }
}
