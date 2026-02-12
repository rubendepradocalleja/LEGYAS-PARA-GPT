// Archivo: Comercial/ComercialInventarioValoradoForm.cs
using System;
using System.Data;
using System.Globalization;
using System.Windows.Forms;
using LEGYAS.Data;
using LEGYAS.Utils;

namespace LEGYAS.Comercial
{
    /// <summary>
    /// Inventario permanente valorado (stock) con antigüedad.
    /// Circuito: Vehículos (V_Vehiculos) -> Operaciones/Venta -> Factura/Recibo (si aplica)
    /// </summary>
    public partial class ComercialInventarioValoradoForm : Form
    {
        private readonly DataGridView _grid = new DataGridView();
        private readonly DateTimePicker _dtpAsOf = new DateTimePicker();
        private readonly CheckBox _chkSoloStock = new CheckBox();
        private readonly Button _btnRefrescar = new Button();
        private readonly Button _btnExcel = new Button();
        private readonly Button _btnPdf = new Button();
        private readonly Button _btnCerrar = new Button();
        private readonly Label _lblTotales = new Label();

        public ComercialInventarioValoradoForm()
        {
            Text = "Comercial - Inventario permanente valorado";
            StartPosition = FormStartPosition.CenterParent;
            Width = 1150;
            Height = 680;

            var top = new Panel { Dock = DockStyle.Top, Height = 44 };
            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 38 };

            _dtpAsOf.Format = DateTimePickerFormat.Short;
            _dtpAsOf.Width = 110;
            _dtpAsOf.Left = 10;
            _dtpAsOf.Top = 10;

            _chkSoloStock.Text = "Solo stock (excluye VENDIDO/BAJA)";
            _chkSoloStock.AutoSize = true;
            _chkSoloStock.Left = 130;
            _chkSoloStock.Top = 12;
            _chkSoloStock.Checked = true;

            _btnRefrescar.Text = "Refrescar";
            _btnRefrescar.Left = 420;
            _btnRefrescar.Top = 8;
            _btnRefrescar.Width = 110;
            _btnRefrescar.Click += (s, e) => LoadData();

            _btnExcel.Text = "Exportar Excel";
            _btnExcel.Left = 540;
            _btnExcel.Top = 8;
            _btnExcel.Width = 120;
            _btnExcel.Click += (s, e) => ExportExcel();

            _btnPdf.Text = "Exportar PDF";
            _btnPdf.Left = 670;
            _btnPdf.Top = 8;
            _btnPdf.Width = 110;
            _btnPdf.Click += (s, e) => ExportPdf();

            top.Controls.Add(_dtpAsOf);
            top.Controls.Add(_chkSoloStock);
            top.Controls.Add(_btnRefrescar);
            top.Controls.Add(_btnExcel);
            top.Controls.Add(_btnPdf);

            _grid.Dock = DockStyle.Fill;
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.MultiSelect = false;
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells;

            _lblTotales.Dock = DockStyle.Fill;
            _lblTotales.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;

            _btnCerrar.Text = "Cerrar";
            _btnCerrar.Width = 110;
            _btnCerrar.Dock = DockStyle.Right;
            _btnCerrar.Click += (s, e) => Close();

            bottom.Controls.Add(_lblTotales);
            bottom.Controls.Add(_btnCerrar);

            Controls.Add(_grid);
            Controls.Add(top);
            Controls.Add(bottom);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            _dtpAsOf.Value = DateTime.Today;
            LoadData();
        }

        private static AccessDb OpenDbSmart()
        {
            // Preferimos DbSession (BD principal elegida) si está lista.
            if (DbSession.IsReady)
                return DbSession.OpenDb();

            // Fallback legacy
            return AccessDb.OpenMain();
        }

