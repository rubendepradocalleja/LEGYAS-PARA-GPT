using System;
using System.IO;
using System.Windows.Forms;

namespace LEGYAS.Legacy
{
    /// <summary>
    /// Importa fuentes VB6 (.frm) y genera:
    /// - suggestions.csv (menú legacy + cobertura)
    /// - pendientes_legacy.csv (tablero de migración)
    ///
    /// UI hecha a mano (sin designer) y con layout robusto para DPI.
    /// </summary>
    public sealed partial class LegacyImportVb6SourcesForm : Form
    {
        private TextBox _txtFolder;
        private Button _btnBrowse;
        private Button _btnGenerate;
        private CheckBox _chkAutoMatch;
        private NumericUpDown _numMinScore;
        private TextBox _txtLog;

        public LegacyImportVb6SourcesForm()
        {
            Text = "Legacy: Importar VB6 y generar CSV";
            StartPosition = FormStartPosition.CenterParent;
            Width = 980;
            Height = 620;

            BuildUi();
        }

        private void BuildUi()
        {
            // Root layout
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2
            };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            // Header panel
            var header = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                ColumnCount = 4,
                RowCount = 3,
                Padding = new Padding(10),
                AutoSize = true
            };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));      // label
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f)); // textbox
            header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));      // browse
            header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));      // generate

            // Row 0: Folder
            var lblFolder = new Label
            {
                Text = "Carpeta VB6:",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 6, 8, 6)
            };

            _txtFolder = new TextBox
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 3, 8, 3)
            };

            _btnBrowse = new Button
            {
                Text = "Examinar…",
                AutoSize = true,
                Margin = new Padding(0, 2, 8, 2)
            };
            _btnBrowse.Click += (s, e) => Browse();

            _btnGenerate = new Button
            {
                Text = "Generar CSV",
                AutoSize = true,
                Margin = new Padding(0, 2, 0, 2)
            };
            _btnGenerate.Click += (s, e) => Generate();

            header.Controls.Add(lblFolder, 0, 0);
            header.Controls.Add(_txtFolder, 1, 0);
            header.Controls.Add(_btnBrowse, 2, 0);
            header.Controls.Add(_btnGenerate, 3, 0);

            // Row 1: Auto-match + min score
            _chkAutoMatch = new CheckBox
            {
                Text = "Autocompletar suggestions.csv con equivalencias a Forms C# existentes (auto-match)",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 6, 8, 6)
            };

            var pnlScore = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                AutoSize = true,
                WrapContents = false,
                Margin = new Padding(0, 3, 0, 3)
            };

            var lblMin = new Label
            {
                Text = "Score mínimo:",
                AutoSize = true,
                Margin = new Padding(0, 8, 6, 0)
            };

            _numMinScore = new NumericUpDown
            {
                Minimum = 0,
                Maximum = 100,
                Value = 60,
                Width = 60,
                Margin = new Padding(0, 4, 0, 0)
            };

            pnlScore.Controls.Add(lblMin);
            pnlScore.Controls.Add(_numMinScore);

            // En la fila 1 usamos col 1..3 para que ocupe ancho
            header.Controls.Add(_chkAutoMatch, 1, 1);
            header.SetColumnSpan(_chkAutoMatch, 3);
            header.Controls.Add(pnlScore, 1, 2);
            header.SetColumnSpan(pnlScore, 3);

            // Log
            _txtLog = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Both,
                Font = new System.Drawing.Font("Consolas", 9f)
            };

            root.Controls.Add(header, 0, 0);
            root.Controls.Add(_txtLog, 0, 1);

            Controls.Add(root);
        }

        private void Browse()
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Selecciona la carpeta raíz con fuentes VB6 (debe contener .frm).";
                dlg.ShowNewFolderButton = false;

                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _txtFolder.Text = dlg.SelectedPath;
                    Log("Carpeta seleccionada: " + dlg.SelectedPath);
                }
            }
        }

        private void Generate()
        {
            var dir = (_txtFolder.Text ?? "").Trim();

            if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir))
            {
                MessageBox.Show(this, "Selecciona una carpeta válida.", "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                var outDir = AppDomain.CurrentDomain.BaseDirectory;

                Log("Escaneando .frm en: " + dir);
                Log("Salida CSV en: " + outDir);

                var res = Vb6SourceScanner.GenerateAll(dir, outDir);

                Log("OK. Formularios detectados: " + res.formsCount);
                Log("suggestions.csv: " + res.suggestionsCsv);
                Log("pendientes_legacy.csv: " + res.pendientesCsv);

                if (_chkAutoMatch.Checked)
                {
                    int min = (int)_numMinScore.Value;

                    Log("Auto-match activado. Indexando Forms C#…");
                    var mr = LegacyAutoMatcher.AutoFillSuggestions(outDir, force: false, minScoreToWrite: min);

                    Log("Auto-match OK. Total filas: " + mr.TotalRows + " | Actualizadas: " + mr.UpdatedRows + " | Omitidas: " + mr.SkippedRows);
                    Log("suggestions.csv actualizado: " + mr.OutputCsvPath);
                }

                MessageBox.Show(this,
                    "CSV generados correctamente.\n\n" +
                    "Formularios: " + res.formsCount + "\n" +
                    "Archivos generados junto al EXE:\n" +
                    " - suggestions.csv\n" +
                    " - pendientes_legacy.csv\n\n" +
                    "Reinicia LEGYAS para que el menú Legacy y los paneles los lean.",
                    "LEGYAS",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                Log("ERROR: " + ex);
                MessageBox.Show(this, "Error generando CSV:\n" + ex.Message, "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Log(string msg)
        {
            _txtLog.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + msg + Environment.NewLine);
        }
    }
}
