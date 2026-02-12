using System;
using System.Data;
using System.Data.OleDb;
using System.Windows.Forms;

namespace LEGYAS
{
    public partial class IvaListadoForm : Form
    {
        private readonly int _empresaId;

        // Constructor histórico (lo usa DiarioContableForm)
        // true = repercutido (ventas), false = soportado (compras)
        public IvaListadoForm(int empresaId, bool ivaRepercutido) : this(empresaId)
        {
            try
            {
                // 0 = Ambos, 1 = Repercutido, 2 = Soportado
                cboTipo.SelectedIndex = ivaRepercutido ? 1 : 2;
            }
            catch { }
        }

        public IvaListadoForm(int empresaId)
        {
            InitializeComponent();
            _empresaId = empresaId;

            // Defaults
            if (cboTipo.Items.Count == 0)
            {
                cboTipo.Items.Add("Ambos");
                cboTipo.Items.Add("Repercutido (Ventas)");
                cboTipo.Items.Add("Soportado (Compras)");
            }
            if (cboTipo.SelectedIndex < 0) cboTipo.SelectedIndex = 0;

            dtDesde.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            dtHasta.Value = dtDesde.Value.AddMonths(1).AddDays(-1);

            btnCargar.Click += btnCargar_Click;
            btnCerrar.Click += btnCerrar_Click;
        }

        // El Designer lo engancha
        private void IvaListadoForm_Load(object sender, EventArgs e)
        {
            Cargar();
        }

        private void btnCargar_Click(object sender, EventArgs e)
        {
            Cargar();
        }

        private void btnCerrar_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void Cargar()
        {
            try
            {
                var desde = dtDesde.Value.Date;
                var hasta = dtHasta.Value.Date.AddDays(1).AddTicks(-1);

                int tipo = cboTipo.SelectedIndex; // 0 ambos, 1 rep, 2 sop
                var dt = ObtenerLibroIva(_empresaId, desde, hasta, tipo);

                grid.AutoGenerateColumns = true;
                grid.DataSource = dt;

                decimal totalBase = 0m;
                decimal totalCuota = 0m;

                foreach (DataRow r in dt.Rows)
                {
                    totalBase += ToDec(r["BASE"]);
                    totalCuota += ToDec(r["CUOTA"]);
                }

                lblTotalBase.Text = "Base: " + totalBase.ToString("N2");
                lblTotalCuota.Text = "Cuota: " + totalCuota.ToString("N2");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "IVA", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static DataTable ObtenerLibroIva(int empresaId, DateTime desde, DateTime hasta, int tipo)
        {
            // tipo: 0 ambos, 1 repercutido (ventas), 2 soportado (compras)
            var dt = new DataTable();
            dt.Columns.Add("FECHA", typeof(DateTime));
            dt.Columns.Add("TIPO", typeof(string));
            dt.Columns.Add("DOC", typeof(string));
            dt.Columns.Add("NIF", typeof(string));
            dt.Columns.Add("NOMBRE", typeof(string));
            dt.Columns.Add("BASE", typeof(decimal));
            dt.Columns.Add("CUOTA", typeof(decimal));
            dt.Columns.Add("TOTAL", typeof(decimal));

            using (var cn = DbHelper.OpenConnection("SAMOA.MDB"))
            {

                // ✅ asegura circuito (no duplicamos)
                try
                {
                    using (var dbx = LEGYAS.Data.DbSession.OpenDb())
                    {
                        LEGYAS.Facturacion.FacturacionBootstrap.Ensure(dbx);
                        LEGYAS.Contabilidad.TrazabilidadContableBootstrap.Ensure(dbx);
                    }
                }
                catch { }

                using (var cmd = new OleDbCommand(
                    "SELECT Fecha AS FECHA, Serie AS SERIE, Numero AS NUMERO, '' AS NIF, Cliente AS CLIENTE_NOMBRE, " +
                    "Base AS BASE_IMPONIBLE, Iva AS IVA_IMPORTE, Total AS TOTAL " +
                    "FROM FAC_Facturas " +
                    "WHERE EmpresaId=? AND Fecha>=? AND Fecha<=? AND AsientoId IS NOT NULL",
                    cn))
                {
                    cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Integer, Value = empresaId });
                    cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Date, Value = desde });
                    cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Date, Value = hasta });

                    using (var da = new OleDbDataAdapter(cmd))
                    {
                        var tmp = new DataTable();
                        da.Fill(tmp);
                        foreach (DataRow r in tmp.Rows)
                        {
                            var row = dt.NewRow();
                            row["FECHA"] = ToDate(r["FECHA"]);
                            row["TIPO"] = "Repercutido";
                            row["DOC"] = "" + Safe(r["SERIE"]) + Safe(r["NUMERO"]);
                            row["NIF"] = Safe(r["NIF"]);
                            row["NOMBRE"] = Safe(r["CLIENTE_NOMBRE"]);
                            row["BASE"] = ToDec(r["BASE_IMPONIBLE"]);
                            row["CUOTA"] = ToDec(r["IVA_IMPORTE"]);
                            row["TOTAL"] = ToDec(r["TOTAL"]);
                            dt.Rows.Add(row);
                        }
                    }
                }


                if (tipo == 0 || tipo == 2)
                {
                    using (var cmd = new OleDbCommand(
                        "SELECT FECHA, NUMERO, PROVEEDOR_NOMBRE, BASE_IMP, CUOTA_IVA, TOTAL " +
                        "FROM COMPRAS " +
                        "WHERE EMPRESA_ID=? AND FECHA>=? AND FECHA<=? AND ASIENTO_ID IS NOT NULL",
                        cn))
                    {
                        cmd.Parameters.Add(new OleDbParameter("@p1", empresaId));
                        cmd.Parameters.Add(new OleDbParameter("@p2", desde));
                        cmd.Parameters.Add(new OleDbParameter("@p3", hasta));

                        using (var da = new OleDbDataAdapter(cmd))
                        {
                            var tmp = new DataTable();
                            da.Fill(tmp);
                            foreach (DataRow r in tmp.Rows)
                            {
                                var row = dt.NewRow();
                                row["FECHA"] = ToDate(r["FECHA"]);
                                row["TIPO"] = "Soportado";
                                row["DOC"] = "C" + Safe(r["NUMERO"]);
                                row["NIF"] = ""; // compras no guarda NIF en tabla (si lo tienes, lo añadimos)
                                row["NOMBRE"] = Safe(r["PROVEEDOR_NOMBRE"]);
                                row["BASE"] = ToDec(r["BASE_IMP"]);
                                row["CUOTA"] = ToDec(r["CUOTA_IVA"]);
                                row["TOTAL"] = ToDec(r["TOTAL"]);
                                dt.Rows.Add(row);
                            }
                        }
                    }
                }
            }

            // Ordenar por fecha
            dt.DefaultView.Sort = "FECHA ASC";
            return dt.DefaultView.ToTable();
        }

        private static string Safe(object v)
        {
            if (v == null || v == DBNull.Value) return "";
            return Convert.ToString(v);
        }

        private static decimal ToDec(object v)
        {
            try { return (v == null || v == DBNull.Value) ? 0m : Convert.ToDecimal(v); }
            catch { return 0m; }
        }

        private static DateTime ToDate(object v)
        {
            try { return (v == null || v == DBNull.Value) ? DateTime.MinValue : Convert.ToDateTime(v); }
            catch { return DateTime.MinValue; }
        }
    }
}
