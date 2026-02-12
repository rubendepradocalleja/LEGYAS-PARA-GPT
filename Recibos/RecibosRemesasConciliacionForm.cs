using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using LEGYAS.Core;
using LEGYAS.Tools;
using LEGYAS.UI.Empresas;

namespace LEGYAS.Recibos
{
    public partial class RecibosRemesasConciliacionForm : Form
    {
        private readonly Panel topEmpresa = new Panel();
        private readonly ComboBox cboEmpresa = new ComboBox();
        private readonly Button btnEmpresas = new Button();
        private readonly Label lblEmpresa = new Label();

        private readonly TabControl tabs = new TabControl();

        // Tab 1
        private readonly ComboBox cboBanco = new ComboBox();
        private readonly DateTimePicker dtDesde = new DateTimePicker();
        private readonly DateTimePicker dtHasta = new DateTimePicker();
        private readonly Button btnBuscarPend = new Button();
        private readonly Button btnCrearRemesa = new Button();
        private readonly Button btnExportCsvRemesa = new Button();
        private readonly DataGridView gridPend = new DataGridView();

        // Tab 2
        private readonly TextBox txtCsv = new TextBox();
        private readonly Button btnBrowseCsv = new Button();
        private readonly ComboBox cboColId = new ComboBox();
        private readonly ComboBox cboColEstado = new ComboBox();
        private readonly ComboBox cboColFecha = new ComboBox();
        private readonly ComboBox cboColImporte = new ComboBox();
        private readonly CheckBox chkContabilizar = new CheckBox();
        private readonly Button btnAplicarCsv = new Button();
        private readonly DataGridView gridCsv = new DataGridView();
        private CsvTable csv;

        // Tab 3
        private readonly DataGridView gridRemesas = new DataGridView();
        private readonly DataGridView gridRemesaLineas = new DataGridView();
        private readonly Button btnRefrescarRemesas = new Button();

        public RecibosRemesasConciliacionForm()
        {
            Text = "Remesas + Conciliación bancaria (CSV)";
            Width = 1200;
            Height = 780;
            StartPosition = FormStartPosition.CenterParent;

            // P0: Multiempresa
            MultiEmpresaBootstrap.Ensure();
            RecibosRemesasConciliacionService.EnsureSchema();

            BuildEmpresaBar();

            tabs.Dock = DockStyle.Fill;
            Controls.Add(tabs);

            BuildTabRemesar();
            BuildTabCsv();
            BuildTabRemesas();

            Load += (s, e) =>
            {
                LoadEmpresas();
                LoadBancos();
                RefreshRemesas();
                BuscarPendientes();
            };

            EmpresaContext.EmpresaChanged += id =>
            {
                try { BeginInvoke(new Action(() => { RefreshRemesas(); BuscarPendientes(); })); } catch { }
            };
        }

        private void BuildEmpresaBar()
        {
            topEmpresa.Dock = DockStyle.Top;
            topEmpresa.Height = 46;
            Controls.Add(topEmpresa);

            lblEmpresa.AutoSize = true;
            lblEmpresa.Left = 10;
            lblEmpresa.Top = 14;
            lblEmpresa.Text = "Empresa:";

            cboEmpresa.DropDownStyle = ComboBoxStyle.DropDownList;
            cboEmpresa.Left = 80;
            cboEmpresa.Top = 10;
            cboEmpresa.Width = 420;
            cboEmpresa.SelectedIndexChanged += (s, e) =>
            {
                if (cboEmpresa.SelectedValue == null || cboEmpresa.SelectedValue == DBNull.Value) return;
                var id = Convert.ToInt64(cboEmpresa.SelectedValue);
                EmpresaService.SetCurrentEmpresaId(id);
            };

            btnEmpresas.Text = "Gestionar empresas...";
            btnEmpresas.Left = 510;
            btnEmpresas.Top = 10;
            btnEmpresas.Width = 170;
            btnEmpresas.Click += (s, e) =>
            {
                using (var f = new EmpresasForm())
                    f.ShowDialog(this);

                LoadEmpresas();
            };

            topEmpresa.Controls.AddRange(new Control[] { lblEmpresa, cboEmpresa, btnEmpresas });
        }

