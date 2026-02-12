using Legyas.Core;
using LEGYAS;
using LEGYAS.Data;
using LEGYAS.Facturacion;
using LEGYAS.Recambios;
using System;
using System.Data;
using System.Windows.Forms;

namespace Legyas.Recambios
{
    public sealed class RecambiosSalidaEditorForm : LegyasModuleForm
    {
        private long _salidaId;
        private long _albaranId;
        private long _facturaId;

        private DateTimePicker _dtFecha;
        private TextBox _txtSerie, _txtNumero, _txtCliente, _txtMotivo, _txtRef, _txtObs;
        private DataGridView _grid;

        private Button _btnGuardar, _btnEmitir, _btnAlbaran;
        private Button _btnFactBorrador, _btnEmitirRecibo, _btnEmitirCobrar, _btnPdfs, _btnAbrirFactura;
        private Label _lblInfo;

        private DataTable _dtLineas;

        public RecambiosSalidaEditorForm(long salidaId, string motivoPreset = null)
        {
            _salidaId = salidaId;

            Text = salidaId <= 0 ? "Salida (Nuevo)" : "Salida (Editar)";
            Width = 1180;
            Height = 760;
            StartPosition = FormStartPosition.CenterParent;

            _dtFecha = new DateTimePicker { Width = 140, Value = DateTime.Today };
            _txtSerie = new TextBox { Width = 60, Text = "A" };
            _txtNumero = new TextBox { Width = 90, Text = "0" };
            _txtCliente = new TextBox { Width = 220 };
            _txtMotivo = new TextBox { Width = 200, Text = string.IsNullOrWhiteSpace(motivoPreset) ? "Salida" : motivoPreset.Trim() };
            _txtRef = new TextBox { Width = 140 };
            _txtObs = new TextBox { Width = 220 };

            _btnGuardar = new Button { Text = "Guardar", Width = 110 };
            _btnEmitir = new Button { Text = "Guardar y Emitir (stock)", Width = 170 };
            _btnAlbaran = new Button { Text = "Albarán", Width = 90 };

            // ✅ SALTO GIGANTE: cierre de circuito
            _btnFactBorrador = new Button { Text = "Factura (borrador)", Width = 140 };
            _btnEmitirRecibo = new Button { Text = "Emitir + Recibo", Width = 125 };
            _btnEmitirCobrar = new Button { Text = "Emitir + Cobrar", Width = 125 };
            _btnPdfs = new Button { Text = "PDFs", Width = 70 };
            _btnAbrirFactura = new Button { Text = "Abrir factura", Width = 105 };

            _btnGuardar.Click += (s, e) => Guardar(emitir: false, cerrar: true);
            _btnEmitir.Click += (s, e) => Guardar(emitir: true, cerrar: true);
            _btnAlbaran.Click += (s, e) => CrearOAbrirAlbaran();

            _btnFactBorrador.Click += (s, e) => Facturar(emitirFactura: false, crearRecibo: false, cobrar: false, exportPdf: false);
            _btnEmitirRecibo.Click += (s, e) => Facturar(emitirFactura: true, crearRecibo: true, cobrar: false, exportPdf: false);
            _btnEmitirCobrar.Click += (s, e) => Facturar(emitirFactura: true, crearRecibo: true, cobrar: true, exportPdf: false);
            _btnPdfs.Click += (s, e) => Facturar(emitirFactura: true, crearRecibo: true, cobrar: true, exportPdf: true);
            _btnAbrirFactura.Click += (s, e) => AbrirFactura();

            var top = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 98,
                Padding = new Padding(8),
                AutoScroll = true,
                WrapContents = true
            };

            _lblInfo = new Label { AutoSize = true, Text = "Factura: -" };

