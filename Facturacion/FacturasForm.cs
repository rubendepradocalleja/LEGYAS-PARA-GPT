// Archivo: Facturacion/FacturasForm.cs  (REEMPLAZAR ENTERO)
using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using LEGYAS.Data;

namespace LEGYAS.Facturacion
{
    public partial class FacturasForm : LEGYAS.Core.LegyasModuleForm
    {
        private DataTable _dt;

        // filtros “VBSIR”
        private readonly string _tipoFiltro;
        private readonly string _formaPagoFiltro;
        private readonly bool _soloEmitidas;

        // UI extra (sin tocar Designer)
        private Button _btnAnular;

        // Constructor normal (necesario para el Designer)
        public FacturasForm()
        {
            InitializeComponent();
        }

        // ✅ Constructor con 1 argumento (para MainForm / Hub)
        public FacturasForm(int empresaId) : this()
        {
            // EmpresaId lo setea el host por IModuleEmpresaAware
        }

        // ✅ Constructor VBSIR (por tipo/forma pago)
        public FacturasForm(int empresaId, string tipo, string formaPago = null, bool soloEmitidas = false) : this(empresaId)
        {
            _tipoFiltro = string.IsNullOrWhiteSpace(tipo) ? null : tipo.Trim();
            _formaPagoFiltro = string.IsNullOrWhiteSpace(formaPago) ? null : formaPago.Trim();
            _soloEmitidas = soloEmitidas;
        }

        // ====== HANDLERS que exige FacturasForm.Designer.cs ======

        private void FacturasForm_Load(object sender, EventArgs e)
        {
            TryInitComboEstado();
            EnsureAnularButton();

            // defaults fechas
            try
            {
                var hoy = DateTime.Today;
                if (dtDesde != null) dtDesde.Value = new DateTime(hoy.Year, hoy.Month, 1);
                if (dtHasta != null) dtHasta.Value = hoy;
            }
            catch { }

            // si viene “solo emitidas”, deja el combo acorde
            if (_soloEmitidas && cmbEstado != null)
            {
                var idx = -1;
                for (int i = 0; i < cmbEstado.Items.Count; i++)
                {
                    if ((cmbEstado.Items[i]?.ToString() ?? "").Equals("EMITIDA", StringComparison.OrdinalIgnoreCase))
                    {
                        idx = i;
                        break;
                    }
                }
                if (idx >= 0) cmbEstado.SelectedIndex = idx;
            }

            // recargas por fechas (no está en designer, pero suma)
            try
            {
                if (dtDesde != null) dtDesde.ValueChanged += (s2, e2) => Reload();
                if (dtHasta != null) dtHasta.ValueChanged += (s2, e2) => Reload();
            }
            catch { }

            Reload();
        }

        private void grid_SelectionChanged(object sender, EventArgs e) => UpdateButtons();
        private void txtBuscar_TextChanged(object sender, EventArgs e) => Reload();
        private void cmbEstado_SelectedIndexChanged(object sender, EventArgs e) => Reload();
        private void btnRefrescar_Click(object sender, EventArgs e) => Reload();
        private void btnCerrar_Click(object sender, EventArgs e) => Close();
        private void btnNueva_Click(object sender, EventArgs e) => Nueva();
        private void btnEditar_Click(object sender, EventArgs e) => AbrirSeleccionada();
        private void btnEmitir_Click(object sender, EventArgs e) => EmitirSeleccionada();
        private void btnRectificar_Click(object sender, EventArgs e) => RectificarSeleccionada();
        private void btnAnular_Click(object sender, EventArgs e) => AnularSeleccionada();

