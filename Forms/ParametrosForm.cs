using System;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Config;
using LEGYAS.Data;

namespace LEGYAS.Forms
{
    public partial class ParametrosForm : Form
    {
        private readonly int _empresaId;
        private readonly AccessDb _db;
        private readonly ParametrosService _svc;

        private DataGridView _grid;
        private Button _btnGuardar;
        private Button _btnRecargar;

        public ParametrosForm(int empresaId)
        {
            _empresaId = empresaId;

            var dbPath = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(dbPath))
                throw new InvalidOperationException("No hay BD principal.");

            _db = new AccessDb(dbPath);
            _svc = new ParametrosService(_db);
            _svc.Ensure();

            Text = "Parámetros (EmpresaId=" + _empresaId + ")";
            Width = 900;
            Height = 650;
            StartPosition = FormStartPosition.CenterParent;

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = true,
                AllowUserToDeleteRows = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };

            _btnGuardar = new Button { Text = "Guardar", Width = 120, Height = 32 };
            _btnRecargar = new Button { Text = "Recargar", Width = 120, Height = 32 };

            _btnRecargar.Click += (s, e) => Cargar();
            _btnGuardar.Click += (s, e) => Guardar();

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(8) };
            top.Controls.Add(_btnRecargar);
            top.Controls.Add(_btnGuardar);

            Controls.Add(_grid);
            Controls.Add(top);

            Load += (s, e) => Cargar();
            FormClosed += (s, e) => { try { _db.Dispose(); } catch { } };
        }

        private void Cargar()
        {
            var dt = _svc.GetAll(_empresaId);
            _grid.DataSource = dt;

            if (_grid.Columns.Contains("EMPRESA_ID"))
                _grid.Columns["EMPRESA_ID"].ReadOnly = true;
        }

        private void Guardar()
        {
            var dt = _grid.DataSource as DataTable;
            if (dt == null) return;

            try
            {
                foreach (DataRow r in dt.Rows)
                {
                    if (r.RowState == DataRowState.Deleted) continue;

                    var clave = Convert.ToString(r["CLAVE"]);
                    var valor = Convert.ToString(r["VALOR"]);

                    if (string.IsNullOrWhiteSpace(clave)) continue;

                    _svc.Set(_empresaId, clave.Trim(), (valor ?? "").Trim());
                }

                MessageBox.Show(this, "Guardado.", "Parámetros", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Cargar();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
