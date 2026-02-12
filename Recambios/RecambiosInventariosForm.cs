using System;
using System.Data;
using System.Linq;
using System.Windows.Forms;
using Legyas.Core;
using LEGYAS.Data;
using LEGYAS.Recambios;

namespace Legyas.Recambios
{
    public sealed class RecambiosInventariosForm : LegyasModuleForm
    {
        private DateTimePicker _dtDesde, _dtHasta;
        private TextBox _txtBuscar;
        private Button _btnBuscar, _btnNuevoGeneral, _btnNuevoRotativo, _btnAbrir, _btnAplicar, _btnBorrar;
        private DataGridView _grid;
        private Label _lblInfo;

        private DataTable _dt;

        public RecambiosInventariosForm()
        {
            Text = "Recambios - Inventarios (General / Rotativo)";
            Width = 1200;
            Height = 720;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();

            Load += (s, e) => Refrescar();
        }

        protected override void OnEmpresaChanged()
        {
            Refrescar();
        }

        public override void Refrescar()
        {
            try
            {
                var dbPath = AppDb.ResolveMainDbPath();
                if (string.IsNullOrWhiteSpace(dbPath))
                {
                    _grid.DataSource = null;
                    return;
                }

                using (var db = new AccessDb(dbPath))
                {
                    var svc = new RecambiosDocumentosService(db);

                    var desde = _dtDesde.Value.Date;
                    var hasta = _dtHasta.Value.Date.AddDays(1).AddSeconds(-1);

                    var empresaId = EmpresaId > 0 ? EmpresaId : global::LEGYAS.AppState.EmpresaId;
                    if (empresaId <= 0)
                    {
                        _grid.DataSource = null;
                        _lblInfo.Text = "Empresa no seleccionada.";
                        return;
                    }

                    _dt = svc.ListInventarios(empresaId, desde, hasta);

                    // Filtro texto (Motivo / Ref / Estado / Observaciones / Id)
                    var q = (_txtBuscar.Text ?? "").Trim();
                    if (q.Length > 0 && _dt != null)
                    {
                        var outDt = _dt.Clone();
                        foreach (DataRow r in _dt.Rows)
                        {
                            var hay =
                                (Convert.ToString(r["Motivo"]) ?? "").IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                                (Convert.ToString(r["Ref"]) ?? "").IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                                (Convert.ToString(r["Estado"]) ?? "").IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                                (Convert.ToString(r["Observaciones"]) ?? "").IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                                (Convert.ToString(r["Id"]) ?? "").IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;

                            if (hay) outDt.ImportRow(r);
                        }
                        _grid.DataSource = outDt;
                        _lblInfo.Text = $"Inventarios: {outDt.Rows.Count}";
                    }
                    else
                    {
                        _grid.DataSource = _dt;
                        _lblInfo.Text = $"Inventarios: {(_dt?.Rows.Count ?? 0)}";
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Inventarios", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BuildUi()
        {
            var top = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 70,
                Padding = new Padding(10),
                WrapContents = false,
                AutoScroll = true
            };

            _dtDesde = new DateTimePicker { Width = 120, Value = DateTime.Today.AddMonths(-1) };
            _dtHasta = new DateTimePicker { Width = 120, Value = DateTime.Today };

            _txtBuscar = new TextBox { Width = 220 };
            _btnBuscar = new Button { Text = "Buscar", Width = 90 };
            _btnBuscar.Click += (s, e) => Refrescar();

            _btnNuevoGeneral = new Button { Text = "Nuevo GENERAL", Width = 140 };
            _btnNuevoGeneral.Click += (s, e) => NuevoGeneral();

            _btnNuevoRotativo = new Button { Text = "Nuevo ROTATIVO", Width = 140 };
            _btnNuevoRotativo.Click += (s, e) => NuevoRotativo();

            _btnAbrir = new Button { Text = "Abrir", Width = 90 };
            _btnAbrir.Click += (s, e) => AbrirSeleccionado();

            _btnAplicar = new Button { Text = "Aplicar", Width = 90 };
            _btnAplicar.Click += (s, e) => AplicarSeleccionado();

            _btnBorrar = new Button { Text = "Borrar", Width = 90 };
            _btnBorrar.Click += (s, e) => BorrarSeleccionado();

            _lblInfo = new Label { AutoSize = true, Padding = new Padding(10, 10, 0, 0) };

            top.Controls.Add(new Label { Text = "Desde:", AutoSize = true, Padding = new Padding(0, 10, 0, 0) });
            top.Controls.Add(_dtDesde);
            top.Controls.Add(new Label { Text = "Hasta:", AutoSize = true, Padding = new Padding(10, 10, 0, 0) });
            top.Controls.Add(_dtHasta);

            top.Controls.Add(new Label { Text = "  ", AutoSize = true });
            top.Controls.Add(_txtBuscar);
            top.Controls.Add(_btnBuscar);

            top.Controls.Add(new Label { Text = "  ", AutoSize = true });
            top.Controls.Add(_btnNuevoGeneral);
            top.Controls.Add(_btnNuevoRotativo);

            top.Controls.Add(new Label { Text = "  ", AutoSize = true });
            top.Controls.Add(_btnAbrir);
            top.Controls.Add(_btnAplicar);
            top.Controls.Add(_btnBorrar);

            top.Controls.Add(_lblInfo);

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells
            };

            _grid.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex >= 0) AbrirSeleccionado();
            };

            Controls.Add(_grid);
            Controls.Add(top);

        }

