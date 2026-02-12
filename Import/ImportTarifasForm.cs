using System;
using System.IO;
using System.Windows.Forms;
using LEGYAS.Data;
using LEGYAS.Importacion;

namespace LEGYAS.Importacion
{
    public sealed class ImportTarifasForm : Form
    {
        private TextBox txtPath;
        private Button btnBrowse;
        private Button btnImport;
        private TextBox txtLog;

        public ImportTarifasForm()
        {
            Text = "Importación - Tarifas / Baremos (ZIP/DAT/CSV)";
            Width = 900;
            Height = 600;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
        }

        private void BuildUi()
        {
            var top = new Panel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(10, 10, 10, 6) };
            var mid = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };

            Controls.Add(mid);
            Controls.Add(top);

            txtPath = new TextBox { Dock = DockStyle.Fill };
            btnBrowse = new Button { Text = "...", Width = 44, Dock = DockStyle.Right };
            btnImport = new Button { Text = "Importar", Width = 120, Dock = DockStyle.Right };

            top.Controls.Add(btnImport);
            top.Controls.Add(btnBrowse);
            top.Controls.Add(txtPath);

            txtLog = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical };
            mid.Controls.Add(txtLog);

            btnBrowse.Click += (s, e) =>
            {
                using (var ofd = new OpenFileDialog())
                {
                    ofd.Filter = "Tarifas (*.zip;*.dat;*.csv;*.txt)|*.zip;*.dat;*.csv;*.txt|Todos (*.*)|*.*";
                    if (ofd.ShowDialog(this) == DialogResult.OK)
                        txtPath.Text = ofd.FileName;
                }
            };

            btnImport.Click += (s, e) => DoImport();
        }

        private void DoImport()
        {
            var path = (txtPath.Text ?? "").Trim();
            if (path.Length == 0 || !File.Exists(path))
            {
                MessageBox.Show("Selecciona un fichero válido.", "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var dbPath = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(dbPath)) return;

            try
            {
                using (var db = new AccessDb(dbPath))
                {
                    Recambios.RecambiosBootstrap.Ensure(db);

                    var svc = new ImportTarifasService(db);
                    var r = svc.ImportFromZipOrFile(path);

                    txtLog.AppendText($"Files: {r.Files}\r\n");
                    txtLog.AppendText($"Imported: {r.Imported}\r\n");
                    txtLog.AppendText($"Rejected: {r.Rejected}\r\n");
                    foreach (var err in r.Errors)
                        txtLog.AppendText("ERR: " + err + "\r\n");
                }

                MessageBox.Show("Importación terminada.", "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error importando:\n\n" + ex, "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}