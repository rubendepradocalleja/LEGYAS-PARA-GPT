// Tools/TableLauncherForm.cs
using System;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using LEGYAS.Data;

namespace LEGYAS.Tools
{
    public partial class TableLauncherForm : LEGYAS.Core.LegyasModuleForm
    {
        // ====== HANDLERS que exige el Designer ======

        private void txtFiltro_TextChanged(object sender, EventArgs e)
        {
            // Filtrado en vivo (si molesta lo cambiamos a Enter)
            LoadTables();
        }

        private void btnPreview_Click(object sender, EventArgs e)
        {
            PreviewSelected();
        }

        private void btnOpen_Click(object sender, EventArgs e)
        {
            OpenSelected();
        }

        // ====== OPEN Selected (abre editor CRUD real) ======

        private void OpenSelected()
        {
            var list = Find<System.Windows.Forms.ListBox>("lstTables") ?? Find<System.Windows.Forms.ListBox>("lst");
            if (list == null || list.SelectedItem == null) return;

            var tableName = ExtractTableName(list.SelectedItem);
            var title = $"Tabla - {tableName}";

            // Editor genérico de tabla (ya lo tienes en el proyecto)
            var frm = new LEGYAS.UI.GenericTableModuleForm(tableName, title);
            frm.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            frm.Show(this);
        }

        private DataTable _preview;

        public TableLauncherForm()
        {
            InitializeComponent();
            Load += TableLauncherForm_Load;
        }

        private void TableLauncherForm_Load(object sender, EventArgs e)
        {
            UpdateHeader();
            LoadTables();
        }

        protected override void OnEmpresaChanged()
        {
            base.OnEmpresaChanged();
            UpdateHeader();
        }

        // --- handlers que el Designer suele enganchar ---
        private void btnReloadTables_Click(object sender, EventArgs e) => LoadTables();
        private void btnLoad_Click(object sender, EventArgs e) => PreviewSelected();
        private void btnExportCsv_Click(object sender, EventArgs e) => ExportPreviewCsv();

        private void lstTables_DoubleClick(object sender, EventArgs e) => PreviewSelected();

        private void txtFilter_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                LoadTables();
            }
        }

        // --- core ---
        private void UpdateHeader()
        {
            var lblEmpresa = Find<Label>("lblEmpresa");
            var lblEstado = Find<Label>("lblEstado");
            var lblDbFile = Find<Label>("lblDbFile");

            if (lblEmpresa != null)
                lblEmpresa.Text = $"Empresa: {EmpresaCodigo} - {EmpresaNombre} (ID={EmpresaId})";

            if (lblDbFile != null)
                lblDbFile.Text = DbSession.CurrentFilePath ?? "";

            if (lblEstado != null)
                lblEstado.Text = DbSession.IsReady ? "BD lista" : "BD no seleccionada";
        }

        private void LoadTables()
        {
            var list = Find<ListBox>("lstTables") ?? Find<ListBox>("lst");
            var txt = Find<TextBox>("txtFilter") ?? Find<TextBox>("txtFiltro");
            var lblEstado = Find<Label>("lblEstado");

            if (list == null) return;

            list.Items.Clear();
            _preview = null;
            SetGrid(null);

            if (!DbSession.IsReady)
            {
                if (lblEstado != null) lblEstado.Text = "BD no seleccionada (DbSession).";
                return;
            }

            try
            {
                using (var db = DbSession.OpenDb())
                {
                    var filter = (txt?.Text ?? "").Trim();

                    // Usamos la firma compatible (GetTables(db, filter))
                    var tables = DbSchemaReader.GetTables(db, filter);

                    foreach (var t in tables)
                        list.Items.Add(t);

                    if (lblEstado != null) lblEstado.Text = $"Tablas/Vistas: {list.Items.Count}";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "Table Launcher", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void PreviewSelected()
        {
            var list = Find<ListBox>("lstTables") ?? Find<ListBox>("lst");
            if (list == null || list.SelectedItem == null) return;

            var top = GetTopValue();
            var tableName = ExtractTableName(list.SelectedItem);

            try
            {
                using (var db = DbSession.OpenDb())
                {
                    // Firma compatible: Preview(db, table, top)
                    _preview = DbSchemaReader.Preview(db, tableName, top);
                    SetGrid(_preview);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "Preview", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportPreviewCsv()
        {
            if (_preview == null || _preview.Columns.Count == 0)
            {
                MessageBox.Show("No hay preview cargado.", "Export CSV", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var sfd = new SaveFileDialog())
            {
                sfd.Filter = "CSV (*.csv)|*.csv";
                sfd.FileName = "preview.csv";
                if (sfd.ShowDialog(this) != DialogResult.OK) return;

                var sb = new StringBuilder();

                // header
                sb.AppendLine(string.Join(";", _preview.Columns.Cast<DataColumn>().Select(c => Csv(c.ColumnName))));

                // rows
                foreach (DataRow r in _preview.Rows)
                {
                    sb.AppendLine(string.Join(";", _preview.Columns.Cast<DataColumn>().Select(c => Csv(r[c]))));
                }

                File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
                MessageBox.Show("Exportado.", "CSV", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void SetGrid(DataTable dt)
        {
            var grid = Find<DataGridView>("gridPreview") ?? Find<DataGridView>("grid");
            if (grid != null) grid.DataSource = dt;
        }

        private int GetTopValue()
        {
            var num = Find<NumericUpDown>("numTop");
            if (num != null) return (int)num.Value;
            return 50;
        }

        private static string ExtractTableName(object selected)
        {
            if (selected is LEGYAS.Data.TableInfo ti) return ti.Name;
            return (selected?.ToString() ?? "").Replace("TABLE:", "").Replace("VIEW:", "").Trim();
        }

        private static string Csv(object v)
        {
            var s = v == null || v == DBNull.Value ? "" : Convert.ToString(v);
            s = s ?? "";
            // si lleva separadores o comillas
            if (s.Contains(";") || s.Contains("\"") || s.Contains("\n") || s.Contains("\r"))
                s = "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }

        private T Find<T>(string name) where T : class
        {
            var c = Controls.Find(name, true).FirstOrDefault();
            return c as T;
        }
    }
}
