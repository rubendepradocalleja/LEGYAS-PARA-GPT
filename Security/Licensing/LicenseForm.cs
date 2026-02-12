using System;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace LEGYAS.Security.Licensing
{
    public partial class LicenseForm : Form
    {
        private Label _lblTitle;
        private Label _lblStatus;
        private TextBox _txtLicense;
        private Button _btnLoadFile;
        private Button _btnInstall;
        private Button _btnCancel;
        private Button _btnCopyMachineId;
        private Label _lblMachine;

        private readonly LicenseCheckResult _initial;

        public LicenseForm(LicenseCheckResult initial)
        {
            _initial = initial;

            Text = "Licencia LEGYAS";
            StartPosition = FormStartPosition.CenterScreen;
            Width = 820;
            Height = 520;
            MinimizeBox = false;
            MaximizeBox = false;
            FormBorderStyle = FormBorderStyle.FixedDialog;

            BuildUi();
            RenderInitial();
        }

        private void BuildUi()
        {
            _lblTitle = new Label
            {
                Left = 16,
                Top = 14,
                Width = 780,
                Height = 22,
                Text = "Gestión de licencia (offline)",
                Font = new System.Drawing.Font("Segoe UI", 12f, System.Drawing.FontStyle.Bold)
            };

            _lblStatus = new Label
            {
                Left = 16,
                Top = 45,
                Width = 780,
                Height = 44
            };

            _lblMachine = new Label
            {
                Left = 16,
                Top = 92,
                Width = 640,
                Height = 18
            };

            _btnCopyMachineId = new Button
            {
                Left = 668,
                Top = 88,
                Width = 128,
                Height = 26,
                Text = "Copiar MachineId"
            };
            _btnCopyMachineId.Click += (s, e) =>
            {
                try
                {
                    Clipboard.SetText(MachineFingerprint.GetMachineId());
                }
                catch { }
            };

            _txtLicense = new TextBox
            {
                Left = 16,
                Top = 122,
                Width = 780,
                Height = 290,
                Multiline = true,
                ScrollBars = ScrollBars.Both,
                WordWrap = false
            };

            _btnLoadFile = new Button
            {
                Left = 16,
                Top = 424,
                Width = 170,
                Height = 30,
                Text = "Cargar archivo..."
            };
            _btnLoadFile.Click += OnLoadFile;

            _btnInstall = new Button
            {
                Left = 520,
                Top = 424,
                Width = 130,
                Height = 30,
                Text = "Instalar"
            };
            _btnInstall.Click += OnInstall;

            _btnCancel = new Button
            {
                Left = 666,
                Top = 424,
                Width = 130,
                Height = 30,
                Text = "Salir"
            };
            _btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            Controls.Add(_lblTitle);
            Controls.Add(_lblStatus);
            Controls.Add(_lblMachine);
            Controls.Add(_btnCopyMachineId);
            Controls.Add(_txtLicense);
            Controls.Add(_btnLoadFile);
            Controls.Add(_btnInstall);
            Controls.Add(_btnCancel);
        }

        private void RenderInitial()
        {
            var mid = MachineFingerprint.GetMachineId();
            _lblMachine.Text = "MachineId: " + mid;

            if (_initial != null && !_initial.IsValid)
            {
                _lblStatus.Text =
                    "Estado: BLOQUEADO\n" +
                    "Motivo: " + (_initial.Reason ?? "Licencia requerida");
            }
            else
            {
                _lblStatus.Text = "Estado: OK";
            }

            // Cargar licencia actual si existe
            try
            {
                var raw = LicenseStorage.LoadRaw();
                if (!string.IsNullOrWhiteSpace(raw))
                    _txtLicense.Text = raw;
            }
            catch { }
        }

        private void OnLoadFile(object sender, EventArgs e)
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Title = "Selecciona la licencia";
                ofd.Filter = "Licencia LEGYAS (*.legyas;*.txt;*.json)|*.legyas;*.txt;*.json|Todos (*.*)|*.*";
                ofd.Multiselect = false;

                if (ofd.ShowDialog(this) != DialogResult.OK) return;

                try
                {
                    var raw = File.ReadAllText(ofd.FileName, Encoding.UTF8);
                    _txtLicense.Text = raw ?? "";
                }
                catch (Exception ex)
                {
                    MessageBox.Show("No se pudo leer el archivo.\n\n" + ex.Message,
                        "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void OnInstall(object sender, EventArgs e)
        {
            string err;
            if (!LicenseService.TryInstallFromRaw(_txtLicense.Text, out err))
            {
                MessageBox.Show(err ?? "No se pudo instalar la licencia.",
                    "Licencia inválida", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Re-check para mostrar info
            var check = LicenseService.CheckCurrentLicense();
            if (check.IsValid)
            {
                MessageBox.Show("Licencia instalada correctamente.\n\nDías restantes: " + check.DaysLeft,
                    "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);

                DialogResult = DialogResult.OK;
                Close();
                return;
            }

            MessageBox.Show(check.Reason ?? "Licencia inválida.",
                "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
