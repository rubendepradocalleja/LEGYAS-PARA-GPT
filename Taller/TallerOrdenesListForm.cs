// REEMPLAZAR ENTERO
using LEGYAS;
using LEGYAS.Core;
using LEGYAS.Data;
using LEGYAS.Security;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Windows.Forms;

namespace LEGYAS.Taller
{
    public partial class TallerOrdenesListForm : LegyasModuleForm
    {
        private DataGridView _grid;
        private DateTimePicker _dtDesde, _dtHasta;
        private TextBox _txtBuscar;
        private Button _btnCargar, _btnEditar;

        private DataTable _dt;

        public TallerOrdenesListForm()
        {
            Text = "Taller - Órdenes (Listado)";
            Width = 1200;
            Height = 750;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Preset();
            LoadList();
        }

        protected override void OnEmpresaChanged()
        {
            try { LoadList(); } catch { }
        }

        private int EmpresaIdSafe => EmpresaId > 0 ? EmpresaId : (AppState.EmpresaId > 0 ? AppState.EmpresaId : 0);
        private static AccessDb OpenDbSmart() => DbSession.IsReady ? DbSession.OpenDb() : AccessDb.OpenMain();

        private void BuildUi()
        {
            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, WrapContents = false, AutoScroll = true, Padding = new Padding(8) };
            _dtDesde = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short };
            _dtHasta = new DateTimePicker { Width = 120, Format = DateTimePickerFormat.Short };
            _txtBuscar = new TextBox { Width = 260 };

            _btnCargar = new Button { Text = "Cargar", Width = 90 };
            _btnEditar = new Button { Text = "Editar (fila)", Width = 120 };

            _btnCargar.Click += (s, e) => LoadList();
            _btnEditar.Click += (s, e) => EditSelected();

            top.Controls.Add(new Label { Text = "Desde:", AutoSize = true, Padding = new Padding(0, 10, 0, 0) });
            top.Controls.Add(_dtDesde);
            top.Controls.Add(new Label { Text = "Hasta:", AutoSize = true, Padding = new Padding(10, 10, 0, 0) });
            top.Controls.Add(_dtHasta);
            top.Controls.Add(new Label { Text = "Buscar:", AutoSize = true, Padding = new Padding(10, 10, 0, 0) });
            top.Controls.Add(_txtBuscar);
            top.Controls.Add(_btnCargar);
            top.Controls.Add(_btnEditar);

            Controls.Add(top);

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

            Controls.Add(_grid);
        }

        private void Preset()
        {
            _dtHasta.Value = DateTime.Today;
            _dtDesde.Value = DateTime.Today.AddDays(-60);
        }

        private void LoadList()
        {
            int emp = EmpresaIdSafe;
            if (emp <= 0)
            {
                MessageBox.Show(this, "Selecciona empresa.", "LEGYAS");
                return;
            }

            using (var db = OpenDbSmart())
            {
                var d1 = _dtDesde.Value.Date;
                var d2 = _dtHasta.Value.Date.AddDays(1).AddSeconds(-1);
                var q = (_txtBuscar.Text ?? "").Trim();

                var sql =
                    "SELECT TOP 600 Id, FechaApertura, Estado, ClienteNombre, VehiculoMatricula, VehiculoModelo, TotalPresupuesto " +
                    "FROM TL_Ordenes WHERE EmpresaId=? AND FechaApertura BETWEEN ? AND ? ";

                var ps = new List<System.Data.OleDb.OleDbParameter>
                {
                    AccessDb.P("@p1", emp),
                    AccessDb.P("@p2", d1),
                    AccessDb.P("@p3", d2),
                };

                if (!string.IsNullOrWhiteSpace(q))
                {
                    sql += " AND (ClienteNombre LIKE ? OR VehiculoMatricula LIKE ? OR VehiculoModelo LIKE ? OR Estado LIKE ?)";
                    var like = "%" + q.Replace("'", "''") + "%";
                    ps.Add(AccessDb.P("@q1", like));
                    ps.Add(AccessDb.P("@q2", like));
                    ps.Add(AccessDb.P("@q3", like));
                    ps.Add(AccessDb.P("@q4", like));
                }

                sql += " ORDER BY FechaApertura DESC, Id DESC";

                _dt = db.Query(sql, ps.ToArray());
                _grid.DataSource = _dt;
            }
        }

        private long SelectedId()
        {
            if (_grid.CurrentRow == null) return 0;
            var drv = _grid.CurrentRow.DataBoundItem as DataRowView;
            if (drv == null) return 0;
            try { return Convert.ToInt64(drv.Row["Id"]); } catch { return 0; }
        }

        private void EditSelected()
        {
            var id = SelectedId();
            if (id <= 0) { MessageBox.Show(this, "Selecciona una orden."); return; }

            using (var db = OpenDbSmart())
            {
                var dt = db.Query("SELECT * FROM TL_Ordenes WHERE Id=?", AccessDb.P("@p1", id));
                if (dt.Rows.Count == 0) return;

                using (var f = LEGYAS.UI.GenericRowEditForm.CreateEdit("TL_Ordenes", dt.Rows[0], null, DbSession.CurrentConnectionString))
                {
                    if (f.ShowDialog(this) == DialogResult.OK)
                        LoadList();
                }
            }
        }
    }
}
