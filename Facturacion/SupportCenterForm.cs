using System;
using System.Data;
using System.Text;
using System.Windows.Forms;
using System.Data.OleDb;
using LEGYAS.QA;

namespace LEGYAS.Facturacion
{
    public partial class SupportCenterForm : Form
    {
        private const string MDB = "SAMOA.MDB";
        private Button _btnQa;

        public SupportCenterForm()
        {
            InitializeComponent();

            btnDiagnostico.Click += (s, e) => CargarDiagnostico();
            btnExportarErrores.Click += (s, e) => ExportarErrores();
            btnExportarLogs.Click += (s, e) => ExportarLogs();
            btnExportarAuditoria.Click += (s, e) => ExportarAuditoria();
            btnCopiarDiag.Click += (s, e) => CopiarDiagnostico();

            // Botón QA Runner (sin Designer)
            _btnQa = new Button { Text = "QA Runner (Circuitos)", Width = 180, Height = 28 };
            _btnQa.Click += (s, e) =>
            {
                using (var f = new QaRunnerForm())
                    f.ShowDialog(this);
            };

            try
            {
                // Lo intentamos colocar cerca de los demás botones.
                Controls.Add(_btnQa);
                _btnQa.Left = 12;
                _btnQa.Top = 12;
                _btnQa.BringToFront();
            }
            catch { }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            CargarDiagnostico();
        }

        private void CargarDiagnostico()
        {
            var sb = new StringBuilder();
            sb.AppendLine("LEGYAS - Centro de Soporte");
            sb.AppendLine("Fecha: " + DateTime.Now);
            sb.AppendLine("Usuario: " + Safe(() => Environment.UserName));
            sb.AppendLine("Máquina: " + Safe(() => Environment.MachineName));
            sb.AppendLine();
            sb.AppendLine("Tablas clave:");

            string[] tables =
            {
                "FC_SII_ENVIO",
                "FC_TBAI_ENVIO",
                "FC_LROE_EXPORT",
                "FC_ENVIO_LOG",
                "FC_AUDIT_LOG"
            };

            foreach (var t in tables)
            {
                sb.AppendLine(" - " + t + ": " + (ExisteTabla(t) ? "OK" : "NO EXISTE"));
            }

            sb.AppendLine();
            sb.AppendLine("Pendientes:");
            sb.AppendLine(" - SII: " + SafeCount("SELECT COUNT(*) FROM FC_SII_ENVIO WHERE ESTADO='PENDIENTE'"));
            sb.AppendLine(" - TBAI: " + SafeCount("SELECT COUNT(*) FROM FC_TBAI_ENVIO WHERE ESTADO='PENDIENTE'"));
            sb.AppendLine();
            sb.AppendLine("Errores:");
            sb.AppendLine(" - SII: " + SafeCount("SELECT COUNT(*) FROM FC_SII_ENVIO WHERE ESTADO='ERROR' OR (ERROR IS NOT NULL AND ERROR<>'')"));
            sb.AppendLine(" - TBAI: " + SafeCount("SELECT COUNT(*) FROM FC_TBAI_ENVIO WHERE ESTADO='ERROR' OR (ERROR IS NOT NULL AND ERROR<>'')"));
            sb.AppendLine(" - LROE: " + SafeCount("SELECT COUNT(*) FROM FC_LROE_EXPORT WHERE ESTADO='ERROR' OR (ERROR IS NOT NULL AND ERROR<>'')"));

            txtDiag.Text = sb.ToString();
        }

