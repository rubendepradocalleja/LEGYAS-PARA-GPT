// Archivo: Tools/DbExplorerForm.cs
// UPDATE: al cargar una BD, guardamos ruta+connectionString en DbSession para que otros módulos (Taller) la usen.
// Reemplaza tu Tools/DbExplorerForm.cs por ESTE.

using System;
using System.IO;
using System.Windows.Forms;

namespace LEGYAS.Tools
{
    public partial class DbExplorerForm : LEGYAS.Core.LegyasModuleForm
    {
        private LEGYAS.Data.AccessDb _db;
        private LEGYAS.Data.DbSchemaReader _schema;

        public DbExplorerForm()
        {
            InitializeComponent();
        }

        protected override void OnEmpresaChanged()
        {
            lblEmpresa.Text = $"Empresa: {EmpresaCodigo} - {EmpresaNombre} (ID={EmpresaId})";
        }

        public override void Refrescar()
        {
            // no-op
        }

        private void btnSeleccionar_Click(object sender, EventArgs e)
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Filter = "Access DB (*.mdb;*.accdb)|*.mdb;*.accdb|Todos (*.*)|*.*";
                dlg.Title = "Selecciona la base de datos del VBSIR (MDB/ACCDB)";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                txtRuta.Text = dlg.FileName;
                LoadDb(dlg.FileName);
            }
        }

        private void LoadDb(string path)
        {
            if (!File.Exists(path))
            {
                MessageBox.Show("No existe el fichero.", "DbExplorer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                var cs = LEGYAS.Data.AccessConnectionFactory.BuildForFile(path);

                // Guardamos sesión global (SALTO GIGANTE: los módulos ya pueden usar la BD sin volver a seleccionar)
                LEGYAS.Data.DbSession.Set(path, cs);

                _db?.Dispose();
                _db = new LEGYAS.Data.AccessDb(cs);
                _schema = new LEGYAS.Data.DbSchemaReader(_db);

                var tables = _schema.GetTables();
                lstTablas.Items.Clear();
                foreach (var t in tables) lstTablas.Items.Add(t);

                lblEstado.Text = $"Cargado: {tables.Count} tablas/vistas";
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error cargando BD", MessageBoxButtons.OK, MessageBoxIcon.Error);
                lblEstado.Text = "Error";
            }
        }

        private void lstTablas_SelectedIndexChanged(object sender, EventArgs e)
        {
            var sel = lstTablas.SelectedItem as LEGYAS.Data.TableInfo;
            if (sel == null || _schema == null) return;

            try
            {
                var cols = _schema.GetColumns(sel.Name);
                lstColumnas.Items.Clear();
                foreach (var c in cols) lstColumnas.Items.Add(c);

                var dt = _schema.Preview(sel.Name, top: 50);
                gridPreview.DataSource = dt;

                lblEstado.Text = $"{sel.Type}: {sel.Name} | {cols.Count} columnas | {dt.Rows.Count} filas (TOP 50)";
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error leyendo tabla", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnBuscarTabla_Click(object sender, EventArgs e)
        {
            var q = (txtBuscarTabla.Text ?? "").Trim().ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(q)) return;

            for (int i = 0; i < lstTablas.Items.Count; i++)
            {
                var t = lstTablas.Items[i]?.ToString()?.ToLowerInvariant() ?? "";
                if (t.Contains(q))
                {
                    lstTablas.SelectedIndex = i;
                    lstTablas.TopIndex = i;
                    return;
                }
            }

            MessageBox.Show("No encontrado.", "Buscar", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
