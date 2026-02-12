using System;
using System.Data;
using System.Windows.Forms;

using LEGYAS.Bancos;
using LEGYAS.Contabilidad;
using LEGYAS.Data;
using LEGYAS.Tools.Export;

namespace LEGYAS.Recibos
{
    // IMPORTANTE: tiene que ser partial porque existe RecibosListadoForm.Designer.cs
    public partial class RecibosListadoForm : Form
    {
        private readonly RecibosListadoTipo _tipo;

        // Controles (nombres "raros" para no chocar con los del Designer)
        private DataGridView br_grid;
        private ComboBox br_cboEstado;
        private DateTimePicker br_dtDesde;
        private DateTimePicker br_dtHasta;
        private CheckBox br_chkSoloVencidos;
        private Button br_btnBuscar;

        private ComboBox br_cboBanco;
        private Button br_btnBancos;
        private Button br_btnAsignarBanco;

        private Button br_btnCobrar;
        private Button br_btnCobrarCont;
        private Button br_btnContabilizar;
        private Button br_btnImpagado;
        private Button br_btnPendiente;
        private Button br_btnAnular;
        private Button br_btnExport;
        private Button br_btnExportPdf;
        private Button br_btnPrintReciboPdf; // ya declarado

        public RecibosListadoForm() : this(ParseTipoOrDefault("TODOS")) { }

