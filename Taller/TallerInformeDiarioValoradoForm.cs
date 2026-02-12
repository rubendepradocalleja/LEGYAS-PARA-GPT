using System;
using System.Data;
using System.Linq;
using System.Windows.Forms;
using LEGYAS.Data;
using LEGYAS.Tools.Export;

namespace LEGYAS.Taller
{
    public sealed class TallerInformeDiarioValoradoForm : Form
    {
        private DateTimePicker dtDesde, dtHasta;
        private ComboBox cboEstado, cboTipo, cboActividad;
        private Button btnBuscar, btnCsv, btnPdf;
        private TabControl tabs;
        private DataGridView gridDetalle, gridResumen;
        private Label lblTotales;

        public TallerInformeDiarioValoradoForm()
        {
            Text = "Taller - Informe diario de actividad (valorado)";
            Width = 1200;
            Height = 800;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Load += (s, e) =>
            {
                dtDesde.Value = DateTime.Today.AddDays(-30);
                dtHasta.Value = DateTime.Today;
                LoadCombos();
                Buscar();
            };
        }

        private void BuildUi()
        {
            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(8), AutoSize = false };

            top.Controls.Add(new Label { Text = "Desde", AutoSize = true, Padding = new Padding(0, 8, 6, 0) });
            dtDesde = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short };
            top.Controls.Add(dtDesde);

