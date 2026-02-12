// Archivo: Comercial/ComercialObjetivosStockForm.cs
using System;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using LEGYAS.Config;
using LEGYAS.Data;
using LEGYAS.Utils;

namespace LEGYAS.Comercial
{
    /// <summary>
    /// Objetivos y realizaciones + cálculo del stock y antigüedad.
    /// - Stock actual (por tramos de días)
    /// - Ventas del periodo (realización)
    /// - Objetivos (guardados en C_PARAMETROS por empresa)
    /// </summary>
    public partial class ComercialObjetivosStockForm : Form
    {
        private readonly DataGridView _grid = new DataGridView();
        private readonly DateTimePicker _dtpDesde = new DateTimePicker();
        private readonly DateTimePicker _dtpHasta = new DateTimePicker();

        private readonly NumericUpDown _numObjUnidades = new NumericUpDown();
        private readonly NumericUpDown _numObjImporte = new NumericUpDown();

        private readonly Button _btnGuardarObj = new Button();
        private readonly Button _btnCargar = new Button();
        private readonly Button _btnExcel = new Button();
        private readonly Button _btnPdf = new Button();
        private readonly Button _btnCerrar = new Button();
        private readonly Label _lblInfo = new Label();

        public ComercialObjetivosStockForm()
        {
            Text = "Comercial - Objetivos y realizaciones (stock y antigüedad)";
            StartPosition = FormStartPosition.CenterParent;
            Width = 1100;
            Height = 700;

            var top = new Panel { Dock = DockStyle.Top, Height = 70 };
            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 38 };

            _dtpDesde.Format = DateTimePickerFormat.Short;
            _dtpHasta.Format = DateTimePickerFormat.Short;

            _dtpDesde.Left = 10;
            _dtpDesde.Top = 10;
            _dtpDesde.Width = 110;

            _dtpHasta.Left = 130;
            _dtpHasta.Top = 10;
            _dtpHasta.Width = 110;

            var lblObjU = new Label { Text = "Objetivo unidades:", AutoSize = true, Left = 260, Top = 14 };
            _numObjUnidades.Left = 370;
            _numObjUnidades.Top = 10;
            _numObjUnidades.Width = 80;
            _numObjUnidades.Minimum = 0;
            _numObjUnidades.Maximum = 100000;

            var lblObjI = new Label { Text = "Objetivo importe:", AutoSize = true, Left = 470, Top = 14 };
            _numObjImporte.Left = 570;
            _numObjImporte.Top = 10;
            _numObjImporte.Width = 120;
            _numObjImporte.Minimum = 0;
            _numObjImporte.Maximum = 1000000000;
            _numObjImporte.DecimalPlaces = 2;
            _numObjImporte.ThousandsSeparator = true;

            _btnGuardarObj.Text = "Guardar objetivos";
            _btnGuardarObj.Left = 710;
            _btnGuardarObj.Top = 8;
            _btnGuardarObj.Width = 140;
            _btnGuardarObj.Click += (s, e) => SaveObjetivos();

            _btnCargar.Text = "Cargar";
            _btnCargar.Left = 10;
            _btnCargar.Top = 38;
            _btnCargar.Width = 110;
            _btnCargar.Click += (s, e) => LoadData();

            _btnExcel.Text = "Exportar Excel";
            _btnExcel.Left = 130;
            _btnExcel.Top = 38;
            _btnExcel.Width = 120;
            _btnExcel.Click += (s, e) => ExportExcel();

            _btnPdf.Text = "Exportar PDF";
            _btnPdf.Left = 260;
            _btnPdf.Top = 38;
            _btnPdf.Width = 110;
            _btnPdf.Click += (s, e) => ExportPdf();

            top.Controls.Add(_dtpDesde);
            top.Controls.Add(_dtpHasta);
            top.Controls.Add(lblObjU);
            top.Controls.Add(_numObjUnidades);
            top.Controls.Add(lblObjI);
            top.Controls.Add(_numObjImporte);
            top.Controls.Add(_btnGuardarObj);
            top.Controls.Add(_btnCargar);
            top.Controls.Add(_btnExcel);
            top.Controls.Add(_btnPdf);

            _grid.Dock = DockStyle.Fill;
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells;

            _lblInfo.Dock = DockStyle.Fill;
            _lblInfo.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;

