// Archivo: Taller/TallerFacturarOrdenesForm.cs
using System;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Data;
using LEGYAS.Facturacion;
using LEGYAS.Services;

namespace LEGYAS.Taller
{
    /// <summary>
    /// Selector simple de OT para crear factura (borrador / emitir).
    /// </summary>
    public partial class TallerFacturarOrdenesForm : Form
    {
        private ComboBox _cboOrden;
        private Button _btnCargar, _btnFactura, _btnFacturaEmitir;
        private DataGridView _gridTrabajos, _gridPiezas;
        private Label _lblInfo;
        private TabControl _tabs;
        private CheckBox _chkDescontarStock;

        private long _ordenId;

        public TallerFacturarOrdenesForm()
        {
            Text = "Taller - Facturar OT";
            Width = 1100;
            Height = 700;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Load += (s, e) => LoadOrdenes();
        }

        private void BuildUi()
        {
            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, Padding = new Padding(10), AutoScroll = true, WrapContents = false };

            _cboOrden = new ComboBox { Width = 560, DropDownStyle = ComboBoxStyle.DropDownList };

            _chkDescontarStock = new CheckBox { Text = "Descontar stock recambios", AutoSize = true, Checked = false, Padding = new Padding(10, 12, 0, 0) };

            _btnCargar = new Button { Text = "Cargar", Width = 120 };
            _btnCargar.Click += (s, e) => LoadDetalle();

            _btnFactura = new Button { Text = "Crear factura (borrador)", Width = 190 };
            _btnFactura.Click += (s, e) => CrearFactura(false);

            _btnFacturaEmitir = new Button { Text = "Crear y emitir", Width = 150 };
            _btnFacturaEmitir.Click += (s, e) => CrearFactura(true);

            _lblInfo = new Label { AutoSize = true, Padding = new Padding(10, 12, 0, 0) };

            top.Controls.Add(new Label { Text = "OT:", AutoSize = true, Padding = new Padding(0, 12, 0, 0) });
            top.Controls.Add(_cboOrden);
            top.Controls.Add(_chkDescontarStock);
            top.Controls.Add(_btnCargar);
            top.Controls.Add(_btnFactura);
            top.Controls.Add(_btnFacturaEmitir);
            top.Controls.Add(_lblInfo);

            _tabs = new TabControl { Dock = DockStyle.Fill };

            _gridTrabajos = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells };
            _gridPiezas = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells };

            var tab1 = new TabPage("Trabajos (MO)") { Padding = new Padding(6) };
            var tab2 = new TabPage("Piezas") { Padding = new Padding(6) };
            tab1.Controls.Add(_gridTrabajos);
            tab2.Controls.Add(_gridPiezas);

            _tabs.TabPages.Add(tab1);
            _tabs.TabPages.Add(tab2);

            Controls.Add(_tabs);
            Controls.Add(top);
        }

        private void LoadOrdenes()
        {
            var path = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(path)) return;

            using (var db = new AccessDb(path))
            {
                TallerBootstrap.Ensure(db);

                var dt = db.Query(
                    "SELECT Id, Serie, Numero, Estado, VehiculoMatricula, ClienteNombre, FechaApertura " +
                    "FROM TL_Ordenes ORDER BY FechaApertura DESC, Id DESC");

                dt.Columns.Add("TXT", typeof(string));
                foreach (DataRow r in dt.Rows)
                {
                    var serie = Convert.ToString(r["Serie"]) ?? "";
                    var num = Convert.ToString(r["Numero"]) ?? "";
                    var est = Convert.ToString(r["Estado"]) ?? "";
                    var mat = Convert.ToString(r["VehiculoMatricula"]) ?? "";
                    var cli = Convert.ToString(r["ClienteNombre"]) ?? "";
                    r["TXT"] = $"[{est}] {serie}-{num}  {mat}  {cli}";
                }

                _cboOrden.DisplayMember = "TXT";
                _cboOrden.ValueMember = "Id";
                _cboOrden.DataSource = dt;

                if (dt.Rows.Count > 0)
                {
                    _cboOrden.SelectedIndex = 0;
                    LoadDetalle(); // ✅ auto-carga para que no se vea “gris”
                }
                _lblInfo.Text = $"OT: {dt.Rows.Count}";
            }
        }

        private void LoadDetalle()
        {
            if (_cboOrden.SelectedValue == null) return;
            _ordenId = Convert.ToInt64(_cboOrden.SelectedValue);

            var path = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(path)) return;

            using (var db = new AccessDb(path))
            {
                var t = db.Query("SELECT * FROM TL_OrdenTrabajos WHERE OrdenId=? ORDER BY Id", AccessDb.P("@p1", _ordenId));
                var p = db.Query("SELECT * FROM TL_OrdenPiezas WHERE OrdenId=? ORDER BY Id", AccessDb.P("@p1", _ordenId));

                _gridTrabajos.DataSource = t;
                _gridPiezas.DataSource = p;

                _lblInfo.Text = $"OT {_ordenId} | Trabajos: {t.Rows.Count} | Piezas: {p.Rows.Count}";
            }
        }

        private void CrearFactura(bool emitir)
        {
            if (_cboOrden.SelectedValue == null) return;
            _ordenId = Convert.ToInt64(_cboOrden.SelectedValue);

            var empresaId = LEGYAS.AppState.EmpresaId;
            if (empresaId <= 0)
            {
                MessageBox.Show(this, "Selecciona una empresa primero.", "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var path = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(path)) return;

            try
            {
                Factura f;
                using (var db = new AccessDb(path))
                    f = TallerFacturaBridge.BuildFacturaBorradorFromOrden(db, empresaId, _ordenId);

                using (var editor = new FacturaBorradorForm(f))
                {
                    if (editor.ShowDialog(this) != DialogResult.OK)
                        return;
                }

                var svc = new FacturacionService(empresaId);
                var facturaId = svc.SaveBorrador(f);
                f.Id = facturaId;

                if (emitir)
                    svc.Emitir(facturaId);

                
using (var db = new AccessDb(path))
{
    TallerFacturaBridge.MarkOrdenFacturada(db, _ordenId, facturaId);

    // Descontar stock SOLO si el usuario lo marca (regla VBSIR/LEGYAS)
    if (_chkDescontarStock != null && _chkDescontarStock.Checked)
    {
        var u = string.IsNullOrWhiteSpace(AppState.UsuarioLogin) ? AppState.UsuarioNombre : AppState.UsuarioLogin;
        try
        {
            RecambiosTallerBridgeService.ConsumirPiezasDeOrden(db, empresaId, _ordenId, u);
        }
        catch (Exception exStock)
        {
            MessageBox.Show(this,
                "Factura creada, pero falló el descuento de stock:\n" + exStock.Message,
                "Stock recambios", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
MessageBox.Show(this, $"Factura creada (ID={facturaId}).", "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LoadDetalle();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Facturar OT", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
