using System;
using System.Data;
using System.Globalization;
using System.Windows.Forms;

namespace LEGYAS
{
    public partial class AltaCompraForm : Form
    {
        private readonly int _empresaId;
        private readonly bool _modoEdicion;
        private readonly long _compraId;

        public long? CompraIdGuardada { get; private set; }

        public AltaCompraForm(int empresaId)
        {
            InitializeComponent();
            _empresaId = empresaId;
            _modoEdicion = false;
            _compraId = 0;

            this.Text = "Nueva compra";
            btnGuardar.Text = "Crear";
            this.Load += AltaCompraForm_Load;
        }

        public AltaCompraForm(int empresaId, long compraId)
        {
            InitializeComponent();
            _empresaId = empresaId;
            _modoEdicion = true;
            _compraId = compraId;

            this.Text = "Editar compra";
            btnGuardar.Text = "Guardar";
            this.Load += AltaCompraForm_Load;
        }

        private void AltaCompraForm_Load(object sender, EventArgs e)
        {
            try
            {
                DbHelper.EnsureTablaCompras();
            }
            catch { }

            if (!_modoEdicion)
            {
                dtpFecha.Value = DateTime.Today;
                long num = DbHelper.GetSiguienteNumeroCompra(_empresaId, dtpFecha.Value.Year);
                txtNumero.Text = num.ToString();
                txtEstado.Text = "BORRADOR";
            }
            else
            {
                var row = DbHelper.GetCompraById(_compraId);
                if (row == null)
                {
                    MessageBox.Show("No se encontró la compra a editar.", "Compras", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    this.DialogResult = DialogResult.Cancel;
                    this.Close();
                    return;
                }

                txtNumero.Text = row.Table.Columns.Contains("NUMERO") ? (row["NUMERO"] ?? "").ToString() : "";
                dtpFecha.Value = row.Table.Columns.Contains("FECHA") && row["FECHA"] != DBNull.Value ? Convert.ToDateTime(row["FECHA"]) : DateTime.Today;

                txtProveedorNombre.Text = row.Table.Columns.Contains("PROVEEDOR_NOMBRE") ? (row["PROVEEDOR_NOMBRE"] ?? "").ToString() : "";
                txtCuenta400.Text = row.Table.Columns.Contains("CUENTA_400") ? (row["CUENTA_400"] ?? "").ToString() : "";
                txtCuentaGasto.Text = row.Table.Columns.Contains("CUENTA_GASTO") ? (row["CUENTA_GASTO"] ?? "").ToString() : "";
                txtConcepto.Text = row.Table.Columns.Contains("CONCEPTO") ? (row["CONCEPTO"] ?? "").ToString() : "";

                txtBaseImp.Text = row.Table.Columns.Contains("BASE_IMP") && row["BASE_IMP"] != DBNull.Value ? Convert.ToDecimal(row["BASE_IMP"]).ToString("0.00") : "0.00";
                txtTipoIva.Text = row.Table.Columns.Contains("TIPO_IVA") && row["TIPO_IVA"] != DBNull.Value ? Convert.ToDouble(row["TIPO_IVA"]).ToString("0.##") : "21";
                txtCuotaIva.Text = row.Table.Columns.Contains("CUOTA_IVA") && row["CUOTA_IVA"] != DBNull.Value ? Convert.ToDecimal(row["CUOTA_IVA"]).ToString("0.00") : "0.00";
                txtTotal.Text = row.Table.Columns.Contains("TOTAL") && row["TOTAL"] != DBNull.Value ? Convert.ToDecimal(row["TOTAL"]).ToString("0.00") : "0.00";

                txtEstado.Text = row.Table.Columns.Contains("ESTADO") ? (row["ESTADO"] ?? "").ToString() : "BORRADOR";
            }

            HookRecalculo();
            Recalcular();
        }

        private void HookRecalculo()
        {
            txtBaseImp.TextChanged += (s, e) => Recalcular();
            txtTipoIva.TextChanged += (s, e) => Recalcular();
        }

        private void Recalcular()
        {
            decimal baseImp;
            double tipoIva;

            if (!TryParseDecimal(txtBaseImp.Text, out baseImp))
                baseImp = 0m;
            if (!TryParseDouble(txtTipoIva.Text, out tipoIva))
                tipoIva = 0.0;

            decimal cuota = baseImp * (decimal)(tipoIva / 100.0);
            decimal total = baseImp + cuota;

            txtCuotaIva.Text = cuota.ToString("0.00");
            txtTotal.Text = total.ToString("0.00");
        }

        private bool Validar()
        {
            long numero;
            if (!long.TryParse((txtNumero.Text ?? "").Trim(), out numero) || numero <= 0)
            {
                MessageBox.Show("Número inválido.", "Compras", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtNumero.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(txtConcepto.Text))
            {
                MessageBox.Show("El concepto es obligatorio.", "Compras", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtConcepto.Focus();
                return false;
            }

            decimal baseImp;
            if (!TryParseDecimal(txtBaseImp.Text, out baseImp))
            {
                MessageBox.Show("Base imponible inválida.", "Compras", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtBaseImp.Focus();
                return false;
            }

            double tipoIva;
            if (!TryParseDouble(txtTipoIva.Text, out tipoIva))
            {
                MessageBox.Show("Tipo IVA inválido.", "Compras", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtTipoIva.Focus();
                return false;
            }

            return true;
        }

        private void btnGuardar_Click(object sender, EventArgs e)
        {
            if (!Validar()) return;

            long numero = long.Parse((txtNumero.Text ?? "0").Trim());
            DateTime fecha = dtpFecha.Value.Date;

            // Proveedor (por ahora manual)
            long? proveedorId = null;
            string proveedorNombre = (txtProveedorNombre.Text ?? "").Trim();

            string cuenta400 = (txtCuenta400.Text ?? "").Trim();
            string cuentaGasto = (txtCuentaGasto.Text ?? "").Trim();
            string concepto = (txtConcepto.Text ?? "").Trim();

            decimal baseImp = ParseDecimalOrZero(txtBaseImp.Text);
            double tipoIva = ParseDoubleOrZero(txtTipoIva.Text);
            decimal cuotaIva = ParseDecimalOrZero(txtCuotaIva.Text);
            decimal total = ParseDecimalOrZero(txtTotal.Text);

            try
            {
                if (!_modoEdicion)
                {
                    long id = DbHelper.InsertCompra(
                        _empresaId,
                        numero,
                        fecha,
                        proveedorId,
                        proveedorNombre,
                        cuenta400,
                        cuentaGasto,
                        concepto,
                        baseImp,
                        tipoIva,
                        cuotaIva,
                        total,
                        "BORRADOR");

                    CompraIdGuardada = id;
                }
                else
                {
                    DbHelper.UpdateCompra(
                        _compraId,
                        fecha,
                        proveedorId,
                        proveedorNombre,
                        cuenta400,
                        cuentaGasto,
                        concepto,
                        baseImp,
                        tipoIva,
                        cuotaIva,
                        total);

                    CompraIdGuardada = _compraId;
                }

                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error guardando compra: " + ex.Message, "Compras", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCancelar_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        private static bool TryParseDecimal(string s, out decimal value)
        {
            // permite coma o punto
            s = (s ?? "").Trim();
            return decimal.TryParse(s, NumberStyles.Any, CultureInfo.CurrentCulture, out value)
                   || decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out value);
        }

        private static bool TryParseDouble(string s, out double value)
        {
            s = (s ?? "").Trim();
            return double.TryParse(s, NumberStyles.Any, CultureInfo.CurrentCulture, out value)
                   || double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out value);
        }

        private static decimal ParseDecimalOrZero(string s)
        {
            decimal v;
            return TryParseDecimal(s, out v) ? v : 0m;
        }

        private static double ParseDoubleOrZero(string s)
        {
            double v;
            return TryParseDouble(s, out v) ? v : 0.0;
        }
    }
}
