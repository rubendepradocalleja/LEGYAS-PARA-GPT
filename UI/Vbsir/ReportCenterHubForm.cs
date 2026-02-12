using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using LEGYAS.Reports;

namespace LEGYAS.UI.Vbsir
{
    public sealed class ReportCenterHubForm : VbsirHubBaseForm
    {
        private TextBox _txtSearch;
        private ListBox _lst;
        private Label _lblTitle;
        private Label _lblDesc;
        private Button _btnOpen;
        private Button _btnEdit;
        private Button _btnNew;
        private Button _btnReload;

        private List<ReportDefinition> _all = new List<ReportDefinition>();
        private ReportDefinition _selected;

        public ReportCenterHubForm()
        {
            Text = "Centro de Informes";
            TitleLabel.Text = "CENTRO DE INFORMES";

            BuildLeft();
            BuildRight();

            Load += (s, e) => Reload();
        }

        private void BuildLeft()
        {
            LeftPanel.Controls.Clear();

            _txtSearch = new TextBox { Dock = DockStyle.Top };
            _txtSearch.ForeColor = Color.Gray;
            _txtSearch.Text = "Buscar informe...";
            _txtSearch.GotFocus += (s, e) =>
            {
                if (_txtSearch.Text == "Buscar informe...")
                {
                    _txtSearch.Text = "";
                    _txtSearch.ForeColor = SystemColors.WindowText;
                }
            };
            _txtSearch.LostFocus += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(_txtSearch.Text))
                {
                    _txtSearch.Text = "Buscar informe...";
                    _txtSearch.ForeColor = Color.Gray;
                }
            };
            _txtSearch.TextChanged += (s, e) => ApplyFilter();

            _lst = new ListBox { Dock = DockStyle.Fill };
            _lst.SelectedIndexChanged += (s, e) =>
            {
                _selected = _lst.SelectedItem as ReportDefinition;
                RenderSelected();
            };

            LeftPanel.Controls.Add(_lst);
            LeftPanel.Controls.Add(_txtSearch);
        }

        private void BuildRight()
        {
            RightPanel.Controls.Clear();

            _lblTitle = new Label
            {
                Dock = DockStyle.Top,
                Height = 34,
                Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 12f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft
            };

            _lblDesc = new Label
            {
                Dock = DockStyle.Top,
                Height = 120,
                ForeColor = Color.DimGray
            };

            var actions = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(0), WrapContents = false };

            _btnOpen = new Button { Text = "Abrir", Width = 120, Height = 30 };
            _btnOpen.Click += (s, e) => OpenSelected();

            _btnEdit = new Button { Text = "Editar", Width = 120, Height = 30 };
            _btnEdit.Click += (s, e) => EditSelected();

            _btnNew = new Button { Text = "Nuevo informe", Width = 140, Height = 30 };
            _btnNew.Click += (s, e) => NewReport();

            _btnReload = new Button { Text = "Recargar", Width = 120, Height = 30 };
            _btnReload.Click += (s, e) => Reload();

            actions.Controls.Add(_btnOpen);
            actions.Controls.Add(_btnEdit);
            actions.Controls.Add(_btnNew);
            actions.Controls.Add(_btnReload);

            RightPanel.Controls.Add(new Panel { Dock = DockStyle.Fill }); // espacio
            RightPanel.Controls.Add(actions);
            RightPanel.Controls.Add(_lblDesc);
            RightPanel.Controls.Add(_lblTitle);
        }

        private void Reload()
        {
            _all = ReportStore.MergeBuiltInWithUser(BuiltInReports.All());

            ApplyFilter();

            if (_lst.Items.Count > 0)
                _lst.SelectedIndex = 0;
        }

        private void ApplyFilter()
        {
            var q = (_txtSearch.Text ?? "").Trim().ToLowerInvariant();

            var filtered = _all
                .Where(r =>
                    string.IsNullOrWhiteSpace(q) ||
                    (r.Title ?? "").ToLowerInvariant().Contains(q) ||
                    (r.Module ?? "").ToLowerInvariant().Contains(q) ||
                    (r.Key ?? "").ToLowerInvariant().Contains(q))
                .OrderBy(r => r.Module ?? "")
                .ThenBy(r => r.Title ?? "")
                .ToList();

            _lst.BeginUpdate();
            _lst.Items.Clear();
            foreach (var r in filtered) _lst.Items.Add(r);
            _lst.EndUpdate();
        }

        private void RenderSelected()
        {
            if (_selected == null)
            {
                _lblTitle.Text = "";
                _lblDesc.Text = "";
                _btnOpen.Enabled = false;
                _btnEdit.Enabled = false;
                return;
            }

            _lblTitle.Text = $"{_selected.Module} · {_selected.Title}";
            _lblDesc.Text = $"{_selected.Description}\n\nKey: {_selected.Key}\nParams: {(_selected.Params?.Count ?? 0)}";
            _btnOpen.Enabled = true;
            _btnEdit.Enabled = true;
        }

        private void OpenSelected()
        {
            if (_selected == null) return;
            if (_selected.IsDynamic || string.IsNullOrWhiteSpace(_selected.Sql))
            {
                MessageBox.Show(this,
                    "Este informe es dinámico (sin SQL) y no se puede editar desde el diseñador.\n\n" +
                    "Si quieres uno editable, crea uno nuevo en SQL en el Centro de Informes.",
                    "Editar informe",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }
            RequestOpen(new ReportRunnerForm(_selected));
        }

        private void EditSelected()
        {
            if (_selected == null) return;
            if (_selected.IsDynamic || string.IsNullOrWhiteSpace(_selected.Sql))
            {
                MessageBox.Show(this,
                    "Este informe es dinámico (sin SQL) y no se puede editar desde el diseñador.\n\n" +
                    "Si quieres uno editable, crea uno nuevo en SQL en el Centro de Informes.",
                    "Editar informe",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }
            using (var f = new ReportDesignerForm(_selected))
            {
                if (f.ShowDialog(this) == DialogResult.OK)
                    Reload();
            }
        }

        private void NewReport()
        {
            using (var f = new ReportDesignerForm())
            {
                if (f.ShowDialog(this) == DialogResult.OK)
                    Reload();
            }
        }
    }
}
