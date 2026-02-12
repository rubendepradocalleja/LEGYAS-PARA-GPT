using System;
using System.Data;
using System.Data.OleDb;
using System.Text;
using System.Windows.Forms;
using LEGYAS;

namespace LEGYAS.Facturacion
{
    public partial class FiscalLogsForm : Form
    {
        private const string MDB = "SAMOA.MDB";
        private readonly string _moduloInicial;

        public FiscalLogsForm(string moduloInicial = null)
        {
            _moduloInicial = string.IsNullOrWhiteSpace(moduloInicial) ? null : moduloInicial.Trim().ToUpperInvariant();
            InitializeComponent();
        }

        private void FiscalLogsForm_Shown(object sender, EventArgs e)
        {
            try
            {
                FiscalSchemaService.EnsureFiscalSchemas();
            }
            catch { /* no bloquea el visor */ }

            CargarCombos();
            if (_moduloInicial != null) SelectComboValue(cmbModulo, _moduloInicial);
            Refrescar();
        }

        private void CargarCombos()
        {
            cmbModulo.Items.Clear();
            cmbModulo.Items.Add("(TODOS)");
            cmbModulo.Items.Add("SII");
            cmbModulo.Items.Add("TBAI");
            cmbModulo.Items.Add("LROE");

            cmbEstado.Items.Clear();
            cmbEstado.Items.Add("(TODOS)");
            cmbEstado.Items.Add("INFO");
            cmbEstado.Items.Add("ERROR");

            cmbModulo.SelectedIndex = 0;
            cmbEstado.SelectedIndex = 0;
        }

        private static void SelectComboValue(ComboBox cmb, string value)
        {
            if (cmb == null) return;
            if (value == null) return;

            for (int i = 0; i < cmb.Items.Count; i++)
            {
                var s = (cmb.Items[i] ?? "").ToString().Trim();
                if (string.Equals(s, value, StringComparison.OrdinalIgnoreCase))
                {
                    cmb.SelectedIndex = i;
                    return;
                }
            }
        }

        private void BtnRefrescar_Click(object sender, EventArgs e) => Refrescar();

        private void BtnVerDetalle_Click(object sender, EventArgs e)
        {
            var id = GetSelectedId();
            if (id == null)
            {
                MessageBox.Show("Selecciona un registro.", "Logs fiscales", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var sql = "SELECT MODULO, OPERACION, ESTADO, MENSAJE, PAYLOAD, RESPUESTA, CREATED_AT FROM FC_ENVIO_LOG WHERE ID=?";
            var dt = DbHelper.ExecuteQuery(MDB, sql, new OleDbParameter("@p1", id.Value));
            if (dt.Rows.Count == 0) return;

            var r = dt.Rows[0];
            var sb = new StringBuilder();
            sb.AppendLine($"MODULO: {r["MODULO"]}");
            sb.AppendLine($"OPERACION: {r["OPERACION"]}");
            sb.AppendLine($"ESTADO: {r["ESTADO"]}");
            sb.AppendLine($"FECHA: {r["CREATED_AT"]}");
            sb.AppendLine("");
            sb.AppendLine("MENSAJE:");
            sb.AppendLine((r["MENSAJE"] ?? "").ToString());
            sb.AppendLine("");
            sb.AppendLine("PAYLOAD:");
            sb.AppendLine((r["PAYLOAD"] ?? "").ToString());
            sb.AppendLine("");
            sb.AppendLine("RESPUESTA:");
            sb.AppendLine((r["RESPUESTA"] ?? "").ToString());

            MessageBox.Show(sb.ToString(), "Detalle de log", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnBorrar_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("¿Borrar logs filtrados? Esta acción no se puede deshacer.", "Logs fiscales",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

            var where = BuildWhere(out var pars);
            var sql = "DELETE FROM FC_ENVIO_LOG" + where;

            using (var cn = DbHelper.OpenConnection(MDB))
            using (var cmd = new OleDbCommand(sql, cn))
            {
                if (pars != null && pars.Length > 0) cmd.Parameters.AddRange(pars);
                cmd.ExecuteNonQuery();
            }

            Refrescar();
        }

        private void Refrescar()
        {
            try
            {
                var where = BuildWhere(out var pars);
                var sql = "SELECT TOP 500 ID, EMPRESA_ID, MODULO, OPERACION, REF_ID, ESTADO, LEFT(MENSAJE, 255) AS MENSAJE, CREATED_AT " +
                          "FROM FC_ENVIO_LOG" + where + " ORDER BY ID DESC";

                var dt = DbHelper.ExecuteQuery(MDB, sql, pars);
                dgv.DataSource = dt;
                lblCount.Text = $"{dt.Rows.Count} registros (máx 500)";
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Logs fiscales", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string BuildWhere(out OleDbParameter[] pars)
        {
            var list = new System.Collections.Generic.List<string>();
            var p = new System.Collections.Generic.List<OleDbParameter>();

            // MODULO
            var modulo = (cmbModulo.SelectedItem ?? "").ToString();
            if (!string.IsNullOrWhiteSpace(modulo) && modulo != "(TODOS)")
            {
                list.Add("MODULO=?");
                p.Add(new OleDbParameter("@p_mod", modulo));
            }

            // ESTADO
            var estado = (cmbEstado.SelectedItem ?? "").ToString();
            if (!string.IsNullOrWhiteSpace(estado) && estado != "(TODOS)")
            {
                list.Add("ESTADO=?");
                p.Add(new OleDbParameter("@p_est", estado));
            }

            // EMPRESA
            if (int.TryParse(txtEmpresaId.Text.Trim(), out var empresaId) && empresaId > 0)
            {
                list.Add("EMPRESA_ID=?");
                p.Add(new OleDbParameter("@p_emp", empresaId));
            }

            // TEXTO
            var q = (txtBuscar.Text ?? "").Trim();
            if (!string.IsNullOrEmpty(q))
            {
                list.Add("(MENSAJE LIKE ? OR PAYLOAD LIKE ? OR RESPUESTA LIKE ?)");
                var like = "%" + q + "%";
                p.Add(new OleDbParameter("@p_q1", like));
                p.Add(new OleDbParameter("@p_q2", like));
                p.Add(new OleDbParameter("@p_q3", like));
            }

            pars = p.ToArray();
            return list.Count == 0 ? "" : (" WHERE " + string.Join(" AND ", list));
        }

        private long? GetSelectedId()
        {
            if (dgv.CurrentRow == null) return null;
            if (dgv.CurrentRow.Cells["ID"] == null) return null;

            var v = dgv.CurrentRow.Cells["ID"].Value;
            if (v == null || v == DBNull.Value) return null;
            if (long.TryParse(v.ToString(), out var id)) return id;
            return null;
        }
    }
}
