using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace LEGYAS.Legacy
{
    public partial class LegacyScaffoldCenterForm : Form
    {
        private TextBox _txtSearch;
        private ComboBox _cmbModule;
        private Button _btnReload;
        private Button _btnPickOut;
        private Button _btnGenerate;
        private TextBox _txtOut;
        private CheckBox _chkByModule;
        private CheckBox _chkUpdateCsv;
        private CheckBox _chkOpenFolder;
        private DataGridView _grid;
        private TextBox _log;

        private List<LegacyFeature> _all = new List<LegacyFeature>();

        public LegacyScaffoldCenterForm()
        {
            Text = "LEGYAS - Generador masivo (Scaffold Center)";
            Width = 1200;
            Height = 720;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (DesignMode) return;

            LoadFeatures();
            ApplyFilter();
        }

        private void BuildUi()
        {
            var top = new Panel { Dock = DockStyle.Top, Height = 120, Padding = new Padding(10) };
            var mid = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 420 };
            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 210, Padding = new Padding(10) };

            _txtSearch = new TextBox { Left = 10, Top = 10, Width = 380 };
            _txtSearch.TextChanged += (s, e) => ApplyFilter();

            _cmbModule = new ComboBox { Left = 400, Top = 10, Width = 260, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbModule.SelectedIndexChanged += (s, e) => ApplyFilter();

            _btnReload = new Button { Left = 670, Top = 9, Width = 120, Height = 26, Text = "Recargar" };
            _btnReload.Click += (s, e) => { LoadFeatures(); ApplyFilter(); };

            _txtOut = new TextBox { Left = 10, Top = 44, Width = 650 };
            _btnPickOut = new Button { Left = 670, Top = 42, Width = 120, Height = 26, Text = "Salida..." };
            _btnPickOut.Click += (s, e) => PickOutput();

            _chkByModule = new CheckBox { Left = 810, Top = 10, Width = 320, Text = "Subcarpeta por módulo", Checked = true };
            _chkUpdateCsv = new CheckBox { Left = 810, Top = 34, Width = 360, Text = "Actualizar pendientes_legacy.csv", Checked = true };
            _chkOpenFolder = new CheckBox { Left = 810, Top = 58, Width = 320, Text = "Abrir carpeta al terminar", Checked = true };

            _btnGenerate = new Button { Left = 810, Top = 78, Width = 350, Height = 32, Text = "GENERAR scaffold (selección)" };
            _btnGenerate.Click += (s, e) => GenerateSelected();

            var lbl1 = new Label { Left = 10, Top = 92, Width = 780, Text = "Selecciona varias filas con Ctrl/Shift. Doble click = preview clase." };

            top.Controls.Add(_txtSearch);
            top.Controls.Add(_cmbModule);
            top.Controls.Add(_btnReload);
            top.Controls.Add(_txtOut);
            top.Controls.Add(_btnPickOut);
            top.Controls.Add(_chkByModule);
            top.Controls.Add(_chkUpdateCsv);
            top.Controls.Add(_chkOpenFolder);
            top.Controls.Add(_btnGenerate);
            top.Controls.Add(lbl1);

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                MultiSelect = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoGenerateColumns = true
            };
            _grid.CellDoubleClick += (s, e) => PreviewRow();

            mid.Panel1.Controls.Add(_grid);

            _log = new TextBox { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Both, Font = new System.Drawing.Font("Consolas", 9F) };
            bottom.Controls.Add(_log);

            Controls.Add(mid);
            Controls.Add(bottom);
            Controls.Add(top);
        }

        private void LoadFeatures()
        {
            try
            {
                LegacyRegistry.Reload();
                _all = LegacyRegistry.GetAll().ToList();

                _cmbModule.Items.Clear();
                _cmbModule.Items.Add("(Todos)");

                var modules = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var f in _all)
                {
                    var m = (f.Module ?? "").Trim();
                    if (m.Length == 0) m = "(Sin módulo)";
                    modules.Add(m);
                }

                foreach (var m in modules.OrderBy(x => x))
                    _cmbModule.Items.Add(m);

                _cmbModule.SelectedIndex = 0;

                string baseDir = AppDomain.CurrentDomain.BaseDirectory ?? "";
                _txtOut.Text = Path.Combine(baseDir, "Generated");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error cargando legacy:\r\n" + ex.Message, "LEGYAS",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ApplyFilter()
        {
            if (_all == null) return;

            string q = (_txtSearch.Text ?? "").Trim().ToLowerInvariant();
            string mod = Convert.ToString(_cmbModule.SelectedItem) ?? "(Todos)";
            bool filterModule = mod != "(Todos)";

            var list = _all.Where(f =>
            {
                if (filterModule)
                {
                    var m = (f.Module ?? "").Trim();
                    if (m.Length == 0) m = "(Sin módulo)";
                    if (!string.Equals(m, mod, StringComparison.OrdinalIgnoreCase))
                        return false;
                }

                if (q.Length == 0) return true;

                return ((f.Caption ?? "").ToLowerInvariant().Contains(q)) ||
                       ((f.Vb6Form ?? "").ToLowerInvariant().Contains(q)) ||
                       ((f.SuggestedForm ?? "").ToLowerInvariant().Contains(q)) ||
                       ((f.Status ?? "").ToLowerInvariant().Contains(q));
            }).ToList();

            _grid.DataSource = list;
        }

        private void PickOutput()
        {
            using (var fbd = new FolderBrowserDialog())
            {
                fbd.Description = "Carpeta raíz de salida para el scaffold";
                fbd.SelectedPath = _txtOut.Text;

                if (fbd.ShowDialog(this) == DialogResult.OK)
                    _txtOut.Text = fbd.SelectedPath;
            }
        }

        private void PreviewRow()
        {
            try
            {
                if (_grid.CurrentRow == null) return;
                var f = _grid.CurrentRow.DataBoundItem as LegacyFeature;
                if (f == null) return;

                var baseName = string.IsNullOrWhiteSpace(f.SuggestedForm) ? (f.Caption ?? f.Vb6Form ?? "LegacyFeatureForm") : f.SuggestedForm;
                var className = LegacyScaffolder.SanitizeIdentifier(baseName);

                MessageBox.Show("Clase sugerida:\r\n" + className, "Preview", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch { }
        }

        private void GenerateSelected()
        {
            try
            {
                var rows = _grid.SelectedRows;
                if (rows == null || rows.Count == 0)
                {
                    MessageBox.Show("Selecciona al menos una fila.", "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                string outRoot = _txtOut.Text;
                if (string.IsNullOrWhiteSpace(outRoot))
                {
                    MessageBox.Show("Elige una carpeta de salida.", "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var opt = new LegacyScaffolder.Options
                {
                    OutputRoot = outRoot,
                    GroupByModule = _chkByModule.Checked,
                    UpdateLegacyCsvStatus = _chkUpdateCsv.Checked,
                    OpenFolderWhenDone = _chkOpenFolder.Checked
                };

                var sb = new StringBuilder();
                sb.AppendLine("=== SCAFFOLD CENTER ===");
                sb.AppendLine("Salida: " + outRoot);
                sb.AppendLine("Seleccionados: " + rows.Count);
                sb.AppendLine();

                int createdTotal = 0;
                int skippedTotal = 0;

                foreach (DataGridViewRow r in rows)
                {
                    var f = r.DataBoundItem as LegacyFeature;
                    if (f == null) continue;

                    var res = LegacyScaffolder.Generate(f, opt);

                    createdTotal += res.CreatedFiles.Count;
                    skippedTotal += res.SkippedFiles.Count;

                    sb.AppendLine("[" + (f.Caption ?? f.Vb6Form ?? "") + "]");
                    sb.AppendLine(res.Message);
                    if (!string.IsNullOrWhiteSpace(res.UpdatedCsvPath))
                        sb.AppendLine("CSV: actualizado");
                    sb.AppendLine();
                }

                sb.AppendLine("TOTAL creados: " + createdTotal);
                sb.AppendLine("TOTAL omitidos: " + skippedTotal);
                sb.AppendLine();
                sb.AppendLine("✅ Recompila para que los nuevos Forms existan y se abran desde el menú/palette.");

                _log.Text = sb.ToString();

                MessageBox.Show("Hecho. Archivos creados: " + createdTotal + "\r\nRecompila para verlos en acción.",
                    "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error:\r\n" + ex.Message, "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
