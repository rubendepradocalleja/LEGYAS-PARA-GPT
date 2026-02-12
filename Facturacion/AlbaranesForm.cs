using System;
using System.Windows.Forms;
using Legyas.Core;
using LEGYAS.Data;

namespace LEGYAS.Facturacion
{
    public sealed class AlbaranesForm : LegyasModuleForm
    {
        private DataGridView _grid;
        private Button _btnNuevo, _btnEditar, _btnEmitir, _btnFacturar, _btnRefrescar;

        public AlbaranesForm()
        {
            Text = "Albaranes";
            Width = 1100;
            Height = 700;
            StartPosition = FormStartPosition.CenterParent;

            _btnNuevo = new Button { Text = "Nuevo", Width = 120 };
            _btnEditar = new Button { Text = "Editar", Width = 120 };
            _btnEmitir = new Button { Text = "Emitir", Width = 120 };
            _btnFacturar = new Button { Text = "Facturar", Width = 120 };
            _btnRefrescar = new Button { Text = "Refrescar", Width = 120 };

            _btnNuevo.Click += (s, e) => { using (var f = new AlbaranBorradorForm(0)) f.ShowDialog(this); Refrescar(); };
            _btnEditar.Click += (s, e) => { var id = SelectedId(); if (id > 0) using (var f = new AlbaranBorradorForm(id)) f.ShowDialog(this); Refrescar(); };
            _btnEmitir.Click += (s, e) => Emitir();
            _btnFacturar.Click += (s, e) => FacturarDesdeAlbaran();
            _btnRefrescar.Click += (s, e) => Refrescar();

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(8) };
            top.Controls.AddRange(new Control[] { _btnNuevo, _btnEditar, _btnEmitir, _btnFacturar, _btnRefrescar });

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
                var svc = new AlbaranesService(db);

                // Asegura columnas de enlace (no rompe si ya existen)
                try { AlbaranFacturaBridge.MarkAlbaranFacturado(db, -1, -1); } catch { } // trick: fuerza EnsureLinkSchema
                // ↑ Si no te gusta el "trick", quítalo. Es solo para asegurar columnas.
                //    (o llama a un EnsureLinkSchema público; si lo prefieres lo cambiamos)

                _grid.DataSource = db.Query(
                    "SELECT Id, Fecha, Serie, Numero, ClienteNombre, Base, Iva, Total, Estado " +
                    "FROM ALB_Albaranes ORDER BY Fecha DESC, Id DESC");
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
                var svc = new AlbaranesService(db);
                svc.Emitir(id);
            }

            Refrescar();
        }

        private void FacturarDesdeAlbaran()
        {
            var albaranId = SelectedId();
            if (albaranId <= 0) return;

            if (EmpresaId <= 0)
            {
                MessageBox.Show(this, "Selecciona una empresa primero.", "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var path = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(path)) return;

            try
            {
                Factura factura;
                using (var db = new AccessDb(path))
                {
                    factura = AlbaranFacturaBridge.BuildFacturaBorradorFromAlbaran(db, EmpresaId, albaranId);
                }

                using (var editor = new FacturaBorradorForm(factura))
                {
                    if (editor.ShowDialog(this) != DialogResult.OK)
                        return;
                }

                var svc = new FacturacionService(EmpresaId);
                var facturaId = svc.SaveBorrador(factura);
                factura.Id = facturaId;

                if (MessageBox.Show(this, "¿Emitir la factura ahora?", "Facturación", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    svc.Emitir(facturaId);
                }

                using (var db = new AccessDb(path))
                {
                    AlbaranFacturaBridge.MarkAlbaranFacturado(db, albaranId, facturaId);
                }

                MessageBox.Show(this, $"Factura creada (ID={facturaId}).", "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Refrescar();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Facturar desde albarán", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
