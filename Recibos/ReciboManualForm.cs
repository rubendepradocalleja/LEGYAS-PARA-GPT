// Archivo: Recibos/ReciboManualForm.cs
using System;
using System.Data;
using System.Globalization;
using System.Windows.Forms;
using LEGYAS.Data;
using LEGYAS.Utils;

namespace LEGYAS.Recibos
{
    public partial class ReciboManualForm : Form
    {
        private TextBox _txtClienteId;
        private ComboBox _cboBanco;
        private DateTimePicker _dtVenc;
        private TextBox _txtImporte;
        private TextBox _txtObs;
        private Button _btnOk;
        private Button _btnCancel;

        public ReciboManualForm()
        {
            Text = "Nuevo recibo (manual)";
            Width = 520;
            Height = 300;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            LoadBancos();
        }

        private static AccessDb OpenDbSmart()
        {
            if (DbSession.IsReady) return DbSession.OpenDb();
            return AccessDb.OpenMain();
        }

        private int EmpresaIdSafe => (AppState.EmpresaId > 0) ? AppState.EmpresaId : 0;

        private void BuildUi()
        {
            var p = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 6,
                Padding = new Padding(10),
                AutoSize = true
            };
            p.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            _txtClienteId = new TextBox { Width = 120 };
            CueBanner.Set(_txtClienteId, "ClienteId");

            _cboBanco = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 320 };