            top.Controls.AddRange(new Control[]
            {
                new Label{Text="Fecha:", AutoSize=true, Padding=new Padding(0,8,0,0)}, _dtFecha,
                new Label{Text="Serie:", AutoSize=true, Padding=new Padding(10,8,0,0)}, _txtSerie,
                new Label{Text="Número:", AutoSize=true, Padding=new Padding(10,8,0,0)}, _txtNumero,
                new Label{Text="Cliente:", AutoSize=true, Padding=new Padding(10,8,0,0)}, _txtCliente,
                new Label{Text="Motivo:", AutoSize=true, Padding=new Padding(10,8,0,0)}, _txtMotivo,
                new Label{Text="Ref:", AutoSize=true, Padding=new Padding(10,8,0,0)}, _txtRef,
                new Label{Text="Obs:", AutoSize=true, Padding=new Padding(10,8,0,0)}, _txtObs,

                _btnGuardar, _btnEmitir, _btnAlbaran,
                new Label{Text="  |  ", AutoSize=true, Padding=new Padding(0,8,0,0)},
                _btnFactBorrador, _btnEmitirRecibo, _btnEmitirCobrar, _btnPdfs, _btnAbrirFactura,
                new Label{Text="   ", AutoSize=true},
                _lblInfo
            });

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = true,
                AllowUserToDeleteRows = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells,
                SelectionMode = DataGridViewSelectionMode.CellSelect
            };

            Controls.Add(_grid);
            Controls.Add(top);

