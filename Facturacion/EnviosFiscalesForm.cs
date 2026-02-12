using System;
using System.ComponentModel;
using System.Data;
using System.Data.OleDb;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using LEGYAS;

namespace LEGYAS.Facturacion
{
    public partial class EnviosFiscalesForm : Form
    {
        private const string MDB = "SAMOA.MDB";

        private BackgroundWorker _bw;
        private volatile bool _cancelRequested;

        // Filtro multiempresa (por defecto: empresa actual)
        private ComboBox _cmbEmpresaFiltro;
        private int? _empresaFiltro;

        public EnviosFiscalesForm()
        {
            InitializeComponent();

            // Evita que el diseñador de VS intente ejecutar lógica de runtime
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;

            BuildEmpresaFiltroUi();
            EnsureProcesarButtons();

            this.Shown += EnviosFiscalesForm_Shown;

            btnSiiRefrescar.Click += (s, e) => CargarSii();
            btnSiiReintentar.Click += (s, e) => ReintentarSeleccionado("FC_SII_ENVIO", dgvSii);
            btnSiiMarcarEnviado.Click += (s, e) => MarcarEnviadoSeleccionado("FC_SII_ENVIO", dgvSii);
            btnSiiVerDetalle.Click += (s, e) => VerDetalleSeleccionado("SII", dgvSii);
            btnSiiVerLogs.Click += (s, e) => AbrirLogs("SII");

            btnTbaiRefrescar.Click += (s, e) => CargarTbai();
            btnTbaiReintentar.Click += (s, e) => ReintentarSeleccionado("FC_TBAI_ENVIO", dgvTbai);
            btnTbaiMarcarEnviado.Click += (s, e) => MarcarEnviadoSeleccionado("FC_TBAI_ENVIO", dgvTbai);
            btnTbaiVerDetalle.Click += (s, e) => VerDetalleSeleccionado("TicketBAI", dgvTbai);
            btnTbaiVerLogs.Click += (s, e) => AbrirLogs("TBAI");

            btnLroeRefrescar.Click += (s, e) => CargarLroe();
            btnLroeExportar.Click += (s, e) => ExportarLroe();
            btnLroeVerDetalle.Click += (s, e) => VerDetalleSeleccionado("LROE", dgvLroe);
            btnLroeVerLogs.Click += (s, e) => AbrirLogs("LROE");

            btnProcesarTodo.Click += BtnProcesarTodo_Click;
            btnRefrescarTodo.Click += (s, e) => RefrescarTodo();
            btnCancelar.Click += (s, e) => RequestCancel();
            btnUltimosErrores.Click += (s, e) => AbrirUltimosErrores();
            btnSoporte.Click += (s, e) => AbrirSoporte();
        }

        private void EnviosFiscalesForm_Shown(object sender, EventArgs e)
        {
            EnsureTablasMinimas();
            RefrescarTodo();
        }

        private void RefrescarTodo()
        {
            CargarSii();
            CargarTbai();
            CargarLroe();
        }

        // -------------------------
        // TABLAS (mínimo viable + compatibilidad)
        // -------------------------
        private void EnsureTablasMinimas()
        {
            // ✅ Circuito único: el esquema fiscal se garantiza en FiscalSchemaService.
            // Evitamos duplicar CREATE TABLE aquí.
            try
            {
                FiscalSchemaService.EnsureFiscalSchemas();
            }
            catch
            {
                // no rompemos la UI
            }

            // Auditoría (best-effort): se autocrea desde el servicio
            try { new AuditLogService(); } catch { }
        }

        private void TryCreate(string sql)
        {
            try { DbHelper.ExecuteNonQuery(MDB, sql); }
            catch { /* si existe, ignoramos */ }
        }

        private void EnsureColumn(string table, string column, string typeSql)
        {
            try
            {
                // Si existe, esto funciona. Si no, casca.
                DbHelper.ExecuteQuery(MDB, $"SELECT TOP 1 [{column}] FROM {table}");
            }
            catch
            {
                try { DbHelper.ExecuteNonQuery(MDB, $"ALTER TABLE {table} ADD COLUMN [{column}] {typeSql}"); }
                catch { /* ignoramos */ }
            }
        }

        // -------------------------
        // CARGA GRIDS
        // -------------------------
        private void CargarSii()
        {
            var where = BuildEmpresaWhere("EMPRESA_ID");
            dgvSii.DataSource = SafeQuery("FC_SII_ENVIO",
                "SELECT TOP 500 ID, EMPRESA_ID, FACTURA_ID, FECHA_ENCOLADO, ESTADO, ERROR FROM FC_SII_ENVIO " + where + " ORDER BY ID DESC");
        }