            _btnCerrar.Text = "Cerrar";
            _btnCerrar.Width = 110;
            _btnCerrar.Dock = DockStyle.Right;
            _btnCerrar.Click += (s, e) => Close();

            bottom.Controls.Add(_lblInfo);
            bottom.Controls.Add(_btnCerrar);

            Controls.Add(_grid);
            Controls.Add(top);
            Controls.Add(bottom);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            var today = DateTime.Today;
            _dtpDesde.Value = new DateTime(today.Year, today.Month, 1);
            _dtpHasta.Value = today;

            LoadObjetivos();
            LoadData();
        }

        private int EmpresaIdSafe => (LEGYAS.AppState.EmpresaId > 0) ? LEGYAS.AppState.EmpresaId : 0;

        private static AccessDb OpenDbSmart()
        {
            if (DbSession.IsReady) return DbSession.OpenDb();
            return AccessDb.OpenMain();
        }

        private void LoadObjetivos()
        {
            try
            {
                using (var db = OpenDbSmart())
                {
                    var ps = new ParametrosService(db);
                    ps.Ensure();

                    _numObjUnidades.Value = ps.GetInt(EmpresaIdSafe, "COM_OBJ_UNIDADES", 0);
                    _numObjImporte.Value = ps.GetDecimal(EmpresaIdSafe, "COM_OBJ_IMPORTE", 0m);
                }
            }
            catch
            {
                // silencioso (no bloquea)
            }
        }