        private void LoadEmpresas()
        {
            var dt = EmpresaService.GetEmpresas();
            cboEmpresa.DisplayMember = "Nombre";
            cboEmpresa.ValueMember = "Id";
            cboEmpresa.DataSource = dt;

            // seleccionar actual
            var current = EmpresaContext.EmpresaId;
            for (int i = 0; i < cboEmpresa.Items.Count; i++)
            {
                var drv = cboEmpresa.Items[i] as DataRowView;
                if (drv != null && drv["Id"] != DBNull.Value && Convert.ToInt64(drv["Id"]) == current)
                {
                    cboEmpresa.SelectedIndex = i;
                    break;
                }
            }
        }

        private void BuildTabRemesar()
        {
            var page = new TabPage("Crear Remesa");
            tabs.TabPages.Add(page);

            var top = new Panel { Dock = DockStyle.Top, Height = 56 };
            page.Controls.Add(top);

            cboBanco.DropDownStyle = ComboBoxStyle.DropDownList;
            cboBanco.Width = 320;
            cboBanco.Left = 10; cboBanco.Top = 16;

            dtDesde.Format = DateTimePickerFormat.Short;
            dtDesde.Left = 350; dtDesde.Top = 16; dtDesde.Width = 110;

            dtHasta.Format = DateTimePickerFormat.Short;
            dtHasta.Left = 470; dtHasta.Top = 16; dtHasta.Width = 110;

            btnBuscarPend.Text = "Buscar";
            btnBuscarPend.Left = 590; btnBuscarPend.Top = 14; btnBuscarPend.Width = 90;
            btnBuscarPend.Click += (s, e) => BuscarPendientes();

            btnCrearRemesa.Text = "Crear Remesa + Marcar REMESADO";
            btnCrearRemesa.Left = 690; btnCrearRemesa.Top = 14; btnCrearRemesa.Width = 250;
            btnCrearRemesa.Click += (s, e) => CrearRemesa();

            btnExportCsvRemesa.Text = "Exportar CSV (selección)";
            btnExportCsvRemesa.Left = 950; btnExportCsvRemesa.Top = 14; btnExportCsvRemesa.Width = 200;
            btnExportCsvRemesa.Click += (s, e) => ExportCsvSeleccion();

            top.Controls.AddRange(new Control[] { cboBanco, dtDesde, dtHasta, btnBuscarPend, btnCrearRemesa, btnExportCsvRemesa });

            gridPend.Dock = DockStyle.Fill;
            gridPend.AllowUserToAddRows = false;
            gridPend.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            gridPend.MultiSelect = true;
            page.Controls.Add(gridPend);

            InitGridPend();
        }

