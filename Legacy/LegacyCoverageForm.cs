using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace LEGYAS.Legacy
{
    // partial por si existe Designer (aunque no lo necesitamos)
    public partial class LegacyCoverageForm : Form
    {
        private DataGridView _grid;
        private TextBox _txtFilter;
        private Label _lblStats;

        private List<RowVm> _all = new List<RowVm>();

        public LegacyCoverageForm()
        {
            // Si existe InitializeComponent (por Designer), no molesta llamarlo:
            // (si no existe, deja esta línea comentada)
            // InitializeComponent();

            Text = "LEGYAS – Cobertura VBSIR (Legacy)";
            StartPosition = FormStartPosition.CenterScreen;
            Width = 1200;
            Height = 700;

            var topPanel = new Panel { Dock = DockStyle.Top, Height = 60, Padding = new Padding(12) };

            _txtFilter = new TextBox { Width = 500 };
            _txtFilter.TextChanged += (s, e) => ApplyFilter();

            var btnReload = new Button { Text = "Recargar CSV", Width = 130, Left = 520 };
            btnReload.Click += (s, e) => LoadData();

            var btnOpen = new Button { Text = "Abrir seleccionado", Width = 160, Left = 660 };
            btnOpen.Click += (s, e) => OpenSelected();

            var btnExport = new Button { Text = "Exportar pendientes (CSV)", Width = 190, Left = 830 };
            btnExport.Click += (s, e) => ExportPending();

            _lblStats = new Label { AutoSize = true, Left = 1030, Top = 8 };

            topPanel.Controls.Add(_txtFilter);
            topPanel.Controls.Add(btnReload);
            topPanel.Controls.Add(btnOpen);
            topPanel.Controls.Add(btnExport);
            topPanel.Controls.Add(_lblStats);

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoGenerateColumns = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false
            };

            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "VB6_Form", DataPropertyName = "Vb6Form", Width = 160 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Caption (VBSIR)", DataPropertyName = "Vb6Caption", Width = 420 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Sugerencia LEGYAS", DataPropertyName = "SuggestedForm", Width = 220 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Score", DataPropertyName = "Score", Width = 70 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Estado", DataPropertyName = "Status", Width = 120 });

            _grid.DoubleClick += (s, e) => OpenSelected();

            Controls.Add(_grid);
            Controls.Add(topPanel);

            Load += (s, e) => LoadData();
        }

        private void LoadData()
        {
            try
            {
                var baseDir = AppDomain.CurrentDomain.BaseDirectory;
                var csvPath = Path.Combine(baseDir, "suggestions.csv");

                var all = LegacyCsvLoader.LoadSuggestions(csvPath);
                var best = LegacyCsvLoader.BestPerVb6Form(all);

                _all = best.Select(b =>
                {
                    bool exists = !string.IsNullOrWhiteSpace(b.CandidateCSharpForm) &&
                                  LegacyFormFactory.TryCreateFormByClassName(b.CandidateCSharpForm) != null;

                    return new RowVm
                    {
                        Vb6Form = b.Vb6Form,
                        Vb6Caption = b.Vb6Caption,
                        SuggestedForm = b.CandidateCSharpForm,
                        Score = b.Score,
                        Status = exists ? "Implementado" : "Pendiente"
                    };
                }).ToList();

                ApplyFilter();

                int total = _all.Count;
                int impl = _all.Count(x => x.Status == "Implementado");
                int pend = total - impl;

                _lblStats.Text = "Total VB6: " + total + "  |  Implementado: " + impl + "  |  Pendiente: " + pend;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "No se pudo cargar suggestions.csv.\n\n" +
                    "1) Copia suggestions.csv a la carpeta del EXE de LEGYAS.\n" +
                    "2) Vuelve a abrir este panel.\n\n" +
                    "Detalles: " + ex.Message,
                    "LegacyCoverage",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }

        private void ApplyFilter()
        {
            var f = (_txtFilter.Text ?? "").Trim();

            IEnumerable<RowVm> data = _all;

            if (!string.IsNullOrWhiteSpace(f))
            {
                data = data.Where(r =>
                    ContainsIgnoreCase(r.Vb6Form, f) ||
                    ContainsIgnoreCase(r.Vb6Caption, f) ||
                    ContainsIgnoreCase(r.SuggestedForm, f) ||
                    ContainsIgnoreCase(r.Status, f));
            }

            _grid.DataSource = data.ToList();
        }

        private static bool ContainsIgnoreCase(string haystack, string needle)
        {
            if (haystack == null) return false;
            if (needle == null) return false;
            return haystack.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void OpenSelected()
        {
            if (_grid.CurrentRow == null)
                return;

            var row = _grid.CurrentRow.DataBoundItem as RowVm;
            if (row == null)
                return;

            if (!string.IsNullOrWhiteSpace(row.SuggestedForm))
            {
                var form = LegacyFormFactory.TryCreateFormByClassName(row.SuggestedForm);
                if (form != null)
                {
                    form.StartPosition = FormStartPosition.CenterParent;
                    form.Show(this);
                    return;
                }
            }

            new NotImplementedFeatureForm(row.Vb6Form, row.Vb6Caption, row.SuggestedForm, row.Score)
                .ShowDialog(this);
        }

        private void ExportPending()
        {
            try
            {
                var baseDir = AppDomain.CurrentDomain.BaseDirectory;
                var defaultPath = Path.Combine(baseDir, "pendientes_legacy.csv");

                var dlg = new SaveFileDialog
                {
                    Title = "Exportar pendientes (Legacy)",
                    Filter = "CSV (*.csv)|*.csv",
                    FileName = Path.GetFileName(defaultPath),
                    InitialDirectory = baseDir
                };

                if (dlg.ShowDialog(this) != DialogResult.OK)
                    return;

                var pending = _all
                    .Where(x => x.Status == "Pendiente")
                    .Select(x => new LegacyExport.LegacyPendingItem
                    {
                        Vb6Form = x.Vb6Form,
                        Caption = x.Vb6Caption,
                        SuggestedForm = x.SuggestedForm,
                        Score = x.Score,
                        Status = x.Status,
                        Module = LegacyExport.GetModuleFromCaption(x.Vb6Caption)
                    })
                    .ToList();

                LegacyExport.ExportPendingCsv(dlg.FileName, pending);

                MessageBox.Show(
                    "Exportación OK:\n" + dlg.FileName + "\n\n" +
                    "Siguiente paso: pásame este CSV y te saco el roadmap por bloques.",
                    "Legacy",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error exportando:\n" + ex.Message, "Legacy", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private sealed class RowVm
        {
            public string Vb6Form { get; set; }
            public string Vb6Caption { get; set; }
            public string SuggestedForm { get; set; }
            public int Score { get; set; }
            public string Status { get; set; }

            public RowVm()
            {
                Vb6Form = "";
                Vb6Caption = "";
                SuggestedForm = "";
                Status = "";
            }
        }
    }
}
