using System;
using System.Data;
using System.Windows.Forms;
using Legyas.Core;
using LEGYAS.Data;
using LEGYAS.Recambios;

namespace Legyas.Recambios
{
    public sealed class RecambiosEntradaEditorForm : LegyasModuleForm
    {
        private readonly long _entradaId;

        private DateTimePicker _dtFecha;
        private TextBox _txtSerie, _txtNumero, _txtProveedor, _txtRef, _txtObs;
        private DataGridView _grid;
        private Button _btnGuardar, _btnEmitir;
        private DataTable _dtLineas;

        public RecambiosEntradaEditorForm(long entradaId)
        {
            _entradaId = entradaId;

            Text = entradaId <= 0 ? "Entrada (Nuevo)" : "Entrada (Editar)";
            Width = 1100;
            Height = 720;
            StartPosition = FormStartPosition.CenterParent;

            _dtFecha = new DateTimePicker { Width = 140, Value = DateTime.Today };
            _txtSerie = new TextBox { Width = 60, Text = "A" };
            _txtNumero = new TextBox { Width = 90, Text = "0" };
            _txtProveedor = new TextBox { Width = 220 };
            _txtRef = new TextBox { Width = 140 };
            _txtObs = new TextBox { Width = 220 };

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
                new Label{Text="Proveedor:", AutoSize=true, Padding=new Padding(10,8,0,0)}, _txtProveedor,
                new Label{Text="Ref:", AutoSize=true, Padding=new Padding(10,8,0,0)}, _txtRef,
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
            _dtLineas.Columns.Add("Descripcion", typeof(string));
            _dtLineas.Columns.Add("Cantidad", typeof(double));
            _dtLineas.Columns.Add("CosteUnit", typeof(decimal));
            _dtLineas.Columns.Add("PrecioUnit", typeof(decimal));
        }

        private void Cargar()
        {
            SetupLineas();

            if (_entradaId > 0)
            {
                var path = AppDb.ResolveMainDbPath();
                if (string.IsNullOrWhiteSpace(path)) return;

                using (var db = new AccessDb(path))
                {
                    var svc = new RecambiosDocumentosService(db);

                    var cab = svc.LoadEntrada(_entradaId);
                    if (cab.Rows.Count > 0)
                    {
                        var r = cab.Rows[0];
                        _dtFecha.Value = Convert.ToDateTime(r["Fecha"]);
                        _txtSerie.Text = Convert.ToString(r["Serie"]);
                        _txtNumero.Text = Convert.ToString(r["Numero"]);
                        _txtProveedor.Text = Convert.ToString(r["Proveedor"]);
                        _txtRef.Text = Convert.ToString(r["Ref"]);
                        _txtObs.Text = Convert.ToString(r["Observaciones"]);
                    }

                    var lin = svc.LoadEntradaLineas(_entradaId);
                    foreach (DataRow r in lin.Rows)
                        _dtLineas.Rows.Add(r["ArticuloId"], r["Descripcion"], r["Cantidad"], r["CosteUnit"], r["PrecioUnit"]);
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
                var svc = new RecambiosDocumentosService(db);

                long id = _entradaId;

                if (id <= 0)
                {
                    long numero; long.TryParse((_txtNumero.Text ?? "0").Trim(), out numero);
                    id = svc.CreateEntrada(_dtFecha.Value.Date, (_txtSerie.Text ?? "A").Trim(), numero, (_txtProveedor.Text ?? "").Trim(), (_txtRef.Text ?? "").Trim(), (_txtObs.Text ?? "").Trim());
                }
                else
                {
                    db.ExecuteNonQuery(
                        "UPDATE R_Entradas SET Fecha=?, Serie=?, Numero=?, Proveedor=?, Ref=?, Observaciones=? WHERE Id=?",
                        AccessDb.P("@p1", _dtFecha.Value.Date),
                        AccessDb.P("@p2", (_txtSerie.Text ?? "A").Trim()),
                        AccessDb.P("@p3", ToLong((_txtNumero.Text ?? "0").Trim())),
                        AccessDb.P("@p4", (_txtProveedor.Text ?? "").Trim()),
                        AccessDb.P("@p5", (_txtRef.Text ?? "").Trim()),
                        AccessDb.P("@p6", (_txtObs.Text ?? "").Trim()),
                        AccessDb.P("@p7", id));
                }

                svc.SaveEntradaLineas(id, _dtLineas);

                if (emitir) svc.EmitirEntrada(EmpresaId, id);
            }

            DialogResult = DialogResult.OK;
            Close();
        }

        private static long ToLong(string s) { long n; long.TryParse(s, out n); return n; }
    }
}
