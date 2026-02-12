using System;
using System.Windows.Forms;
using LEGYAS.Core;

namespace LEGYAS.UI
{
    /// <summary>
    /// Host genérico: incrusta GenericTableModuleForm dentro de un LegyasModuleForm.
    /// No usa diseñador (pero puede convivir con .Designer.cs sin llamarlo).
    /// </summary>
    public partial class EmbeddedTableForm : LegyasModuleForm
    {
        private readonly string _table;
        private readonly string _title;

        private Panel _host;
        private Label _lblTitle;
        private Label _lblEmpresa;

        private GenericTableModuleForm _child;

        public EmbeddedTableForm(string tableOrView, string title)
        {
            _table = (tableOrView ?? "").Trim();
            _title = string.IsNullOrWhiteSpace(title) ? _table : title;

            Text = _title;
            Width = 1200;
            Height = 720;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();

            Load += (s, e) => LoadChild();
        }

        protected override void OnEmpresaChanged()
        {
            UpdateEmpresaLabel();
            try { _child?.Refrescar(); } catch { }
        }

        private void BuildUi()
        {
            var top = new Panel { Dock = DockStyle.Top, Height = 56, Padding = new Padding(12) };

            _lblTitle = new Label
            {
                AutoSize = true,
                Text = _title,
                Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold)
            };

            _lblEmpresa = new Label
            {
                AutoSize = true,
                Top = 28,
                Left = 0
            };

            top.Controls.Add(_lblTitle);
            top.Controls.Add(_lblEmpresa);

            _host = new Panel { Dock = DockStyle.Fill };

            Controls.Add(_host);
            Controls.Add(top);

            UpdateEmpresaLabel();
        }

        private void UpdateEmpresaLabel()
        {
            _lblEmpresa.Text = $"Empresa: {EmpresaCodigo} - {EmpresaNombre} (ID={EmpresaId})";
        }

        private void LoadChild()
        {
            if (string.IsNullOrWhiteSpace(_table))
            {
                MessageBox.Show(this, "Tabla/vista no indicada.", "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            _host.Controls.Clear();

            _child = new GenericTableModuleForm(_table, _title);
            _child.TopLevel = false;
            _child.FormBorderStyle = FormBorderStyle.None;
            _child.Dock = DockStyle.Fill;

            _host.Controls.Add(_child);
            _child.Show();

            try { _child.Refrescar(); } catch { }
        }
    }
}