        private void CargarTbai()
        {
            var where = BuildEmpresaWhere("EMPRESA_ID");
            dgvTbai.DataSource = SafeQuery("FC_TBAI_ENVIO",
                "SELECT TOP 500 ID, EMPRESA_ID, FACTURA_ID, TIPO, FECHA_ENCOLADO, ESTADO, ERROR FROM FC_TBAI_ENVIO " + where + " ORDER BY ID DESC");
        }


        private void CargarLroe()
        {
            var where = BuildEmpresaWhere("EMPRESA_ID");
            dgvLroe.DataSource = SafeQuery("FC_LROE_EXPORT",
                "SELECT TOP 500 ID, EMPRESA_ID, FECHA_EXPORT, ESTADO, ERROR, RUTA FROM FC_LROE_EXPORT " + where + " ORDER BY ID DESC");
        }

        private DataTable SafeQuery(string tableName, string sql)
        {
            try
            {
                return DbHelper.ExecuteQuery(MDB, sql);
            }
            catch (Exception ex)
            {
                var dt = new DataTable();
                dt.Columns.Add("ERROR", typeof(string));
                var r = dt.NewRow();
                r["ERROR"] = $"No se pudo leer {tableName}: {ex.Message}";
                dt.Rows.Add(r);
                return dt;
            }
        }

        // -------------------------
        // ACCIONES GRID
        // -------------------------
        private int? GetSelectedId(DataGridView dgv)
        {
            if (dgv.CurrentRow == null) return null;
            if (dgv.CurrentRow.DataBoundItem == null) return null;

            try
            {
                var v = dgv.CurrentRow.Cells["ID"].Value;
                if (v == null || v == DBNull.Value) return null;
                return Convert.ToInt32(v);
            }
            catch
            {
                return null;
            }
        }

