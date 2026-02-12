// Archivo: Comercial/ComercialAnalisisBeneficioForm.cs
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using LEGYAS.Data;
using LEGYAS.Utils;

namespace LEGYAS.Comercial
{
    /// <summary>
    /// Análisis de beneficio por operación.
    /// Calcula margen = Total - (CosteVehiculo + Sum(Lineas.Importe)).
    /// Si Margen está guardado en V_Operaciones, también lo muestra.
    /// </summary>
    public partial class ComercialAnalisisBeneficioForm : Form
    {
        private readonly DataGridView _grid = new DataGridView();
        private readonly DateTimePicker _dtpDesde = new DateTimePicker();
        private readonly DateTimePicker _dtpHasta = new DateTimePicker();
        private readonly CheckBox _chkSoloVentas = new CheckBox();
        private readonly Button _btnCargar = new Button();
        private readonly Button _btnExcel = new Button();
        private readonly Button _btnPdf = new Button();
        private readonly Button _btnCerrar = new Button();
        private readonly Label _lblInfo = new Label();

        public ComercialAnalisisBeneficioForm()
        {
            Text = "Comercial - Análisis de beneficio por operación";
            StartPosition = FormStartPosition.CenterParent;
            Width = 1200;
            Height = 700;

            var top = new Panel { Dock = DockStyle.Top, Height = 44 };
            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 38 };

            _dtpDesde.Format = DateTimePickerFormat.Short;
            _dtpHasta.Format = DateTimePickerFormat.Short;

            _dtpDesde.Left = 10;
            _dtpDesde.Top = 10;
            _dtpDesde.Width = 110;

            _dtpHasta.Left = 130;
            _dtpHasta.Top = 10;
            _dtpHasta.Width = 110;

            _chkSoloVentas.Text = "Solo VENTA";
            _chkSoloVentas.AutoSize = true;
            _chkSoloVentas.Left = 250;
            _chkSoloVentas.Top = 12;
            _chkSoloVentas.Checked = true;

            _btnCargar.Text = "Cargar";
            _btnCargar.Left = 350;
            _btnCargar.Top = 8;
            _btnCargar.Width = 110;
            _btnCargar.Click += (s, e) => LoadData();

            _btnExcel.Text = "Exportar Excel";
            _btnExcel.Left = 470;
            _btnExcel.Top = 8;
            _btnExcel.Width = 120;
            _btnExcel.Click += (s, e) => ExportExcel();

            _btnPdf.Text = "Exportar PDF";
            _btnPdf.Left = 600;
            _btnPdf.Top = 8;
            _btnPdf.Width = 110;
            _btnPdf.Click += (s, e) => ExportPdf();

            top.Controls.Add(_dtpDesde);
            top.Controls.Add(_dtpHasta);
            top.Controls.Add(_chkSoloVentas);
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
            _dtpDesde.Value = new DateTime(today.Year, 1, 1);
            _dtpHasta.Value = today;
            LoadData();
        }

