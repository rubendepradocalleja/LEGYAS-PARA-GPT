using System;
using System.Data;
using System.Linq;
using System.Windows.Forms;
using Legyas.Core;
using LEGYAS.Data;
using LEGYAS.Recambios;

namespace Legyas.Recambios
{
    public sealed class RecambiosInventarioEditorForm : LegyasModuleForm
    {
        private readonly long _invId;

        private DateTimePicker _dtFecha;
        private TextBox _txtMotivo, _txtRef, _txtObs;
        private Button _btnAddArt, _btnRemove, _btnRecalc, _btnGuardar, _btnAplicar;
        private Label _lblTotal;

        private DataGridView _grid;
        private DataTable _dtLineas;

        public RecambiosInventarioEditorForm(long inventarioId)
        {
            _invId = inventarioId;

            Text = inventarioId <= 0 ? "Inventario (Nuevo)" : $"Inventario #{inventarioId}";
            Width = 1200;
            Height = 740;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();

            Load += (s, e) => Cargar();
        }

        private void BuildUi()
        {
            _dtFecha = new DateTimePicker { Width = 130, Value = DateTime.Today };
            _txtMotivo = new TextBox { Width = 260, Text = "Regularización inventario" };
            _txtRef = new TextBox { Width = 130, Text = "INV" };
            _txtObs = new TextBox { Width = 240 };

            _btnAddArt = new Button { Text = "Añadir artículo", Width = 130 };
            _btnRemove = new Button { Text = "Quitar línea", Width = 110 };
            _btnRecalc = new Button { Text = "Recalcular", Width = 100 };

            _btnGuardar = new Button { Text = "Guardar", Width = 110 };
            _btnAplicar = new Button { Text = "Guardar y Aplicar", Width = 150 };

            _lblTotal = new Label { AutoSize = true, Padding = new Padding(10, 10, 0, 0) };

            _btnAddArt.Click += (s, e) => AddArticulo();
            _btnRemove.Click += (s, e) => RemoveSelected();
            _btnRecalc.Click += (s, e) => RecalcAll();

            _btnGuardar.Click += (s, e) => Guardar(false);
            _btnAplicar.Click += (s, e) => Guardar(true);

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 80, Padding = new Padding(8), AutoScroll = true, WrapContents = false };
            top.Controls.AddRange(new Control[]
            {
                new Label{Text="Fecha:", AutoSize=true, Padding=new Padding(0,10,0,0)}, _dtFecha,
                new Label{Text="Motivo:", AutoSize=true, Padding=new Padding(10,10,0,0)}, _txtMotivo,
                new Label{Text="Ref:", AutoSize=true, Padding=new Padding(10,10,0,0)}, _txtRef,
                new Label{Text="Obs:", AutoSize=true, Padding=new Padding(10,10,0,0)}, _txtObs,
                new Label{Text="  ", AutoSize=true},

                _btnAddArt, _btnRemove, _btnRecalc,
                new Label{Text="  ", AutoSize=true},
                _btnGuardar, _btnAplicar,
                _lblTotal
            });

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = true,
                AllowUserToDeleteRows = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };

            _grid.CellEndEdit += (s, e) =>
            {
                if (e.RowIndex >= 0) RecalcRow(e.RowIndex);
                UpdateTotal();
            };

