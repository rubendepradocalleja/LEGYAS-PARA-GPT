// REEMPLAZO COMPLETO de UI/OrdenForm.cs
// Cambios clave:
// - Facturar YA NO hace INSERT directo a tablas "RFACT". En su lugar llama al motor real: LEGYAS.Facturacion.FacturacionService
// - Cumple el circuito oficial (SIF/Veri*Factu, TicketBAI, SII, contabilidad) que ya tenéis implementado.
// Requisitos:
// - Tener los botones/controles del Designer V3 (btnSelCliente, btnSelVehiculo, btnFacturar, etc.).
// - Tener LookupTableForm + CatalogTables (selector cliente/vehículo).
//
// Compatible C# 7.3.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows.Forms;
using LEGYAS.Config;
using LEGYAS.Model;
using LEGYAS.Repository;
using LEGYAS.UI.Common;
using LEGYAS.UI.Helpers;

namespace LEGYAS.UI
{
    public partial class OrdenForm : Form
    {
        private readonly string _cs;
        private readonly OrdenRepository _repo;

        private Orden _orden;
        private BindingList<OrdenLinea> _lineas;

        public int IdOrden => _orden != null ? _orden.IdOrden : 0;

        // Nueva orden
        public OrdenForm(string connectionString, int empresaId)
        {
            _cs = connectionString;
            _repo = new OrdenRepository(_cs);

            InitializeComponent();

            _orden = new Orden();
            _orden.EmpresaId = empresaId;
            _orden.Fecha = DateTime.Now;
            _orden.Estado = "ABIERTA";

            _lineas = new BindingList<OrdenLinea>();

            InitUi();
            BindData();
            RecalcAndPaintTotals();
        }

        // Editar orden
        public OrdenForm(string connectionString, int idOrden, bool modoEdicion)
        {
            _cs = connectionString;
            _repo = new OrdenRepository(_cs);

            InitializeComponent();

            _orden = _repo.LoadOrden(idOrden);
            if (_orden == null)
            {
                MessageBox.Show(this, "No se encontró la orden: " + idOrden, "Orden", MessageBoxButtons.OK, MessageBoxIcon.Error);
                _orden = new Orden();
                _lineas = new BindingList<OrdenLinea>();
            }
            else
            {
                var ls = _repo.LoadLineas(idOrden);
                _lineas = new BindingList<OrdenLinea>(ls ?? new List<OrdenLinea>());
            }

            InitUi();
            BindData();
            RecalcAndPaintTotals();
        }

        private void InitUi()
        {
            gridLineas.AutoGenerateColumns = true;
            gridLineas.AllowUserToAddRows = true;
            gridLineas.AllowUserToDeleteRows = true;

            gridLineas.DataError += (s, e) => { e.ThrowException = false; };
            gridLineas.CellEndEdit += (s, e) => RecalcAndPaintTotals();
            gridLineas.UserDeletedRow += (s, e) => RecalcAndPaintTotals();
            gridLineas.RowsRemoved += (s, e) => RecalcAndPaintTotals();
            gridLineas.RowsAdded += (s, e) => RecalcAndPaintTotals();

            btnAddTexto.Click += (s, e) => { _lineas.Add(OrdenLineaGridHelper.NuevaLineaTexto()); RecalcAndPaintTotals(); };
            btnAddMO.Click += (s, e) => { _lineas.Add(OrdenLineaGridHelper.NuevaLineaMO()); RecalcAndPaintTotals(); };
            btnAddPieza.Click += (s, e) => { _lineas.Add(OrdenLineaGridHelper.NuevaLineaPieza()); RecalcAndPaintTotals(); };

            btnEliminarLinea.Click += (s, e) => DeleteSelectedLine();

            btnGuardar.Click += btnGuardar_Click;
            btnCancelar.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            btnSelCliente.Click += (s, e) => SelectCliente();
            btnSelVehiculo.Click += (s, e) => SelectVehiculo();

            btnFacturar.Click += (s, e) => FacturarReal();

            cmbEstado.Items.Clear();
            cmbEstado.Items.Add("ABIERTA");
            cmbEstado.Items.Add("EN PROCESO");
            cmbEstado.Items.Add("TERMINADA");
            cmbEstado.Items.Add("FACTURADA");
        }

        private void BindData()
        {
            txtIdOrden.Text = _orden.IdOrden > 0 ? _orden.IdOrden.ToString() : "(nuevo)";
            dtpFecha.Value = _orden.Fecha == DateTime.MinValue ? DateTime.Now : _orden.Fecha;

            txtIdCliente.Text = _orden.IdCliente.ToString();
            txtIdVehiculo.Text = _orden.IdVehiculo.ToString();

            cmbEstado.SelectedItem = string.IsNullOrWhiteSpace(_orden.Estado) ? "ABIERTA" : _orden.Estado;

            txtObservaciones.Text = _orden.Observaciones ?? "";

            gridLineas.DataSource = _lineas;

            btnFacturar.Enabled = (_orden.IdOrden > 0);
        }

