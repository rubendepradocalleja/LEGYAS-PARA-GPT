// Archivo: Recibos/RecibosProcesosVbsirForm.cs (NUEVO)
using System;
using System.Data;
using System.Linq;
using System.Windows.Forms;
using LEGYAS.Data;

namespace LEGYAS.Recibos
{
    /// <summary>
    /// Pantalla "Procesos" estilo VBSIR (sin duplicar circuito):
    /// - Anulación por fechas
    /// - Baja por clientes (ANULAR)
    /// - Agrupar por fecha vencimiento
    /// - Informe cartera
    /// - Baja operación (Remesa)
    /// - Pase histórico (archivar)
    /// </summary>
    public sealed class RecibosProcesosVbsirForm : Form
    {
        private TabControl _tabs;

        // Tab Anulación
        private DateTimePicker _anulDesde;
        private DateTimePicker _anulHasta;
        private CheckBox _anulArchivar;
        private Button _btnAnularFechas;

        // Tab Baja cliente
        private TextBox _cliFiltro;
        private ListBox _cliList;
        private Button _btnCliCargar;
        private Button _btnCliAnular;
        private CheckBox _cliArchivar;

        // Tab Agrupar
        private Button _btnAgrupar;
        private DataGridView _gridAgrupar;

        // Tab Cartera
        private Button _btnCartera;
        private DataGridView _gridCartera;

        // Tab Remesas
        private Button _btnRemesasCargar;
        private Button _btnRemesaBaja;
        private Button _btnWizard;
        private DataGridView _gridRemesas;

        // Tab Histórico
        private DateTimePicker _histCorte;
        private Button _btnPaseHistorico;

        public RecibosProcesosVbsirForm()
        {
            Text = "Recibos - Procesos (VBSIR)";
            Width = 1150;
            Height = 740;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Preset();
        }

        private static AccessDb OpenDbSmart()
        {
            if (DbSession.IsReady) return DbSession.OpenDb();
            return AccessDb.OpenMain();
        }

        private void BuildUi()
        {
            _tabs = new TabControl { Dock = DockStyle.Fill };
            Controls.Add(_tabs);

            // --- Anulación por fechas ---
            var t1 = new TabPage("Anulación por fechas");
            var p1 = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(10), AutoScroll = true, WrapContents = false };
            p1.Controls.Add(new Label { Text = "Venc. desde:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            _anulDesde = new DateTimePicker { Width = 140, Format = DateTimePickerFormat.Short };
            p1.Controls.Add(_anulDesde);

            p1.Controls.Add(new Label { Text = "hasta:", AutoSize = true, Padding = new Padding(10, 8, 0, 0) });
            _anulHasta = new DateTimePicker { Width = 140, Format = DateTimePickerFormat.Short };
            p1.Controls.Add(_anulHasta);

            _anulArchivar = new CheckBox { Text = "Archivar tras anular", AutoSize = true, Padding = new Padding(15, 8, 0, 0) };
            p1.Controls.Add(_anulArchivar);

            _btnAnularFechas = new Button { Text = "Anular", Width = 100 };
            _btnAnularFechas.Click += (s, e) => AnularPorFechas();
            p1.Controls.Add(_btnAnularFechas);

            t1.Controls.Add(p1);
            t1.Controls.Add(new Label
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(10),
                Text = "Anula recibos (no cobrados) por fecha de vencimiento.\nRegla: BAJA = ANULAR (no borrar)."
            });
            _tabs.TabPages.Add(t1);

            // --- Baja por clientes ---
            var t2 = new TabPage("Baja por cliente");
            var p2 = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical, SplitterDistance = 380 };
            t2.Controls.Add(p2);

