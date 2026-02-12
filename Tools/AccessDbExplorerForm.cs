using Org.BouncyCastle.Asn1.Cmp;
using System;
using System.Data;
using System.IO;
using System.Windows.Forms;

namespace LEGYAS.Tools
{
    /// <summary>
    /// Explorador visual de MDB/ACCDB (VBSIR legacy).
    /// - Selecciona archivo
    /// - Lista tablas
    /// - Previsualiza (TOP N)
    /// - Cuenta filas
    /// - Exporta tabla a CSV
    /// </summary>
    public partial class AccessDbExplorerForm : Form
    {
        private string _dbPath;

        public AccessDbExplorerForm()
        {
            InitializeComponent();
            Text = "VBSIR / LEGYAS - Explorador Access (MDB/ACCDB)";
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (DesignMode) return;

            lblStatus.Text = "Selecciona un MDB/ACCDB para empezar.";
            cmbPreviewRows.SelectedIndex = 2; // 200
        }

        private void btnBrowse_Click(object sender, EventArgs e)
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Title = "Seleccionar base de datos Access (legacy VBSIR)";
                ofd.Filter = "Access (*.mdb;*.accdb)|*.mdb;*.accdb|Todos (*.*)|*.*";
                ofd.CheckFileExists = true;

                if (ofd.ShowDialog(this) != DialogResult.OK)
                    return;

                LoadDatabase(ofd.FileName);
            }
        }

        private void LoadDatabase(string path)
        {
            try
            {
                _dbPath = path;
                txtPath.Text = path;

                lstTables.Items.Clear();
                grid.DataSource = null;

                var tables = AccessDbReader.GetUserTables(path);
                foreach (var t in tables) lstTables.Items.Add(t);

                lblStatus.Text = "Tablas: " + tables.Count + "   |   " + Path.GetFileName(path);
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo abrir la BD:\r\n" + ex.Message, "Explorador Access",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void lstTables_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (lstTables.SelectedItem == null) return;
            string table = Convert.ToString(lstTables.SelectedItem) ?? "";
            if (table.Length == 0) return;

            PreviewTable(table);
        }

        private int GetPreviewRows()
        {
            int n;
            if (int.TryParse(Convert.ToString(cmbPreviewRows.SelectedItem), out n)) return n;
            return 200;
        }

        private void PreviewTable(string tableName)
        {
            if (string.IsNullOrWhiteSpace(_dbPath)) return;

            try
            {
                int n = GetPreviewRows();
                DataTable dt = AccessDbReader.LoadTable(_dbPath, tableName, n);
                grid.DataSource = dt;

                lblTable.Text = "Tabla: " + tableName;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error cargando tabla:\r\n" + ex.Message, "Explorador Access",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCount_Click(object sender, EventArgs e)
        {
            if (lstTables.SelectedItem == null) return;
            if (string.IsNullOrWhiteSpace(_dbPath)) return;

            string table = Convert.ToString(lstTables.SelectedItem) ?? "";
            if (table.Length == 0) return;

            try
            {
                int rows = AccessDbReader.CountRows(_dbPath, table);
                lblStatus.Text = "Filas en [" + table + "]: " + rows;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error contando filas:\r\n" + ex.Message, "Explorador Access",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnExportCsv_Click(object sender, EventArgs e)
        {
            if (lstTables.SelectedItem == null) return;
            if (string.IsNullOrWhiteSpace(_dbPath)) return;

            string table = Convert.ToString(lstTables.SelectedItem) ?? "";
            if (table.Length == 0) return;

            using (var sfd = new SaveFileDialog())
            {
                sfd.Title = "Exportar tabla a CSV";
                sfd.Filter = "CSV (*.csv)|*.csv|Todos (*.*)|*.*";
                sfd.FileName = table + ".csv";

                if (sfd.ShowDialog(this) != DialogResult.OK)
                    return;

                try
                {
                    string delim = txtDelimiter.Text;
                    if (string.IsNullOrWhiteSpace(delim)) delim = ";";

                    AccessDbReader.ExportTableToCsv(_dbPath, table, sfd.FileName, delim);
                    lblStatus.Text = "Exportado OK: " + sfd.FileName;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error exportando:\r\n" + ex.Message, "Explorador Access",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void btnOpenFolder_Click(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(_dbPath) || !File.Exists(_dbPath)) return;
                string dir = Path.GetDirectoryName(_dbPath) ?? "";
                if (dir.Length == 0) return;

                System.Diagnostics.Process.Start(dir);
            }
            catch
            {
                // ignorar
            }
        }
    }
}
