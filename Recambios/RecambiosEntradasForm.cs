using System;
using System.Windows.Forms;
using Legyas.Core;
using LEGYAS.Data;

namespace Legyas.Recambios
{
    public sealed class RecambiosEntradasForm : LegyasModuleForm
    {
        private DataGridView _grid;
        private Button _btnNuevo, _btnEditar, _btnEmitir, _btnRefrescar;

        public RecambiosEntradasForm()
        {
            Text = "Recambios - Entradas";
            Width = 1100;
            Height = 700;
            StartPosition = FormStartPosition.CenterParent;

            _btnNuevo = new Button { Text = "Nuevo", Width = 120 };
            _btnEditar = new Button { Text = "Editar", Width = 120 };
            _btnEmitir = new Button { Text = "Emitir", Width = 120 };
            _btnRefrescar = new Button { Text = "Refrescar", Width = 120 };

            _btnNuevo.Click += (s, e) => { using (var f = new RecambiosEntradaEditorForm(0)) f.ShowDialog(this); Refrescar(); };
            _btnEditar.Click += (s, e) => { var id = SelectedId(); if (id > 0) using (var f = new RecambiosEntradaEditorForm(id)) f.ShowDialog(this); Refrescar(); };
            _btnEmitir.Click += (s, e) => Emitir();
            _btnRefrescar.Click += (s, e) => Refrescar();

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(8) };
            top.Controls.AddRange(new Control[] { _btnNuevo, _btnEditar, _btnEmitir, _btnRefrescar });

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false
            };

            Controls.Add(_grid);
            Controls.Add(top);

            Load += (s, e) => Refrescar();
        }

        protected override void OnEmpresaChanged() => Refrescar();

        public override void Refrescar()
        {
            var path = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(path)) return;

            using (var db = new AccessDb(path))
            {
                LEGYAS.Recambios.RecambiosBootstrap.Ensure(db);
                _grid.DataSource = db.Query("SELECT Id, Fecha, Serie, Numero, Proveedor, Estado, Ref FROM R_Entradas WHERE EmpresaId=? ORDER BY Fecha DESC, Id DESC", AccessDb.P("@e", EmpresaId));
            }
        }

        private long SelectedId()
        {
            if (_grid.CurrentRow == null) return 0;
            long id; long.TryParse(Convert.ToString(_grid.CurrentRow.Cells["Id"].Value), out id);
            return id;
        }

        private void Emitir()
        {
            var id = SelectedId();
            if (id <= 0) return;

            var path = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(path)) return;

            using (var db = new AccessDb(path))
            {
                var svc = new LEGYAS.Recambios.RecambiosDocumentosService(db);
                svc.EmitirEntrada(EmpresaId, id);
            }

            Refrescar();
        }
    }
}
