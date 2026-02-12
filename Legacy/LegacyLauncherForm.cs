using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace LEGYAS.Legacy
{
    /// <summary>
    /// Código-behind compatible con Designer (LegacyLauncherForm.Designer.cs).
    /// - NO rompe el diseñador: implementa los handlers que el Designer referencia.
    /// - Carga pendientes_legacy.csv + suggestions.csv junto al EXE.
    /// - Filtra por módulo y búsqueda.
    /// - Abre Form real si existe; si no, placeholder profesional.
    /// </summary>
    public sealed partial class LegacyLauncherForm : Form
    {
        // Si alguien quiere engancharse desde fuera (opcional).
        public event EventHandler OpenFormRequested;

        private string _baseDir;
        private List<Item> _items = new List<Item>();
        private List<Item> _view = new List<Item>();

        private sealed class Item
        {
            public string Vb6Form { get; set; }
            public string Caption { get; set; }
            public string Module { get; set; }
            public string SuggestedForm { get; set; }
            public string Status { get; set; }
            public int Score { get; set; }

            public string DisplayTitle
            {
                get
                {
                    var t = string.IsNullOrWhiteSpace(Caption) ? (Vb6Form ?? "") : Caption;
                    var st = string.IsNullOrWhiteSpace(Status) ? "Pendiente" : Status;
                    var sc = Score > 0 ? (" (" + Score + ")") : "";
                    return t + "   [" + st + "]" + sc;
                }
            }
        }

        public LegacyLauncherForm()
        {
            InitializeComponent();

            // Ajustes mínimos para que el grid se vea bien
            if (grid != null)
            {
                grid.AutoGenerateColumns = true;
                grid.ReadOnly = true;
                grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
                grid.MultiSelect = false;
            }

            Load += (s, e) => Reload();
        }

        private void Reload()
        {
            _baseDir = AppDomain.CurrentDomain.BaseDirectory;

            var sugPath = Path.Combine(_baseDir, "suggestions.csv");
            var penPath = Path.Combine(_baseDir, "pendientes_legacy.csv");

            if (!File.Exists(sugPath) || !File.Exists(penPath))
            {
                MessageBox.Show(this,
                    "Faltan CSV junto al EXE.\n\n" +
                    "Genera primero desde:\nHerramientas -> Legacy: importar fuentes VB6 y generar CSV…",
                    "LEGYAS",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                _items = new List<Item>();
                ApplyFilterAndBind();
                return;
            }

            try
            {
                var pendientes = LegacyPendientesCsv.Load(penPath);

                var allSug = LegacyCsvLoader.LoadSuggestions(sugPath);
                var best = LegacyCsvLoader.BestPerVb6Form(allSug)
                    .ToDictionary(x => (x.Vb6Form ?? "").Trim(), x => x, StringComparer.OrdinalIgnoreCase);

                _items = pendientes.Select(p =>
                {
                    LegacySuggestionRow s;
                    best.TryGetValue((p.Vb6Form ?? "").Trim(), out s);

                    var suggested =
                        !string.IsNullOrWhiteSpace(p.SuggestedForm)
                            ? p.SuggestedForm
                            : (s != null ? (s.CandidateCSharpForm ?? "") : "");

                    var score = (p.Score > 0) ? p.Score : (s != null ? s.Score : 0);

                    return new Item
                    {
                        Vb6Form = p.Vb6Form ?? "",
                        Caption = p.Caption ?? "",
                        Module = p.Module ?? "",
                        Status = string.IsNullOrWhiteSpace(p.Status) ? "Pendiente" : p.Status,
                        SuggestedForm = suggested ?? "",
                        Score = score
                    };
                }).ToList();

                FillModules();
                ApplyFilterAndBind();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Error cargando Legacy Launcher:\n\n" + ex.Message, "LEGYAS",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void FillModules()
        {
            if (cmbModulo == null) return;

            var modules = _items
                .Select(x => string.IsNullOrWhiteSpace(x.Module) ? "(Sin módulo)" : x.Module.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                .ToList();

            cmbModulo.BeginUpdate();
            try
            {
                cmbModulo.Items.Clear();
                cmbModulo.Items.Add("(Todos)");
                foreach (var m in modules) cmbModulo.Items.Add(m);
                cmbModulo.SelectedIndex = 0;
            }
            finally
            {
                cmbModulo.EndUpdate();
            }
        }

        private void ApplyFilterAndBind()
        {
            var q = (txtBuscar?.Text ?? "").Trim();
            var mod = (cmbModulo?.SelectedItem ?? "(Todos)").ToString();

            IEnumerable<Item> data = _items;

            if (!string.IsNullOrWhiteSpace(mod) && !string.Equals(mod, "(Todos)", StringComparison.OrdinalIgnoreCase))
            {
                data = data.Where(x =>
                {
                    var m = string.IsNullOrWhiteSpace(x.Module) ? "(Sin módulo)" : x.Module.Trim();
                    return string.Equals(m, mod, StringComparison.OrdinalIgnoreCase);
                });
            }

            if (!string.IsNullOrWhiteSpace(q))
            {
                data = data.Where(x =>
                    Contains(x.Vb6Form, q) ||
                    Contains(x.Caption, q) ||
                    Contains(x.Module, q) ||
                    Contains(x.SuggestedForm, q) ||
                    Contains(x.Status, q));
            }

            _view = data
                .OrderBy(x => string.IsNullOrWhiteSpace(x.Module) ? "(Sin módulo)" : x.Module, StringComparer.OrdinalIgnoreCase)
                .ThenBy(x => x.Caption ?? x.Vb6Form, StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (grid != null)
            {
                // Mostramos columnas útiles (si tienes columnas en designer, esto no las pisa)
                grid.DataSource = null;
                grid.DataSource = _view;
            }

            if (lblInfo != null)
                lblInfo.Text = "Items: " + _view.Count + " / " + _items.Count;
        }

        private static bool Contains(string a, string b)
        {
            if (a == null) return false;
            return a.IndexOf(b ?? "", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void OpenCurrent()
        {
            if (grid == null || grid.CurrentRow == null) return;

            var it = grid.CurrentRow.DataBoundItem as Item;
            if (it == null) return;

            TryOpenItem(it);
        }

        private void TryOpenItem(Item it)
        {
            // Para compatibilidad con posibles enganches externos
            try { OpenFormRequested?.Invoke(this, EventArgs.Empty); } catch { }

            var cls = (it.SuggestedForm ?? "").Trim();

            if (!string.IsNullOrWhiteSpace(cls))
            {
                var f = LegacyFormFactory.TryCreateFormByClassName(cls);
                if (f != null)
                {
                    f.StartPosition = FormStartPosition.CenterParent;
                    f.ShowDialog(this);
                    return;
                }
            }

            using (var ph = new GenericLegacyPlaceholderForm(it.Vb6Form, it.Caption, it.Module, it.SuggestedForm, it.Status, it.Score))
            {
                ph.ShowDialog(this);
            }
        }

        // =========================
        // Handlers que pide el Designer
        // =========================

        private void txtBuscar_TextChanged(object sender, EventArgs e) => ApplyFilterAndBind();

        private void cmbModulo_SelectedIndexChanged(object sender, EventArgs e) => ApplyFilterAndBind();

        private void btnRefrescar_Click(object sender, EventArgs e) => Reload();

        private void btnAbrir_Click(object sender, EventArgs e) => OpenCurrent();

        private void grid_CellDoubleClick(object sender, DataGridViewCellEventArgs e) => OpenCurrent();
    }
}