        private void InitGridPend()
        {
            gridPend.Columns.Clear();
            gridPend.AutoGenerateColumns = false;

            var colSel = new DataGridViewCheckBoxColumn { Name = "Sel", HeaderText = "", Width = 28 };
            gridPend.Columns.Add(colSel);

            gridPend.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Id", HeaderText = "Id", Width = 70 });
            gridPend.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "FechaVencimiento", HeaderText = "Vto", Width = 90 });
            gridPend.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Cliente", HeaderText = "Cliente", Width = 260 });
            gridPend.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Importe", HeaderText = "Importe", Width = 90 });
            gridPend.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "BancoId", HeaderText = "BancoId", Width = 80 });
            gridPend.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "FacturaId", HeaderText = "FacturaId", Width = 80 });
            gridPend.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Estado", HeaderText = "Estado", Width = 90 });
        }

        private void BuildTabCsv()
        {
            var page = new TabPage("Importar CSV (Cobros/Devoluciones)");
            tabs.TabPages.Add(page);

            var top = new Panel { Dock = DockStyle.Top, Height = 86 };
            page.Controls.Add(top);

            txtCsv.Left = 10; txtCsv.Top = 14; txtCsv.Width = 760;

            btnBrowseCsv.Text = "Examinar...";
            btnBrowseCsv.Left = 780; btnBrowseCsv.Top = 12; btnBrowseCsv.Width = 110;
            btnBrowseCsv.Click += (s, e) => BrowseCsv();

            cboColId.Left = 10; cboColId.Top = 48; cboColId.Width = 200; cboColId.DropDownStyle = ComboBoxStyle.DropDownList;
            cboColEstado.Left = 220; cboColEstado.Top = 48; cboColEstado.Width = 200; cboColEstado.DropDownStyle = ComboBoxStyle.DropDownList;
            cboColFecha.Left = 430; cboColFecha.Top = 48; cboColFecha.Width = 200; cboColFecha.DropDownStyle = ComboBoxStyle.DropDownList;
            cboColImporte.Left = 640; cboColImporte.Top = 48; cboColImporte.Width = 200; cboColImporte.DropDownStyle = ComboBoxStyle.DropDownList;

            chkContabilizar.Text = "Al cobrar: Cobrar + Contabilizar (si existe)";
            chkContabilizar.Left = 850; chkContabilizar.Top = 48; chkContabilizar.Width = 320;
            chkContabilizar.Checked = true;

            btnAplicarCsv.Text = "Aplicar CSV";
            btnAplicarCsv.Left = 900; btnAplicarCsv.Top = 12; btnAplicarCsv.Width = 180;
            btnAplicarCsv.Click += (s, e) => AplicarCsv();

            top.Controls.AddRange(new Control[] { txtCsv, btnBrowseCsv, btnAplicarCsv, cboColId, cboColEstado, cboColFecha, cboColImporte, chkContabilizar });

            gridCsv.Dock = DockStyle.Fill;
            gridCsv.AllowUserToAddRows = false;
            gridCsv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            page.Controls.Add(gridCsv);
        }

        private void BuildTabRemesas()
        {
            var page = new TabPage("Remesas (histórico)");
            tabs.TabPages.Add(page);

            var top = new Panel { Dock = DockStyle.Top, Height = 44 };
            page.Controls.Add(top);

            btnRefrescarRemesas.Text = "Refrescar";
            btnRefrescarRemesas.Left = 10; btnRefrescarRemesas.Top = 10; btnRefrescarRemesas.Width = 120;
            btnRefrescarRemesas.Click += (s, e) => RefreshRemesas();
            top.Controls.Add(btnRefrescarRemesas);

            var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 260 };
            page.Controls.Add(split);

            gridRemesas.Dock = DockStyle.Fill;
            gridRemesas.ReadOnly = true;
            gridRemesas.AllowUserToAddRows = false;
            gridRemesas.SelectionMode = DataGridViewSelectionMode.FullRowSelect;

            gridRemesaLineas.Dock = DockStyle.Fill;
            gridRemesaLineas.ReadOnly = true;
            gridRemesaLineas.AllowUserToAddRows = false;
            gridRemesaLineas.SelectionMode = DataGridViewSelectionMode.FullRowSelect;

            split.Panel1.Controls.Add(gridRemesas);
            split.Panel2.Controls.Add(gridRemesaLineas);

            gridRemesas.SelectionChanged += (s, e) => LoadLineasSeleccion();
        }

        private void LoadBancos()
        {
            var dt = RecibosRemesasConciliacionService.GetBancos();

            var table = dt.Copy();
            var row = table.NewRow();
            row["Id"] = DBNull.Value;
            row["Codigo"] = "";
            row["Nombre"] = "(Todos)";
            table.Rows.InsertAt(row, 0);

            cboBanco.DisplayMember = "Nombre";
            cboBanco.ValueMember = "Id";
            cboBanco.DataSource = table;

            dtDesde.Value = DateTime.Today.AddMonths(-1);
            dtHasta.Value = DateTime.Today.AddMonths(1);
        }

        private void BuscarPendientes()
        {
            long? bancoId = null;
            if (cboBanco.SelectedValue != null && cboBanco.SelectedValue != DBNull.Value)
                bancoId = Convert.ToInt64(cboBanco.SelectedValue);

            var dt = RecibosRemesasConciliacionService.GetRecibosPendientes(bancoId, dtDesde.Value.Date, dtHasta.Value.Date);
            gridPend.DataSource = dt;
        }

        private List<long> GetSelectedPendientes()
        {
            var ids = new List<long>();
            foreach (DataGridViewRow r in gridPend.Rows)
            {
                var sel = r.Cells["Sel"].Value;
                var isSel = sel != null && sel != DBNull.Value && Convert.ToBoolean(sel);
                if (!isSel) continue;

                if (r.Cells["Id"].Value == null || r.Cells["Id"].Value == DBNull.Value) continue;
                ids.Add(Convert.ToInt64(r.Cells["Id"].Value));
            }
            return ids;
        }

        private void CrearRemesa()
        {
            var ids = GetSelectedPendientes();
            if (ids.Count == 0)
            {
                MessageBox.Show("Selecciona recibos.", "Remesas", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            long? bancoId = null;
            if (cboBanco.SelectedValue != null && cboBanco.SelectedValue != DBNull.Value)
                bancoId = Convert.ToInt64(cboBanco.SelectedValue);

            var nombre = "REMESA " + DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            var remesaId = RecibosRemesasConciliacionService.CrearRemesa(bancoId, nombre, DateTime.Now, ids);

            MessageBox.Show("Remesa creada: " + remesaId + "\nRecibos marcados como REMESADO.", "OK",
                MessageBoxButtons.OK, MessageBoxIcon.Information);

            BuscarPendientes();
            RefreshRemesas();
            tabs.SelectedIndex = 2;
        }

        private void ExportCsvSeleccion()
        {
            var ids = GetSelectedPendientes();
            if (ids.Count == 0)
            {
                MessageBox.Show("Selecciona recibos.", "CSV", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (var sfd = new SaveFileDialog())
            {
                sfd.Filter = "CSV (*.csv)|*.csv";
                sfd.FileName = "remesa_seleccion_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".csv";
                if (sfd.ShowDialog(this) != DialogResult.OK) return;

                using (var sw = new StreamWriter(sfd.FileName))
                {
                    sw.WriteLine("IdRecibo;Estado;Fecha;Importe;Motivo");
                    foreach (var id in ids)
                        sw.WriteLine(id + ";COBRADO;" + DateTime.Today.ToString("yyyy-MM-dd") + ";;");
                }

                MessageBox.Show("CSV exportado (plantilla de retorno).", "OK",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void BrowseCsv()
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Filter = "CSV (*.csv)|*.csv|Todos (*.*)|*.*";
                if (ofd.ShowDialog(this) != DialogResult.OK) return;

                txtCsv.Text = ofd.FileName;

                csv = CsvSimple.Read(ofd.FileName);
                var dt = ToDataTable(csv);

                gridCsv.DataSource = dt;

                FillColumnPickers(csv.Headers);
            }
        }

        private void FillColumnPickers(string[] headers)
        {
            Action<ComboBox> fill = c =>
            {
                c.Items.Clear();
                foreach (var h in headers) c.Items.Add(h);
                if (c.Items.Count > 0) c.SelectedIndex = 0;
            };

            fill(cboColId);
            fill(cboColEstado);
            fill(cboColFecha);
            fill(cboColImporte);

            AutoPick(cboColId, headers, new[] { "idrecibo", "recibo", "id" });
            AutoPick(cboColEstado, headers, new[] { "estado", "status" });
            AutoPick(cboColFecha, headers, new[] { "fecha", "date" });
            AutoPick(cboColImporte, headers, new[] { "importe", "amount", "imp" });
        }

        private void AutoPick(ComboBox c, string[] headers, string[] keys)
        {
            for (int i = 0; i < headers.Length; i++)
            {
                var h = (headers[i] ?? "").Trim().ToLowerInvariant();
                foreach (var k in keys)
                {
                    if (h.Contains(k))
                    {
                        c.SelectedIndex = i;
                        return;
                    }
                }
            }
        }

        private void AplicarCsv()
        {
            if (csv == null)
            {
                MessageBox.Show("Carga un CSV primero.", "CSV", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var colId = (cboColId.SelectedItem != null) ? cboColId.SelectedItem.ToString() : "";
            var colEstado = (cboColEstado.SelectedItem != null) ? cboColEstado.SelectedItem.ToString() : "";
            var colFecha = (cboColFecha.SelectedItem != null) ? cboColFecha.SelectedItem.ToString() : "";

            int idxId = Array.IndexOf(csv.Headers, colId);
            int idxEstado = Array.IndexOf(csv.Headers, colEstado);
            int idxFecha = Array.IndexOf(csv.Headers, colFecha);
            int idxMotivo = Array.FindIndex(csv.Headers, h => string.Equals(h, "Motivo", StringComparison.OrdinalIgnoreCase));

            if (idxId < 0 || idxEstado < 0)
            {
                MessageBox.Show("Mapeo inválido (Id/Estado).", "CSV", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var cobrar = new List<long>();
            var impagar = new List<long>();

            foreach (var r in csv.Rows)
            {
                if (idxId >= r.Length) continue;
                var sId = (r[idxId] ?? "").Trim();
                long id;
                if (!long.TryParse(sId, out id)) continue;

                var est = (idxEstado < r.Length) ? (r[idxEstado] ?? "") : "";
                var norm = RecibosEstados.Normalize(est);

                if (norm == RecibosEstados.COBRADO) cobrar.Add(id);
                else if (norm == RecibosEstados.IMPAGADO) impagar.Add(id);
            }

            var fecha = DateTime.Now;
            foreach (var r in csv.Rows)
            {
                if (idxFecha < 0 || idxFecha >= r.Length) continue;
                var s = (r[idxFecha] ?? "").Trim();
                DateTime d;
                if (TryParseDate(s, out d)) { fecha = d; break; }
            }

            if (cobrar.Count > 0)
                RecibosCarteraActionInvoker.Cobrar(cobrar, null, fecha, chkContabilizar.Checked);

            if (impagar.Count > 0)
            {
                string motivo = "IMPAGO (CSV)";
                if (idxMotivo >= 0)
                {
                    foreach (var r in csv.Rows)
                    {
                        if (idxMotivo >= r.Length) continue;
                        var m = (r[idxMotivo] ?? "").Trim();
                        if (!string.IsNullOrEmpty(m)) { motivo = m; break; }
                    }
                }
                RecibosCarteraActionInvoker.MarcarImpagado(impagar, fecha, motivo);
            }

            MessageBox.Show("Aplicado.\nCobros: " + cobrar.Count + "\nImpagos: " + impagar.Count, "OK",
                MessageBoxButtons.OK, MessageBoxIcon.Information);

            BuscarPendientes();
            RefreshRemesas();
        }

        private bool TryParseDate(string s, out DateTime dt)
        {
            dt = DateTime.MinValue;
            if (string.IsNullOrWhiteSpace(s)) return false;

            if (DateTime.TryParse(s, CultureInfo.CurrentCulture, DateTimeStyles.None, out dt)) return true;
            if (DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt)) return true;

            return false;
        }

        private void RefreshRemesas()
        {
            gridRemesas.DataSource = RecibosRemesasConciliacionService.ListRemesas();
        }

        private void LoadLineasSeleccion()
        {
            if (gridRemesas.SelectedRows.Count == 0) return;
            var r = gridRemesas.SelectedRows[0];
            if (r.Cells["Id"].Value == null || r.Cells["Id"].Value == DBNull.Value) return;

            var id = Convert.ToInt64(r.Cells["Id"].Value);
            gridRemesaLineas.DataSource = RecibosRemesasConciliacionService.GetRemesaLineas(id);
        }

        private DataTable ToDataTable(CsvTable t)
        {
            var dt = new DataTable();
            foreach (var h in t.Headers) dt.Columns.Add(h);

            foreach (var r in t.Rows)
            {
                var row = dt.NewRow();
                for (int i = 0; i < t.Headers.Length; i++)
                    row[i] = i < r.Length ? (object)(r[i] ?? "") : "";
                dt.Rows.Add(row);
            }

            return dt;
        }
    }
}
