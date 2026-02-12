using System.Globalization;
using System;
using System.Data;
using System.Windows.Forms;

using LEGYAS.Data;
using LEGYAS.Facturacion;
using LEGYAS.Recibos;

namespace LEGYAS.Comercial
{
    /// <summary>
    /// Venta rápida: selecciona vehículo + cliente + total, emite factura y marca vehículo VENDIDO.
    /// Cubre el circuito Comercial → Facturación → Recibos (si aplica).
    /// </summary>
    public sealed class ComercialVentaRapidaForm : Form
    {
        private ComboBox cmbVeh;
        private TextBox txtClienteId;
        private TextBox txtTotal;
        private TextBox txtSerie;
        private Button btnEmitir;
        private Label lbl;

        public ComercialVentaRapidaForm()
        {
            Text = "Comercial - Venta rápida";
            Width = 520;
            Height = 260;
            StartPosition = FormStartPosition.CenterParent;

            lbl = new Label { Dock = DockStyle.Top, Height = 24, Text = "Emite factura de vehículo y actualiza estado a VENDIDO." };
            Controls.Add(lbl);

            var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 5, Padding = new Padding(12) };
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65));

            panel.Controls.Add(new Label { Text = "Vehículo (Id - Matricula)", AutoSize = true }, 0, 0);
            cmbVeh = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            panel.Controls.Add(cmbVeh, 1, 0);

            panel.Controls.Add(new Label { Text = "ClienteId", AutoSize = true }, 0, 1);
            txtClienteId = new TextBox { Dock = DockStyle.Fill };
            panel.Controls.Add(txtClienteId, 1, 1);

            panel.Controls.Add(new Label { Text = "Total", AutoSize = true }, 0, 2);
            txtTotal = new TextBox { Dock = DockStyle.Fill, Text = "0" };
            panel.Controls.Add(txtTotal, 1, 2);

            panel.Controls.Add(new Label { Text = "Serie factura", AutoSize = true }, 0, 3);
            txtSerie = new TextBox { Dock = DockStyle.Fill, Text = "A" };
            panel.Controls.Add(txtSerie, 1, 3);

            btnEmitir = new Button { Text = "Emitir factura y vender", Dock = DockStyle.Fill, Height = 36 };
            btnEmitir.Click += BtnEmitir_Click;
            panel.Controls.Add(btnEmitir, 0, 4);
            panel.SetColumnSpan(btnEmitir, 2);

            Controls.Add(panel);

            Load += (s, e) => LoadVehiculos();
        }

        private void LoadVehiculos()
        {
            try
            {
                var path = AppDb.ResolveMainDbPath();
                if (string.IsNullOrWhiteSpace(path)) return;

                using (var db = new AccessDb(path))
                {
                    ComercialBootstrap.Ensure(db);
                    var dt = db.Query("SELECT Id, Matricula, Marca, Modelo, Estado FROM V_Vehiculos ORDER BY Id DESC");
                    cmbVeh.Items.Clear();
                    foreach (DataRow r in dt.Rows)
                    {
                        var id = Convert.ToInt64(r["Id"]);
                        var mat = Convert.ToString(r["Matricula"] ?? "");
                        var marca = Convert.ToString(r["Marca"] ?? "");
                        var modelo = Convert.ToString(r["Modelo"] ?? "");
                        var estado = Convert.ToString(r["Estado"] ?? "");
                        cmbVeh.Items.Add(new VehItem { Id = id, Text = id + " - " + mat + " " + marca + " " + modelo + " [" + estado + "]" });
                    }
                    if (cmbVeh.Items.Count > 0) cmbVeh.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnEmitir_Click(object sender, EventArgs e)
        {
            try
            {
                if (cmbVeh.Items.Count > 0 && cmbVeh.SelectedIndex < 0) cmbVeh.SelectedIndex = 0;

                var item = cmbVeh.SelectedItem as VehItem;
                if (item == null)
                {
                    MessageBox.Show("Selecciona un vehículo.", "Venta rápida", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                int empresaId = LEGYAS.AppState.EmpresaId;
                if (empresaId <= 0)
                {
                    MessageBox.Show("Selecciona una empresa primero.", "Venta rápida", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                // ====== Inputs UI ======
                int clienteId = ParseInt(txtClienteId.Text);
                if (clienteId <= 0)
                {
                    MessageBox.Show("ClienteId inválido.", "Venta rápida", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtClienteId.Focus();
                    return;
                }

                decimal total = ParseDec(txtTotal.Text);
                if (total <= 0m)
                {
                    MessageBox.Show("Total inválido (debe ser > 0).", "Venta rápida", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtTotal.Focus();
                    return;
                }

                // Crear factura (borrador + emitir)
                var f = new Factura();
                f.EmpresaId = empresaId;
                f.Serie = (txtSerie.Text ?? "A").Trim();
                f.ClienteId = clienteId;
                f.Nombre = "Cliente " + clienteId;
                f.Nif = "";
                f.Direccion = "";
                f.CP = "";
                f.Poblacion = "";
                f.Provincia = "";
                f.Pais = "";
                f.Fecha = DateTime.Now;
                f.Observaciones = "Venta vehículo (rápida)";

                var li = new FacturaLinea();
                li.Orden = 1;
                li.Concepto = "Venta vehículo Id=" + item.Id;
                li.Cantidad = 1m;
                li.PrecioUnitario = total;
                li.DtoPct = 0m;
                li.IvaPct = 21m;
                f.Lineas.Add(li);

                var svc = new FacturacionService(empresaId);
                var facturaId = svc.SaveBorrador(f);
                svc.Emitir(facturaId);

                // Marca vehículo vendido + crea operación
                var path = AppDb.ResolveMainDbPath();
                using (var db = new AccessDb(path))
                {
                    ComercialBootstrap.Ensure(db);
                    db.Execute("UPDATE V_Vehiculos SET Estado='VENDIDO' WHERE Id=?", AccessDb.P("@p1", item.Id));
                    db.Execute(
                        "INSERT INTO V_Operaciones (VehiculoId, Tipo, Fecha, ClienteId, Estado, Total, Margen, FacturaId, Observaciones) VALUES (?,?,?,?,?,?,?,?,?)",
                        AccessDb.P("@p1", item.Id),
                        AccessDb.P("@p2", "VENTA"),
                        AccessDb.P("@p3", DateTime.Now),
                        AccessDb.P("@p4", clienteId),
                        AccessDb.P("@p5", "FACTURADA"),
                        AccessDb.P("@p6", total),
                        AccessDb.P("@p7", 0m),
                        AccessDb.P("@p8", facturaId),
                        AccessDb.P("@p9", "Venta rápida")
                    );
                }

                // Generar recibo si aplica
                try
                {
                    using (var db = new AccessDb(AppDb.ResolveMainDbPath()))
                    {
                        var rs = new RecibosService(db);
                        rs.TryGenerarDesdeFactura(empresaId, facturaId);
                    }
                }
                catch { }

                MessageBox.Show("Factura emitida y vehículo vendido.\nFacturaId=" + facturaId, "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private static int ParseInt(string s)
        {
            int n;
            if (int.TryParse((s ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) return n;
            if (int.TryParse((s ?? "").Trim(), NumberStyles.Integer, CultureInfo.CurrentCulture, out n)) return n;
            return 0;
        }

        private static decimal ParseDec(string s)
        {
            decimal n;
            var t = (s ?? "0").Trim();

            if (decimal.TryParse(t, NumberStyles.Any, CultureInfo.InvariantCulture, out n)) return n;
            if (decimal.TryParse(t, NumberStyles.Any, CultureInfo.CurrentCulture, out n)) return n;

            // admite coma o punto
            t = t.Replace(",", ".");
            if (decimal.TryParse(t, NumberStyles.Any, CultureInfo.InvariantCulture, out n)) return n;

            return 0m;
        }


        private sealed class VehItem
        {
            public long Id;
            public string Text;
            public override string ToString() { return Text; }
        }
    }
}
