using System;
using System.IO;
using System.Windows.Forms;

namespace LEGYAS
{
    /// <summary>
    /// Asistente de primera ejecución (cliente-friendly).
    /// Devuelve SelectedDatabasePath al pulsar Aceptar.
    /// </summary>
    public sealed partial class SetupMainDatabaseForm : Form
    {
        private TextBox _txtPath;
        private Button _btnBrowseExisting;
        private Button _btnCreateNew;
        private Button _btnOk;
        private Button _btnCancel;
        private Label _lbl;

        public string SelectedDatabasePath { get; private set; } = "";

        public SetupMainDatabaseForm()
        {
            Text = "Configuración inicial: base de datos principal";
            Width = 780;
            Height = 230;
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            BuildUi();
        }

        private void BuildUi()
        {
            _lbl = new Label
            {
                Left = 12,
                Top = 12,
                Width = 740,
                Height = 42,
                Text = "No hay base de datos principal configurada.\n" +
                       "Selecciona una BD existente o crea una nueva (recomendado)."
            };

            _txtPath = new TextBox
            {
                Left = 12,
                Top = 60,
                Width = 625,
                Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right
            };

            _btnBrowseExisting = new Button
            {
                Text = "Elegir existente…",
                Left = 645,
                Top = 58,
                Width = 120,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            _btnBrowseExisting.Click += (s, e) => BrowseExisting();

            _btnCreateNew = new Button
            {
                Text = "Crear nueva…",
                Left = 12,
                Top = 92,
                Width = 140
            };
            _btnCreateNew.Click += (s, e) => CreateNew();

            _btnOk = new Button
            {
                Text = "Aceptar",
                Left = 570,
                Top = 140,
                Width = 90,
                DialogResult = DialogResult.OK,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right
            };
            _btnOk.Click += (s, e) => OnOk();

            _btnCancel = new Button
            {
                Text = "Cancelar",
                Left = 675,
                Top = 140,
                Width = 90,
                DialogResult = DialogResult.Cancel,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right
            };

            Controls.Add(_lbl);
            Controls.Add(_txtPath);
            Controls.Add(_btnBrowseExisting);
            Controls.Add(_btnCreateNew);
            Controls.Add(_btnOk);
            Controls.Add(_btnCancel);

            AcceptButton = _btnOk;
            CancelButton = _btnCancel;
        }

        private void BrowseExisting()
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = "Selecciona la base de datos principal";
                dlg.Filter = "Access (*.accdb;*.mdb)|*.accdb;*.mdb|Todos (*.*)|*.*";
                dlg.CheckFileExists = true;

                if (dlg.ShowDialog(this) == DialogResult.OK)
                    _txtPath.Text = dlg.FileName;
            }
        }

        private void CreateNew()
        {
            string targetDir = DatabaseBootstrapper.DefaultDataDir;
            string target = Path.Combine(targetDir, DatabaseBootstrapper.DefaultDbFileName);

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string template1 = Path.Combine(baseDir, "Datos", "Template.accdb");
            string template2 = Path.Combine(baseDir, "Template.accdb");

            string template = File.Exists(template1) ? template1 : (File.Exists(template2) ? template2 : null);

            if (template == null)
            {
                MessageBox.Show(this,
                    "No se ha encontrado ninguna plantilla (Template.accdb).\n\n" +
                    "Coloca 'Template.accdb' en la carpeta del EXE o en 'Datos\\Template.accdb'.\n" +
                    "O elige una BD existente.\n",
                    "LEGYAS",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            try
            {
                DatabaseBootstrapper.CreateFromTemplate(template, target);
                _txtPath.Text = target;

                MessageBox.Show(this, "Base de datos creada en:\n" + target, "LEGYAS",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "No se pudo crear la BD:\n" + ex.Message, "LEGYAS",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnOk()
        {
            var p = (_txtPath.Text ?? "").Trim();
            if (string.IsNullOrWhiteSpace(p) || !File.Exists(p))
            {
                MessageBox.Show(this, "Selecciona o crea una BD válida.", "LEGYAS",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                DialogResult = DialogResult.None;
                return;
            }

            SelectedDatabasePath = p;
        }
    }
}
