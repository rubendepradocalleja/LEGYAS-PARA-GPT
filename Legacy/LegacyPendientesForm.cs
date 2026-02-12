using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace LEGYAS.Legacy
{
    /// <summary>
    /// Panel de "pendientes" (migración VB6 -> C#) basado en pendientes_legacy.csv.
    /// Incluye Sync configurable desde suggestions.csv.
    /// </summary>
    public sealed partial class LegacyPendientesForm : Form
    {
        private DataGridView _grid;
        private TextBox _txtFilter;
        private Label _lblStats;
        private Button _btnGuardar;
        private Button _btnRecargar;
        private Button _btnAbrir;
        private Button _btnSync;

        private string _csvPath;
        private List<RowVm> _all = new List<RowVm>();

        public LegacyPendientesForm()
        {
            Text = "Pendientes VBSIR (Legacy)";
            Width = 1250;
            Height = 680;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Load += (s, e) => LoadData();
        }

        private void BuildUi()
        {
            var top = new Panel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(10) };

            _txtFilter = new TextBox { Left = 10, Top = 10, Width = 360, Anchor = AnchorStyles.Left | AnchorStyles.Top };
            var tip = new ToolTip();
            tip.SetToolTip(_txtFilter, "Filtrar (VB6, caption, módulo, suggested, status)");
            _txtFilter.TextChanged += (s, e) => ApplyFilter();

            _btnRecargar = new Button { Text = "Recargar", Left = 380, Top = 8, Width = 90 };
            _btnRecargar.Click += (s, e) => LoadData();

            _btnGuardar = new Button { Text = "Guardar", Left = 476, Top = 8, Width = 90 };
            _btnGuardar.Click += (s, e) => Save();

            _btnAbrir = new Button { Text = "Abrir sugerido", Left = 572, Top = 8, Width = 120 };
            _btnAbrir.Click += (s, e) => OpenSuggested();

            _btnSync = new Button { Text = "Sync", Left = 698, Top = 8, Width = 70 };
            _btnSync.Click += (s, e) => SyncFromSuggestions();

            _lblStats = new Label
            {
                Left = 780,
                Top = 12,
                Width = 440,
                Height = 20,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                TextAlign = System.Drawing.ContentAlignment.MiddleRight
            };

            top.Controls.Add(_txtFilter);
            top.Controls.Add(_btnRecargar);
            top.Controls.Add(_btnGuardar);
            top.Controls.Add(_btnAbrir);
            top.Controls.Add(_btnSync);
            top.Controls.Add(_lblStats);

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoGenerateColumns = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false
            };

            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "VB6_Form", DataPropertyName = "Vb6Form", Width = 160, ReadOnly = true });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Caption", DataPropertyName = "Caption", Width = 320, ReadOnly = true });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Module", DataPropertyName = "Module", Width = 180, ReadOnly = true });

            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "SuggestedForm", DataPropertyName = "SuggestedForm", Width = 320 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Status", DataPropertyName = "Status", Width = 140 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Score", DataPropertyName = "Score", Width = 70 });

            _grid.DoubleClick += (s, e) => OpenSuggested();

            Controls.Add(_grid);
            Controls.Add(top);
        }

        private void LoadData()
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            _csvPath = Path.Combine(baseDir, "pendientes_legacy.csv");

            if (!File.Exists(_csvPath))
            {
                MessageBox.Show(this,
                    "No existe pendientes_legacy.csv junto al EXE.\n\n" +
                    "Ve a Herramientas > Legacy: importar fuentes VB6 y generar CSV…",
                    "LEGYAS",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                _all = new List<RowVm>();
                ApplyFilter();
                return;
            }

            try
            {
                _all = LegacyPendientesCsv.Load(_csvPath)
                    .Select(x => new RowVm
                    {
                        Vb6Form = x.Vb6Form ?? "",
                        Caption = x.Caption ?? "",
                        Module = x.Module ?? "",
                        SuggestedForm = x.SuggestedForm ?? "",
                        Status = string.IsNullOrWhiteSpace(x.Status) ? "Pendiente" : x.Status,
                        Score = x.Score
                    })
                    .ToList();

                ApplyFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Error leyendo pendientes_legacy.csv:\n\n" + ex.Message, "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ApplyFilter()
        {
            var f = (_txtFilter.Text ?? "").Trim();

            IEnumerable<RowVm> data = _all;

            if (!string.IsNullOrWhiteSpace(f))
            {
                data = data.Where(r =>
                    Contains(r.Vb6Form, f) ||
                    Contains(r.Caption, f) ||
                    Contains(r.Module, f) ||
                    Contains(r.SuggestedForm, f) ||
                    Contains(r.Status, f));
            }

            var list = data.ToList();
            _grid.DataSource = null;
            _grid.DataSource = list;

            int total = _all.Count;
            int impl = _all.Count(x => (x.Status ?? "").IndexOf("implement", StringComparison.OrdinalIgnoreCase) >= 0);
            int pend = total - impl;

            _lblStats.Text = $"Total: {total} | Implementado: {impl} | Pendiente: {pend}";
        }

        private bool Contains(string a, string b)
        {
            if (a == null) return false;
            return a.IndexOf(b ?? "", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void Save()
        {
            try
            {
                var current = _grid.DataSource as List<RowVm>;
                if (current != null)
                {
                    var map = current.ToDictionary(x => x.Vb6Form ?? "", x => x, StringComparer.OrdinalIgnoreCase);
                    foreach (var r in _all)
                    {
                        RowVm v;
                        if (map.TryGetValue(r.Vb6Form ?? "", out v))
                        {
                            r.SuggestedForm = v.SuggestedForm ?? "";
                            r.Status = v.Status ?? "";
                            r.Score = v.Score;
                        }
                    }
                }

                var rows = _all.Select(x => new LegacyPendientesRow
                {
                    Vb6Form = x.Vb6Form,
                    Caption = x.Caption,
                    Module = x.Module,
                    SuggestedForm = x.SuggestedForm,
                    Status = x.Status,
                    Score = x.Score
                }).ToList();

                LegacyPendientesCsv.Save(_csvPath, rows);

                MessageBox.Show(this, "Guardado OK:\n" + _csvPath, "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Information);
                ApplyFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Error guardando:\n\n" + ex.Message, "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SyncFromSuggestions()
        {
            try
            {
                var baseDir = AppDomain.CurrentDomain.BaseDirectory;
                var suggestionsPath = Path.Combine(baseDir, "suggestions.csv");

                if (!File.Exists(suggestionsPath))
                {
                    MessageBox.Show(this,
                        "No existe suggestions.csv junto al EXE.\n\n" +
                        "Ve a Herramientas > Legacy: importar fuentes VB6 y generar CSV…\n" +
                        "y marca Auto-match si quieres sugerencias automáticas.",
                        "LEGYAS",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return;
                }

                // Preguntamos el mínimo score para aplicar.
                // Si no has usado Auto-match, normalmente Score será 0, así que pon 0.
                int minScore = LegacyPrompt.AskInt(this, "Sync", "Score mínimo para aplicar (0..100):", 60, 0, 100);

                var pendientes = _all.Select(x => new LegacyPendientesRow
                {
                    Vb6Form = x.Vb6Form,
                    Caption = x.Caption,
                    Module = x.Module,
                    SuggestedForm = x.SuggestedForm,
                    Status = x.Status,
                    Score = x.Score
                }).ToList();

                var res = LegacyPendientesSync.ApplySuggestionsToPendientes(
                    pendientes,
                    suggestionsPath,
                    overwriteSuggestedForm: false,
                    overwriteScore: true,
                    minScoreToApply: minScore,
                    requireCandidateNotEmpty: true
                );

                var map = pendientes.ToDictionary(x => (x.Vb6Form ?? "").Trim(), x => x, StringComparer.OrdinalIgnoreCase);
                foreach (var r in _all)
                {
                    LegacyPendientesRow p;
                    if (map.TryGetValue((r.Vb6Form ?? "").Trim(), out p))
                    {
                        r.SuggestedForm = p.SuggestedForm ?? r.SuggestedForm;
                        r.Score = p.Score;
                    }
                }

                ApplyFilter();

                MessageBox.Show(this,
                    "Sync terminado.\n\n" +
                    "Actualizadas: " + res.Updated + "\n" +
                    "Omitidas: " + res.Skipped + "\n" +
                    "Sin match: " + res.MissingInSuggestions + "\n" +
                    "Omitidas por score: " + res.SkippedByLowScore + "\n" +
                    "Omitidas por candidate vacío: " + res.SkippedByEmptyCandidate + "\n\n" +
                    "NOTA: Si todo queda omitido por score=0, vuelve al importador y marca Auto-match.",
                    "LEGYAS",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Error en sync:\n\n" + ex.Message, "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OpenSuggested()
        {
            try
            {
                if (_grid.CurrentRow == null) return;

                var vm = _grid.CurrentRow.DataBoundItem as RowVm;
                if (vm == null) return;

                var className = (vm.SuggestedForm ?? "").Trim();
                if (string.IsNullOrWhiteSpace(className))
                {
                    MessageBox.Show(this, "No hay SuggestedForm en la fila seleccionada.", "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var f = LegacyFormFactory.TryCreateFormByClassName(className);
                if (f == null)
                {
                    MessageBox.Show(this, "No se encontró el Form C#:\n" + className, "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                f.StartPosition = FormStartPosition.CenterParent;
                f.ShowDialog(this);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Error abriendo Form:\n\n" + ex.Message, "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private sealed class RowVm
        {
            public string Vb6Form { get; set; }
            public string Caption { get; set; }
            public string Module { get; set; }
            public string SuggestedForm { get; set; }
            public string Status { get; set; }
            public int Score { get; set; }
        }
    }
}