        private static AccessDb OpenDbSmart()
        {
            if (DbSession.IsReady) return DbSession.OpenDb();
            return AccessDb.OpenMain();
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

                    // Extra costes por operación
                    var dtExtras = db.Query("SELECT OperacionId, SUM(Importe) AS ExtraCoste FROM V_OperacionLineas GROUP BY OperacionId");
                    var extraByOp = new Dictionary<long, decimal>();
                    foreach (DataRow r in dtExtras.Rows)
                    {
                        var opId = ToLong(r["OperacionId"]);
                        if (opId <= 0) continue;
                        extraByOp[opId] = ToDec(r["ExtraCoste"]);
                    }

                    var sql =
                        "SELECT o.Id, o.Fecha, o.Tipo, o.Estado, o.Total, o.Margen, o.FacturaId, o.VehiculoId, " +
                        "v.Matricula, v.Marca, v.Modelo, v.CosteCompra, v.Gastos, v.CosteTotal, v.Pvp " +
                        "FROM V_Operaciones o LEFT JOIN V_Vehiculos v ON v.Id=o.VehiculoId " +
                        "WHERE o.Fecha>=? AND o.Fecha<=? ";

                    if (_chkSoloVentas.Checked)
                        sql += "AND (o.Tipo='VENTA' OR UCASE(o.Tipo)='VENTA') ";

                    sql += "ORDER BY o.Fecha DESC, o.Id DESC";

                    var ops = db.Query(
                        sql,
                        AccessDb.P("@p1", desde),
                        AccessDb.P("@p2", hasta.AddDays(1).AddSeconds(-1)));

                    var dt = new DataTable();
                    dt.Columns.Add("OperacionId", typeof(long));
                    dt.Columns.Add("Fecha", typeof(DateTime));
                    dt.Columns.Add("Tipo", typeof(string));
                    dt.Columns.Add("Estado", typeof(string));
                    dt.Columns.Add("Vehiculo", typeof(string));
                    dt.Columns.Add("Total", typeof(decimal));
                    dt.Columns.Add("CosteVehiculo", typeof(decimal));
                    dt.Columns.Add("CosteExtra", typeof(decimal));
                    dt.Columns.Add("CosteTotal", typeof(decimal));
                    dt.Columns.Add("MargenGuardado", typeof(decimal));
                    dt.Columns.Add("MargenCalculado", typeof(decimal));
                    dt.Columns.Add("FacturaId", typeof(long));

                    decimal sumTotal = 0m;
                    decimal sumMargCalc = 0m;

                    foreach (DataRow r in ops.Rows)
                    {
                        var opId = ToLong(r["Id"]);
                        var fecha = ToDate(r["Fecha"]);
                        var tipo = ToStr(r["Tipo"]).Trim().ToUpperInvariant();
                        var estado = ToStr(r["Estado"]).Trim().ToUpperInvariant();
                        var total = ToDec(r["Total"]);
                        var margenGuard = ToDec(r["Margen"]);
                        var facturaId = ToLong(r["FacturaId"]);

                        var cCompra = ToDec(r["CosteCompra"]);
                        var gastos = ToDec(r["Gastos"]);
                        var costeVeh = ToDec(r["CosteTotal"]);
                        if (costeVeh <= 0m) costeVeh = cCompra + gastos;

                        var extra = 0m;
                        if (extraByOp.TryGetValue(opId, out var exv)) extra = exv;

                        var costeTotal = costeVeh + extra;
                        var margenCalc = total - costeTotal;

                        var vehTxt = $"{ToStr(r["Matricula"])} | {ToStr(r["Marca"])} {ToStr(r["Modelo"])}".Trim();

                        var row = dt.NewRow();
                        row["OperacionId"] = opId;
                        row["Fecha"] = (fecha == DateTime.MinValue) ? (object)DBNull.Value : fecha;
                        row["Tipo"] = string.IsNullOrWhiteSpace(tipo) ? "OTRO" : tipo;
                        row["Estado"] = string.IsNullOrWhiteSpace(estado) ? "" : estado;
                        row["Vehiculo"] = vehTxt;
                        row["Total"] = total;
                        row["CosteVehiculo"] = costeVeh;
                        row["CosteExtra"] = extra;
                        row["CosteTotal"] = costeTotal;
                        row["MargenGuardado"] = margenGuard;
                        row["MargenCalculado"] = margenCalc;
                        row["FacturaId"] = facturaId;

                        dt.Rows.Add(row);

                        sumTotal += total;
                        sumMargCalc += margenCalc;
                    }

                    _grid.DataSource = dt;
                    _lblInfo.Text = $"Rango: {desde:dd/MM/yyyy} - {hasta:dd/MM/yyyy} | Total ventas/ops: {sumTotal:N2} | Margen calculado: {sumMargCalc:N2}";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Análisis beneficio", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportExcel()
        {
            try
            {
                var dt = _grid.DataSource as DataTable;
                if (dt == null || dt.Rows.Count == 0) return;

                using (var sfd = new SaveFileDialog { Filter = "Excel|*.xlsx", FileName = "Analisis_Beneficio.xlsx" })
                {
                    if (sfd.ShowDialog(this) == DialogResult.OK)
                        ExcelExport.ExportDataTableToXlsx(dt, sfd.FileName, "Beneficio");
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

                using (var sfd = new SaveFileDialog { Filter = "PDF|*.pdf", FileName = "Analisis_Beneficio.pdf" })
                {
                    if (sfd.ShowDialog(this) == DialogResult.OK)
                        PdfExport.ExportDataTableToPdf(dt, sfd.FileName, "Análisis beneficio por operación");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Exportar PDF", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static string ToStr(object v) => (v == null || v == DBNull.Value) ? "" : Convert.ToString(v) ?? "";

        private static long ToLong(object v)
        {
            if (v == null || v == DBNull.Value) return 0;
            long n;
            return long.TryParse(Convert.ToString(v), out n) ? n : 0;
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
