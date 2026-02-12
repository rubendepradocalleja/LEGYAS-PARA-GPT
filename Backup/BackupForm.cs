using System;
using System.IO;
using System.Windows.Forms;

namespace LEGYAS
{
    public partial class BackupForm : Form
    {
        public BackupForm()
        {
            InitializeComponent();

            btnCrearBackup.Click += (s, e) => CrearBackup();
            btnCerrar.Click += (s, e) => Close();

            btnSelSamoa.Click += (s, e) => SeleccionarMdb(txtSamoa);
            btnSelBdparam.Click += (s, e) => SeleccionarMdb(txtBdparam);
            btnSelDestino.Click += (s, e) => SeleccionarCarpeta(txtDestino);

            Load += (s, e) => CargarInfo();
            FormClosing += (s, e) => GuardarConfig();
        }

        private void CargarInfo()
        {
            // Cargamos lo último usado (si existe)
            BackupConfig.LoadPaths(out string samoa, out string bdparam, out string destino);

            txtSamoa.Text = samoa ?? "";
            txtBdparam.Text = bdparam ?? "";

            if (!string.IsNullOrWhiteSpace(destino))
                txtDestino.Text = destino;
            else
                txtDestino.Text = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Backups");
        }

        private void GuardarConfig()
        {
            try
            {
                BackupConfig.SavePaths(txtSamoa.Text, txtBdparam.Text, txtDestino.Text);
            }
            catch
            {
                // Silencioso
            }
        }

        private void SeleccionarMdb(TextBox destino)
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Title = "Seleccionar base de datos (MDB)";
                ofd.Filter = "Access MDB (*.mdb)|*.mdb|Todos los archivos (*.*)|*.*";
                ofd.CheckFileExists = true;
                ofd.Multiselect = false;

                try
                {
                    string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                    if (Directory.Exists(baseDir)) ofd.InitialDirectory = baseDir;
                }
                catch { }

                if (ofd.ShowDialog(this) == DialogResult.OK)
                    destino.Text = ofd.FileName;
            }
        }

        private void SeleccionarCarpeta(TextBox destino)
        {
            using (var fbd = new FolderBrowserDialog())
            {
                fbd.Description = "Seleccionar carpeta destino para copias de seguridad";

                try
                {
                    if (Directory.Exists(destino.Text))
                        fbd.SelectedPath = destino.Text;
                }
                catch { }

                if (fbd.ShowDialog(this) == DialogResult.OK)
                    destino.Text = fbd.SelectedPath;
            }
        }

        private void CrearBackup()
        {
            string destino = (txtDestino.Text ?? "").Trim();
            if (string.IsNullOrWhiteSpace(destino))
            {
                MessageBox.Show("Indica la carpeta destino de backups.", "Copias de seguridad",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string samoa = (txtSamoa.Text ?? "").Trim();
            string bdparam = (txtBdparam.Text ?? "").Trim();

            int ok = 0;
            txtLog.Clear();

            try
            {
                if (File.Exists(samoa))
                {
                    string p = BackupService.BackupFile(samoa, destino);
                    BackupService.PruneOldBackups(destino, "SAMOA_*.MDB", 30);
                    Log($"OK: {p}");
                    ok++;
                }
                else if (!string.IsNullOrWhiteSpace(samoa))
                {
                    Log($"SKIP: SAMOA no encontrado ({samoa})");
                }
            }
            catch (Exception ex) { Log("ERROR SAMOA: " + ex.Message); }

            try
            {
                if (File.Exists(bdparam))
                {
                    string p = BackupService.BackupFile(bdparam, destino);
                    BackupService.PruneOldBackups(destino, "BDPARAM_*.MDB", 30);
                    Log($"OK: {p}");
                    ok++;
                }
                else if (!string.IsNullOrWhiteSpace(bdparam))
                {
                    Log($"SKIP: BDPARAM no encontrado ({bdparam})");
                }
            }
            catch (Exception ex) { Log("ERROR BDPARAM: " + ex.Message); }

            // Guardamos rutas para el automático (y para próxima vez)
            GuardarConfig();

            if (ok > 0)
            {
                MessageBox.Show("Copia(s) creada(s) correctamente.", "Copias de seguridad",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show("No se ha podido crear ninguna copia. Revisa las rutas.", "Copias de seguridad",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void Log(string s)
        {
            txtLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {s}{Environment.NewLine}");
        }
    }
}