            top.Controls.Add(new Label { Text = "Hasta", AutoSize = true, Padding = new Padding(12, 8, 6, 0) });
            dtHasta = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short };
            top.Controls.Add(dtHasta);

            top.Controls.Add(new Label { Text = "Estado", AutoSize = true, Padding = new Padding(12, 8, 6, 0) });
            cboEstado = new ComboBox { Width = 140, DropDownStyle = ComboBoxStyle.DropDownList };
            top.Controls.Add(cboEstado);

            top.Controls.Add(new Label { Text = "Tipo", AutoSize = true, Padding = new Padding(12, 8, 6, 0) });
            cboTipo = new ComboBox { Width = 160, DropDownStyle = ComboBoxStyle.DropDownList };
            top.Controls.Add(cboTipo);

            top.Controls.Add(new Label { Text = "Actividad", AutoSize = true, Padding = new Padding(12, 8, 6, 0) });
            cboActividad = new ComboBox { Width = 160, DropDownStyle = ComboBoxStyle.DropDownList };
            top.Controls.Add(cboActividad);

            btnBuscar = new Button { Text = "Buscar", Width = 90, Height = 28, Margin = new Padding(12, 6, 0, 0) };
            btnBuscar.Click += (s, e) => Buscar();
            top.Controls.Add(btnBuscar);

            btnCsv = new Button { Text = "Export CSV", Width = 110, Height = 28, Margin = new Padding(10, 6, 0, 0) };
            btnCsv.Click += (s, e) => ExportActualCsv();
            top.Controls.Add(btnCsv);

            btnPdf = new Button { Text = "Export PDF", Width = 110, Height = 28, Margin = new Padding(6, 6, 0, 0) };
            btnPdf.Click += (s, e) => ExportActualPdf();
            top.Controls.Add(btnPdf);

            lblTotales = new Label { Dock = DockStyle.Bottom, Height = 28, Padding = new Padding(8), TextAlign = System.Drawing.ContentAlignment.MiddleLeft };

            tabs = new TabControl { Dock = DockStyle.Fill };

            gridDetalle = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells };
            gridResumen = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells };

            var tp1 = new TabPage("Detalle") { Padding = new Padding(6) };
            tp1.Controls.Add(gridDetalle);

            var tp2 = new TabPage("Resumen") { Padding = new Padding(6) };
            tp2.Controls.Add(gridResumen);

            tabs.TabPages.Add(tp1);
            tabs.TabPages.Add(tp2);

            Controls.Add(tabs);
            Controls.Add(lblTotales);
            Controls.Add(top);

            // Layout persistente (derecho sobre tabla)
            ExportUi.AttachLayoutMenu(gridDetalle, "TALLER.DIARIO.DETALLE");
            ExportUi.AttachLayoutMenu(gridResumen, "TALLER.DIARIO.RESUMEN");
        }

        private void LoadCombos()
        {
            cboEstado.Items.Clear();
            cboTipo.Items.Clear();
            cboActividad.Items.Clear();

            cboEstado.Items.Add("Todos");
            cboEstado.Items.Add("ABIERTA");
            cboEstado.Items.Add("EN_CURSO");
            cboEstado.Items.Add("CERRADA");
            cboEstado.Items.Add("FACTURADA");
            cboEstado.SelectedIndex = 0;

            cboTipo.Items.Add("Todos");
            cboTipo.SelectedIndex = 0;

            cboActividad.Items.Add("Todos");
            cboActividad.SelectedIndex = 0;

            // Si existen columnas TipoOrden / Actividad, cargamos valores distintos
            try
            {
                var path = AppDb.ResolveMainDbPath();
                using (var db = new AccessDb(path))
                {
                    try { TallerBootstrap.Ensure(db); } catch { }

                    int emp = AppState.EmpresaId;

                    // TipoOrden
                    try
                    {
                        var dtTipo = db.Query("SELECT DISTINCT TipoOrden FROM TL_Ordenes WHERE EmpresaId=? AND TipoOrden Is Not Null AND TipoOrden<>''",
                            AccessDb.P("@p1", emp));
                        foreach (DataRow r in dtTipo.Rows)
                            cboTipo.Items.Add(Convert.ToString(r[0]) ?? "");
                    }
                    catch { }

                    // Actividad
                    try
                    {
                        var dtAct = db.Query("SELECT DISTINCT Actividad FROM TL_Ordenes WHERE EmpresaId=? AND Actividad Is Not Null AND Actividad<>''",
                            AccessDb.P("@p1", emp));
                        foreach (DataRow r in dtAct.Rows)
                            cboActividad.Items.Add(Convert.ToString(r[0]) ?? "");
                    }
                    catch { }
                }
            }
            catch { }
        }

        private void Buscar()
        {
            int emp = AppState.EmpresaId;
            if (emp <= 0)
            {
                MessageBox.Show("Selecciona una empresa primero.", "LEGYAS");
                return;
            }

            var d1 = dtDesde.Value.Date;
            var d2 = dtHasta.Value.Date.AddDays(1).AddSeconds(-1);

            var estado = (cboEstado.SelectedItem ?? "Todos").ToString();
            var tipo = (cboTipo.SelectedItem ?? "Todos").ToString();
            var act = (cboActividad.SelectedItem ?? "Todos").ToString();

            try
            {
                var path = AppDb.ResolveMainDbPath();
                using (var db = new AccessDb(path))
                {
                    try { TallerBootstrap.Ensure(db); } catch { }

                    // Query robusta (si no existen columnas, no filtra por ellas)
                    var sql =
                        "SELECT Id, FechaApertura, FechaCierre, Estado, " +
                        "TipoOrden, Actividad, " +
                        "Serie, Numero, ClienteNombre, VehiculoMatricula, VehiculoModelo, Km, " +
                        "TotalMO, TotalMAT, Total " +
                        "FROM TL_Ordenes " +
                        "WHERE EmpresaId=? AND FechaApertura BETWEEN ? AND ?";

                    var ps = new System.Collections.Generic.List<System.Data.OleDb.OleDbParameter>
                    {
                        AccessDb.P("@p1", emp),
                        AccessDb.P("@p2", d1),
                        AccessDb.P("@p3", d2)
                    };

                    if (estado != "Todos")
                    {
                        sql += " AND Estado=?";
                        ps.Add(AccessDb.P("@p4", estado));
                    }

                    // TipoOrden
                    if (tipo != "Todos")
                    {
                        sql += " AND TipoOrden=?";
                        ps.Add(AccessDb.P("@p5", tipo));
                    }

                    // Actividad
                    if (act != "Todos")
                    {
                        sql += " AND Actividad=?";
                        ps.Add(AccessDb.P("@p6", act));
                    }

                    sql += " ORDER BY FechaApertura DESC, Id DESC";

                    DataTable dt;
                    try
                    {
                        dt = db.Query(sql, ps.ToArray());
                    }
                    catch
                    {
                        // fallback si TipoOrden/Actividad no existen
                        var sql2 =
                            "SELECT Id, FechaApertura, FechaCierre, Estado, Serie, Numero, ClienteNombre, VehiculoMatricula, VehiculoModelo, Km, TotalMO, TotalMAT, Total " +
                            "FROM TL_Ordenes WHERE EmpresaId=? AND FechaApertura BETWEEN ? AND ? " +
                            (estado != "Todos" ? "AND Estado=? " : "") +
                            "ORDER BY FechaApertura DESC, Id DESC";

                        var ps2 = new System.Collections.Generic.List<System.Data.OleDb.OleDbParameter>
                        {
                            AccessDb.P("@p1", emp),
                            AccessDb.P("@p2", d1),
                            AccessDb.P("@p3", d2)
                        };
                        if (estado != "Todos") ps2.Add(AccessDb.P("@p4", estado));

                        dt = db.Query(sql2, ps2.ToArray());
                    }

                    gridDetalle.DataSource = dt;

                    // Totales
                    decimal sumMo = 0m, sumMat = 0m, sumTot = 0m;
                    foreach (DataRow r in dt.Rows)
                    {
                        sumMo += ToDec(r, "TotalMO");
                        sumMat += ToDec(r, "TotalMAT");
                        sumTot += ToDec(r, "Total");
                    }
                    lblTotales.Text = $"Total MO: {sumMo:0.00}   Total MAT: {sumMat:0.00}   TOTAL: {sumTot:0.00}   (registros: {dt.Rows.Count})";

                    // Resumen por Estado / Tipo / Actividad (si existen)
                    var resumen = BuildResumen(dt);
                    gridResumen.DataSource = resumen;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Taller - Informe diario", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportActualCsv()
        {
            if (tabs.SelectedTab != null && tabs.SelectedTab.Text == "Resumen")
                ExportUi.ExportGridToCsv(this, gridResumen, "taller_resumen", "TALLER.DIARIO.RESUMEN");
            else
                ExportUi.ExportGridToCsv(this, gridDetalle, "taller_diario_detalle", "TALLER.DIARIO.DETALLE");
        }

        private void ExportActualPdf()
        {
            var sub = $"EmpresaId={AppState.EmpresaId}  {dtDesde.Value:dd/MM/yyyy} - {dtHasta.Value:dd/MM/yyyy}";
            if (tabs.SelectedTab != null && tabs.SelectedTab.Text == "Resumen")
                ExportUi.ExportGridToPdf(this, gridResumen, "Taller - Informe diario (Resumen)", "taller_resumen", "TALLER.DIARIO.RESUMEN", sub);
            else
                ExportUi.ExportGridToPdf(this, gridDetalle, "Taller - Informe diario (Detalle)", "taller_diario_detalle", "TALLER.DIARIO.DETALLE", sub);
        }

        private static DataTable BuildResumen(DataTable dt)
        {
            var res = new DataTable("Resumen");
            res.Columns.Add("Grupo", typeof(string));
            res.Columns.Add("Clave", typeof(string));
            res.Columns.Add("TotalMO", typeof(decimal));
            res.Columns.Add("TotalMAT", typeof(decimal));
            res.Columns.Add("Total", typeof(decimal));

            void AddGroup(string grupo, string colName)
            {
                if (!dt.Columns.Contains(colName)) return;

                var groups = dt.Rows
                    .Cast<DataRow>()
                    .GroupBy(r => (r[colName] == DBNull.Value ? "" : Convert.ToString(r[colName]) ?? "").Trim())
                    .OrderBy(g => g.Key);

                foreach (var g in groups)
                {
                    decimal mo = 0m, mat = 0m, tot = 0m;
                    foreach (var r in g)
                    {
                        mo += ToDec(r, "TotalMO");
                        mat += ToDec(r, "TotalMAT");
                        tot += ToDec(r, "Total");
                    }

                    var nr = res.NewRow();
                    nr["Grupo"] = grupo;
                    nr["Clave"] = string.IsNullOrWhiteSpace(g.Key) ? "(vacío)" : g.Key;
                    nr["TotalMO"] = mo;
                    nr["TotalMAT"] = mat;
                    nr["Total"] = tot;
                    res.Rows.Add(nr);
                }
            }

            AddGroup("Estado", "Estado");
            AddGroup("Tipo", "TipoOrden");
            AddGroup("Actividad", "Actividad");

            return res;
        }
        private static decimal ToDec(DataRow r, string col)
        {
            try
            {
                if (r.Table.Columns.Contains(col) && r[col] != DBNull.Value)
                    return Convert.ToDecimal(r[col]);
            }
            catch { }
            return 0m;
        }
    }
}