        private bool TryGetSelectedInvId(out long invId, out string estado)
        {
            invId = 0;
            estado = "";

            if (_grid.CurrentRow == null) return false;
            var drv = _grid.CurrentRow.DataBoundItem as DataRowView;
            if (drv == null) return false;

            try
            {
                invId = Convert.ToInt64(drv["Id"]);
                estado = Convert.ToString(drv["Estado"]) ?? "";
                return invId > 0;
            }
            catch { return false; }
        }

        private void AbrirSeleccionado()
        {
            if (!TryGetSelectedInvId(out var id, out var _)) return;

            using (var f = new RecambiosInventarioEditorForm(id))
            {
                f.SetEmpresa(EmpresaId, EmpresaCodigo, EmpresaNombre);
                if (f.ShowDialog(this) == DialogResult.OK)
                    Refrescar();
            }
        }

        private void AplicarSeleccionado()
        {
            if (!TryGetSelectedInvId(out var id, out var estado)) return;

            if (string.Equals(estado, "APLICADO", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show(this, "Este inventario ya est aplicado.", "Inventarios", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (MessageBox.Show(this,
                $"Vas a aplicar el inventario #{id}.\n\nEsto generar AJUSTES de stock.\n\nContinuar?",
                "Aplicar inventario",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            try
            {
                var dbPath = AppDb.ResolveMainDbPath();
                using (var db = new AccessDb(dbPath))
                {
                    var svc = new RecambiosDocumentosService(db);
                    svc.AplicarInventario(EmpresaId, id);
                }

                Refrescar();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Aplicar inventario", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BorrarSeleccionado()
        {
            if (!TryGetSelectedInvId(out var id, out var estado)) return;

            var msg = string.Equals(estado, "APLICADO", StringComparison.OrdinalIgnoreCase)
                ? $"El inventario #{id} est APLICADO.\n\nBorrarlo NO revierte el stock (ya hay movimientos).\n\nBorrar igualmente?"
                : $"Borrar inventario #{id}?";

            var icon = string.Equals(estado, "APLICADO", StringComparison.OrdinalIgnoreCase)
                ? MessageBoxIcon.Warning
                : MessageBoxIcon.Question;

            if (MessageBox.Show(this, msg, "Borrar inventario", MessageBoxButtons.YesNo, icon) != DialogResult.Yes)
                return;

            try
            {
                var dbPath = AppDb.ResolveMainDbPath();
                using (var db = new AccessDb(dbPath))
                {
                    var svc = new RecambiosDocumentosService(db);
                    svc.DeleteInventario(id);
                }

                Refrescar();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Borrar inventario", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void NuevoGeneral()
        {
            if (!RecambiosInventarioSeedDialog.TryShowGeneral(this, out var opt)) return;

            try
            {
                var dbPath = AppDb.ResolveMainDbPath();
                using (var db = new AccessDb(dbPath))
                {
                    var svc = new RecambiosDocumentosService(db);

                    var invId = svc.CreateInventario(
                        DateTime.Today,
                        "Inventario GENERAL",
                        "INV-GEN",
                        opt.Observaciones ?? "");

                    var arts = svc.GetArticulosInventarioGeneral(
                        opt.SoloConStock,
                        opt.FamiliaFiltro,
                        opt.UbicacionFiltro,
                        opt.OrdenarPorUbicacion);

                    svc.SeedInventarioLineasFromArticulos(invId, arts, conteoIgualSistema: true);
                    Refrescar();

                    using (var f = new RecambiosInventarioEditorForm(invId))
                    {
                        f.SetEmpresa(EmpresaId, EmpresaCodigo, EmpresaNombre);
                        if (f.ShowDialog(this) == DialogResult.OK)
                            Refrescar();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Nuevo inventario GENERAL", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void NuevoRotativo()
        {
            if (!RecambiosInventarioSeedDialog.TryShowRotativo(this, out var opt)) return;

            try
            {
                var dbPath = AppDb.ResolveMainDbPath();
                using (var db = new AccessDb(dbPath))
                {
                    var svc = new RecambiosDocumentosService(db);

                    var invId = svc.CreateInventario(
                        DateTime.Today,
                        "Inventario ROTATIVO",
                        "INV-ROT",
                        opt.Observaciones ?? "");

                    var arts = svc.GetArticulosInventarioRotativo(
                        opt.MesesSinContar <= 0 ? 6 : opt.MesesSinContar,
                        opt.MaxArticulos <= 0 ? 200 : opt.MaxArticulos,
                        opt.SoloConStock,
                        opt.FamiliaFiltro,
                        opt.UbicacionFiltro,
                        opt.OrdenarPorUbicacion);

                    svc.SeedInventarioLineasFromArticulos(invId, arts, conteoIgualSistema: true);
                    Refrescar();

                    using (var f = new RecambiosInventarioEditorForm(invId))
                    {
                        f.SetEmpresa(EmpresaId, EmpresaCodigo, EmpresaNombre);
                        if (f.ShowDialog(this) == DialogResult.OK)
                            Refrescar();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Nuevo inventario ROTATIVO", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void InformeSeleccionado()
        {
            if (!TryGetSelectedInvId(out var id, out var _)) return;

            using (var f = new RecambiosInventarioReportForm(id))
            {
                f.SetEmpresa(EmpresaId, EmpresaCodigo, EmpresaNombre);
                f.ShowDialog(this);
            }
        }
    }
}
