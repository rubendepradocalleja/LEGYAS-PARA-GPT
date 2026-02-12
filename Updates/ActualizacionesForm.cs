using System;
using System.Data;
using System.IO;
using System.Windows.Forms;

namespace LEGYAS.Updates
{
    /// <summary>
    /// Centro de Actualizaciones: registra paquetes mensuales (Baremo/ Tarifa).
    /// En esta fase: copia + manifiesto + log en BD. (Importación masiva vendrá después).
    /// </summary>
    public sealed partial class ActualizacionesForm : Form
    {
        private TextBox _txtFile;
        private Button _btnBrowse;
        private Button _btnAnalyze;
        private Button _btnRegister;
        private TextBox _txtInfo;
        private DataGridView _grid;
        private OpenFileDialog _ofd;

        private UpdatePackageInfo _current;

        public ActualizacionesForm()
        {
            Text = "Actualizaciones";
            Width = 980;
            Height = 650;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            RefreshGrid();
        }

        private void BuildUi()
        {
            var top = new Panel { Dock = DockStyle.Top, Height = 78, Padding = new Padding(10) };
            var mid = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 190 };

            _txtFile = new TextBox { Dock = DockStyle.Top, Height = 26 };
            _btnBrowse = new Button { Text = "Seleccionar...", Width = 120, Height = 28 };
            _btnAnalyze = new Button { Text = "Analizar", Width = 120, Height = 28, Left = 130 };
            _btnRegister = new Button { Text = "Registrar", Width = 120, Height = 28, Left = 260, Enabled = false };

            var btnRow = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 34, FlowDirection = FlowDirection.LeftToRight };
            btnRow.Controls.Add(_btnBrowse);
            btnRow.Controls.Add(_btnAnalyze);
            btnRow.Controls.Add(_btnRegister);

            _txtInfo = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical };

            top.Controls.Add(_txtInfo);
            top.Controls.Add(btnRow);
            top.Controls.Add(_txtFile);

            _grid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
            mid.Panel1.Controls.Add(_grid);

            var help = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                Text =
"FASE 1 (YA): Registrar paquetes mensuales (copia + manifest + log).\r\n" +
"FASE 2: Importación a tablas específicas (con preview/diffs/rollback).\r\n\r\n" +
"Paquetes soportados:\r\n" +
" - Baremo ACES (.zip con BARMO/BAROPB/LIBES/OPBLIBES/MODELOS)\r\n" +
" - Tarifa PR completa (.zip con un fichero grande)\r\n" +
" - TARIFA legacy (.DAT)\r\n",
                ScrollBars = ScrollBars.Vertical
            };
            mid.Panel2.Controls.Add(help);

            Controls.Add(mid);
            Controls.Add(top);

            _ofd = new OpenFileDialog
            {
                Filter = "Paquetes (*.zip;*.dat)|*.zip;*.dat|Todos (*.*)|*.*",
                Title = "Seleccionar paquete de actualización"
            };

            _btnBrowse.Click += (s, e) =>
            {
                if (_ofd.ShowDialog(this) == DialogResult.OK)
                {
                    _txtFile.Text = _ofd.FileName;
                    _current = null;
                    _btnRegister.Enabled = false;
                    _txtInfo.Text = "";
                }
            };

            _btnAnalyze.Click += (s, e) => Analyze();
            _btnRegister.Click += (s, e) => Register();
        }

        private void Analyze()
        {
            var path = (_txtFile.Text ?? "").Trim();
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                MessageBox.Show(this, "Selecciona un fichero válido.", "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                _current = UpdateAnalyzer.Analyze(path);
                _txtInfo.Text = BuildInfo(_current);
                _btnRegister.Enabled = (_current.Type != UpdatePackageType.Unknown);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Register()
        {
            if (_current == null || _current.Type == UpdatePackageType.Unknown)
            {
                MessageBox.Show(this, "Analiza primero un paquete reconocido.", "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                var reg = UpdateRegistry.Register(_current);
                UpdatesDb.Insert(_current, reg);

                MessageBox.Show(
                    this,
                    "Registrado OK:\r\n" + reg.FolderPath,
                    "Actualizaciones",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );

                RefreshGrid();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RefreshGrid()
        {
            try
            {
                var dt = UpdatesDb.GetLast(50);
                _grid.DataSource = dt;
            }
            catch
            {
                // si la BD no está lista aún, no molestamos
            }
        }

        private string BuildInfo(UpdatePackageInfo info)
        {
            if (info == null) return "";
            return
                "Tipo: " + info.Type + "\r\n" +
                "Nombre: " + info.DisplayName + "\r\n" +
                "Tamaño: " + info.SizeBytes + " bytes\r\n" +
                "Versión detectada: " + (info.DetectedVersion ?? "") + "\r\n" +
                "Entradas: " + (info.Entries?.Count ?? 0) + "\r\n" +
                (info.Entries != null && info.Entries.Count > 0 ? (" - " + string.Join("\r\n - ", info.Entries)) : "");
        }
    }
}