        public RecibosListadoForm(RecibosListadoTipo tipo)
        {
            _tipo = tipo;

            Text = "Cartera de Recibos (Circuito REAL)";
            Width = 1300;
            Height = 720;
            StartPosition = FormStartPosition.CenterScreen;

            BuildUi();

            Load += (s, e) =>
            {
                try
                {
                    using (var db = OpenDb())
                        RecibosBootstrap.Ensure(db);

                    LoadBancos();
                    PresetTipo();
                    Buscar();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, "Recibos", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
        }

        // =========================================================
        // UI
        // =========================================================

        private void BuildUi()
        {
            var top = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 72,
                Padding = new Padding(8),
                AutoScroll = true,
                WrapContents = false
            };

            br_cboEstado = new ComboBox { Width = 140, DropDownStyle = ComboBoxStyle.DropDownList };
            br_cboEstado.Items.Add("TODOS");
            br_cboEstado.Items.Add("PENDIENTE");
            br_cboEstado.Items.Add("EMITIDO");
            br_cboEstado.Items.Add("COBRADO");
            br_cboEstado.Items.Add("IMPAGADO");
            br_cboEstado.Items.Add("ANULADO");
            br_cboEstado.SelectedIndex = 0;

            br_dtDesde = new DateTimePicker { Width = 140, Format = DateTimePickerFormat.Short };
            br_dtHasta = new DateTimePicker { Width = 140, Format = DateTimePickerFormat.Short };
            br_dtDesde.Value = DateTime.Today.AddMonths(-2);
            br_dtHasta.Value = DateTime.Today.AddMonths(2);

            br_chkSoloVencidos = new CheckBox { Text = "Solo vencidos", AutoSize = true };

            br_btnBuscar = new Button { Text = "Buscar", Width = 100 };
            br_btnBuscar.Click += (s, e) => Buscar();

            br_cboBanco = new ComboBox { Width = 240, DropDownStyle = ComboBoxStyle.DropDownList };

            br_btnBancos = new Button { Text = "Bancos...", Width = 100 };
            br_btnBancos.Click += (s, e) =>
            {
                try
                {
                    using (var db = OpenDb())
                    {
                        var f = new BancosForm(db);
                        f.ShowDialog(this);
                    }
                    LoadBancos();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, "Bancos", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };

            br_btnAsignarBanco = new Button { Text = "Asignar banco a selección", Width = 190 };
            br_btnAsignarBanco.Click += (s, e) => AsignarBancoSeleccion();

            br_btnCobrar = new Button { Text = "Cobrar", Width = 100 };
            br_btnCobrar.Click += (s, e) => CobrarSeleccion(false);

            br_btnCobrarCont = new Button { Text = "Cobrar + Contabilizar", Width = 170 };
            br_btnCobrarCont.Click += (s, e) => CobrarSeleccion(true);

            br_btnContabilizar = new Button { Text = "Contabilizar selección", Width = 160 };
            br_btnContabilizar.Click += (s, e) => ContabilizarSeleccion();

            br_btnImpagado = new Button { Text = "Marcar IMPAGADO", Width = 140 };
            br_btnImpagado.Click += (s, e) => CambiarEstadoSeleccion("IMPAGADO");

            br_btnPendiente = new Button { Text = "Marcar PENDIENTE", Width = 150 };
            br_btnPendiente.Click += (s, e) => CambiarEstadoSeleccion("PENDIENTE");

            br_btnAnular = new Button { Text = "Anular", Width = 90 };
            br_btnAnular.Click += (s, e) => CambiarEstadoSeleccion("ANULADO");

            br_btnExport = new Button { Text = "Export CSV", Width = 110 };
            br_btnExport.Click += (s, e) => ExportCsv();

            br_btnExportPdf = new Button { Text = "Export PDF", Width = 110 };

            br_btnPrintReciboPdf = new Button { Text = "Imprimir recibo(s)", Width = 140 };
            br_btnPrintReciboPdf.Click += (s, e) => ImprimirReciboSeleccion(); // <-- Añadido
            br_btnExportPdf.Click += (s, e) =>
                ExportUi.ExportGridToPdf(
                    this,
                    br_grid,
                    "Recibos - Cartera",
                    "recibos_cartera",
                    "RECIBOS.CARTERA",
                    $"EmpresaId={AppState.EmpresaId}"
                );

            top.Controls.Add(new Label { Text = "Estado:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            top.Controls.Add(br_cboEstado);

            top.Controls.Add(new Label { Text = "Desde:", AutoSize = true, Padding = new Padding(10, 8, 0, 0) });
            top.Controls.Add(br_dtDesde);

            top.Controls.Add(new Label { Text = "Hasta:", AutoSize = true, Padding = new Padding(10, 8, 0, 0) });
            top.Controls.Add(br_dtHasta);

            top.Controls.Add(br_chkSoloVencidos);
            top.Controls.Add(br_btnBuscar);

            top.Controls.Add(new Label { Text = "Banco:", AutoSize = true, Padding = new Padding(14, 8, 0, 0) });
            top.Controls.Add(br_cboBanco);
            top.Controls.Add(br_btnBancos);
            top.Controls.Add(br_btnAsignarBanco);

            top.Controls.Add(br_btnCobrar);
            top.Controls.Add(br_btnCobrarCont);
            top.Controls.Add(br_btnContabilizar);
            top.Controls.Add(br_btnImpagado);
            top.Controls.Add(br_btnPendiente);
            top.Controls.Add(br_btnAnular);
            top.Controls.Add(br_btnExport);
            top.Controls.Add(br_btnExportPdf);
            top.Controls.Add(br_btnPrintReciboPdf);

            br_grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AutoGenerateColumns = true,
                AllowUserToAddRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = true
            };

            // ✅ Layout (click derecho: guardar/aplicar)
            ExportUi.AttachLayoutMenu(br_grid, "RECIBOS.CARTERA");

            Controls.Add(br_grid);
            Controls.Add(top);
        }

        // =========================================================
        // Tipo (sin depender de nombres del enum)
        // =========================================================

        private static RecibosListadoTipo ParseTipoOrDefault(string name)
        {
            try
            {
                RecibosListadoTipo t;
                if (Enum.TryParse(name, true, out t))
                    return t;
            }
            catch { }
            return default(RecibosListadoTipo);
        }

        private bool IsTipo(params string[] names)
        {
            foreach (var n in names)
            {
                try
                {
                    RecibosListadoTipo t;
                    if (Enum.TryParse(n, true, out t) && _tipo.Equals(t))
                        return true;
                }
                catch { }
            }
            return false;
        }

        private void PresetTipo()
        {
            if (IsTipo("PENDIENTES", "PENDIENTE"))
                br_cboEstado.SelectedItem = "PENDIENTE";
            else if (IsTipo("IMPAGADOS", "IMPAGADO"))
                br_cboEstado.SelectedItem = "IMPAGADO";
            else if (IsTipo("COBRADOS", "COBRADO"))
                br_cboEstado.SelectedItem = "COBRADO";
            else if (IsTipo("VENCIDOS", "VENCIDO"))
            {
                br_cboEstado.SelectedItem = "TODOS";
                br_chkSoloVencidos.Checked = true;
            }
        }

        // =========================================================
        // Bancos
        // =========================================================

        private void LoadBancos()
        {
            try
            {
                using (var db = OpenDb())
                {
                    RecibosBootstrap.Ensure(db);

                    var dt = db.Query("SELECT Id, (IIF(Codigo IS NULL,'',Codigo) & ' - ' & Nombre) AS Nombre FROM B_Bancos ORDER BY Nombre");

                    var dt2 = dt.Clone();
                    var r0 = dt2.NewRow();
                    r0["Id"] = 0;
                    r0["Nombre"] = "— (sin banco) —";
                    dt2.Rows.Add(r0);
                    foreach (DataRow r in dt.Rows) dt2.ImportRow(r);

                    br_cboBanco.DataSource = dt2;
                    br_cboBanco.DisplayMember = "Nombre";
                    br_cboBanco.ValueMember = "Id";
                    br_cboBanco.SelectedValue = 0;
                }
            }
            catch { }
        }

        // =========================================================
        // Query cartera REAL (REC_Recibos)
        // =========================================================

        private void Buscar()
        {
            using (var db = OpenDb())
            {
                RecibosBootstrap.Ensure(db);

                int empresaId = AppState.EmpresaId;
                var where = "r.EmpresaId=" + empresaId;

                var estado = Convert.ToString(br_cboEstado.SelectedItem) ?? "TODOS";
                if (!string.Equals(estado, "TODOS", StringComparison.OrdinalIgnoreCase))
                    where += " AND UCASE(r.Estado)='" + estado.Replace("'", "''").ToUpperInvariant() + "'";

                var d1 = br_dtDesde.Value.Date;
                var d2 = br_dtHasta.Value.Date;
                where += " AND r.FechaVencimiento>=#" + d1.ToString("yyyy-MM-dd") + "# AND r.FechaVencimiento<=#" + d2.ToString("yyyy-MM-dd") + "#";

                if (br_chkSoloVencidos.Checked)
                    where += " AND r.FechaVencimiento<#" + DateTime.Today.ToString("yyyy-MM-dd") + "# AND (UCASE(r.Estado) <> 'COBRADO') AND (UCASE(r.Estado) <> 'ANULADO')";

                if (IsTipo("IMPAGADOS", "IMPAGADO"))
                    where += " AND UCASE(r.Estado)='IMPAGADO'";

                var sql =
                    "SELECT r.Id, r.Serie, r.Numero, r.FechaEmision, r.FechaVencimiento, " +
                    "r.Cliente, r.Importe, r.Estado, r.FacturaId, r.PreAsientoId, r.AsientoId, " +
                    "r.BancoId, b.Nombre AS Banco, r.Banco AS BancoTexto, r.Domiciliado, r.FechaCobro, r.Concepto " +
                    "FROM REC_Recibos r " +
                    "LEFT JOIN B_Bancos b ON b.Id=r.BancoId " +
                    "WHERE " + where + " " +
                    "ORDER BY r.FechaVencimiento DESC, r.Id DESC";

                br_grid.DataSource = db.Query(sql);
            }
        }

        // =========================================================
        // Selección
        // =========================================================

        private long[] SelectedIds()
        {
            if (br_grid.SelectedRows == null || br_grid.SelectedRows.Count == 0)
            {
                if (br_grid.CurrentRow == null) return new long[0];
                try
                {
                    var id0 = Convert.ToInt64(br_grid.CurrentRow.Cells["Id"].Value);
                    return (id0 > 0) ? new long[] { id0 } : new long[0];
                }
                catch { return new long[0]; }
            }

            var list = new System.Collections.Generic.List<long>();
            foreach (DataGridViewRow rr in br_grid.SelectedRows)
            {
                try
                {
                    var id = Convert.ToInt64(rr.Cells["Id"].Value);
                    if (id > 0) list.Add(id);
                }
                catch { }
            }
            return list.ToArray();
        }

        private void AsignarBancoSeleccion()
        {
            var ids = SelectedIds();
            if (ids.Length == 0)
            {
                MessageBox.Show(this, "Selecciona uno o varios recibos.", "Banco", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            long bancoId = 0;
            try { bancoId = Convert.ToInt64(br_cboBanco.SelectedValue); } catch { bancoId = 0; }

            if (MessageBox.Show(this, "Asignar banco (Id=" + bancoId + ") a " + ids.Length + " recibo(s)?",
                    "Asignar banco", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            using (var db = OpenDb())
            {
                var rs = new RecibosService(db);
                rs.SetBancoBulk(ids, bancoId);
            }

            Buscar();
        }

        // =========================================================
        // Cobro + Contabilización
        // =========================================================

        private void CobrarSeleccion(bool contabilizar)
        {
            var ids = SelectedIds();
            if (ids.Length == 0)
            {
                MessageBox.Show(this, "Selecciona uno o varios recibos.", "Cobrar", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var msg = contabilizar
                ? ("Cobrar y CONTABILIZAR " + ids.Length + " recibo(s)?")
                : ("Cobrar " + ids.Length + " recibo(s) y generar pre-asiento?");
            if (MessageBox.Show(this, msg, "Cobros masivos", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            int okCobro = 0;
            int okCont = 0;

            using (var db = OpenDb())
            {
                var rs = new RecibosService(db);
                var cont = new ContabilizacionService(db);

                foreach (var id in ids)
                {
                    long preId = 0;
                    try
                    {
                        preId = rs.CobrarRecibo(id, DateTime.Today);
                        if (preId > 0) okCobro++;
                    }
                    catch { }

                    if (contabilizar && preId > 0)
                    {
                        try
                        {
                            cont.ContabilizarPreAsiento(preId);
                            okCont++;
                        }
                        catch { }
                    }
                }
            }

            Buscar();
            MessageBox.Show(this,
                contabilizar ? ("Cobros: " + okCobro + " / Contabilizados: " + okCont) : ("Cobros: " + okCobro),
                "Cobros masivos",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private void ContabilizarSeleccion()
        {
            if (br_grid.SelectedRows == null || br_grid.SelectedRows.Count == 0)
            {
                MessageBox.Show(this, "Selecciona uno o varios recibos.", "Contabilizar", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (MessageBox.Show(this, "Contabilizar pre-asientos de los recibos seleccionados?",
                    "Contabilizar", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            int ok = 0, skip = 0;

            using (var db = OpenDb())
            {
                var cont = new ContabilizacionService(db);

                foreach (DataGridViewRow rr in br_grid.SelectedRows)
                {
                    long preId = 0;
                    long asientoId = 0;

                    try { preId = Convert.ToInt64(rr.Cells["PreAsientoId"].Value); } catch { preId = 0; }
                    try { asientoId = Convert.ToInt64(rr.Cells["AsientoId"].Value); } catch { asientoId = 0; }

                    if (asientoId > 0 || preId <= 0) { skip++; continue; }

                    try
                    {
                        cont.ContabilizarPreAsiento(preId);
                        ok++;
                    }
                    catch { }
                }
            }

            Buscar();
            MessageBox.Show(this, "Contabilizados: " + ok + " (omitidos: " + skip + ")", "Contabilizar",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void CambiarEstadoSeleccion(string estado)
        {
            var ids = SelectedIds();
            if (ids.Length == 0)
            {
                MessageBox.Show(this, "Selecciona uno o varios recibos.", "Estado", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (MessageBox.Show(this, "Cambiar estado a " + estado + " en " + ids.Length + " recibo(s)?",
                    "Estado", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            using (var db = OpenDb())
            {
                var rs = new RecibosService(db);

                foreach (var id in ids)
                {
                    try
                    {
                        if (estado == "IMPAGADO") rs.MarcarImpagado(id);
                        else if (estado == "PENDIENTE") rs.MarcarPendiente(id);
                        else if (estado == "ANULADO") rs.AnularRecibo(id);
                        else
                        {
                            db.ExecuteNonQuery("UPDATE REC_Recibos SET Estado=? WHERE Id=?",
                                AccessDb.P("@p1", estado),
                                AccessDb.P("@p2", id));
                        }
                    }
                    catch { }
                }
            }

            Buscar();
        }

        // =========================================================
        // Export
        // =========================================================

        
        private void ImprimirReciboSeleccion()
        {
            var ids = SelectedIds();
            if (ids == null || ids.Length == 0)
            {
                MessageBox.Show(this, "Selecciona al menos un recibo.", "Imprimir", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var sfd = new SaveFileDialog
            {
                Filter = "PDF (*.pdf)|*.pdf",
                FileName = ids.Length == 1 ? "recibo.pdf" : "recibos.pdf"
            })
            {
                if (sfd.ShowDialog(this) != DialogResult.OK) return;

                try
                {
                    using (var db = OpenDb())
                    {
                        RecibosBootstrap.Ensure(db);
                        ReciboPrintService.ExportRecibosPdf(db, ids, sfd.FileName);
                    }

                    MessageBox.Show(this, "PDF generado.", "Imprimir", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, "Imprimir", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

private void ExportCsv()
        {
            ExportUi.ExportGridToCsv(this, br_grid, "recibos_cartera", "RECIBOS.CARTERA");
        }

        // =========================================================
        // DB
        // =========================================================

        private AccessDb OpenDb()
        {
            var path = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(path))
                throw new InvalidOperationException("No se encuentra la base de datos.");
            return new AccessDb(path);
        }
    }
}