            Load += (s, e) => LoadData();
        }

        private static AccessDb OpenDbSmart()
        {
            if (DbSession.IsReady) return DbSession.OpenDb();
            return AccessDb.OpenMain();
        }

        private void LoadData()
        {
            using (var db = OpenDbSmart())
            {
                var svc = new RecambiosDocumentosService(db);

                if (_salidaId > 0)
                {
                    var cab = svc.LoadSalida(_salidaId);
                    if (cab.Rows.Count > 0)
                    {
                        var r0 = cab.Rows[0];
                        _dtFecha.Value = ToDate(r0["Fecha"], DateTime.Today);
                        _txtSerie.Text = (Convert.ToString(r0["Serie"]) ?? "A").Trim();
                        _txtNumero.Text = Convert.ToString(r0["Numero"]) ?? "0";
                        _txtCliente.Text = Convert.ToString(r0["Cliente"]) ?? "";
                        _txtMotivo.Text = Convert.ToString(r0["Motivo"]) ?? "";
                        _txtRef.Text = Convert.ToString(r0["Ref"]) ?? "";
                        _txtObs.Text = Convert.ToString(r0["Observaciones"]) ?? "";
                        try { _albaranId = Convert.ToInt64(r0["AlbaranId"]); } catch { _albaranId = 0; }

                        // Best-effort: salida->factura si existe columna
                        try { _facturaId = Convert.ToInt64(r0["FacturaId"]); } catch { _facturaId = 0; }
                    }

                    _dtLineas = svc.LoadSalidaLineas(_salidaId);
                }
                else
                {
                    _dtLineas = svc.BuildSalidaLineasTable();
                }

                // Si no viene por salida, intentar desde albarán
                if (_facturaId <= 0 && _albaranId > 0)
                    _facturaId = TryGetFacturaIdFromAlbaran(db, _albaranId);

                _grid.DataSource = _dtLineas;
            }

            RefreshInfo();
        }

        private void RefreshInfo()
        {
            _btnAbrirFactura.Enabled = _facturaId > 0;
            _lblInfo.Text = _facturaId > 0 ? ("Factura: ID=" + _facturaId) : "Factura: -";
        }

        private void Guardar(bool emitir, bool cerrar)
        {
            if (AppState.EmpresaId <= 0)
            {
                MessageBox.Show("Selecciona una empresa.", "Recambios", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var db = OpenDbSmart())
            {
                var svc = new RecambiosDocumentosService(db);

                var fecha = _dtFecha.Value.Date;
                var serie = (_txtSerie.Text ?? "A").Trim();
                var numero = ToLong(_txtNumero.Text);
                var cliente = (_txtCliente.Text ?? "").Trim();
                var motivo = (_txtMotivo.Text ?? "").Trim();
                var refDoc = (_txtRef.Text ?? "").Trim();
                var obs = (_txtObs.Text ?? "").Trim();

                long? albaranIdNullable = _albaranId > 0 ? (long?)_albaranId : null;

                if (_salidaId <= 0)
                    _salidaId = svc.CreateSalida(fecha, serie, numero, cliente, motivo, albaranIdNullable, refDoc, obs);
                else
                    svc.UpdateSalida(_salidaId, fecha, serie, numero, cliente, motivo, albaranIdNullable, refDoc, obs);

                svc.SaveSalidaLineas(_salidaId, _dtLineas);

                if (emitir)
                    svc.EmitirSalida(AppState.EmpresaId, _salidaId);

                if (cerrar)
                    Close();
            }
        }

        private void AsegurarSalidaGuardada()
        {
            // Guardar sin cerrar
            Guardar(emitir: false, cerrar: false);
        }

        private void AsegurarSalidaEmitida(AccessDb db)
        {
            if (AppState.EmpresaId <= 0) throw new InvalidOperationException("Empresa no seleccionada.");
            if (_salidaId <= 0) throw new InvalidOperationException("Guarda la salida primero.");

            var dt = db.Query("SELECT Estado FROM R_Salidas WHERE Id=?", AccessDb.P("@p1", _salidaId));
            var estado = (dt.Rows.Count > 0) ? (Convert.ToString(dt.Rows[0][0]) ?? "") : "";
            if (estado.Equals("EMITIDA", StringComparison.OrdinalIgnoreCase)) return;

            var svc = new RecambiosDocumentosService(db);
            svc.EmitirSalida(AppState.EmpresaId, _salidaId);
        }

        private void CrearOAbrirAlbaran()
        {
            if (AppState.EmpresaId <= 0)
            {
                MessageBox.Show("Selecciona una empresa.", "Albarán", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (_salidaId <= 0)
            {
                MessageBox.Show("Guarda la salida primero.", "Albarán", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var db = OpenDbSmart())
            {
                var bridge = new RecambiosSalidaAlbaranBridge(db);
                _albaranId = bridge.CreateAlbaranFromSalida(AppState.EmpresaId, _salidaId, emitirAlbaran: false);
            }

            if (_albaranId > 0)
            {
                using (var f = new AlbaranBorradorForm(_albaranId))
                    f.ShowDialog(this);

                using (var db = OpenDbSmart())
                    _facturaId = TryGetFacturaIdFromAlbaran(db, _albaranId);

                RefreshInfo();
            }
        }

        private void Facturar(bool emitirFactura, bool crearRecibo, bool cobrar, bool exportPdf)
        {
            if (AppState.EmpresaId <= 0)
            {
                MessageBox.Show("Selecciona una empresa.", "Recambios", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                // 1) Guardar salida + líneas
                AsegurarSalidaGuardada();

                using (var db = OpenDbSmart())
                {
                    // 2) Emitir salida para mover stock
                    AsegurarSalidaEmitida(db);

                    // 3) Circuito: Salida -> Factura -> Recibo (+ Cobro)
                    _facturaId = RecambiosFacturacionCircuitService.CrearFacturaDesdeSalida(
                        db,
                        AppState.EmpresaId,
                        _salidaId,
                        emitirFactura,
                        crearRecibo,
                        cobrar,
                        usuario: AppState.UsuarioLogin
                    );

                    if (exportPdf && _facturaId > 0)
                        RecambiosFacturacionCircuitService.ExportarPdfFacturaYRecibo(db, AppState.EmpresaId, _facturaId);
                }

                RefreshInfo();

                if (_facturaId > 0)
                {
                    using (var f = new FacturaEditorForm(_facturaId))
                        f.ShowDialog(this);
                }
                else
                {
                    MessageBox.Show("No se pudo generar la factura.", "Recambios", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Circuito Recambios", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void AbrirFactura()
        {
            if (_facturaId <= 0)
            {
                MessageBox.Show("Aún no hay factura asociada.", "Factura", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var f = new FacturaEditorForm(_facturaId))
                f.ShowDialog(this);
        }

        private static long TryGetFacturaIdFromAlbaran(AccessDb db, long albaranId)
        {
            try
            {
                var o = db.ExecuteScalar("SELECT FacturaId FROM ALB_Albaranes WHERE Id=?", AccessDb.P("@p1", albaranId));
                if (o == null || o == DBNull.Value) return 0;
                long n; long.TryParse(Convert.ToString(o), out n);
                return n;
            }
            catch
            {
                return 0;
            }
        }

        private static long ToLong(object v)
        {
            try { return Convert.ToInt64(v); } catch { return 0; }
        }

        private static DateTime ToDate(object v, DateTime def)
        {
            try
            {
                if (v == null || v == DBNull.Value) return def;
                return Convert.ToDateTime(v);
            }
            catch { return def; }
        }
    }
}
