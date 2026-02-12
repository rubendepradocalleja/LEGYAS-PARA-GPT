using System;
using System.IO;
using System.Windows.Forms;

namespace LEGYAS.Legacy
{
    /// <summary>
    /// Pantalla placeholder "pro" para funcionalidades legacy aún no migradas.
    /// </summary>
    public sealed partial class GenericLegacyPlaceholderForm : Form
    {
        private readonly string _vb6Form;
        private readonly string _caption;
        private readonly string _module;
        private readonly string _suggestedForm;
        private readonly string _status;
        private readonly int _score;

        public GenericLegacyPlaceholderForm(string vb6Form, string caption, string module, string suggestedForm, string status, int score)
        {
            _vb6Form = vb6Form ?? "";
            _caption = caption ?? "";
            _module = module ?? "";
            _suggestedForm = suggestedForm ?? "";
            _status = status ?? "";
            _score = score;

            Text = string.IsNullOrWhiteSpace(_caption) ? ("Legacy: " + _vb6Form) : ("Legacy: " + _caption);
            StartPosition = FormStartPosition.CenterParent;
            Width = 860;
            Height = 520;

            BuildUi();
        }

        private void BuildUi()
        {
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(12)
            };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var header = new Label
            {
                AutoSize = true,
                Font = new System.Drawing.Font("Segoe UI", 14f, System.Drawing.FontStyle.Bold),
                Text = "Funcionalidad aún no migrada (modo Legacy)"
            };

            var info = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Font = new System.Drawing.Font("Consolas", 10f)
            };

            info.Text =
                "VB6_Form     : " + _vb6Form + Environment.NewLine +
                "Caption      : " + _caption + Environment.NewLine +
                "Module       : " + _module + Environment.NewLine +
                "SuggestedForm: " + _suggestedForm + Environment.NewLine +
                "Status       : " + _status + Environment.NewLine +
                "Score        : " + _score + Environment.NewLine +
                Environment.NewLine +
                "Qué significa esto:" + Environment.NewLine +
                "- En VBSIR existía esta pantalla/función." + Environment.NewLine +
                "- En LEGYAS aún no está implementada (o no hay equivalencia clara)." + Environment.NewLine +
                Environment.NewLine +
                "Qué hacer ahora (manual, sin automatismos):" + Environment.NewLine +
                "1) Crea un Form real (pantalla nueva) para esta función." + Environment.NewLine +
                "2) En Pendientes, rellena SuggestedForm con el nombre completo del Form." + Environment.NewLine +
                "3) Marca Status = En progreso / Implementado." + Environment.NewLine;

            var buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                AutoSize = true,
                WrapContents = false
            };

            var btnClose = new Button { Text = "Cerrar", Width = 120 };
            btnClose.Click += (s, e) => Close();

            var btnOpenFolder = new Button { Text = "Abrir carpeta CSV", Width = 150 };
            btnOpenFolder.Click += (s, e) =>
            {
                try
                {
                    var dir = AppDomain.CurrentDomain.BaseDirectory;
                    if (Directory.Exists(dir))
                        System.Diagnostics.Process.Start("explorer.exe", dir);
                }
                catch { }
            };

            buttons.Controls.Add(btnClose);
            buttons.Controls.Add(btnOpenFolder);

            root.Controls.Add(header, 0, 0);
            root.Controls.Add(info, 0, 1);
            root.Controls.Add(buttons, 0, 2);

            Controls.Add(root);
        }
    }
}
