// Archivo: Comercial/ComercialActividadDiariaForm.cs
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
    /// Informe diario de actividad del almacén comercial valorado por tipo de transacción y modelo.
    /// Transacciones incluidas:
    /// - ENTRADA: alta/entrada de vehículo (V_Vehiculos.FechaEntrada)
    /// - Operaciones: V_Operaciones.Tipo (PROPUESTA/VENTA/CAMBIO/MEJORA)
    /// </summary>
    public partial class ComercialActividadDiariaForm : Form
    {
        private readonly DataGridView _grid = new DataGridView();
        private readonly DateTimePicker _dtpDesde = new DateTimePicker();
        private readonly DateTimePicker _dtpHasta = new DateTimePicker();
        private readonly Button _btnCargar = new Button();
        private readonly Button _btnExcel = new Button();
        private readonly Button _btnPdf = new Button();
        private readonly Button _btnCerrar = new Button();
        private readonly Label _lblInfo = new Label();

        public ComercialActividadDiariaForm()
        {
            Text = "Comercial - Actividad diaria (valorada)";
            StartPosition = FormStartPosition.CenterParent;
            Width = 1100;
            Height = 680;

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

            _btnCargar.Text = "Cargar";
            _btnCargar.Left = 250;
            _btnCargar.Top = 8;
            _btnCargar.Width = 110;
            _btnCargar.Click += (s, e) => LoadData();

            _btnExcel.Text = "Exportar Excel";
            _btnExcel.Left = 370;
            _btnExcel.Top = 8;
            _btnExcel.Width = 120;
            _btnExcel.Click += (s, e) => ExportExcel();

            _btnPdf.Text = "Exportar PDF";
            _btnPdf.Left = 500;
            _btnPdf.Top = 8;
            _btnPdf.Width = 110;
            _btnPdf.Click += (s, e) => ExportPdf();

            top.Controls.Add(_dtpDesde);
            top.Controls.Add(_dtpHasta);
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

                    int empresaId = LEGYAS.AppState.EmpresaId;

                    // ENTRADAS (vehículos)
                    var dtEntradas = db.Query(
                        "SELECT FechaEntrada, Marca, Modelo, CosteCompra, Gastos, CosteTotal " +
                        "FROM V_Vehiculos WHERE EmpresaId=? AND FechaEntrada>=? AND FechaEntrada<=?",
                        AccessDb.P("@p1", empresaId),
                        AccessDb.P("@p2", desde),
                        AccessDb.P("@p3", hasta.AddDays(1).AddSeconds(-1)));

                    // OPERACIONES
                    var dtOps = db.Query(
                        "SELECT o.Id, o.Fecha, o.Tipo, o.Total, o.Margen, v.Marca, v.Modelo " +
                        "FROM V_Operaciones o LEFT JOIN V_Vehiculos v ON v.Id=o.VehiculoId AND v.EmpresaId=? " +
                        "WHERE o.EmpresaId=? AND o.Fecha>=? AND o.Fecha<=?",
                        AccessDb.P("@p1", empresaId),
                        AccessDb.P("@p2", empresaId),
                        AccessDb.P("@p3", desde),
                        AccessDb.P("@p4", hasta.AddDays(1).AddSeconds(-1)));

                    var eventos = new List<Evento>();

                    foreach (DataRow r in dtEntradas.Rows)
                    {
                        var f = ToDate(r["FechaEntrada"]);
                        if (f == DateTime.MinValue) continue;

                        var cCompra = ToDec(r["CosteCompra"]);
                        var gastos = ToDec(r["Gastos"]);
                        var cTotal = ToDec(r["CosteTotal"]);
                        if (cTotal <= 0m) cTotal = cCompra + gastos;

                        eventos.Add(new Evento
                        {
                            Fecha = f.Date,
                            Tipo = "ENTRADA",
                            Marca = ToStr(r["Marca"]),
                            Modelo = ToStr(r["Modelo"]),
                            Importe = cTotal,
                            Margen = 0m
                        });
                    }

                    foreach (DataRow r in dtOps.Rows)
                    {
                        var f = ToDate(r["Fecha"]);
                        if (f == DateTime.MinValue) continue;

                        eventos.Add(new Evento
                        {
                            Fecha = f.Date,
                            Tipo = (ToStr(r["Tipo"]).Trim().ToUpperInvariant()),
                            Marca = ToStr(r["Marca"]),
                            Modelo = ToStr(r["Modelo"]),
                            Importe = ToDec(r["Total"]),
                            Margen = ToDec(r["Margen"])
                        });
                    }

                    var grouped = eventos
                        .GroupBy(x => new { x.Fecha, x.Tipo, x.Marca, x.Modelo })
                        .OrderBy(g => g.Key.Fecha)
                        .ThenBy(g => g.Key.Tipo)
                        .ThenBy(g => g.Key.Marca)
                        .ThenBy(g => g.Key.Modelo)
                        .Select(g => new
                        {
                            g.Key.Fecha,
                            g.Key.Tipo,
                            g.Key.Marca,
                            g.Key.Modelo,
                            Unidades = g.Count(),
                            Importe = g.Sum(x => x.Importe),
                            Margen = g.Sum(x => x.Margen)
                        })
                        .ToList();

                    var dt = new DataTable();
                    dt.Columns.Add("Fecha", typeof(DateTime));
                    dt.Columns.Add("Tipo", typeof(string));
                    dt.Columns.Add("Marca", typeof(string));
                    dt.Columns.Add("Modelo", typeof(string));
                    dt.Columns.Add("Unidades", typeof(int));
                    dt.Columns.Add("Importe", typeof(decimal));
                    dt.Columns.Add("Margen", typeof(decimal));

                    decimal sumImp = 0m;
                    decimal sumMar = 0m;

                    foreach (var g in grouped)
                    {
                        var row = dt.NewRow();
                        row["Fecha"] = g.Fecha;
                        row["Tipo"] = string.IsNullOrWhiteSpace(g.Tipo) ? "OTRO" : g.Tipo;
                        row["Marca"] = g.Marca;
                        row["Modelo"] = g.Modelo;
                        row["Unidades"] = g.Unidades;
                        row["Importe"] = g.Importe;
                        row["Margen"] = g.Margen;
                        dt.Rows.Add(row);

                        sumImp += g.Importe;
                        sumMar += g.Margen;
                    }

                    _grid.DataSource = dt;
                    _lblInfo.Text = $"Rango: {desde:dd/MM/yyyy} - {hasta:dd/MM/yyyy} | Total importe: {sumImp:N2} | Total margen: {sumMar:N2}";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Actividad diaria", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportExcel()
        {
            try
            {
                var dt = _grid.DataSource as DataTable;
                if (dt == null || dt.Rows.Count == 0) return;

                using (var sfd = new SaveFileDialog { Filter = "Excel|*.xlsx", FileName = "Actividad_Comercial.xlsx" })
                {
                    if (sfd.ShowDialog(this) == DialogResult.OK)
                        ExcelExport.ExportDataTableToXlsx(dt, sfd.FileName, "Actividad");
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

                using (var sfd = new SaveFileDialog { Filter = "PDF|*.pdf", FileName = "Actividad_Comercial.pdf" })
                {
                    if (sfd.ShowDialog(this) == DialogResult.OK)
                        PdfExport.ExportDataTableToPdf(dt, sfd.FileName, "Actividad Comercial (Valorada)");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Exportar PDF", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private sealed class Evento
        {
            public DateTime Fecha;
            public string Tipo;
            public string Marca;
            public string Modelo;
            public decimal Importe;
            public decimal Margen;
        }

        private static string ToStr(object v) => (v == null || v == DBNull.Value) ? "" : Convert.ToString(v) ?? "";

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
