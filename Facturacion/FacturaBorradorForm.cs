using System;
using System.Globalization;
using System.Windows.Forms;

namespace LEGYAS.Facturacion
{
    public partial class FacturaBorradorForm : Form
    {
        private readonly Factura _factura;

        public FacturaBorradorForm(Factura factura)
        {
            _factura = factura ?? throw new ArgumentNullException(nameof(factura));
            InitializeComponent();
        }

        private void FacturaBorradorForm_Load(object sender, EventArgs e)
        {
            try
            {
                // Cabecera
                txtSerie.Text = string.IsNullOrWhiteSpace(_factura.Serie) ? "A" : _factura.Serie;
                dtFecha.Value = _factura.Fecha == DateTime.MinValue ? DateTime.Today : _factura.Fecha;

                txtClienteId.Text = _factura.ClienteId > 0
                    ? _factura.ClienteId.ToString(CultureInfo.InvariantCulture)
                    : "";
txtClienteNombre.Text = _factura.ClienteNombre ?? "";
                txtObs.Text = _factura.Observaciones ?? "";

                // Grid
                gridLineas.AllowUserToAddRows = true;
                gridLineas.AllowUserToDeleteRows = true;

                // Si no hay columnas definidas, creamos unas básicas
                EnsureGridColumns();

                gridLineas.Rows.Clear();
                foreach (var l in _factura.Lineas)
                    AddLineaToGrid(l.Concepto, l.Cantidad, l.PrecioUnitario, l.DtoPct, l.IvaPct);

                RecalcularYMostrarTotales();

                AplicarBloqueoSiCorresponde();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Error cargando borrador:\n\n" + ex.Message, "Factura (Borrador)",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                Close();
            }
        }

        // ---------- Eventos (nombres EXACTOS del Designer) ----------

        private void btnAgregarLinea_Click(object sender, EventArgs e)
        {
            EnsureGridColumns();
            AddLineaToGrid("", 1m, 0m, 0m, 21m);
            RecalcularYMostrarTotales();

            AplicarBloqueoSiCorresponde();
        }

        private void btnQuitarLinea_Click(object sender, EventArgs e)
        {
            if (gridLineas.CurrentRow != null && !gridLineas.CurrentRow.IsNewRow)
            {
                gridLineas.Rows.Remove(gridLineas.CurrentRow);
                RecalcularYMostrarTotales();

                AplicarBloqueoSiCorresponde();
            }
        }

        private void gridLineas_CellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            RecalcularYMostrarTotales();

            AplicarBloqueoSiCorresponde();
        }