            Controls.Add(_grid);
            Controls.Add(top);
        }

        private void SetupLineas()
        {
            _dtLineas = new DataTable();

            _dtLineas.Columns.Add("ArticuloId", typeof(long));
            _dtLineas.Columns.Add("Codigo", typeof(string));
            _dtLineas.Columns.Add("Descripcion", typeof(string));
            _dtLineas.Columns.Add("Ubicacion", typeof(string));

            _dtLineas.Columns.Add("CantidadSistema", typeof(double));
            _dtLineas.Columns.Add("CantidadConteo", typeof(double));
            _dtLineas.Columns.Add("Diferencia", typeof(double));

            _dtLineas.Columns.Add("CosteUnit", typeof(decimal));
            _dtLineas.Columns.Add("Importe", typeof(decimal));
        }

        private void Cargar()
        {
            SetupLineas();

            var path = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(path)) return;

            using (var db = new AccessDb(path))
            {
                var svc = new RecambiosDocumentosService(db);

                if (_invId > 0)
                {
                    var cab = svc.LoadInventario(_invId);
                    if (cab.Rows.Count > 0)
                    {
                        var r = cab.Rows[0];
                        _dtFecha.Value = SafeDate(r["Fecha"], DateTime.Today);
                        _txtMotivo.Text = Convert.ToString(r["Motivo"]) ?? "";
                        _txtRef.Text = Convert.ToString(r["Ref"]) ?? "";
                        _txtObs.Text = Convert.ToString(r["Observaciones"]) ?? "";
                    }

                    var lin = svc.LoadInventarioLineasView(_invId);
                    foreach (DataRow r in lin.Rows)
                    {
                        var sistema = SafeDouble(r["CantidadSistema"]);
                        var conteo = SafeDouble(r["CantidadConteo"]);
                        var diff = conteo - sistema;
                        var coste = SafeDec(r["CosteUnit"]);
                        var imp = (decimal)diff * coste;

                        _dtLineas.Rows.Add(
                            SafeLong(r["ArticuloId"]),
                            Convert.ToString(r["Codigo"]) ?? "",
                            Convert.ToString(r["Descripcion"]) ?? "",
                            Convert.ToString(r["Ubicacion"]) ?? "",
                            sistema,
                            conteo,
                            diff,
                            coste,
                            imp
                        );
                    }
                }
            }

            _grid.DataSource = _dtLineas;

            // Columnas (readonly / ocultas)
            TrySetReadOnly("ArticuloId", true);
            TrySetReadOnly("CantidadSistema", true);
            TrySetReadOnly("Diferencia", true);
            TrySetReadOnly("Importe", true);

            UpdateTotal();
        }

        private void TrySetReadOnly(string col, bool ro)
        {
            if (_grid.Columns == null) return;
            if (!_grid.Columns.Contains(col)) return;
            _grid.Columns[col].ReadOnly = ro;

            if (col == "ArticuloId") _grid.Columns[col].Visible = false;
        }

        private void AddArticulo()
        {
            var dbPath = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(dbPath)) return;

            using (var db = new AccessDb(dbPath))
            {
                var repo = new RecambiosRepository(db);

                using (var p = new RecambiosArticuloPickerForm(EmpresaId))
                {
                    if (p.ShowDialog(this) != DialogResult.OK) return;

                    var artId = p.SelectedArticuloId;
                    if (artId <= 0)
                    {
                        // Fallback por referencia/código si en algún esquema no llega Id
                        var dt = db.Query("SELECT Id FROM R_Articulos WHERE Codigo=?", AccessDb.P("@p1", (p.SelectedReferencia ?? "").Trim()));
                        if (dt.Rows.Count > 0) artId = SafeLong(dt.Rows[0]["Id"]);
                    }

                    if (artId <= 0)
                    {
                        MessageBox.Show(this, "No se pudo resolver el ArticuloId.", "Inventario", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    // Evitar duplicados
                    foreach (DataRow r in _dtLineas.Rows)
                    {
                        if (r.RowState == DataRowState.Deleted) continue;
                        if (SafeLong(r["ArticuloId"]) == artId)
                        {
                            MessageBox.Show(this, "El artículo ya está en el inventario.", "Inventario", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            return;
                        }
                    }

                    var sistema = repo.GetStock(artId);
                    var coste = p.SelectedCoste;
                    var conteo = sistema; // neutro por defecto

                    _dtLineas.Rows.Add(
                        artId,
                        p.SelectedReferencia ?? "",
                        p.SelectedDescripcion ?? "",
                        "", // ubicación (se verá al recalc si existe cfg)
                        sistema,
                        conteo,
                        0.0,
                        coste,
                        0m
                    );

                    UpdateTotal();
                }
            }
        }

        private void RemoveSelected()
        {
            if (_grid.CurrentRow == null) return;
            if (_grid.CurrentRow.DataBoundItem is DataRowView drv)
            {
                drv.Row.Delete();
                UpdateTotal();
            }
        }

        private void RecalcAll()
        {
            for (int i = 0; i < _dtLineas.Rows.Count; i++)
                RecalcRow(i);

            UpdateTotal();
        }

        private void RecalcRow(int rowIndex)
        {
            if (rowIndex < 0 || rowIndex >= _grid.Rows.Count) return;
            var drv = _grid.Rows[rowIndex].DataBoundItem as DataRowView;
            if (drv == null) return;

            var r = drv.Row;
            var sistema = SafeDouble(r["CantidadSistema"]);
            var conteo = SafeDouble(r["CantidadConteo"]);
            var diff = conteo - sistema;

            r["Diferencia"] = diff;

            var coste = SafeDec(r["CosteUnit"]);
            r["Importe"] = (decimal)diff * coste;
        }

        private void UpdateTotal()
        {
            decimal total = 0m;
            foreach (DataRow r in _dtLineas.Rows)
            {
                if (r.RowState == DataRowState.Deleted) continue;
                total += SafeDec(r["Importe"]);
            }

            _lblTotal.Text = "Total valoración: " + total.ToString("N2");
        }

        private void Guardar(bool aplicar)
        {
            var path = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(path)) return;

            using (var db = new AccessDb(path))
            {
                var svc = new RecambiosDocumentosService(db);

                long id = _invId;

                if (id <= 0)
                {
                    id = svc.CreateInventario(
                        _dtFecha.Value.Date,
                        (_txtMotivo.Text ?? "").Trim(),
                        (_txtRef.Text ?? "").Trim(),
                        (_txtObs.Text ?? "").Trim());
                }
                else
                {
                    db.ExecuteNonQuery(
                        "UPDATE R_Inventarios SET Fecha=?, Motivo=?, Ref=?, Observaciones=? WHERE Id=?",
                        AccessDb.P("@p1", _dtFecha.Value.Date),
                        AccessDb.P("@p2", (_txtMotivo.Text ?? "").Trim()),
                        AccessDb.P("@p3", (_txtRef.Text ?? "").Trim()),
                        AccessDb.P("@p4", (_txtObs.Text ?? "").Trim()),
                        AccessDb.P("@p5", id));
                }

                svc.SaveInventarioLineas(id, _dtLineas, EmpresaId);

                if (aplicar) svc.AplicarInventario(EmpresaId, id);
            }

            DialogResult = DialogResult.OK;
            Close();
        }

        private static long SafeLong(object o)
        {
            try
            {
                if (o == null || o == DBNull.Value) return 0;
                return Convert.ToInt64(o);
            }
            catch { return 0; }
        }

        private static double SafeDouble(object o)
        {
            try
            {
                if (o == null || o == DBNull.Value) return 0.0;
                return Convert.ToDouble(o);
            }
            catch { return 0.0; }
        }

        private static decimal SafeDec(object o)
        {
            try
            {
                if (o == null || o == DBNull.Value) return 0m;
                return Convert.ToDecimal(o);
            }
            catch { return 0m; }
        }

        private static DateTime SafeDate(object o, DateTime fallback)
        {
            try
            {
                if (o == null || o == DBNull.Value) return fallback;
                return Convert.ToDateTime(o);
            }
            catch { return fallback; }
        }
    }
}
