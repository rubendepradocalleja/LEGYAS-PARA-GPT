using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace LEGYAS.Legacy
{
    /// <summary>
    /// Command Palette estilo VSCode (Ctrl+K):
    /// - buscas por texto
    /// - Enter abre el form real o placeholder
    ///
    /// IMPORTANTE:
    /// Está marcado como 'partial' para no chocar si existe
    /// un archivo LegacyCommandPaletteForm.Designer.cs generado por Visual Studio.
    /// </summary>
    public partial class LegacyCommandPaletteForm : Form
    {
        private readonly TextBox _txt;
        private readonly ListView _list;
        private readonly Label _lbl;
        private readonly Timer _timer;

        private List<LegacyFeature> _all;
        private List<LegacyFeature> _filtered;

        public event Action<LegacyFeature> FeatureChosen;

        public LegacyCommandPaletteForm()
        {
            // Si existe Designer, lo usamos. Si no, seguimos con UI por código.
            try { InitializeComponent(); } catch { }

            Text = "Buscar función (Legacy)";
            Width = 900;
            Height = 520;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            KeyPreview = true;

            // Si el Designer ya creó estos controles, los reutilizamos.
            // Si no, los creamos aquí.
            _txt = FindControl("txtQuery") as TextBox ?? new TextBox { Dock = DockStyle.Top };
            _txt.Font = new System.Drawing.Font("Segoe UI", 12F);
            _txt.TextChanged += (s, e) => DebouncedFilter();

            _lbl = FindControl("lblInfo") as Label ?? new Label { Dock = DockStyle.Top, Height = 22 };
            _lbl.Padding = new Padding(8, 4, 8, 0);

            _list = FindControl("listResults") as ListView ?? new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true
            };

            if (_list.Columns.Count == 0)
            {
                _list.Columns.Add("Función", 420);
                _list.Columns.Add("Módulo", 160);
                _list.Columns.Add("Estado", 120);
                _list.Columns.Add("SuggestedForm", 180);
            }

            _list.DoubleClick += (s, e) => ChooseSelected();
            _list.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.Handled = true;
                    ChooseSelected();
                }
            };

            // Si no venimos de Designer, montamos el layout
            if (!Controls.Contains(_list))
            {
                Controls.Add(_list);
                Controls.Add(_lbl);
                Controls.Add(_txt);
            }

            _timer = new Timer();
            _timer.Interval = 180;
            _timer.Tick += (s, e) =>
            {
                _timer.Stop();
                ApplyFilterNow();
            };

            KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape)
                    Close();
            };
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);

            try
            {
                _all = LegacyRegistry.GetAll().ToList();
                _filtered = _all;

                FillList(_filtered);
                _txt.Focus();
                _txt.SelectAll();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Command Palette: " + ex.Message, "LEGYAS",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private Control FindControl(string name)
        {
            try
            {
                var found = Controls.Find(name, true);
                if (found != null && found.Length > 0) return found[0];
            }
            catch { }
            return null;
        }

        private void DebouncedFilter()
        {
            _timer.Stop();
            _timer.Start();
        }

        private void ApplyFilterNow()
        {
            string q = (_txt.Text ?? "").Trim();
            if (q.Length == 0)
            {
                _filtered = _all;
                FillList(_filtered);
                return;
            }

            string qq = q.ToLowerInvariant();

            _filtered = _all.Where(f =>
                    ((f.Caption ?? "").ToLowerInvariant().Contains(qq)) ||
                    ((f.Vb6Form ?? "").ToLowerInvariant().Contains(qq)) ||
                    ((f.Module ?? "").ToLowerInvariant().Contains(qq)) ||
                    ((f.SuggestedForm ?? "").ToLowerInvariant().Contains(qq)) ||
                    ((f.Status ?? "").ToLowerInvariant().Contains(qq)))
                .Take(250)
                .ToList();

            FillList(_filtered);
        }

        private void FillList(List<LegacyFeature> list)
        {
            _list.BeginUpdate();
            try
            {
                _list.Items.Clear();

                foreach (var f in list)
                {
                    var it = new ListViewItem((f.Caption ?? f.Vb6Form ?? ""));
                    it.SubItems.Add(f.Module ?? "");
                    it.SubItems.Add(f.Status ?? "");
                    it.SubItems.Add(f.SuggestedForm ?? "");
                    it.Tag = f;
                    _list.Items.Add(it);
                }

                _lbl.Text = "Resultados: " + list.Count + "  |  Enter abre, Esc cierra";
                if (_list.Items.Count > 0)
                    _list.Items[0].Selected = true;
            }
            finally
            {
                _list.EndUpdate();
            }
        }

        private void ChooseSelected()
        {
            if (_list.SelectedItems.Count == 0) return;
            var f = _list.SelectedItems[0].Tag as LegacyFeature;
            if (f == null) return;

            try
            {
                FeatureChosen?.Invoke(f);
            }
            finally
            {
                Close();
            }
        }
    }
}
