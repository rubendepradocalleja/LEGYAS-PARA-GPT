using System;
using System.Data;
using System.Globalization;
using System.Windows.Forms;
using LEGYAS.Core;
using LEGYAS.Data;
using LEGYAS.Facturacion;

namespace LEGYAS.Comercial
{
    public partial class ComercialOperacionEditorForm : Form
    {
        private long _opId;
        private readonly bool _facturarDirecto;

        private ComboBox _cboTipo, _cboVehiculo;
        private TextBox _txtClienteId, _txtTotal, _txtObs;
        private DataGridView _gridLineas;
        private Button _btnAddLinea, _btnDelLinea, _btnGuardar, _btnFacturar, _btnCerrar;

        public ComercialOperacionEditorForm(long operacionId, bool facturarDirecto = false)
        {
            _opId = operacionId;
            _facturarDirecto = facturarDirecto;

            InitializeComponent();

            BuildUi();
            LoadData();

            Shown += (s, e) =>
            {
                if (_facturarDirecto)
                {
                    try { Facturar(); }
                    catch (Exception ex) { MessageBox.Show(ex.Message); }
                }
            };
        }

        private void BuildUi()
        {
            Width = 980;
            Height = 620;
            StartPosition = FormStartPosition.CenterParent;
            Text = "Comercial - Operación";

            var top = new Panel { Dock = DockStyle.Top, Height = 120 };
            var mid = new Panel { Dock = DockStyle.Fill };
            var footer = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 48, FlowDirection = FlowDirection.RightToLeft };

            _cboTipo = new ComboBox { Width = 180, DropDownStyle = ComboBoxStyle.DropDownList };
            _cboTipo.Items.AddRange(new object[] { "VENTA", "COMPRA", "CAMBIO", "MEJORA" });
            _cboTipo.SelectedIndex = 0;

            _cboVehiculo = new ComboBox { Width = 520, DropDownStyle = ComboBoxStyle.DropDownList };

            _txtClienteId = new TextBox { Width = 120 };
            _txtTotal = new TextBox { Width = 120, Text = "0" };
            _txtObs = new TextBox { Width = 860 };

            _gridLineas = new DataGridView { Dock = DockStyle.Fill, AllowUserToAddRows = true, AllowUserToDeleteRows = true };
            _gridLineas.Columns.Add("Concepto", "Concepto");
            _gridLineas.Columns.Add("Importe", "Importe");

            _btnAddLinea = new Button { Text = "+ Línea", Width = 100 };
            _btnDelLinea = new Button { Text = "- Línea", Width = 100 };
            _btnGuardar = new Button { Text = "Guardar", Width = 110 };
            _btnFacturar = new Button { Text = "Facturar", Width = 110 };
            _btnCerrar = new Button { Text = "Cerrar", Width = 110 };

            _btnAddLinea.Click += (s, e) => _gridLineas.Rows.Add();
            _btnDelLinea.Click += (s, e) =>
            {
                if (_gridLineas.CurrentRow != null && !_gridLineas.CurrentRow.IsNewRow)
                    _gridLineas.Rows.Remove(_gridLineas.CurrentRow);
            };
            _btnGuardar.Click += (s, e) => { try { Guardar(); MessageBox.Show("Guardado."); } catch (Exception ex) { MessageBox.Show(ex.Message); } };
            _btnFacturar.Click += (s, e) => { try { Facturar(); } catch (Exception ex) { MessageBox.Show(ex.Message); } };
            _btnCerrar.Click += (s, e) => Close();

