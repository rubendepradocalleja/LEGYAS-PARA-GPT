// Archivo: Facturacion/FacturaEditorForm.cs  (REEMPLAZAR ENTERO)
using System;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Clientes;
using LEGYAS.Data;
using LEGYAS.Recibos;

namespace LEGYAS.Facturacion
{
    public partial class FacturaEditorForm : LEGYAS.Core.LegyasModuleForm
    {
        private readonly long _facturaId;

        private TextBox _txtCliente, _txtSerie, _txtNumero, _txtEstado;
        private DateTimePicker _dtFecha;
        private DataGridView _grid;
        private Button _btnGuardar, _btnEmitir, _btnRecibo, _btnPickCliente;

        private long _clienteId;
        private string _clienteNif = "";
        private string _clienteDireccion = "";
        private string _clienteEmail = "";
        private string _clienteTelefono = "";

        private DataTable _dtCab;
        private DataTable _dtLin;

        public FacturaEditorForm(long facturaId)
        {
            _facturaId = facturaId;

            Text = "Factura #" + facturaId;
            Width = 1150;
            Height = 740;

            _dtFecha = new DateTimePicker { Width = 140 };
            _txtSerie = new TextBox { Width = 60 };
            _txtNumero = new TextBox { Width = 90, ReadOnly = true };
            _txtEstado = new TextBox { Width = 110, ReadOnly = true };
            _txtCliente = new TextBox { Width = 280 };

            _btnPickCliente = new Button { Text = "Cliente...", Width = 110 };
            _btnPickCliente.Click += (s, e) => PickCliente();

            _btnGuardar = new Button { Text = "Guardar", Width = 110 };
            _btnEmitir = new Button { Text = "Emitir", Width = 110 };
            _btnRecibo = new Button { Text = "Crear Recibo", Width = 120 };

            _btnGuardar.Click += (s, e) => Guardar();
            _btnEmitir.Click += (s, e) => Emitir();
            _btnRecibo.Click += (s, e) => CrearRecibo();

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 72, Padding = new Padding(8), AutoScroll = true };
            top.Controls.AddRange(new Control[]
            {
                new Label{Text="Fecha:", AutoSize=true, Padding=new Padding(0,8,0,0)}, _dtFecha,
                new Label{Text="Serie:", AutoSize=true, Padding=new Padding(10,8,0,0)}, _txtSerie,
                new Label{Text="Número:", AutoSize=true, Padding=new Padding(10,8,0,0)}, _txtNumero,
                new Label{Text="Estado:", AutoSize=true, Padding=new Padding(10,8,0,0)}, _txtEstado,
                new Label{Text="Cliente:", AutoSize=true, Padding=new Padding(10,8,0,0)}, _txtCliente,
                _btnPickCliente,
                _btnGuardar, _btnEmitir, _btnRecibo
            });

            _grid = new DataGridView { Dock = DockStyle.Fill, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };

            Controls.Add(_grid);
            Controls.Add(top);

            Load += (s, e) => Cargar();
        }

        private void Cargar()
        {
            using (var db = DbSession.OpenDb())
            {
                try { FacturacionBootstrap.Ensure(db); } catch { }

                var svc = new FacturasService(db);
                _dtCab = svc.LoadFactura(_facturaId);
                _dtLin = svc.LoadLineas(_facturaId);

                if (_dtCab.Rows.Count > 0)
                {
                    var r = _dtCab.Rows[0];
                    _dtFecha.Value = Convert.ToDateTime(r["Fecha"]);
                    _txtSerie.Text = Convert.ToString(r["Serie"]) ?? "F";
                    _txtNumero.Text = Convert.ToString(r["Numero"]) ?? "0";
                    _txtEstado.Text = Convert.ToString(r["Estado"]) ?? "";
                    _txtCliente.Text = Convert.ToString(r["Cliente"]) ?? "";

                    _clienteId = SafeToLong(r, "ClienteId");
                    _clienteNif = SafeToString(r, "ClienteNif");
                    _clienteDireccion = SafeToString(r, "ClienteDireccion");
                    _clienteEmail = SafeToString(r, "ClienteEmail");
                    _clienteTelefono = SafeToString(r, "ClienteTelefono");
                }
            }

            _grid.DataSource = _dtLin;
        }

        private void PickCliente()
        {
            try
            {
                using (var f = new ClientePickerForm(EmpresaId))
                {
                    if (f.ShowDialog(this) != DialogResult.OK) return;

                    _clienteId = f.SelectedId;
                    _txtCliente.Text = f.SelectedNombre ?? "";
                    _clienteNif = f.SelectedCif ?? "";
                    _clienteDireccion = f.SelectedDireccion ?? "";
                    _clienteTelefono = f.SelectedTelefono ?? "";
                    _clienteEmail = f.SelectedEmail ?? "";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Cliente", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Guardar()
        {
            using (var db = DbSession.OpenDb())
            {
                try { FacturacionBootstrap.Ensure(db); } catch { }

                try
                {
                    db.ExecuteNonQuery(
                        "UPDATE FAC_Facturas SET Fecha=?, Serie=?, Cliente=?, ClienteId=?, ClienteNif=?, ClienteDireccion=?, ClienteEmail=?, ClienteTelefono=? WHERE Id=?",
                        AccessDb.P("@p1", _dtFecha.Value.Date),
                        AccessDb.P("@p2", (_txtSerie.Text ?? "F").Trim()),
                        AccessDb.P("@p3", (_txtCliente.Text ?? "").Trim()),
                        AccessDb.P("@p4", _clienteId),
                        AccessDb.P("@p5", _clienteNif ?? ""),
                        AccessDb.P("@p6", _clienteDireccion ?? ""),
                        AccessDb.P("@p7", _clienteEmail ?? ""),
                        AccessDb.P("@p8", _clienteTelefono ?? ""),
                        AccessDb.P("@p9", _facturaId)
                    );
                }
                catch
                {
                    db.ExecuteNonQuery(
                        "UPDATE FAC_Facturas SET Fecha=?, Serie=?, Cliente=? WHERE Id=?",
                        AccessDb.P("@p1", _dtFecha.Value.Date),
                        AccessDb.P("@p2", (_txtSerie.Text ?? "F").Trim()),
                        AccessDb.P("@p3", (_txtCliente.Text ?? "").Trim()),
                        AccessDb.P("@p4", _facturaId)
                    );
                }

                var svc = new FacturasService(db);
                svc.SaveLineas(_facturaId, _dtLin);
            }

            Cargar();
        }

        private void Emitir()
        {
            using (var db = DbSession.OpenDb())
            {
                var svc = new FacturasService(db);
                svc.Emitir(EmpresaId, _facturaId);
            }
            Cargar();
        }

        private void CrearRecibo()
        {
            long recId;
            using (var db = DbSession.OpenDb())
            {
                var rec = new RecibosService(db);
                recId = rec.CreateFromFactura(EmpresaId, _facturaId);
            }

            MessageBox.Show("Recibo creado: " + recId, "Recibos");
        }

        private static long SafeToLong(DataRow r, string col)
        {
            try
            {
                if (!r.Table.Columns.Contains(col)) return 0;
                var v = r[col];
                if (v == DBNull.Value || v == null) return 0;
                long n;
                return long.TryParse(Convert.ToString(v), out n) ? n : 0;
            }
            catch { return 0; }
        }

        private static string SafeToString(DataRow r, string col)
        {
            try
            {
                if (!r.Table.Columns.Contains(col)) return "";
                return Convert.ToString(r[col]) ?? "";
            }
            catch { return ""; }
        }
    }
}