            _dtVenc = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 120 };
            _dtVenc.Value = DateTime.Today.AddDays(30);

            _txtImporte = new TextBox { Width = 120 };
            CueBanner.Set(_txtImporte, "Importe");

            _txtObs = new TextBox { Multiline = true, Height = 80, ScrollBars = ScrollBars.Vertical };

            _btnOk = new Button { Text = "Crear", Width = 100 };
            _btnCancel = new Button { Text = "Cancelar", Width = 100 };

            _btnOk.Click += (s, e) => Crear();
            _btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            p.Controls.Add(new Label { Text = "ClienteId:", AutoSize = true }, 0, 0);
            p.Controls.Add(_txtClienteId, 1, 0);

            p.Controls.Add(new Label { Text = "Banco:", AutoSize = true }, 0, 1);
            p.Controls.Add(_cboBanco, 1, 1);

            p.Controls.Add(new Label { Text = "Vencimiento:", AutoSize = true }, 0, 2);
            p.Controls.Add(_dtVenc, 1, 2);

            p.Controls.Add(new Label { Text = "Importe:", AutoSize = true }, 0, 3);
            p.Controls.Add(_txtImporte, 1, 3);

            p.Controls.Add(new Label { Text = "Observaciones:", AutoSize = true }, 0, 4);
            p.Controls.Add(_txtObs, 1, 4);

            var btns = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Height = 36 };
            btns.Controls.Add(_btnOk);
            btns.Controls.Add(_btnCancel);

            p.Controls.Add(btns, 1, 5);

            Controls.Add(p);
        }

        private void LoadBancos()
        {
            try
            {
                using (var db = OpenDbSmart())
                {
                    RecibosBootstrap.Ensure(db);

                    var dt = db.Query("SELECT Id, Codigo, Nombre FROM B_Bancos ORDER BY Nombre");
                    var bs = new BindingSource();
                    bs.Add(new BancoItem { Id = 0, Texto = "(Sin banco)" });

                    foreach (DataRow r in dt.Rows)
                    {
                        var id = ToLong(r["Id"]);
                        var cod = Convert.ToString(r["Codigo"]) ?? "";
                        var nom = Convert.ToString(r["Nombre"]) ?? "";
                        bs.Add(new BancoItem { Id = id, Texto = (string.IsNullOrWhiteSpace(cod) ? "" : (cod + " - ")) + nom });
                    }

                    _cboBanco.DataSource = bs;
                    _cboBanco.DisplayMember = "Texto";
                    _cboBanco.ValueMember = "Id";
                }
            }
            catch
            {
                _cboBanco.DataSource = new[] { new BancoItem { Id = 0, Texto = "(Sin banco)" } };
                _cboBanco.DisplayMember = "Texto";
                _cboBanco.ValueMember = "Id";
            }
        }

        private void Crear()
        {
            try
            {
                var cliTxt = (_txtClienteId.Text ?? "").Trim();
                if (!long.TryParse(cliTxt, out var clienteId) || clienteId <= 0)
                    throw new InvalidOperationException("ClienteId inválido.");

                var impTxt = (_txtImporte.Text ?? "").Trim();
                if (!decimal.TryParse(impTxt, NumberStyles.Any, CultureInfo.CurrentCulture, out var importe))
                {
                    if (!decimal.TryParse(impTxt, NumberStyles.Any, CultureInfo.InvariantCulture, out importe))
                        throw new InvalidOperationException("Importe inválido.");
                }
                if (importe <= 0m) throw new InvalidOperationException("El importe debe ser > 0.");

                long bancoId = 0;
                try { bancoId = Convert.ToInt64(_cboBanco.SelectedValue); } catch { bancoId = 0; }

                using (var db = OpenDbSmart())
                {
                    RecibosBootstrap.Ensure(db);

                    var serie = "R";
                    var next = GetNextNumero(db, EmpresaIdSafe, serie);

                    db.Execute(
                        "INSERT INTO R_Recibos (EmpresaId, Origen, OrigenId, ClienteId, BancoId, Serie, Numero, FechaEmision, FechaVencimiento, Importe, Estado, Observaciones) " +
                        "VALUES (?,?,?,?,?,?,?,?,?,?,?,?)",
                        AccessDb.P("@p1", EmpresaIdSafe),
                        AccessDb.P("@p2", "MANUAL"),
                        AccessDb.P("@p3", 0),
                        AccessDb.P("@p4", clienteId),
                        AccessDb.P("@p5", bancoId > 0 ? (object)bancoId : DBNull.Value),
                        AccessDb.P("@p6", serie),
                        AccessDb.P("@p7", next),
                        AccessDb.P("@p8", DateTime.Today),
                        AccessDb.P("@p9", _dtVenc.Value.Date),
                        AccessDb.P("@p10", importe),
                        AccessDb.P("@p11", "PENDIENTE"),
                        AccessDb.P("@p12", _txtObs.Text ?? "")
                    );

                    var usuario = !string.IsNullOrWhiteSpace(AppState.UsuarioLogin) ? AppState.UsuarioLogin : Environment.UserName;

                    // Recuperamos ID del recién insertado (Access: @@IDENTITY)
                    var idObj = db.ExecuteScalar("SELECT @@IDENTITY");
                    var reciboId = 0L;
                    long.TryParse(Convert.ToString(idObj), out reciboId);

                    if (reciboId > 0)
                    {
                        db.Execute(
                            "INSERT INTO R_MovRecibo (ReciboId, Fecha, EstadoNuevo, Usuario, Nota) VALUES (?,?,?,?,?)",
                            AccessDb.P("@m1", reciboId),
                            AccessDb.P("@m2", DateTime.Now),
                            AccessDb.P("@m3", "PENDIENTE"),
                            AccessDb.P("@m4", usuario),
                            AccessDb.P("@m5", "Creación manual")
                        );
                    }
                }

                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Nuevo recibo", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static long GetNextNumero(AccessDb db, int empresaId, string serie)
        {
            try
            {
                var o = db.ExecuteScalar(
                    "SELECT IIF(IsNull(MAX(Numero)),0,MAX(Numero)) + 1 FROM R_Recibos WHERE EmpresaId=? AND Serie=?",
                    AccessDb.P("@p1", empresaId),
                    AccessDb.P("@p2", serie ?? ""));
                long n;
                return long.TryParse(Convert.ToString(o), out n) ? n : 1;
            }
            catch { return 1; }
        }

        private static long ToLong(object v)
        {
            if (v == null || v == DBNull.Value) return 0;
            long n;
            return long.TryParse(Convert.ToString(v), out n) ? n : 0;
        }

        private sealed class BancoItem
        {
            public long Id { get; set; }
            public string Texto { get; set; }
        }
    }
}