        private void LoadData()
        {
            try
            {
                var asOf = _dtpAsOf.Value.Date;

                using (var db = OpenDbSmart())
                {
                    ComercialBootstrap.Ensure(db);

                    var sql =
                        "SELECT Id, Matricula, Marca, Modelo, Version, Km, Anio, Estado, FechaEntrada, " +
                        "CosteCompra, Gastos, CosteTotal, Pvp, Observaciones " +
                        "FROM V_Vehiculos ";

                    if (_chkSoloStock.Checked)
                        sql += "WHERE (Estado IS NULL OR Estado NOT IN ('VENDIDO','BAJA')) ";

                    sql += "ORDER BY FechaEntrada DESC, Id DESC";

                    var raw = db.Query(sql);

                    var dt = new DataTable();
                    dt.Columns.Add("Id", typeof(long));
                    dt.Columns.Add("Matricula", typeof(string));
                    dt.Columns.Add("Marca", typeof(string));
                    dt.Columns.Add("Modelo", typeof(string));
                    dt.Columns.Add("Version", typeof(string));
                    dt.Columns.Add("Km", typeof(long));
                    dt.Columns.Add("Anio", typeof(long));
                    dt.Columns.Add("Estado", typeof(string));
                    dt.Columns.Add("FechaEntrada", typeof(DateTime));
                    dt.Columns.Add("DiasStock", typeof(int));
                    dt.Columns.Add("CosteCompra", typeof(decimal));
                    dt.Columns.Add("Gastos", typeof(decimal));
                    dt.Columns.Add("CosteTotal", typeof(decimal));
                    dt.Columns.Add("Pvp", typeof(decimal));
                    dt.Columns.Add("Obs", typeof(string));

                    decimal sumCoste = 0m;
                    decimal sumPvp = 0m;
                    int unidades = 0;

                    foreach (DataRow r in raw.Rows)
                    {
                        var id = ToLong(r["Id"]);
                        var mat = ToStr(r["Matricula"]);
                        var marca = ToStr(r["Marca"]);
                        var modelo = ToStr(r["Modelo"]);
                        var ver = ToStr(r["Version"]);
                        var km = ToLong(r["Km"]);
                        var anio = ToLong(r["Anio"]);
                        var estado = (ToStr(r["Estado"]).Trim().ToUpperInvariant());
                        var fEntrada = ToDate(r["FechaEntrada"]);

                        var cCompra = ToDec(r["CosteCompra"]);
                        var gastos = ToDec(r["Gastos"]);
                        var cTotal = ToDec(r["CosteTotal"]);
                        if (cTotal <= 0m) cTotal = cCompra + gastos;

                        var pvp = ToDec(r["Pvp"]);
                        var obs = ToStr(r["Observaciones"]);

                        int dias = 0;
                        if (fEntrada != DateTime.MinValue)
                        {
                            var d = (asOf - fEntrada.Date).TotalDays;
                            dias = (d < 0) ? 0 : (int)d;
                        }

                        var row = dt.NewRow();
                        row["Id"] = id;
                        row["Matricula"] = mat;
                        row["Marca"] = marca;
                        row["Modelo"] = modelo;
                        row["Version"] = ver;
                        row["Km"] = km;
                        row["Anio"] = anio;
                        row["Estado"] = string.IsNullOrWhiteSpace(estado) ? "STOCK" : estado;
                        row["FechaEntrada"] = (fEntrada == DateTime.MinValue) ? (object)DBNull.Value : fEntrada;
                        row["DiasStock"] = dias;
                        row["CosteCompra"] = cCompra;
                        row["Gastos"] = gastos;
                        row["CosteTotal"] = cTotal;
                        row["Pvp"] = pvp;
                        row["Obs"] = obs;

                        dt.Rows.Add(row);

                        unidades++;
                        sumCoste += cTotal;
                        sumPvp += pvp;
                    }

                    _grid.DataSource = dt;
                    _lblTotales.Text =
                        $"Fecha valoración: {asOf:dd/MM/yyyy} | Unidades: {unidades} | Valor coste: {sumCoste:N2} | Valor PVP: {sumPvp:N2}";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Inventario valorado", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportExcel()
        {
            try
            {
                var dt = _grid.DataSource as DataTable;
                if (dt == null || dt.Rows.Count == 0) return;

                using (var sfd = new SaveFileDialog { Filter = "Excel|*.xlsx", FileName = "Inventario_Comercial.xlsx" })
                {
                    if (sfd.ShowDialog(this) == DialogResult.OK)
                        ExcelExport.ExportDataTableToXlsx(dt, sfd.FileName, "Inventario");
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

                using (var sfd = new SaveFileDialog { Filter = "PDF|*.pdf", FileName = "Inventario_Comercial.pdf" })
                {
                    if (sfd.ShowDialog(this) == DialogResult.OK)
                        PdfExport.ExportDataTableToPdf(dt, sfd.FileName, "Inventario Comercial Valorado");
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
