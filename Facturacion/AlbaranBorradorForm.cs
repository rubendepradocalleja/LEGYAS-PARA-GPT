using System;
using System.Data;
using System.Windows.Forms;
using Legyas.Core;
using LEGYAS.Config;
using LEGYAS.Data;

namespace LEGYAS.Facturacion
{
    public partial class AlbaranBorradorForm : LegyasModuleForm
    {
        private readonly long _albaranId;

        private DateTimePicker _dtFecha;
        private TextBox _txtSerie, _txtNumero, _txtCliente, _txtObs;

        private DataGridView _grid;
        private Button _btnGuardar, _btnEmitir;

        private DataTable _dtLineas;

        public AlbaranBorradorForm(long albaranId)
        {
            _albaranId = albaranId;

            Text = albaranId <= 0 ? "Albarán (Nuevo)" : "Albarán (Editar)";
            Width = 1100;
            Height = 720;
            StartPosition = FormStartPosition.CenterParent;

            _dtFecha = new DateTimePicker { Width = 140, Value = DateTime.Today };
            _txtSerie = new TextBox { Width = 60, Text = "A" };
            _txtNumero = new TextBox { Width = 90, Text = "0" };
            _txtCliente = new TextBox { Width = 220 };
            _txtObs = new TextBox { Width = 260 };

            _btnGuardar = new Button { Text = "Guardar", Width = 120 };
            _btnEmitir = new Button { Text = "Guardar y Emitir", Width = 160 };

            _btnGuardar.Click += (s, e) => Guardar(false);
            _btnEmitir.Click += (s, e) => Guardar(true);

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 70, Padding = new Padding(8), AutoScroll = true };
            top.Controls.AddRange(new Control[]
            {
                new Label{Text="Fecha:", AutoSize=true, Padding=new Padding(0,8,0,0)}, _dtFecha,
                new Label{Text="Serie:", AutoSize=true, Padding=new Padding(10,8,0,0)}, _txtSerie,
                new Label{Text="Número:", AutoSize=true, Padding=new Padding(10,8,0,0)}, _txtNumero,
                new Label{Text="Cliente:", AutoSize=true, Padding=new Padding(10,8,0,0)}, _txtCliente,
                new Label{Text="Obs:", AutoSize=true, Padding=new Padding(10,8,0,0)}, _txtObs,
                _btnGuardar, _btnEmitir
            });

            _grid = new DataGridView { Dock = DockStyle.Fill, AllowUserToAddRows = true, AllowUserToDeleteRows = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };

            Controls.Add(_grid);
            Controls.Add(top);

            Load += (s, e) => Cargar();
        }

        private void SetupLineas()
        {
            _dtLineas = new DataTable();
            _dtLineas.Columns.Add("ArticuloId", typeof(long));
            _dtLineas.Columns.Add("Concepto", typeof(string));
            _dtLineas.Columns.Add("Cantidad", typeof(double));
            _dtLineas.Columns.Add("Precio", typeof(decimal));
            _dtLineas.Columns.Add("DtoPct", typeof(double));
            _dtLineas.Columns.Add("IvaPct", typeof(double));
        }

        private void Cargar()
        {
            SetupLineas();

            // Serie defecto desde parámetros si EmpresaId disponible
            try
            {
                var path0 = AppDb.ResolveMainDbPath();
                if (!string.IsNullOrWhiteSpace(path0))
                {
                    using (var db0 = new AccessDb(path0))
                    {
                        var ps = new ParametrosService(db0);
                        ps.Ensure();
                        var s = ps.GetString(EmpresaId, "SERIE_ALBARAN_DEFECTO", "A");
                        if (!string.IsNullOrWhiteSpace(s)) _txtSerie.Text = s.Trim();
                    }
                }
            }
            catch { }

            if (_albaranId > 0)
            {
                var path = AppDb.ResolveMainDbPath();
                if (string.IsNullOrWhiteSpace(path)) return;

                using (var db = new AccessDb(path))
                {
                    var svc = new AlbaranesService(db);
                    var cab = svc.LoadCabecera(_albaranId);
                    if (cab.Rows.Count > 0)
                    {
                        var r = cab.Rows[0];
                        _dtFecha.Value = Convert.ToDateTime(r["Fecha"]);
                        _txtSerie.Text = Convert.ToString(r["Serie"]);
                        _txtNumero.Text = Convert.ToString(r["Numero"]);
                        _txtCliente.Text = Convert.ToString(r["ClienteNombre"]);
                        _txtObs.Text = Convert.ToString(r["Observaciones"]);
                    }

                    var lin = svc.LoadLineas(_albaranId);
                    foreach (DataRow r in lin.Rows)
                        _dtLineas.Rows.Add(r["ArticuloId"], r["Concepto"], r["Cantidad"], r["Precio"], r["DtoPct"], r["IvaPct"]);
                }
            }

            _grid.DataSource = _dtLineas;
        }

        private void Guardar(bool emitir)
        {
            var path = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(path)) return;

            using (var db = new AccessDb(path))
            {
                var svc = new AlbaranesService(db);

                long id = _albaranId;

                if (id <= 0)
                {
                    id = svc.CreateBorrador(EmpresaId, _dtFecha.Value.Date, (_txtSerie.Text ?? "A").Trim(), (_txtCliente.Text ?? "").Trim(), (_txtObs.Text ?? "").Trim());
                }
                else
                {
                    db.ExecuteNonQuery(
                        "UPDATE ALB_Albaranes SET EmpresaId=?, Fecha=?, Serie=?, Numero=?, ClienteNombre=?, Observaciones=? WHERE Id=?",
                        AccessDb.P("@p1", EmpresaId),
                        AccessDb.P("@p2", _dtFecha.Value.Date),
                        AccessDb.P("@p3", (_txtSerie.Text ?? "A").Trim()),
                        AccessDb.P("@p4", ToLong((_txtNumero.Text ?? "0").Trim())),
                        AccessDb.P("@p5", (_txtCliente.Text ?? "").Trim()),
                        AccessDb.P("@p6", (_txtObs.Text ?? "").Trim()),
                        AccessDb.P("@p7", id));
                }

                svc.SaveLineas(id, _dtLineas);

                if (emitir) svc.Emitir(id);
            }

            DialogResult = DialogResult.OK;
            Close();
        }

        private static long ToLong(string s) { long n; long.TryParse(s, out n); return n; }
    }
}