        private bool ExisteTabla(string tableName)
        {
            try
            {
                using (var cn = DbHelper.OpenConnection(MDB))
                using (var cmd = cn.CreateCommand())
                {
                    cmd.CommandText = "SELECT COUNT(*) FROM " + tableName;
                    cmd.ExecuteScalar();
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        private int SafeCount(string sql)
        {
            try
            {
                using (var cn = DbHelper.OpenConnection(MDB))
                using (var cmd = cn.CreateCommand())
                {
                    cmd.CommandText = sql;
                    object v = cmd.ExecuteScalar();
                    if (v == null || v == DBNull.Value) return 0;
                    return Convert.ToInt32(v);
                }
            }
            catch
            {
                return 0;
            }
        }

        private string Safe(Func<string> f)
        {
            try { return f() ?? ""; } catch { return ""; }
        }

        private void ExportarErrores()
        {
            try
            {
                var dt = DbHelper.ExecuteQuery(MDB, @"
SELECT 'SII' AS MODULO, 'FC_SII_ENVIO' AS TABLA, ID, FACTURA_ID AS REF, FECHA_ENCOLADO AS FECHA, ESTADO, ERROR
FROM FC_SII_ENVIO
WHERE (ESTADO='ERROR') OR (ERROR IS NOT NULL AND ERROR<>'')
UNION ALL
SELECT 'TBAI' AS MODULO, 'FC_TBAI_ENVIO' AS TABLA, ID, FACTURA_ID AS REF, FECHA_ENCOLADO AS FECHA, ESTADO, ERROR
FROM FC_TBAI_ENVIO
WHERE (ESTADO='ERROR') OR (ERROR IS NOT NULL AND ERROR<>'')
UNION ALL
SELECT 'LROE' AS MODULO, 'FC_LROE_EXPORT' AS TABLA, ID, NULL AS REF, FECHA_EXPORT AS FECHA, ESTADO, ERROR
FROM FC_LROE_EXPORT
WHERE (ESTADO='ERROR') OR (ERROR IS NOT NULL AND ERROR<>'')
ORDER BY FECHA DESC");

                ExportDataTableToTxt(dt, "LEGYAS_errores_fiscales.txt", "Errores fiscales");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Exportar errores", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportarLogs()
        {
            try
            {
                var dt = DbHelper.ExecuteQuery(MDB,
                    "SELECT TOP 2000 ID, EMPRESA_ID, MODULO, OPERACION, REF_ID, ESTADO, MENSAJE, CREATED_AT FROM FC_ENVIO_LOG ORDER BY ID DESC");
                ExportDataTableToTxt(dt, "LEGYAS_logs_fiscales.txt", "Logs fiscales (FC_ENVIO_LOG)");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Exportar logs", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportarAuditoria()
        {
            try
            {
                var dt = DbHelper.ExecuteQuery(MDB,
                    "SELECT TOP 5000 ID, FECHA, USUARIO, MAQUINA, MODULO, ACCION, TABLA, REF_ID, DETALLE FROM FC_AUDIT_LOG ORDER BY ID DESC");
                ExportDataTableToTxt(dt, "LEGYAS_auditoria.txt", "Auditoría (FC_AUDIT_LOG)");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Exportar auditoría", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportDataTableToTxt(DataTable dt, string defaultFileName, string title)
        {
            using (var sfd = new SaveFileDialog())
            {
                sfd.Filter = "Texto (*.txt)|*.txt";
                sfd.FileName = defaultFileName;
                if (sfd.ShowDialog(this) != DialogResult.OK) return;

                var sb = new StringBuilder();
                sb.AppendLine(title);
                sb.AppendLine("Generado: " + DateTime.Now);
                sb.AppendLine();

                for (int i = 0; i < dt.Columns.Count; i++)
                {
                    if (i > 0) sb.Append("\t");
                    sb.Append(dt.Columns[i].ColumnName);
                }
                sb.AppendLine();

                foreach (DataRow r in dt.Rows)
                {
                    for (int i = 0; i < dt.Columns.Count; i++)
                    {
                        if (i > 0) sb.Append("\t");
                        var v = r[i] == DBNull.Value ? "" : Convert.ToString(r[i]);
                        v = (v ?? "").Replace("\r", " ").Replace("\n", " ");
                        sb.Append(v);
                    }
                    sb.AppendLine();
                }

                System.IO.File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
                MessageBox.Show("Exportado: " + sfd.FileName, title, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void CopiarDiagnostico()
        {
            try
            {
                Clipboard.SetText(txtDiag.Text ?? "");
                MessageBox.Show("Diagnóstico copiado al portapapeles.", "Soporte", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Soporte", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
