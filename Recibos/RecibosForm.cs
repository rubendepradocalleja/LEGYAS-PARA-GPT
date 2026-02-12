using LEGYAS.Data;
using LEGYAS.Facturacion;
using System;
using System.Data;
using System.Windows.Forms;

namespace LEGYAS.Recibos
{
    public partial class RecibosForm : LEGYAS.Core.LegyasModuleForm
    {
        private DataGridView _grid;
        private Button _btnEmitir, _btnReload, _btnCobrar, _btnImpagado, _btnAnular;
        private DataTable _dt;

        public RecibosForm()
        {
            Text = "Recibos";
            Width = 1100;
            Height = 700;

            _btnReload = new Button { Text = "Recargar", Width = 100 };
            _btnEmitir = new Button { Text = "Emitir", Width = 100 };
            _btnCobrar = new Button { Text = "Cobrar", Width = 100 };
            _btnImpagado = new Button { Text = "Impagado", Width = 100 };
            _btnAnular = new Button { Text = "Anular", Width = 100 };

            _btnReload.Click += (s, e) => Reload();
            _btnEmitir.Click += (s, e) => Emitir();
            _btnCobrar.Click += (s, e) => CambiarEstado("COBRADO");
            _btnImpagado.Click += (s, e) => CambiarEstado("IMPAGADO");
            _btnAnular.Click += (s, e) => CambiarEstado("ANULADO");

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(8) };
            top.Controls.AddRange(new Control[] { _btnReload, _btnEmitir, _btnCobrar, _btnImpagado, _btnAnular });

            _grid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };

            Controls.Add(_grid);
            Controls.Add(top);

            Load += (s, e) => Reload();
        }

        private void Reload()
        {
            if (!DbSession.IsReady) return;
            using (var db = DbSession.OpenDb())
            {
                FacturacionBootstrap.Ensure(db);
                _dt = db.Query("SELECT Id, FechaEmision, FechaVencimiento, Serie, Numero, Cliente, FacturaId, Importe, Estado, Banco, Domiciliado FROM REC_Recibos WHERE EmpresaId=" + EmpresaId + " ORDER BY FechaVencimiento DESC, Id DESC");
                _grid.DataSource = _dt;
            }
        }

        private long SelectedId()
        {
            if (_grid.CurrentRow == null) return 0;
            var v = _grid.CurrentRow.Cells["Id"].Value;
            if (v == null || v == DBNull.Value) return 0;
            return Convert.ToInt64(v);
        }

        private void CambiarEstado(string estado)
        {
            var id = SelectedId();
            if (id <= 0) return;

            using (var db = DbSession.OpenDb())
            {
                var svc = new RecibosService(db);
                if (estado == "COBRADO") svc.CobrarRecibo(id);
                else if (estado == "IMPAGADO") svc.MarcarImpagado(id);
                else if (estado == "ANULADO") svc.AnularRecibo(id);
            }
            Reload();
        }

        private void Emitir()
        {
            var id = SelectedId();
            if (id <= 0) return;

            using (var db = DbSession.OpenDb())
            {
                var svc = new RecibosService(db);
                svc.Emitir(EmpresaId, id);
            }
            Reload();
        }
    }
}