        private void SaveObjetivos()
        {
            try
            {
                using (var db = OpenDbSmart())
                {
                    var ps = new ParametrosService(db);
                    ps.Ensure();

                    ps.Set(EmpresaIdSafe, "COM_OBJ_UNIDADES", ((int)_numObjUnidades.Value).ToString());
                    ps.Set(EmpresaIdSafe, "COM_OBJ_IMPORTE", _numObjImporte.Value.ToString(CultureInfo.InvariantCulture));

                    MessageBox.Show(this, "Objetivos guardados.", "Comercial", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }

                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Guardar objetivos", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadData()
        {
            try
            {
                var desde = _dtpDesde.Value.Date;
                var hasta = _dtpHasta.Value.Date;

                using (var db = OpenDbSmart())
                {
                    ComercialBootstrap.Ensure(db);

                    // STOCK actual: excluye VENDIDO/BAJA
                    var v = db.Query(
                        "SELECT FechaEntrada, CosteCompra, Gastos, CosteTotal, Pvp " +
                        "FROM V_Vehiculos WHERE (Estado IS NULL OR Estado NOT IN ('VENDIDO','BAJA'))");

                    // Ventas periodo: usamos V_Operaciones.Tipo='VENTA'
                    var ops = db.Query(
                        "SELECT Fecha, Total, Margen FROM V_Operaciones " +
                        "WHERE (Tipo='VENTA' OR UCASE(Tipo)='VENTA') AND Fecha>=? AND Fecha<=?",
                        AccessDb.P("@p1", desde),
                        AccessDb.P("@p2", hasta.AddDays(1).AddSeconds(-1)));

                    // --- Construimos tabla resultado ---
                    var dt = new DataTable();
                    dt.Columns.Add("Seccion", typeof(string));
                    dt.Columns.Add("Categoria", typeof(string));
                    dt.Columns.Add("Unidades", typeof(int));
                    dt.Columns.Add("ValorCoste", typeof(decimal));
                    dt.Columns.Add("ValorPvp", typeof(decimal));
                    dt.Columns.Add("Importe", typeof(decimal));
                    dt.Columns.Add("Margen", typeof(decimal));

                    // STOCK por tramos
                    var today = DateTime.Today;
                    var buckets = new[]
                    {
                        new { Name="0-30 días", Min=0, Max=30 },
                        new { Name="31-60 días", Min=31, Max=60 },
                        new { Name="61-90 días", Min=61, Max=90 },
                        new { Name="91-180 días", Min=91, Max=180 },
                        new { Name="180+ días", Min=181, Max=int.MaxValue }
                    };

                    int stockTotal = 0;
                    decimal stockCoste = 0m;
                    decimal stockPvp = 0m;

                    foreach (var b in buckets)
                    {
                        int unidades = 0;
                        decimal sumC = 0m;
                        decimal sumP = 0m;

                        foreach (DataRow r in v.Rows)
                        {
                            var fEntrada = ToDate(r["FechaEntrada"]);
                            var dias = (fEntrada == DateTime.MinValue) ? 0 : (int)Math.Max(0, (today - fEntrada.Date).TotalDays);

                            if (dias < b.Min || dias > b.Max) continue;

                            var cCompra = ToDec(r["CosteCompra"]);
                            var gastos = ToDec(r["Gastos"]);
                            var cTotal = ToDec(r["CosteTotal"]);
                            if (cTotal <= 0m) cTotal = cCompra + gastos;

                            var pvp = ToDec(r["Pvp"]);

                            unidades++;
                            sumC += cTotal;
                            sumP += pvp;
                        }

                        stockTotal += unidades;
                        stockCoste += sumC;
                        stockPvp += sumP;

                        var row = dt.NewRow();
                        row["Seccion"] = "STOCK";
                        row["Categoria"] = b.Name;
                        row["Unidades"] = unidades;
                        row["ValorCoste"] = sumC;
                        row["ValorPvp"] = sumP;
                        row["Importe"] = 0m;
                        row["Margen"] = 0m;
                        dt.Rows.Add(row);
                    }

                    // Realizaciones (ventas)
                    int ventasU = ops.Rows.Count;
                    decimal ventasImp = 0m;
                    decimal ventasMar = 0m;

                    foreach (DataRow r in ops.Rows)
                    {
                        ventasImp += ToDec(r["Total"]);
                        ventasMar += ToDec(r["Margen"]);
                    }

                    var rowVentas = dt.NewRow();
                    rowVentas["Seccion"] = "REALIZACION";
                    rowVentas["Categoria"] = $"Ventas {desde:dd/MM/yyyy}-{hasta:dd/MM/yyyy}";
                    rowVentas["Unidades"] = ventasU;
                    rowVentas["ValorCoste"] = 0m;
                    rowVentas["ValorPvp"] = 0m;
                    rowVentas["Importe"] = ventasImp;
                    rowVentas["Margen"] = ventasMar;
                    dt.Rows.Add(rowVentas);

                    // Objetivos + % cumplimiento
                    var objU = (int)_numObjUnidades.Value;
                    var objI = (decimal)_numObjImporte.Value;

                    var pctU = (objU <= 0) ? 0m : (100m * ventasU / objU);
                    var pctI = (objI <= 0m) ? 0m : (100m * ventasImp / objI);

                    _grid.DataSource = dt;

                    _lblInfo.Text =
                        $"Stock: {stockTotal} uds | Coste: {stockCoste:N2} | PVP: {stockPvp:N2} || " +
                        $"Ventas periodo: {ventasU} uds | Importe: {ventasImp:N2} | Margen: {ventasMar:N2} || " +
                        $"Objetivos: {objU} uds ({pctU:N1}%) | {objI:N2}€ ({pctI:N1}%)";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Objetivos y realizaciones", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportExcel()
        {
            try
            {
                var dt = _grid.DataSource as DataTable;
                if (dt == null || dt.Rows.Count == 0) return;

                using (var sfd = new SaveFileDialog { Filter = "Excel|*.xlsx", FileName = "Objetivos_Stock_Comercial.xlsx" })
                {
                    if (sfd.ShowDialog(this) == DialogResult.OK)
                        ExcelExport.ExportDataTableToXlsx(dt, sfd.FileName, "ObjetivosStock");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Exportar Excel", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportPdf()
        {
            try
            {
                var dt = _grid.DataSource as DataTable;
                if (dt == null || dt.Rows.Count == 0) return;

                using (var sfd = new SaveFileDialog { Filter = "PDF|*.pdf", FileName = "Objetivos_Stock_Comercial.pdf" })
                {
                    if (sfd.ShowDialog(this) == DialogResult.OK)
                        PdfExport.ExportDataTableToPdf(dt, sfd.FileName, "Objetivos y Stock Comercial");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Exportar PDF", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static decimal ToDec(object v)
        {
            if (v == null || v == DBNull.Value) return 0m;
            decimal n;
            return decimal.TryParse(Convert.ToString(v), NumberStyles.Any, CultureInfo.InvariantCulture, out n)
                ? n
                : (decimal.TryParse(Convert.ToString(v), NumberStyles.Any, CultureInfo.CurrentCulture, out n) ? n : 0m);
        }

        private static DateTime ToDate(object v)
        {
            try { return (v == null || v == DBNull.Value) ? DateTime.MinValue : Convert.ToDateTime(v); }
            catch { return DateTime.MinValue; }
        }
    }
}