        private void ReintentarSeleccionado(string tableName, DataGridView dgv)
        {
            var id = GetSelectedId(dgv);
            if (id == null)
            {
                MessageBox.Show("Selecciona un registro.", "Envíos fiscales", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            FiscalQueueAdminService.MarcarPendiente(tableName, id.Value, forzarAhora: true);
            new AuditLogService().Add("FISCAL", "REINTENTAR", tableName, id.Value, "Marcar como PENDIENTE (forzar ahora) desde EnviosFiscalesForm");

            RefrescarTodo();
        }

        private void MarcarEnviadoSeleccionado(string tableName, DataGridView dgv)
        {
            var id = GetSelectedId(dgv);
            if (id == null)
            {
                MessageBox.Show("Selecciona un registro.", "Envíos fiscales", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            FiscalQueueAdminService.MarcarEnviado(tableName, id.Value);
            new AuditLogService().Add("FISCAL", "MARCAR_ENVIADO", tableName, id.Value, "Marcar como ENVIADO manual");

            RefrescarTodo();
        }

        private void VerDetalleSeleccionado(string label, DataGridView dgv)
        {
            var id = GetSelectedId(dgv);
            if (id == null)
            {
                MessageBox.Show("Selecciona un registro.", "Envíos fiscales", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string tableName = (dgv == dgvSii) ? "FC_SII_ENVIO" :
                               (dgv == dgvTbai) ? "FC_TBAI_ENVIO" :
                               "FC_LROE_EXPORT";

            string payloadField = (tableName == "FC_LROE_EXPORT") ? "CSV" : "PAYLOAD";

            var sql = $"SELECT {payloadField}, ERROR, RESPUESTA FROM {tableName} WHERE ID=?";
            DataTable dt;
            try
            {
                dt = DbHelper.ExecuteQuery(MDB, sql, new OleDbParameter("@p1", id.Value));
            }
            catch
            {
                // fallback para tablas antiguas sin RESPUESTA
                sql = $"SELECT {payloadField}, ERROR FROM {tableName} WHERE ID=?";
                dt = DbHelper.ExecuteQuery(MDB, sql, new OleDbParameter("@p1", id.Value));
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
            sb.AppendLine($"[{label}] ID={id.Value}");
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

        private void ExportarLroe()
        {
            // MVP: genera un CSV básico a partir de FACTURAS si existe tabla
            DataTable dtFact;
            try
            {
                using (var db = LEGYAS.Data.DbSession.OpenDb())
                {
                    LEGYAS.Facturacion.FacturacionBootstrap.Ensure(db);

                    dtFact = db.Query(
                        "SELECT TOP 500 Id, Numero, Fecha, '' AS NIF, Cliente AS Nombre, Base, Iva, Total, Estado " +
                        "FROM FAC_Facturas ORDER BY Fecha DESC, Id DESC"
                    );
                }
            }

            catch (Exception ex)
            {
                MessageBox.Show("No se pudo leer FC_FACTURAS: " + ex.Message, "LROE", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var sb = new StringBuilder();
            sb.AppendLine("ID;NUMERO;FECHA;NIF;BASE;IVA;TOTAL");
            foreach (DataRow r in dtFact.Rows)
            {
                sb.AppendLine($"{r["ID"]};{r["NUMERO"]};{r["FECHA"]};{r["NIF"]};{r["BASE"]};{r["IVA"]};{r["TOTAL"]}");
            }

            var now = DateTime.Now;

            DbHelper.ExecuteNonQuery(MDB,
                "INSERT INTO FC_LROE_EXPORT (FECHA_EXPORT, ESTADO, ERROR, RUTA, CSV) VALUES (?,?,?,?,?)",
                new OleDbParameter("@p1", now),
                new OleDbParameter("@p2", "GENERADO"),
                new OleDbParameter("@p3", DBNull.Value),
                new OleDbParameter("@p4", DBNull.Value),
                new OleDbParameter("@p5", sb.ToString()));

            new AuditLogService().Add("LROE", "EXPORTAR", "FC_LROE_EXPORT", null, "Exportar LROE generado y guardado en tabla");

            MessageBox.Show("LROE exportado (registrado en FC_LROE_EXPORT).", "LROE", MessageBoxButtons.OK, MessageBoxIcon.Information);
            RefrescarTodo();
        }

        // -------------------------
        // LOGS (visor)
        // -------------------------
        private void AbrirLogs(string modulo)
        {
            // Lo resolvemos por reflection para no romper compilación si el form no está todavía
            try
            {
                var t = Type.GetType("LEGYAS.Facturacion.FiscalLogsForm, LEGYAS", false);
                if (t == null)
                {
                    // fallback: buscar en ensamblado actual
                    t = Assembly.GetExecutingAssembly().GetType("LEGYAS.Facturacion.FiscalLogsForm", false);
                }

                if (t == null)
                {
                    MessageBox.Show("No se encontró FiscalLogsForm en el proyecto.", "Logs", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                Form f;
                // intentamos constructor FiscalLogsForm(string modulo)
                var ctor1 = t.GetConstructor(new[] { typeof(string) });
                if (ctor1 != null) f = (Form)ctor1.Invoke(new object[] { modulo });
                else f = (Form)Activator.CreateInstance(t);

                f.StartPosition = FormStartPosition.CenterParent;
                f.ShowDialog(this);
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudieron abrir los logs: " + ex.Message, "Logs", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void AbrirUltimosErrores()
        {
            try
            {
                using (var f = new UltimosErroresFiscalesForm())
                {
                    f.StartPosition = FormStartPosition.CenterParent;
                    f.ShowDialog(this);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo abrir la pantalla de últimos errores: " + ex.Message, "Últimos errores", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void AbrirSoporte()
        {
            try
            {
                // Abrimos el centro de soporte si existe
                var f = new SupportCenterForm();
                f.StartPosition = FormStartPosition.CenterParent;
                f.ShowDialog(this);
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo abrir Soporte: " + ex.Message, "Soporte", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }


        // -------------------------
        // PROCESO MASIVO con progreso real + cancelación
        // -------------------------
        private void BtnProcesarTodo_Click(object sender, EventArgs e)
        {
            if (_bw != null && _bw.IsBusy) return;

            _cancelRequested = false;

            int max = 50;
            int total = GetPendientesCount("FC_SII_ENVIO") + GetPendientesCount("FC_TBAI_ENVIO");
            if (total > (max * 2)) total = max * 2;
            if (total < 1)
            {
                MessageBox.Show("No hay pendientes (SII/TicketBAI).", "Procesar TODO", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            prg.Visible = true;
            prg.Minimum = 0;
            prg.Maximum = total;
            prg.Value = 0;

            SetBusy(true, "Procesando (progreso real)...");
            btnCancelar.Enabled = true;

            _bw = new BackgroundWorker();
            _bw.WorkerReportsProgress = true;
            _bw.WorkerSupportsCancellation = true;

            _bw.DoWork += (s, ev) =>
            {
                int done = 0;
                int okSii = 0, errSii = 0;
                int okTbai = 0, errTbai = 0;

                FiscalProcesadorService.ProcesarPendientesSiiConProgreso(max, GetEmpresaFiltro(),
                    (stepMsg) =>
                    {
                        done++;
                        _bw.ReportProgress(done, "SII: " + stepMsg);
                    },
                    () => _cancelRequested,
                    ref okSii, ref errSii);

                if (!_cancelRequested)
                {
                    FiscalProcesadorService.ProcesarPendientesTbaiConProgreso(max, GetEmpresaFiltro(),
                        (stepMsg) =>
                        {
                            done++;
                            _bw.ReportProgress(done, "TBAI: " + stepMsg);
                        },
                        () => _cancelRequested,
                        ref okTbai, ref errTbai);
                }

                ev.Result = new ProcessResult
                {
                    Cancelled = _cancelRequested,
                    OkSii = okSii,
                    ErrSii = errSii,
                    OkTbai = okTbai,
                    ErrTbai = errTbai
                };
            };

            _bw.ProgressChanged += (s, ev) =>
            {
                try
                {
                    int v = ev.ProgressPercentage;
                    if (v < prg.Minimum) v = prg.Minimum;
                    if (v > prg.Maximum) v = prg.Maximum;
                    prg.Value = v;
                }
                catch { /* ignore */ }

                string msg = ev.UserState as string;
                if (!string.IsNullOrWhiteSpace(msg)) SetStatus(msg);
            };

            _bw.RunWorkerCompleted += (s, ev) =>
            {
                btnCancelar.Enabled = false;
                SetBusy(false, "Listo.");
                prg.Visible = false;

                RefrescarTodo();

                if (ev.Error != null)
                {
                    MessageBox.Show(ev.Error.Message, "Procesar TODO", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                var r = ev.Result as ProcessResult;
                if (r == null)
                {
                    MessageBox.Show("Proceso completado.", "Procesar TODO", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                if (r.Cancelled)
                {
                    MessageBox.Show(
                        $"Cancelado.\n\nSII: OK {r.OkSii}, ERROR {r.ErrSii}\nTicketBAI: OK {r.OkTbai}, ERROR {r.ErrTbai}",
                        "Procesar TODO", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show(
                        $"Completado.\n\nSII: OK {r.OkSii}, ERROR {r.ErrSii}\nTicketBAI: OK {r.OkTbai}, ERROR {r.ErrTbai}",
                        "Procesar TODO", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            };

            _bw.RunWorkerAsync();
        }

        private void RequestCancel()
        {
            _cancelRequested = true;
            btnCancelar.Enabled = false;
            SetStatus("Cancelando...");
        }

        private int GetPendientesCount(string table)
        {
            try
            {
                var dt = DbHelper.ExecuteQuery(MDB, $"SELECT COUNT(*) AS C FROM {table} WHERE ESTADO='PENDIENTE'");
                if (dt.Rows.Count > 0) return Convert.ToInt32(dt.Rows[0]["C"]);
                return 0;
            }
            catch
            {
                return 0;
            }
        }

        private void SetBusy(bool busy, string status = null)
        {
            if (!string.IsNullOrWhiteSpace(status)) SetStatus(status);
            if (btnProcesarTodo != null) btnProcesarTodo.Enabled = !busy;
            if (btnRefrescarTodo != null) btnRefrescarTodo.Enabled = !busy;
            if (tab != null) tab.Enabled = !busy; // evita clicks mientras procesa
            Application.DoEvents();
        }

        private void SetStatus(string status)
        {
            if (lblEstado == null) return;
            lblEstado.Text = status ?? "Listo.";
        }

        private sealed class ProcessResult
        {
            public bool Cancelled;
            public int OkSii;
            public int ErrSii;
            public int OkTbai;
            public int ErrTbai;
        }
        private long? GetSelectedLong(DataGridView dgv, string col)
        {
            try
            {
                if (dgv.CurrentRow == null) return null;
                var v = dgv.CurrentRow.Cells[col].Value;
                if (v == null || v == DBNull.Value) return null;
                return Convert.ToInt64(v);
            }
            catch { return null; }
        }

        private void EncolarAnulacionSeleccionado()
        {
            var empresaId = GetSelectedLong(dgvTbai, "EMPRESA_ID");
            var facturaId = GetSelectedLong(dgvTbai, "FACTURA_ID");

            if (empresaId == null || facturaId == null)
            {
                MessageBox.Show("Selecciona un registro TicketBAI.", "Envíos fiscales", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            TicketBaiService.EnqueueAnulacion((int)empresaId.Value, facturaId.Value);
            new AuditLogService().Add("FISCAL", "ENCOLAR_ANULACION", "FC_TBAI_ENVIO", 0, $"empresa={empresaId} factura={facturaId}");

            RefrescarTodo();
        }
    }
}
