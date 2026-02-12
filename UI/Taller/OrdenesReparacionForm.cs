// REEMPLAZAR ENTERO
using System;
using System.Data;
using System.Linq;
using System.Windows.Forms;
using LEGYAS.Data;
using LEGYAS.Security;
using LEGYAS.Taller;
using LEGYAS.Tools;

namespace LEGYAS.UI.Vbsir
{
    public partial class OrdenesReparacionForm : Form
    {
        private SimpleTableEditor _editor;
        private DataTable _table;
        private string _tableName;

        public OrdenesReparacionForm()
        {
            InitializeComponent();

            Text = "Órdenes de Reparación (lista tabla)";
            TallerBootstrap.Ensure();

            _tableName = ResolveTable();
            _editor = new SimpleTableEditor(_tableName);

            cmbTop.SelectedIndex = 1; // 200
            UiPermissionApplier.Apply(this);
        }

        private static AccessDb OpenDbSmart() => DbSession.IsReady ? DbSession.OpenDb() : AccessDb.OpenMain();

        private string ResolveTable()
        {
            try
            {
                using (var db = OpenDbSmart())
                {
                    if (AccessSchema.TableExists(db, "TL_Ordenes")) return "TL_Ordenes";
                    if (AccessSchema.TableExists(db, "T_Ordenes")) return "T_Ordenes";
                }
            }
            catch { }
            return "TL_Ordenes";
        }

        private bool TableHasEmpresaId()
        {
            try
            {
                using (var db = OpenDbSmart())
                {
                    var cols = new DbSchemaReader(db).GetColumns(_tableName);
                    return cols.Any(c => string.Equals(c.Name, "EmpresaId", StringComparison.OrdinalIgnoreCase));
                }
            }
            catch { return false; }
        }

        private string BuildWhere(string userWhere)
        {
            userWhere = (userWhere ?? "").Trim();
            var emp = AppState.EmpresaId;

            if (TableHasEmpresaId() && emp > 0)
            {
                if (string.IsNullOrWhiteSpace(userWhere))
                    return "EmpresaId=" + emp;
                return "(EmpresaId=" + emp + ") AND (" + userWhere + ")";
            }

            return string.IsNullOrWhiteSpace(userWhere) ? null : userWhere;
        }

        private void btnCargar_Click(object sender, EventArgs e)
        {
            try
            {
                int top = int.Parse((string)cmbTop.SelectedItem);
                string where = BuildWhere(txtWhere.Text);

                _table = _editor.Load(top, string.IsNullOrWhiteSpace(where) ? null : where);
                grid.DataSource = _table;

                btnGuardar.Enabled = true;
                btnExportCsv.Enabled = true;
                lblStatus.Text = "Cargadas " + _table.Rows.Count + " filas (" + _tableName + ").";
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Error cargando", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnGuardar_Click(object sender, EventArgs e)
        {
            try
            {
                if (_table == null) return;
                grid.EndEdit();

                foreach (DataRow r in _table.Rows)
                {
                    if (r.RowState == DataRowState.Deleted) continue;

                    // TL_Ordenes usa FechaApertura/FechaCierre, pero algunas BDs legacy tienen FechaEntrada/FechaSalida.
                    if (_table.Columns.Contains("Estado"))
                    {
                        if (r["Estado"] == DBNull.Value || string.IsNullOrWhiteSpace(Convert.ToString(r["Estado"])))
                            r["Estado"] = "ABIERTA";
                    }

                    if (_table.Columns.Contains("FechaApertura"))
                    {
                        if (r["FechaApertura"] == DBNull.Value)
                            r["FechaApertura"] = DateTime.Now;
                    }
                    else if (_table.Columns.Contains("FechaEntrada"))
                    {
                        if (r["FechaEntrada"] == DBNull.Value)
                            r["FechaEntrada"] = DateTime.Now;
                    }
                }

                var changes = _table.GetChanges();
                if (changes == null)
                {
                    MessageBox.Show(this, "No hay cambios para guardar.", "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                int affected = _editor.Save(_table);
                _table.AcceptChanges();
                lblStatus.Text = "Guardado OK. Filas afectadas: " + affected;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Error guardando", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void txtBuscar_TextChanged(object sender, EventArgs e)
        {
            try
            {
                if (_table == null) return;

                string q = (txtBuscar.Text ?? "").Trim().Replace("'", "''");
                if (string.IsNullOrWhiteSpace(q))
                {
                    _table.DefaultView.RowFilter = "";
                    return;
                }

                // TL_Ordenes
                if (_table.Columns.Contains("ClienteNombre") && _table.Columns.Contains("VehiculoMatricula"))
                {
                    _table.DefaultView.RowFilter =
                        "[ClienteNombre] LIKE '%" + q + "%' OR [VehiculoMatricula] LIKE '%" + q + "%' OR [VehiculoModelo] LIKE '%" + q + "%' OR [Estado] LIKE '%" + q + "%'";
                }
                else
                {
                    _table.DefaultView.RowFilter = "";
                }
            }
            catch { }
        }

        private void btnExportCsv_Click(object sender, EventArgs e)
        {
            if (_table == null) return;

            using (var sfd = new SaveFileDialog())
            {
                sfd.Filter = "CSV (*.csv)|*.csv";
                sfd.FileName = "ordenes_reparacion.csv";
                if (sfd.ShowDialog(this) != DialogResult.OK) return;

                try
                {
                    LEGYAS.Tools.Export.CsvExporter.Export(_table, sfd.FileName);
                    MessageBox.Show(this, "Exportado: " + sfd.FileName, "LEGYAS");
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, "Error exportando", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}