        private void btnGuardar_Click(object sender, EventArgs e)
        {
            try
            {
                // 1) Cabecera -> modelo
                _factura.Serie = (txtSerie.Text ?? "A").Trim();
                if (string.IsNullOrWhiteSpace(_factura.Serie)) _factura.Serie = "A";

                _factura.Fecha = dtFecha.Value.Date;

                if (long.TryParse((txtClienteId.Text ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var cid))
                    _factura.ClienteId = cid;
                else
                    _factura.ClienteId = 0;

                _factura.ClienteNombre = (txtClienteNombre.Text ?? "").Trim();
                _factura.Observaciones = (txtObs.Text ?? "").Trim();

                // 2) Líneas -> modelo
                _factura.Lineas.Clear();
                int orden = 1;

                foreach (DataGridViewRow r in gridLineas.Rows)
                {
                    if (r.IsNewRow) continue;

                    var concepto = GetCellString(r, 0);
                    var cantidad = GetCellDecimal(r, 1, 1m);
                    var precio = GetCellDecimal(r, 2, 0m);
                    var dto = GetCellDecimal(r, 3, 0m);
                    var iva = GetCellDecimal(r, 4, 21m);

                    // Si la fila está totalmente vacía, la ignoramos
                    if (string.IsNullOrWhiteSpace(concepto) && cantidad == 0m && precio == 0m)
                        continue;

                    _factura.Lineas.Add(new FacturaLinea
                    {
                        Orden = orden++,
                        Concepto = concepto ?? "",
                        Cantidad = cantidad,
                        PrecioUnitario = precio,
                        DtoPct = dto,
                        IvaPct = iva
                    });
                }

                if (_factura.Lineas.Count == 0)
                {
                    MessageBox.Show(this, "Añade al menos una línea.", "Factura (Borrador)",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                // 3) Totales -> modelo + UI
                RecalcularYMostrarTotales();

                AplicarBloqueoSiCorresponde();

                // 4) Devuelve OK (FacturasForm guardará en BD)
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "No se pudo preparar el borrador:\n\n" + ex.Message, "Guardar",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCancelar_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        // ---------- Helpers ----------

        private void EnsureGridColumns()
        {
            // Si el grid ya tiene columnas, no tocamos (por si ya las definiste a mano)
            if (gridLineas.Columns.Count > 0) return;

            gridLineas.AutoGenerateColumns = false;
            gridLineas.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Concepto", Width = 360 });
            gridLineas.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Unid", Width = 60 });
            gridLineas.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Precio", Width = 80 });
            gridLineas.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Dto %", Width = 60 });
            gridLineas.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "IVA %", Width = 60 });
            gridLineas.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Base", Width = 90, ReadOnly = true });
        }

        private void AddLineaToGrid(string concepto, decimal cantidad, decimal precio, decimal dto, decimal iva)
        {
            int idx = gridLineas.Rows.Add();
            var r = gridLineas.Rows[idx];

            r.Cells[0].Value = concepto ?? "";
            r.Cells[1].Value = cantidad;
            r.Cells[2].Value = precio;
            r.Cells[3].Value = dto;
            r.Cells[4].Value = iva;

            // base calculada visual
            r.Cells[5].Value = Math.Round((cantidad * precio) * (1m - (dto / 100m)), 2);
        }

        private void RecalcularYMostrarTotales()
        {
            EnsureGridColumns();

            decimal baseTot = 0m, ivaTot = 0m, totalTot = 0m;

            foreach (DataGridViewRow r in gridLineas.Rows)
            {
                if (r.IsNewRow) continue;

                var concepto = GetCellString(r, 0);
                var cantidad = GetCellDecimal(r, 1, 0m);
                var precio = GetCellDecimal(r, 2, 0m);
                var dto = GetCellDecimal(r, 3, 0m);
                var iva = GetCellDecimal(r, 4, 0m);

                if (string.IsNullOrWhiteSpace(concepto) && cantidad == 0m && precio == 0m)
                    continue;

                var bruto = cantidad * precio;
                var dtoImp = bruto * (dto / 100m);
                var baseLinea = Math.Round(bruto - dtoImp, 2);
                var ivaLinea = Math.Round(baseLinea * (iva / 100m), 2);
                var totalLinea = Math.Round(baseLinea + ivaLinea, 2);

                if (r.Cells.Count > 5)
                    r.Cells[5].Value = baseLinea;

                baseTot += baseLinea;
                ivaTot += ivaLinea;
                totalTot += totalLinea;
            }

            baseTot = Math.Round(baseTot, 2);
            ivaTot = Math.Round(ivaTot, 2);
            totalTot = Math.Round(totalTot, 2);

            lblBase.Text = baseTot.ToString("0.00");
            lblIva.Text = ivaTot.ToString("0.00");
            lblTotal.Text = totalTot.ToString("0.00");

            // Modelo (lo usamos luego al guardar)
            _factura.BaseImponible = baseTot;
            _factura.Iva = ivaTot;
            _factura.Total = totalTot;
        }

        private static string GetCellString(DataGridViewRow r, int idx)
        {
            if (r.Cells.Count <= idx) return "";
            var v = r.Cells[idx].Value;
            return v == null ? "" : Convert.ToString(v);
        }

        private static decimal GetCellDecimal(DataGridViewRow r, int idx, decimal def)
        {
            if (r.Cells.Count <= idx) return def;
            var v = r.Cells[idx].Value;
            if (v == null) return def;

            if (v is decimal dd) return dd;
            if (v is double db) return (decimal)db;
            if (v is int i) return i;

            var s = Convert.ToString(v)?.Trim();
            if (string.IsNullOrWhiteSpace(s)) return def;

            // admite coma o punto
            s = s.Replace(",", ".");
            if (decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed))
                return parsed;

            return def;
        }


        // ---------- Bloqueo antifraude (factura en circuito fiscal) ----------

        private void AplicarBloqueoSiCorresponde()
        {
            // 1) Si no está en BORRADOR, es inmutable por definición
            bool noBorrador = !string.Equals(_factura.Estado ?? "BORRADOR", "BORRADOR", StringComparison.OrdinalIgnoreCase);

            // 2) Si ya está en cola/enviado/error en SII o TicketBAI, también bloquea
            bool bloqueadaFiscal = false;
            string fiscalTexto = null;

            try
            {
                var fiscal = FiscalEstadoService.GetEstado(_factura.EmpresaId, _factura.Id);
                bloqueadaFiscal = fiscal != null && fiscal.BloqueaEdicion;
                fiscalTexto = fiscal != null ? fiscal.ToString() : null;
            }
            catch
            {
                bloqueadaFiscal = false;
            }

            if (!noBorrador && !bloqueadaFiscal)
                return;

            SetReadOnlyMode(true);

            if (!string.IsNullOrWhiteSpace(fiscalTexto))
                this.Text = this.Text + "  [" + fiscalTexto + "]";

            string motivo = noBorrador ? ("Estado: " + (_factura.Estado ?? "")) : "Actividad fiscal (SII/TicketBAI)";
            MessageBox.Show(this,
                "Factura bloqueada 🔒\n\nMotivo: " + motivo + "\n\nPuedes consultarla, pero no modificarla.",
                "Factura bloqueada",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private void SetReadOnlyMode(bool readOnly)
        {
            txtSerie.ReadOnly = readOnly;
            dtFecha.Enabled = !readOnly;

            txtClienteId.ReadOnly = readOnly;
            txtClienteNombre.ReadOnly = readOnly;

            txtObs.ReadOnly = readOnly;

            gridLineas.ReadOnly = readOnly;
            gridLineas.AllowUserToAddRows = !readOnly;
            gridLineas.AllowUserToDeleteRows = !readOnly;

            btnAgregarLinea.Enabled = !readOnly;
            btnQuitarLinea.Enabled = !readOnly;
            btnGuardar.Enabled = !readOnly;
        }
    }
}