            footer.Controls.Add(_btnCerrar);
            footer.Controls.Add(_btnFacturar);
            footer.Controls.Add(_btnGuardar);
            footer.Controls.Add(_btnDelLinea);
            footer.Controls.Add(_btnAddLinea);

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 6, RowCount = 3 };
            for (int i = 0; i < 6; i++) layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, i == 2 ? 35 : 13));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));

            layout.Controls.Add(new Label { Text = "Tipo", AutoSize = true }, 0, 0);
            layout.Controls.Add(_cboTipo, 1, 0);
            layout.Controls.Add(new Label { Text = "Vehículo", AutoSize = true }, 2, 0);
            layout.Controls.Add(_cboVehiculo, 3, 0);
            layout.SetColumnSpan(_cboVehiculo, 3);

            layout.Controls.Add(new Label { Text = "ClienteId", AutoSize = true }, 0, 1);
            layout.Controls.Add(_txtClienteId, 1, 1);
            layout.Controls.Add(new Label { Text = "Total", AutoSize = true }, 2, 1);
            layout.Controls.Add(_txtTotal, 3, 1);

            layout.Controls.Add(new Label { Text = "Obs", AutoSize = true }, 0, 2);
            layout.Controls.Add(_txtObs, 1, 2);
            layout.SetColumnSpan(_txtObs, 5);

            top.Controls.Add(layout);
            mid.Controls.Add(_gridLineas);

            Controls.Add(mid);
            Controls.Add(footer);
            Controls.Add(top);
        }

        private void LoadData()
        {
            var path = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(path)) return;

            using (var db = new AccessDb(path))
            {
                ComercialBootstrap.Ensure(db);

                int empresaId = EmpresaScope.EmpresaIdSafe;

                var dtV = db.Query("SELECT Id, Matricula, Marca, Modelo, Estado FROM V_Vehiculos WHERE EmpresaId=? ORDER BY Id DESC",
                    AccessDb.P("@p1", empresaId));

                _cboVehiculo.Items.Clear();
                foreach (DataRow r in dtV.Rows)
                {
                    _cboVehiculo.Items.Add(new VehItem
                    {
                        Id = ToLong(r["Id"]),
                        Matricula = Convert.ToString(r["Matricula"]),
                        Marca = Convert.ToString(r["Marca"]),
                        Modelo = Convert.ToString(r["Modelo"]),
                        Estado = Convert.ToString(r["Estado"])
                    });
                }
                if (_cboVehiculo.Items.Count > 0) _cboVehiculo.SelectedIndex = 0;

                if (_opId > 0)
                {
                    var dt = db.Query("SELECT * FROM V_Operaciones WHERE Id=? AND EmpresaId=?",
                        AccessDb.P("@p1", _opId),
                        AccessDb.P("@p2", empresaId));

                    if (dt.Rows.Count > 0)
                    {
                        var row = dt.Rows[0];
                        string tipo = Convert.ToString(row["Tipo"] ?? "VENTA") ?? "VENTA";
                        int idx = _cboTipo.Items.IndexOf(tipo);
                        _cboTipo.SelectedIndex = idx >= 0 ? idx : 0;

                        long vehId = ToLong(row["VehiculoId"]);
                        SelectVehiculo(vehId);

                        _txtClienteId.Text = Convert.ToString(row["ClienteId"] ?? "0");
                        _txtTotal.Text = Convert.ToString(row["Total"] ?? "0");
                        _txtObs.Text = Convert.ToString(row["Observaciones"] ?? "");

                        _gridLineas.Rows.Clear();
                        var dtL = db.Query("SELECT Concepto, Importe FROM V_OperacionLineas WHERE OperacionId=? AND EmpresaId=? ORDER BY Id",
                            AccessDb.P("@p1", _opId),
                            AccessDb.P("@p2", empresaId));

                        foreach (DataRow lr in dtL.Rows)
                            _gridLineas.Rows.Add(Convert.ToString(lr["Concepto"]), Convert.ToString(lr["Importe"]));
                    }
                }
            }
        }

        private void SelectVehiculo(long vehId)
        {
            for (int i = 0; i < _cboVehiculo.Items.Count; i++)
            {
                var it = _cboVehiculo.Items[i] as VehItem;
                if (it != null && it.Id == vehId)
                {
                    _cboVehiculo.SelectedIndex = i;
                    return;
                }
            }
        }

        private void Guardar()
        {
            int empresaId = EmpresaScope.EmpresaIdSafe;

            var path = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(path)) return;

            using (var db = new AccessDb(path))
            {
                ComercialBootstrap.Ensure(db);

                var tipo = Convert.ToString(_cboTipo.SelectedItem ?? "VENTA") ?? "VENTA";
                var v = _cboVehiculo.SelectedItem as VehItem;
                if (v == null || v.Id <= 0) throw new InvalidOperationException("Selecciona un vehículo.");

                long clienteId;
                long.TryParse((_txtClienteId.Text ?? "").Trim(), out clienteId);
                if (clienteId <= 0) throw new InvalidOperationException("ClienteId inválido.");

                decimal total = ParseDec(_txtTotal.Text);
                if (total < 0m) throw new InvalidOperationException("Total inválido.");

                string obs = _txtObs.Text ?? "";

                if (_opId <= 0)
                {
                    db.ExecuteNonQuery(
                        "INSERT INTO V_Operaciones (EmpresaId, VehiculoId, Tipo, Fecha, ClienteId, Estado, Total, Margen, FacturaId, Observaciones) VALUES (?,?,?,?,?,?,?,?,?,?)",
                        AccessDb.P("@p1", empresaId),
                        AccessDb.P("@p2", v.Id),
                        AccessDb.P("@p3", tipo),
                        AccessDb.P("@p4", DateTime.Today),
                        AccessDb.P("@p5", clienteId),
                        AccessDb.P("@p6", "ABIERTA"),
                        AccessDb.P("@p7", (double)total),
                        AccessDb.P("@p8", 0d),
                        AccessDb.P("@p9", DBNull.Value),
                        AccessDb.P("@p10", obs)
                    );

                    // @@IDENTITY (sin ExecuteScalarLong)
                    long newId = 0;
                    try
                    {
                        var idDt = db.Query("SELECT @@IDENTITY AS NewId");
                        if (idDt.Rows.Count > 0) newId = ToLong(idDt.Rows[0]["NewId"]);
                    }
                    catch { }
                    _opId = newId;
                }
                else
                {
                    db.ExecuteNonQuery(
                        "UPDATE V_Operaciones SET VehiculoId=?, Tipo=?, ClienteId=?, Total=?, Observaciones=? WHERE Id=? AND EmpresaId=?",
                        AccessDb.P("@p1", v.Id),
                        AccessDb.P("@p2", tipo),
                        AccessDb.P("@p3", clienteId),
                        AccessDb.P("@p4", (double)total),
                        AccessDb.P("@p5", obs),
                        AccessDb.P("@p6", _opId),
                        AccessDb.P("@p7", empresaId)
                    );
                }

                db.ExecuteNonQuery("DELETE FROM V_OperacionLineas WHERE OperacionId=? AND EmpresaId=?",
                    AccessDb.P("@p1", _opId),
                    AccessDb.P("@p2", empresaId));

                foreach (DataGridViewRow gr in _gridLineas.Rows)
                {
                    if (gr.IsNewRow) continue;

                    string concepto = Convert.ToString(gr.Cells["Concepto"].Value ?? "") ?? "";
                    decimal imp = ParseDec(Convert.ToString(gr.Cells["Importe"].Value ?? "0"));

                    if (string.IsNullOrWhiteSpace(concepto) && imp == 0m) continue;

                    db.ExecuteNonQuery(
                        "INSERT INTO V_OperacionLineas (EmpresaId, OperacionId, Concepto, Importe) VALUES (?,?,?,?)",
                        AccessDb.P("@p1", empresaId),
                        AccessDb.P("@p2", _opId),
                        AccessDb.P("@p3", concepto),
                        AccessDb.P("@p4", (double)imp)
                    );
                }
            }
        }

        private void Facturar()
        {
            if (_opId <= 0)
            {
                Guardar();
                return;
            }

            var tipo = Convert.ToString(_cboTipo.SelectedItem ?? "VENTA") ?? "VENTA";
            if (!string.Equals(tipo, "VENTA", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Solo se puede facturar una operación de tipo VENTA.");

            var v = _cboVehiculo.SelectedItem as VehItem;
            if (v == null || v.Id <= 0) throw new InvalidOperationException("Selecciona un vehículo.");

            long clienteId;
            long.TryParse((_txtClienteId.Text ?? "").Trim(), out clienteId);
            if (clienteId <= 0) throw new InvalidOperationException("ClienteId inválido.");

            decimal total = ParseDec(_txtTotal.Text);
            if (total <= 0m) throw new InvalidOperationException("Total inválido.");

            int empresaId = EmpresaScope.EmpresaIdSafe;

            var f = new Factura
            {
                EmpresaId = empresaId,
                Serie = "",
                Fecha = DateTime.Today,
                Estado = "BORRADOR",
                ClienteId = clienteId,
                ClienteNombre = "",
                Direccion = "",
                Nif = "",
                Observaciones = "Venta vehículo (Comercial)",
            };

            f.Lineas.Add(new FacturaLinea
            {
                Orden = 1,
                Concepto = "Venta vehículo " + (v.Matricula ?? "") + " (Id=" + v.Id + ")",
                Cantidad = 1m,
                PrecioUnitario = total,
                DtoPct = 0m,
                IvaPct = 21m
            });

            var svc = new FacturacionService(empresaId);
            long facturaId = svc.SaveBorrador(f);
            svc.Emitir(facturaId);

            var path = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(path)) return;

            using (var db = new AccessDb(path))
            {
                ComercialBootstrap.Ensure(db);

                db.ExecuteNonQuery("UPDATE V_Operaciones SET Estado='FACTURADA', FacturaId=? WHERE Id=? AND EmpresaId=?",
                    AccessDb.P("@p1", facturaId),
                    AccessDb.P("@p2", _opId),
                    AccessDb.P("@p3", empresaId));

                db.ExecuteNonQuery("UPDATE V_Vehiculos SET Estado='VENDIDO', Pvp=? WHERE Id=? AND EmpresaId=?",
                    AccessDb.P("@p1", (double)total),
                    AccessDb.P("@p2", v.Id),
                    AccessDb.P("@p3", empresaId));
            }

            MessageBox.Show(this, "Factura emitida (Id=" + facturaId + ").", "Comercial", MessageBoxButtons.OK, MessageBoxIcon.Information);
            Close();
        }

        private static decimal ParseDec(string s)
        {
            decimal n;
            if (decimal.TryParse((s ?? "0").Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out n)) return n;
            if (decimal.TryParse((s ?? "0").Trim(), NumberStyles.Any, CultureInfo.CurrentCulture, out n)) return n;
            return 0m;
        }

        private static long ToLong(object o)
        {
            long n;
            long.TryParse(Convert.ToString(o), out n);
            return n;
        }

        private sealed class VehItem
        {
            public long Id;
            public string Matricula;
            public string Marca;
            public string Modelo;
            public string Estado;

            public override string ToString()
            {
                return (Matricula ?? "") + " - " + (Marca ?? "") + " " + (Modelo ?? "") + " (" + (Estado ?? "") + ")";
            }
        }
    }
}
