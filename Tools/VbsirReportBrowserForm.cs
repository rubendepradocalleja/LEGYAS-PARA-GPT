// Tools/VbsirReportBrowserForm.cs  (REEMPLAZAR ENTERO)
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace LEGYAS.Tools
{
    public sealed class VbsirReportBrowserForm : Form
    {
        private TextBox _txtFolder;
        private TextBox _txtFilter;
        private ListBox _lst;
        private Button _btnBrowse;
        private Button _btnReload;
        private Button _btnOpen;

        private string[] _all = Array.Empty<string>();

        public VbsirReportBrowserForm()
        {
            Text = "Centro de informes VBSIR (.rpt)";
            StartPosition = FormStartPosition.CenterParent;
            Width = 900;
            Height = 600;

            BuildUi();

            _btnBrowse.Click += (s, e) => BrowseFolder();
            _btnReload.Click += (s, e) => Reload();
            _txtFilter.TextChanged += (s, e) => ApplyFilter();
            _btnOpen.Click += (s, e) => OpenSelected();
            _lst.DoubleClick += (s, e) => OpenSelected();

            _txtFolder.Text = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "VBSIR_RPT"));
            Reload();
        }

        private void BuildUi()
        {
            var top = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 78,
                ColumnCount = 6,
                RowCount = 2,
                Padding = new Padding(10)
            };
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));

            top.Controls.Add(new Label { Text = "Carpeta:", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
            _txtFolder = new TextBox { Dock = DockStyle.Fill };
            top.Controls.Add(_txtFolder, 1, 0);

            _btnBrowse = new Button { Text = "Buscar", Dock = DockStyle.Fill };
            top.Controls.Add(_btnBrowse, 2, 0);

            _btnReload = new Button { Text = "Recargar", Dock = DockStyle.Fill };
            top.Controls.Add(_btnReload, 3, 0);

            _btnOpen = new Button { Text = "Abrir", Dock = DockStyle.Fill };
            top.Controls.Add(_btnOpen, 5, 0);
            top.SetRowSpan(_btnOpen, 2);

            top.Controls.Add(new Label { Text = "Filtro:", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 1);
            _txtFilter = new TextBox { Dock = DockStyle.Fill };
            top.Controls.Add(_txtFilter, 1, 1);

            _lst = new ListBox { Dock = DockStyle.Fill };

            Controls.Add(_lst);
            Controls.Add(top);
        }

        private void Reload()
        {
            _all = Array.Empty<string>();
            _lst.Items.Clear();

            var folder = (_txtFolder.Text ?? "").Trim();
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
            {
                _lst.Items.Add("(Carpeta no válida. Crea VBSIR_RPT junto a la app o selecciona la carpeta real.)");
                return;
            }

            try
            {
                _all = Directory
                    .EnumerateFiles(folder, "*.rpt", SearchOption.AllDirectories)
                    .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                    .ToArray();

                ApplyFilter();
            }
            catch (Exception ex)
            {
                _lst.Items.Clear();
                _lst.Items.Add("Error leyendo la carpeta: " + ex.Message);
            }
        }

        private void ApplyFilter()
        {
            _lst.Items.Clear();

            if (_all.Length == 0)
            {
                _lst.Items.Add("(No hay .rpt en la carpeta seleccionada)");
                return;
            }

            var f = (_txtFilter.Text ?? "").Trim();
            var list = string.IsNullOrWhiteSpace(f)
                ? _all
                : _all.Where(x => x.IndexOf(f, StringComparison.OrdinalIgnoreCase) >= 0).ToArray();

            foreach (var p in list) _lst.Items.Add(p);
        }

        private void BrowseFolder()
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Selecciona la carpeta que contiene los .RPT de VBSIR";
                dlg.SelectedPath = Directory.Exists(_txtFolder.Text) ? _txtFolder.Text : AppDomain.CurrentDomain.BaseDirectory;
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                _txtFolder.Text = dlg.SelectedPath;
                Reload();
            }
        }

        private void OpenSelected()
        {
            var p = _lst.SelectedItem as string;
            if (string.IsNullOrWhiteSpace(p) || !File.Exists(p)) return;

            try
            {
                Process.Start(new ProcessStartInfo { FileName = p, UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo abrir el informe.\r\n\r\n" + ex.Message,
                    "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
