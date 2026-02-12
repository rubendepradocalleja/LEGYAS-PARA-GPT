using System;
using System.ComponentModel;
using System.Data;
using System.Data.OleDb;
using System.Text;
using System.Windows.Forms;

namespace LEGYAS.Facturacion
{
    public partial class UltimosErroresFiscalesForm : Form
    {
        private const string MDB = "SAMOA.MDB";

        // Filtro multiempresa (por defecto empresa actual)
        private ComboBox _cmbEmpresaFiltro;
        private int? _empresaFiltro;

        public UltimosErroresFiscalesForm()
        {
            InitializeComponent();

            // Evita que el diseñador de VS intente ejecutar lógica de runtime
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;

            BuildEmpresaFiltroUi();

            btnRefrescar.Click += (s, e) => Cargar();
            btnVerDetalle.Click += (s, e) => VerDetalle();
            btnReintentar.Click += (s, e) => ReintentarSeleccionado();
            btnReintentarTodo.Click += (s, e) => ReintentarTodo();
            btnExportarTxt.Click += (s, e) => ExportarTxt();
            btnCopiarFila.Click += (s, e) => CopiarFila();
            btnAbrirLog.Click += (s, e) => AbrirLog();

            this.Shown += (s, e) => Cargar();
        }

        // -------------------------------------------------------
        // CARGA
        // -------------------------------------------------------
        private void Cargar()
        {
            try
            {
                var empWhere = BuildEmpresaWhere("EMPRESA_ID");

                var dt = new DataTable();
                dt.Columns.Add("MODULO", typeof(string));
                dt.Columns.Add("ID", typeof(long));
                dt.Columns.Add("FECHA", typeof(DateTime));
                dt.Columns.Add("ESTADO", typeof(string));
                dt.Columns.Add("ERROR", typeof(string));

                // SII
                Append(dt, "SII",
                    "SELECT TOP 200 ID, EMPRESA_ID, FECHA_ENCOLADO, ESTADO, ERROR FROM FC_SII_ENVIO WHERE ERROR IS NOT NULL AND ERROR<>'' " + empWhere + " ORDER BY ID DESC",
                    "FECHA_ENCOLADO");

                // TBAI
                Append(dt, "TBAI",
                    "SELECT TOP 200 ID, EMPRESA_ID, FECHA_ENCOLADO, ESTADO, ERROR FROM FC_TBAI_ENVIO WHERE ERROR IS NOT NULL AND ERROR<>'' " + empWhere + " ORDER BY ID DESC",
                    "FECHA_ENCOLADO");

                // LROE
                Append(dt, "LROE",
                    "SELECT TOP 200 ID, EMPRESA_ID, FECHA_EXPORT, ESTADO, ERROR FROM FC_LROE_EXPORT WHERE ERROR IS NOT NULL AND ERROR<>'' " + empWhere + " ORDER BY ID DESC",
                    "FECHA_EXPORT");

                // ordena por fecha desc
                var view = dt.DefaultView;
                view.Sort = "FECHA DESC";
                dgv.DataSource = view.ToTable();

                lblInfo.Text = $"Registros: {dgv.Rows.Count}";
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Últimos errores", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Append(DataTable target, string modulo, string sql, string fechaCol)
        {
            DataTable src;
            try
            {
                src = DbHelper.ExecuteQuery(MDB, sql);
            }
            catch
            {
                return;
            }

            foreach (DataRow r in src.Rows)
            {
                var nr = target.NewRow();
                nr["MODULO"] = modulo;
                nr["ID"] = Convert.ToInt64(r["ID"]);
                nr["FECHA"] = r[fechaCol] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(r[fechaCol]);
                nr["ESTADO"] = r["ESTADO"] == DBNull.Value ? "" : Convert.ToString(r["ESTADO"]);
                nr["ERROR"] = r["ERROR"] == DBNull.Value ? "" : Convert.ToString(r["ERROR"]);
                target.Rows.Add(nr);
            }
        }

        // -------------------------------------------------------
        // SELECCIÓN
        // -------------------------------------------------------
        private bool TryGetSelected(out string modulo, out long id)
        {
            modulo = null;
            id = 0;

            if (dgv.CurrentRow == null) return false;
            if (dgv.CurrentRow.Cells == null) return false;

            object vMod = null;
            object vId = null;

            try
            {
                vMod = dgv.CurrentRow.Cells["MODULO"].Value;
                vId = dgv.CurrentRow.Cells["ID"].Value;
            }
            catch
            {
                // por si el grid no trae nombres (muy raro), intentamos por índices
                if (dgv.CurrentRow.Cells.Count >= 2)
                {
                    vMod = dgv.CurrentRow.Cells[0].Value;
                    vId = dgv.CurrentRow.Cells[1].Value;
                }
            }

            if (vMod == null || vMod == DBNull.Value) return false;
            if (vId == null || vId == DBNull.Value) return false;

            modulo = Convert.ToString(vMod);
            id = Convert.ToInt64(vId);
            return !string.IsNullOrWhiteSpace(modulo);
        }

        private string TableFor(string modulo)
        {
            if (string.Equals(modulo, "SII", StringComparison.OrdinalIgnoreCase)) return "FC_SII_ENVIO";
            if (string.Equals(modulo, "TBAI", StringComparison.OrdinalIgnoreCase)) return "FC_TBAI_ENVIO";
            return "FC_LROE_EXPORT";
        }

        // -------------------------------------------------------
        // ACCIONES
        // -------------------------------------------------------
        private void VerDetalle()
        {
            if (!TryGetSelected(out var modulo, out var id))
            {
                MessageBox.Show("Selecciona un registro.", "Últimos errores", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string table = TableFor(modulo);
            string payloadField = (table == "FC_LROE_EXPORT") ? "CSV" : "PAYLOAD";

            DataTable dt;
            try
            {
                // intentamos RESPUESTA si existe (solo fiscal)
                dt = DbHelper.ExecuteQuery(MDB,
                    $"SELECT {payloadField}, ERROR, RESPUESTA FROM {table} WHERE ID=?",
                    new OleDbParameter("@p1", id));
            }
            catch
            {
                dt = DbHelper.ExecuteQuery(MDB,
                    $"SELECT {payloadField}, ERROR FROM {table} WHERE ID=?",
                    new OleDbParameter("@p1", id));
            }

            string payload = "";
            string error = "";
            string resp = "";

            if (dt.Rows.Count > 0)
            {
                payload = dt.Rows[0][0] == DBNull.Value ? "" : Convert.ToString(dt.Rows[0][0]);
                error = dt.Rows[0]["ERROR"] == DBNull.Value ? "" : Convert.ToString(dt.Rows[0]["ERROR"]);
                if (dt.Columns.Contains("RESPUESTA"))
                    resp = dt.Rows[0]["RESPUESTA"] == DBNull.Value ? "" : Convert.ToString(dt.Rows[0]["RESPUESTA"]);
            }

            var sb = new StringBuilder();
            sb.AppendLine($"[{modulo}] ID={id}");
            if (!string.IsNullOrWhiteSpace(error))
            {
                sb.AppendLine();
                sb.AppendLine("ERROR:");
                sb.AppendLine(error);
            }
            if (!string.IsNullOrWhiteSpace(resp))
            {
                sb.AppendLine();
                sb.AppendLine("RESPUESTA:");
                sb.AppendLine(resp);
            }
            sb.AppendLine();
            sb.AppendLine(payloadField + ":");
            sb.AppendLine(payload ?? "");

            MessageBox.Show(sb.ToString(), "Detalle", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void ReintentarSeleccionado()
        {
            if (!TryGetSelected(out var modulo, out var id))
            {
                MessageBox.Show("Selecciona un registro.", "Últimos errores", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (string.Equals(modulo, "LROE", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show("LROE no tiene 'reintentar' (es exportación).", "Últimos errores",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var table = TableFor(modulo);
            DbHelper.ExecuteNonQuery(MDB, $"UPDATE {table} SET ESTADO=?, ERROR=NULL WHERE ID=?",
                new OleDbParameter("@p1", "PENDIENTE"),
                new OleDbParameter("@p2", (int)id));

            AuditLogService.Log(modulo, "REINTENTAR", table, (int)id, "Reintento desde Últimos errores");
            Cargar();
        }

        private void ReintentarTodo()
        {
            if (MessageBox.Show("¿Reintentar TODOS los errores SII + TBAI?", "Últimos errores",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            int n = 0;

            try
            {
                n += DbHelper.ExecuteNonQuery(MDB,
                    "UPDATE FC_SII_ENVIO SET ESTADO=?, ERROR=NULL WHERE ERROR IS NOT NULL AND ERROR<>''",
                    new OleDbParameter("@p1", "PENDIENTE"));

                n += DbHelper.ExecuteNonQuery(MDB,
                    "UPDATE FC_TBAI_ENVIO SET ESTADO=?, ERROR=NULL WHERE ERROR IS NOT NULL AND ERROR<>''",
                    new OleDbParameter("@p1", "PENDIENTE"));

                AuditLogService.Log("FISCAL", "REINTENTAR_TODO", null, null, $"Reintento masivo. Registros afectados: {n}");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Últimos errores", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            MessageBox.Show($"Reintento masivo aplicado. Registros afectados: {n}", "Últimos errores",
                MessageBoxButtons.OK, MessageBoxIcon.Information);

            Cargar();
        }

        private void ExportarTxt()
        {
            try
            {
                if (dgv.DataSource == null || dgv.Rows.Count == 0)
                {
                    MessageBox.Show("No hay registros para exportar.", "Últimos errores", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                using (var sfd = new SaveFileDialog())
                {
                    sfd.Filter = "Texto (*.txt)|*.txt";
                    sfd.FileName = $"ErroresFiscales_{DateTime.Now:yyyyMMdd_HHmmss}.txt";
                    if (sfd.ShowDialog(this) != DialogResult.OK) return;

                    var sb = new StringBuilder();
                    sb.AppendLine("MODULO\tID\tFECHA\tESTADO\tERROR");

                    foreach (DataGridViewRow row in dgv.Rows)
                    {
                        if (row.IsNewRow) continue;
                        var mod = row.Cells["MODULO"].Value?.ToString() ?? "";
                        var id = row.Cells["ID"].Value?.ToString() ?? "";
                        var fecha = row.Cells["FECHA"].Value?.ToString() ?? "";
                        var estado = row.Cells["ESTADO"].Value?.ToString() ?? "";
                        var err = row.Cells["ERROR"].Value?.ToString() ?? "";
                        err = err.Replace("\r", " ").Replace("\n", " ").Trim();

                        sb.AppendLine($"{mod}\t{id}\t{fecha}\t{estado}\t{err}");
                    }

                    System.IO.File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
                    AuditLogService.Log("FISCAL", "EXPORTAR_ERRORES_TXT", null, null, sfd.FileName);

                    MessageBox.Show("Exportado OK:\r\n" + sfd.FileName, "Últimos errores",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Últimos errores", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void CopiarFila()
        {
            if (!TryGetSelected(out var modulo, out var id))
            {
                MessageBox.Show("Selecciona un registro.", "Últimos errores", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                var row = dgv.CurrentRow;
                var fecha = row.Cells["FECHA"].Value?.ToString() ?? "";
                var estado = row.Cells["ESTADO"].Value?.ToString() ?? "";
                var err = row.Cells["ERROR"].Value?.ToString() ?? "";
                err = err.Replace("\r", " ").Replace("\n", " ").Trim();

                var txt = $"[{modulo}] ID={id}\r\nFECHA={fecha}\r\nESTADO={estado}\r\nERROR={err}";
                Clipboard.SetText(txt);

                AuditLogService.Log(modulo, "COPIAR_FILA", TableFor(modulo), (int)id, "Copiado al portapapeles");
                MessageBox.Show("Copiado al portapapeles.", "Últimos errores", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Últimos errores", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void AbrirLog()
        {
            if (!TryGetSelected(out var modulo, out var id))
            {
                MessageBox.Show("Selecciona un registro.", "Últimos errores", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // Abrimos FiscalLogsForm si existe (reflection para no romper compilación si se renombra)
            try
            {
                var t = Type.GetType("LEGYAS.Facturacion.FiscalLogsForm, LEGYAS");
                if (t == null)
                {
                    MessageBox.Show("No se encontró FiscalLogsForm en el proyecto.", "Últimos errores",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var frm = Activator.CreateInstance(t, new object[] { modulo }) as Form;
                if (frm == null) frm = Activator.CreateInstance(t) as Form;
                if (frm == null) return;

                frm.StartPosition = FormStartPosition.CenterParent;
                frm.ShowDialog(this);

                AuditLogService.Log(modulo, "ABRIR_LOG_DESDE_ERRORES", TableFor(modulo), (int)id, "Abrir visor log");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Últimos errores", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