        private void btnContabilizar_Click(object sender, EventArgs e)
        {
            var id = SelectedId();
            if (id <= 0) return;

            try
            {
                using (var db = DbSession.OpenDb())
                {
                    long preIdLong = LEGYAS.Contabilidad.IntegracionContableService.EnsurePreAsientoFactura(db, EmpresaId, id);
                    if (preIdLong <= 0)
                    {
                        MessageBox.Show("No se pudo generar el PreAsiento.", "Facturas",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    if (preIdLong > int.MaxValue)
                    {
                        MessageBox.Show("PreAsientoId fuera de rango (int).", "Facturas",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                    int preId = (int)preIdLong;

                    string err;
                    var ok = LEGYAS.Contabilidad.ContabilizacionFacade.TryContabilizarPreAsiento(
                        db,
                        preId,
                        EmpresaId,
                        global::LEGYAS.AppState.UsuarioLogin,
                        out err
                    );

                    if (!ok)
                    {
                        MessageBox.Show(err ?? "Error contabilizando.", "Facturas",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }
                }

                MessageBox.Show("Contabilizada OK.", "Facturas",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);

                Reload();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "Contabilizar", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // =========================
        // UI helpers
        // =========================

        private void EnsureAnularButton()
        {
            try
            {
                if (_btnAnular != null) return;
                if (panelTop == null) return;

                _btnAnular = new Button
                {
                    Text = "Anular",
                    Size = btnNueva != null ? btnNueva.Size : new Size(92, 28),
                    Anchor = btnNueva != null ? btnNueva.Anchor : (AnchorStyles.Top | AnchorStyles.Left)
                };

                // posicion al lado de Contabilizar (sin tocar designer)
                try
                {
                    int x = btnContabilizar.Left + btnContabilizar.Width + 8;
                    int y = btnContabilizar.Top;
                    _btnAnular.Location = new Point(x, y);
                }
                catch
                {
                    _btnAnular.Location = new Point(510, 4);
                }

                _btnAnular.Click += btnAnular_Click;
                panelTop.Controls.Add(_btnAnular);

                // asegurar taborder después del contabilizar
                try { panelTop.Controls.SetChildIndex(_btnAnular, panelTop.Controls.GetChildIndex(btnContabilizar) + 1); } catch { }
            }
            catch { }
        }

        private void TryInitComboEstado()
        {
            if (cmbEstado == null) return;

            if (cmbEstado.Items.Count == 0)
            {
                cmbEstado.Items.AddRange(new object[] { "TODOS", "BORRADOR", "EMITIDA", "RECTIFICADA", "ANULADA" });
                cmbEstado.SelectedIndex = 0;
            }
        }

        private long SelectedId()
        {
            try
            {
                if (grid?.CurrentRow == null) return 0;
                if (grid.CurrentRow.DataBoundItem is DataRowView drv)
                    return Convert.ToInt64(drv["Id"]);
            }
            catch { }
            return 0;
        }

        private string SelectedEstado()
        {
            try
            {
                if (grid?.CurrentRow == null) return "";
                if (grid.CurrentRow.DataBoundItem is DataRowView drv)
                    return Convert.ToString(drv["Estado"]) ?? "";
            }
            catch { }
            return "";
        }

        private void UpdateButtons()
        {
            var id = SelectedId();
            var ok = id > 0;
            var est = (SelectedEstado() ?? "").Trim().ToUpperInvariant();

            bool esBorrador = est == "BORRADOR" || string.IsNullOrWhiteSpace(est);
            bool esEmitida = est == "EMITIDA";
            bool esRect = est == "RECTIFICADA";
            bool esAnulada = est == "ANULADA";

            try
            {
                btnEditar.Enabled = ok && esBorrador;
                btnEmitir.Enabled = ok && esBorrador;
                btnRectificar.Enabled = ok && esEmitida;
                btnContabilizar.Enabled = ok && (esEmitida || esRect);
                if (_btnAnular != null)
                    _btnAnular.Enabled = ok && !esAnulada && !esRect;
            }
            catch { }
        }

        // =========================
        // Data
        // =========================

        void Reload()
        {
            if (!DbSession.IsReady)
                return;

            try
            {
                using (var db = DbSession.OpenDb())
                {
                    FacturacionBootstrap.Ensure(db);

                    var where = $"EmpresaId={EmpresaId}";

                    // rango fechas
                    try
                    {
                        if (dtDesde != null && dtHasta != null)
                        {
                            var d1 = dtDesde.Value.Date;
                            var d2 = dtHasta.Value.Date;
                            if (d2 < d1) { var tmp = d1; d1 = d2; d2 = tmp; }

                            // Access: literal de fecha con # y formato US
                            where += $" AND Fecha >= #{d1:MM\\/dd\\/yyyy}# AND Fecha <= #{d2:MM\\/dd\\/yyyy}#";
                        }
                    }
                    catch { }

                    // filtros VBSIR
                    if (!string.IsNullOrWhiteSpace(_tipoFiltro))
                    {
                        var s = _tipoFiltro.Replace("'", "''");
                        where += $" AND Tipo='{s}'";
                    }
                    if (!string.IsNullOrWhiteSpace(_formaPagoFiltro))
                    {
                        var s = _formaPagoFiltro.Replace("'", "''");
                        where += $" AND FormaPago='{s}'";
                    }

                    // filtro estado (si no viene “solo emitidas”)
                    if (_soloEmitidas)
                    {
                        where += " AND Estado='EMITIDA'";
                    }
                    else
                    {
                        var est = (cmbEstado.SelectedItem == null) ? "TODOS" : (cmbEstado.SelectedItem.ToString() ?? "TODOS");
                        est = est.Trim().ToUpperInvariant();
                        if (est != "TODOS" && est.Length > 0)
                            where += $" AND Estado='{est.Replace("'", "''")}'";
                    }

                    // búsqueda (ACE usa * como wildcard)
                    var q = (txtBuscar.Text ?? "").Trim();
                    if (!string.IsNullOrWhiteSpace(q))
                    {
                        var s = q.Replace("'", "''");
                        where += $" AND (Cliente LIKE '*{s}*' OR Serie LIKE '*{s}*' OR Ref LIKE '*{s}*')";
                    }

                    _dt = db.Query(
                        "SELECT Id, Fecha, Serie, Numero, Cliente, Estado, Ref, Base, Iva, Total, AlbaranId, Tipo, FormaPago " +
                        "FROM FAC_Facturas WHERE " + where + " ORDER BY Fecha DESC, Id DESC");

                    grid.DataSource = _dt;
                }

                UpdateButtons();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "Facturas - Reload", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Nueva()
        {
            try
            {
                using (var db = DbSession.OpenDb())
                {
                    var svc = new FacturasService(db);

                    var tipo = string.IsNullOrWhiteSpace(_tipoFiltro) ? "EXTERNA" : _tipoFiltro;
                    var fp = string.IsNullOrWhiteSpace(_formaPagoFiltro) ? "CONTADO" : _formaPagoFiltro;

                    var id = svc.CreateBorrador(EmpresaId, DateTime.Today, "F", "", "", 0, tipo, fp);

                    using (var frm = new FacturaEditorForm(id))
                    {
                        frm.StartPosition = FormStartPosition.CenterParent;
                        frm.ShowDialog(this);
                    }
                }

                Reload();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "Nueva", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void AbrirSeleccionada()
        {
            var id = SelectedId();
            if (id <= 0) return;

            using (var frm = new FacturaEditorForm(id))
            {
                frm.StartPosition = FormStartPosition.CenterParent;
                frm.ShowDialog(this);
            }

            Reload();
        }

        private void EmitirSeleccionada()
        {
            var id = SelectedId();
            if (id <= 0) return;

            try
            {
                using (var db = DbSession.OpenDb())
                {
                    var svc = new FacturasService(db);
                    svc.Emitir(EmpresaId, id);

                    // Auto-recibos (si aplica) - compat
                    try
                    {
                        var recSvc = new LEGYAS.Recibos.RecibosService(db);
                        recSvc.EnsureRecibosPlanDesdeFactura(EmpresaId, id, emitirRecibos: false);
                    }
                    catch { }
                }

                Reload();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "Emitir", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RectificarSeleccionada()
        {
            var id = SelectedId();
            if (id <= 0) return;

            try
            {
                using (var db = DbSession.OpenDb())
                {
                    var svc = new FacturacionService(EmpresaId);
                    var newId = svc.CreateRectificativaTotal(id);
                    if (newId <= 0)
                    {
                        MessageBox.Show("No se pudo crear la rectificativa.", "Rectificar",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    using (var frm = new FacturaEditorForm(newId))
                        frm.ShowDialog(this);
                }

                Reload();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "Rectificar", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void AnularSeleccionada()
        {
            var id = SelectedId();
            if (id <= 0) return;

            var est = (SelectedEstado() ?? "").Trim().ToUpperInvariant();
            if (est == "ANULADA")
                return;

            if (est == "RECTIFICADA")
            {
                MessageBox.Show("La factura está RECTIFICADA. La anulación debe hacerse vía abono/rectificativa.",
                    "Anular factura", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (MessageBox.Show(this,
                "¿Seguro que quieres ANULAR esta factura?\n\n" +
                "Se marcará como ANULADA y se anularán los recibos pendientes asociados (si existen).",
                "Anular factura",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            try
            {
                using (var db = DbSession.OpenDb())
                {
                    var svc = new FacturasService(db);
                    // Requiere el método Anular() añadido en FacturasService (circuito, sin duplicar lógica en UI).
                    svc.Anular(EmpresaId, id, motivo: "Anulación manual", usuario: global::LEGYAS.AppState.UsuarioLogin);
                }

                Reload();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "Anular", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