        private void PullFromUi()
        {
            _orden.Fecha = dtpFecha.Value;

            int idCli;
            int.TryParse((txtIdCliente.Text ?? "").Trim(), out idCli);
            _orden.IdCliente = idCli;

            int idVeh;
            int.TryParse((txtIdVehiculo.Text ?? "").Trim(), out idVeh);
            _orden.IdVehiculo = idVeh;

            var est = cmbEstado.SelectedItem as string;
            _orden.Estado = string.IsNullOrWhiteSpace(est) ? "ABIERTA" : est.Trim();

            _orden.Observaciones = txtObservaciones.Text ?? "";
        }

        private List<OrdenLinea> GetLineasSnapshot()
        {
            return _lineas.Where(l => l != null).ToList();
        }

        private void RecalcAndPaintTotals()
        {
            var list = GetLineasSnapshot();

            decimal total, tmo, tmat;
            OrdenLineaGridHelper.NormalizarYRecalcular(list, out total, out tmo, out tmat);

            lblTotalMO.Text = tmo.ToString("0.00");
            lblTotalMat.Text = tmat.ToString("0.00");
            lblTotal.Text = total.ToString("0.00");
        }

        private void DeleteSelectedLine()
        {
            if (gridLineas.CurrentRow == null) return;

            var item = gridLineas.CurrentRow.DataBoundItem as OrdenLinea;
            if (item == null) return;

            if (MessageBox.Show(this, "¿Eliminar la línea seleccionada?", "Líneas",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            _lineas.Remove(item);
            RecalcAndPaintTotals();
        }

        private void btnGuardar_Click(object sender, EventArgs e)
        {
            try
            {
                gridLineas.EndEdit();

                PullFromUi();

                var lineas = GetLineasSnapshot();

                decimal total, tmo, tmat;
                OrdenLineaGridHelper.NormalizarYRecalcular(lineas, out total, out tmo, out tmat);

                _orden.Total = total;
                _orden.TotalMO = tmo;
                _orden.TotalMaterial = tmat;

                _repo.SaveOrden(_orden, lineas);

                txtIdOrden.Text = _orden.IdOrden.ToString();
                btnFacturar.Enabled = true;

                RecalcAndPaintTotals();

                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Guardar", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SelectCliente()
        {
            try
            {
                using (var f = new LookupTableForm(
                    _cs,
                    CatalogTables.ClienteTabla,
                    CatalogTables.ClientePk,
                    "Seleccionar cliente",
                    CatalogTables.ClientePk,
                    CatalogTables.ClientePk,
                    CatalogTables.ClienteNombre))
                {
                    if (f.ShowDialog(this) == DialogResult.OK)
                        txtIdCliente.Text = f.SelectedId.ToString();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Cliente", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SelectVehiculo()
        {
            try
            {
                using (var f = new LookupTableForm(
                    _cs,
                    CatalogTables.VehiculoTabla,
                    CatalogTables.VehiculoPk,
                    "Seleccionar vehículo",
                    CatalogTables.VehiculoPk,
                    CatalogTables.VehiculoPk,
                    CatalogTables.VehiculoNombre))
                {
                    if (f.ShowDialog(this) == DialogResult.OK)
                        txtIdVehiculo.Text = f.SelectedId.ToString();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Vehículo", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void FacturarReal()
        {
            try
            {
                if (_orden.IdOrden <= 0)
                {
                    MessageBox.Show(this, "Guarda la orden antes de facturar.", "Facturar", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                if (MessageBox.Show(this,
                        "¿Emitir factura desde esta orden?\n\nSe usará el circuito oficial (SIF/Veri*Factu, TicketBAI, SII, contabilidad).",
                        "Facturar",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question) != DialogResult.Yes)
                    return;

                gridLineas.EndEdit();

                // Persistimos la orden primero
                PullFromUi();

                var lineas = GetLineasSnapshot();

                decimal total, tmo, tmat;
                OrdenLineaGridHelper.NormalizarYRecalcular(lineas, out total, out tmo, out tmat);

                _orden.Total = total;
                _orden.TotalMO = tmo;
                _orden.TotalMaterial = tmat;

                _repo.SaveOrden(_orden, lineas);

                // FACTURAR: delega al motor de facturación existente
                IOrdenFacturacionService fact = new LegyasOrdenFacturacionService(_orden.EmpresaId);
                var idFactura = fact.EmitirFacturaDesdeOrden(_orden, lineas);

                // UX: marcar estado en orden (solo UI; si quieres persistir, lo haremos en el repo con un Update rápido)
                cmbEstado.SelectedItem = "FACTURADA";
                MessageBox.Show(this, "Factura emitida correctamente. ID: " + idFactura, "Facturar", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Facturar", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