            var left = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };
            var topCli = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, AutoScroll = true, WrapContents = false };
            topCli.Controls.Add(new Label { Text = "Filtro:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            _cliFiltro = new TextBox { Width = 200 };
            topCli.Controls.Add(_cliFiltro);
            _btnCliCargar = new Button { Text = "Cargar", Width = 90 };
            _btnCliCargar.Click += (s, e) => LoadClientes();
            topCli.Controls.Add(_btnCliCargar);
            left.Controls.Add(topCli);

            _cliList = new ListBox { Dock = DockStyle.Fill };
            left.Controls.Add(_cliList);

            p2.Panel1.Controls.Add(left);

            var right = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };
            _cliArchivar = new CheckBox { Text = "Archivar tras anular", AutoSize = true };
            right.Controls.Add(_cliArchivar);

            _btnCliAnular = new Button { Text = "ANULAR recibos del cliente", Dock = DockStyle.Top, Height = 40, Top = 40 };
            _btnCliAnular.Click += (s, e) => AnularPorCliente();
            right.Controls.Add(_btnCliAnular);

            right.Controls.Add(new Label
            {
                Dock = DockStyle.Fill,
                Top = 90,
                Padding = new Padding(0, 10, 0, 0),
                Text = "Selecciona un cliente (texto del campo Cliente en recibos) y ejecuta la baja.\n" +
                       "Se anulan solo recibos NO cobrados y NO anulados."
            });

            p2.Panel2.Controls.Add(right);
            _tabs.TabPages.Add(t2);

            // --- Agrupar vencimientos ---
            var t3 = new TabPage("Agrupar vencimientos");
            var p3 = new Panel { Dock = DockStyle.Fill };
            var top3 = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(10), AutoScroll = true, WrapContents = false };
            _btnAgrupar = new Button { Text = "Agrupar", Width = 90 };
            _btnAgrupar.Click += (s, e) => LoadAgrupadoVenc();
            top3.Controls.Add(_btnAgrupar);
            p3.Controls.Add(top3);

            _gridAgrupar = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect
            };
            p3.Controls.Add(_gridAgrupar);
            t3.Controls.Add(p3);
            _tabs.TabPages.Add(t3);

            // --- Cartera ---
            var t4 = new TabPage("Informe cartera");
            var p4 = new Panel { Dock = DockStyle.Fill };
            var top4 = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(10), AutoScroll = true, WrapContents = false };
            _btnCartera = new Button { Text = "Cargar cartera", Width = 120 };
            _btnCartera.Click += (s, e) => LoadCartera();
            top4.Controls.Add(_btnCartera);
            p4.Controls.Add(top4);

            _gridCartera = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect
            };
            p4.Controls.Add(_gridCartera);
            t4.Controls.Add(p4);
            _tabs.TabPages.Add(t4);

            // --- Remesas ---
            var t5 = new TabPage("Operaciones / Remesas");
            var p5 = new Panel { Dock = DockStyle.Fill };
            var top5 = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(10), AutoScroll = true, WrapContents = false };

            _btnRemesasCargar = new Button { Text = "Cargar remesas", Width = 120 };
            _btnRemesasCargar.Click += (s, e) => LoadRemesas();
            top5.Controls.Add(_btnRemesasCargar);

            _btnRemesaBaja = new Button { Text = "Baja operación (ANULAR remesa)", Width = 190 };
            _btnRemesaBaja.Click += (s, e) => BajaOperacionRemesa();
            top5.Controls.Add(_btnRemesaBaja);

            _btnWizard = new Button { Text = "Wizard SEPA", Width = 110 };
            _btnWizard.Click += (s, e) => new RecibosRemesasWizardForm().ShowDialog(this);
            top5.Controls.Add(_btnWizard);

            p5.Controls.Add(top5);

            _gridRemesas = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect
            };
            p5.Controls.Add(_gridRemesas);
            t5.Controls.Add(p5);
            _tabs.TabPages.Add(t5);

            // --- Histórico / Archivar ---
            var t6 = new TabPage("Pase histórico");
            var p6 = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(10), AutoScroll = true, WrapContents = false };
            p6.Controls.Add(new Label { Text = "Archivar recibos con vencimiento <= ", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            _histCorte = new DateTimePicker { Width = 140, Format = DateTimePickerFormat.Short };
            p6.Controls.Add(_histCorte);

            _btnPaseHistorico = new Button { Text = "Archivar", Width = 110 };
            _btnPaseHistorico.Click += (s, e) => PaseHistorico();
            p6.Controls.Add(_btnPaseHistorico);

            p6.Controls.Add(new Label
            {
                AutoSize = true,
                Padding = new Padding(10, 8, 0, 0),
                Text = "Nota: en LEGYAS el histórico es el flag Archivado (sin duplicar tabla)."
            });

            t6.Controls.Add(p6);
            _tabs.TabPages.Add(t6);
        }

        private void Preset()
        {
            _anulHasta.Value = DateTime.Today;
            _anulDesde.Value = DateTime.Today.AddMonths(-1);

            _histCorte.Value = DateTime.Today.AddMonths(-3);
        }

        private int EmpresaIdSafe => AppState.EmpresaId > 0 ? AppState.EmpresaId : 0;

        private void GuardRequiredEmpresa()
        {
            if (EmpresaIdSafe <= 0)
                throw new InvalidOperationException("Selecciona una empresa primero.");
        }

        private void AnularPorFechas()
        {
            try
            {
                GuardRequiredEmpresa();

                var d1 = _anulDesde.Value.Date;
                var d2 = _anulHasta.Value.Date.AddDays(1).AddSeconds(-1);

                if (MessageBox.Show(this,
                        $"Se anularán recibos NO cobrados con vencimiento entre {d1:d} y {d2:d}.\n¿Continuar?",
                        "Anulación por fechas",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Warning) != DialogResult.Yes)
                    return;

                using (var db = OpenDbSmart())
                {
                    var dt = db.Query(
                        "SELECT Id FROM REC_Recibos WHERE EmpresaId=? AND FechaVencimiento>=? AND FechaVencimiento<=? AND Estado<>'COBRADO' AND Estado<>'ANULADO'",
                        AccessDb.P("@e", EmpresaIdSafe),
                        AccessDb.P("@d1", d1),
                        AccessDb.P("@d2", d2));

                    var svc = new RecibosService(db);

                    foreach (DataRow r in dt.Rows)
                    {
                        long id = 0;
                        try { id = Convert.ToInt64(r["Id"]); } catch { }
                        if (id > 0) svc.AnularRecibo(id);
                    }

                    if (_anulArchivar.Checked)
                    {
                        db.ExecuteNonQuery(
                            "UPDATE REC_Recibos SET Archivado=TRUE, FechaArchivo=? WHERE EmpresaId=? AND FechaVencimiento>=? AND FechaVencimiento<=? AND Estado='ANULADO'",
                            AccessDb.P("@fa", DateTime.Now),
                            AccessDb.P("@e", EmpresaIdSafe),
                            AccessDb.P("@d1", d1),
                            AccessDb.P("@d2", d2));
                    }

                    MessageBox.Show(this, $"Hecho. Anulados: {dt.Rows.Count}", "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Anulación", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadClientes()
        {
            try
            {
                GuardRequiredEmpresa();
                var q = (_cliFiltro.Text ?? "").Trim();

                using (var db = OpenDbSmart())
                {
                    var sql = "SELECT DISTINCT Cliente FROM REC_Recibos WHERE EmpresaId=? ";
                    if (!string.IsNullOrWhiteSpace(q))
                        sql += " AND Cliente LIKE ? ";
                    sql += " ORDER BY Cliente";

                    DataTable dt = string.IsNullOrWhiteSpace(q)
                        ? db.Query(sql, AccessDb.P("@e", EmpresaIdSafe))
                        : db.Query(sql, AccessDb.P("@e", EmpresaIdSafe), AccessDb.P("@q", "%" + q.Replace("'", "''") + "%"));

                    _cliList.Items.Clear();
                    foreach (DataRow r in dt.Rows)
                    {
                        var c = Convert.ToString(r["Cliente"]) ?? "";
                        if (!string.IsNullOrWhiteSpace(c))
                            _cliList.Items.Add(c);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Clientes", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void AnularPorCliente()
        {
            try
            {
                GuardRequiredEmpresa();
                var cliente = _cliList.SelectedItem as string;
                if (string.IsNullOrWhiteSpace(cliente))
                {
                    MessageBox.Show(this, "Selecciona un cliente.", "Baja por cliente", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                if (MessageBox.Show(this,
                        $"Se anularán recibos NO cobrados del cliente:\n{cliente}\n\n¿Continuar?",
                        "Baja por cliente (ANULAR)",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Warning) != DialogResult.Yes)
                    return;

                using (var db = OpenDbSmart())
                {
                    var dt = db.Query(
                        "SELECT Id FROM REC_Recibos WHERE EmpresaId=? AND Cliente=? AND Estado<>'COBRADO' AND Estado<>'ANULADO'",
                        AccessDb.P("@e", EmpresaIdSafe),
                        AccessDb.P("@c", cliente));

                    var svc = new RecibosService(db);
                    foreach (DataRow r in dt.Rows)
                    {
                        long id = 0;
                        try { id = Convert.ToInt64(r["Id"]); } catch { }
                        if (id > 0) svc.AnularRecibo(id);
                    }

                    if (_cliArchivar.Checked)
                    {
                        db.ExecuteNonQuery(
                            "UPDATE REC_Recibos SET Archivado=TRUE, FechaArchivo=? WHERE EmpresaId=? AND Cliente=? AND Estado='ANULADO'",
                            AccessDb.P("@fa", DateTime.Now),
                            AccessDb.P("@e", EmpresaIdSafe),
                            AccessDb.P("@c", cliente));
                    }

                    MessageBox.Show(this, $"Hecho. Anulados: {dt.Rows.Count}", "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Baja por cliente", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadAgrupadoVenc()
        {
            try
            {
                GuardRequiredEmpresa();
                using (var db = OpenDbSmart())
                {
                    var dt = db.Query(@"
SELECT DateValue(FechaVencimiento) AS FechaVencimiento,
       COUNT(*) AS NumRecibos,
       SUM(Importe) AS Total
FROM REC_Recibos
WHERE EmpresaId=? AND Estado<>'ANULADO'
GROUP BY DateValue(FechaVencimiento)
ORDER BY DateValue(FechaVencimiento)
", AccessDb.P("@e", EmpresaIdSafe));

                    _gridAgrupar.DataSource = dt;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Agrupar", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadCartera()
        {
            try
            {
                GuardRequiredEmpresa();
                using (var db = OpenDbSmart())
                {
                    var dt = db.Query(@"
SELECT Id, FechaEmision, FechaVencimiento, Serie, Numero, Cliente, Importe, Estado, Banco, Concepto, Domiciliado, RemesaId
FROM REC_Recibos
WHERE EmpresaId=? AND Archivado=FALSE AND Estado<>'COBRADO' AND Estado<>'ANULADO'
ORDER BY FechaVencimiento, Cliente
", AccessDb.P("@e", EmpresaIdSafe));

                    _gridCartera.DataSource = dt;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Cartera", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadRemesas()
        {
            try
            {
                GuardRequiredEmpresa();
                using (var db = OpenDbSmart())
                {
                    var dt = db.Query(@"
SELECT Id, Fecha, Nombre, Tipo, Total, NumRecibos, Estado, XmlPath
FROM REC_Remesas
WHERE EmpresaId=?
ORDER BY Fecha DESC, Id DESC
", AccessDb.P("@e", EmpresaIdSafe));

                    _gridRemesas.DataSource = dt;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Remesas", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BajaOperacionRemesa()
        {
            try
            {
                GuardRequiredEmpresa();

                if (_gridRemesas.CurrentRow == null)
                {
                    MessageBox.Show(this, "Selecciona una remesa.", "Baja operación", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var rv = _gridRemesas.CurrentRow.DataBoundItem as DataRowView;
                if (rv == null) return;

                long remesaId = 0;
                try { remesaId = Convert.ToInt64(rv["Id"]); } catch { }
                if (remesaId <= 0) return;

                if (MessageBox.Show(this,
                        $"Se anulará la remesa #{remesaId} y se desasignarán sus recibos (si están REMESADOS).\n\n¿Continuar?",
                        "Baja operación (ANULAR remesa)",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Warning) != DialogResult.Yes)
                    return;

                using (var db = OpenDbSmart())
                {
                    // Marcar remesa anulada
                    db.ExecuteNonQuery("UPDATE REC_Remesas SET Estado='ANULADA' WHERE EmpresaId=? AND Id=?",
                        AccessDb.P("@e", EmpresaIdSafe),
                        AccessDb.P("@id", remesaId));

                    // Desasignar recibos remesados (vuelven a EMITIDO)
                    db.ExecuteNonQuery(@"
UPDATE REC_Recibos
SET Estado='EMITIDO', RemesaId=NULL, FechaRemesa=NULL
WHERE EmpresaId=? AND RemesaId=? AND Estado='REMESADO'
", AccessDb.P("@e", EmpresaIdSafe), AccessDb.P("@r", remesaId));

                    MessageBox.Show(this, "Hecho.", "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }

                LoadRemesas();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Baja operación", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void PaseHistorico()
        {
            try
            {
                GuardRequiredEmpresa();
                var corte = _histCorte.Value.Date.AddDays(1).AddSeconds(-1);

                if (MessageBox.Show(this,
                        $"Se archivarán recibos con vencimiento <= {corte:d}.\n\n¿Continuar?",
                        "Pase histórico",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question) != DialogResult.Yes)
                    return;

                using (var db = OpenDbSmart())
                {
                    var n = db.ExecuteNonQuery(
                        "UPDATE REC_Recibos SET Archivado=TRUE, FechaArchivo=? WHERE EmpresaId=? AND Archivado=FALSE AND FechaVencimiento<=?",
                        AccessDb.P("@fa", DateTime.Now),
                        AccessDb.P("@e", EmpresaIdSafe),
                        AccessDb.P("@c", corte));

                    MessageBox.Show(this, $"Hecho. Archivados: {n}", "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Pase histórico", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
