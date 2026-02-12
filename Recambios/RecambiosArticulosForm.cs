using System;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Core;
using LEGYAS.Data;
using Legyas.Recambios; // para abrir el editor existente

namespace LEGYAS.Recambios
{
    public partial class RecambiosArticulosForm : LegyasModuleForm
    {
        private DataGridView _grid;
        private TextBox _txtBuscar;
        private Button _btnNuevo;
        private Button _btnEditar;
        private Button _btnRefrescar;

        public RecambiosArticulosForm()
        {
            InitializeComponent();

            Text = "Recambios - Artículos";
            // ❌ NO TitleLabel aquí (no existe en LegyasModuleForm)

            BuildUi();
            Load += (s, e) => Refrescar();
        }

        private void BuildUi()
        {
            var top = new Panel { Dock = DockStyle.Top, Height = 42 };

            _txtBuscar = new TextBox { Left = 10, Top = 10, Width = 260 };
            var lbl = new Label { Left = 280, Top = 13, AutoSize = true, Text = "Buscar (código/desc)" };

            _btnNuevo = new Button { Left = 460, Top = 8, Width = 90, Text = "Nuevo" };
            _btnEditar = new Button { Left = 555, Top = 8, Width = 90, Text = "Editar" };
            _btnRefrescar = new Button { Left = 650, Top = 8, Width = 90, Text = "Refrescar" };

            _btnNuevo.Click += (s, e) => Nuevo();
            _btnEditar.Click += (s, e) => EditarSeleccion();
            _btnRefrescar.Click += (s, e) => Refrescar();

            _txtBuscar.TextChanged += (s, e) => Refrescar();

            top.Controls.AddRange(new Control[] { _txtBuscar, lbl, _btnNuevo, _btnEditar, _btnRefrescar });

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false
            };
            _grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) EditarSeleccion(); };

            Controls.Add(_grid);
            Controls.Add(top);
        }

        private static AccessDb OpenDbSmart()
        {
            if (DbSession.IsReady) return DbSession.OpenDb();
            return AccessDb.OpenMain();
        }

        private void Nuevo()
        {
            if (!AppState.HasEmpresa)
            {
                MessageBox.Show(this, "Selecciona empresa antes de entrar en Recambios.", "Empresa",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var f = new RecambiosArticuloEditorForm(0))
                if (f.ShowDialog(this) == DialogResult.OK)
                    Refrescar();
        }

        private void EditarSeleccion()
        {
            var id = GetSelectedArticuloId();
            if (id <= 0)
            {
                MessageBox.Show(this, "Selecciona un artículo.", "Artículos",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var f = new RecambiosArticuloEditorForm(id))
                if (f.ShowDialog(this) == DialogResult.OK)
                    Refrescar();
        }

        private long GetSelectedArticuloId()
        {
            try
            {
                if (_grid.CurrentRow == null) return 0;
                var v = _grid.CurrentRow.Cells["Id"]?.Value;
                if (v == null || v == DBNull.Value) return 0;
                long n;
                return long.TryParse(Convert.ToString(v), out n) ? n : 0;
            }
            catch { return 0; }
        }

        public override void Refrescar()
        {
            try
            {
                if (!AppState.HasEmpresa)
                {
                    _grid.DataSource = null;
                    return;
                }

                using (var db = OpenDbSmart())
                {
                    // Asegura schema (si lo tienes ya metido)
                    try { RecambiosBootstrap.Ensure(db); } catch { }

                    var filtro = (_txtBuscar?.Text ?? "").Trim();

                    var where = "WHERE A.EmpresaId=? ";
                    var ps = new System.Collections.Generic.List<System.Data.OleDb.OleDbParameter>
                    {
                        AccessDb.P("@p0", AppState.EmpresaId)
                    };

                    if (!string.IsNullOrWhiteSpace(filtro))
                    {
                        where += "AND (Nz(A.Codigo,'') LIKE ? OR Nz(A.Descripcion,'') LIKE ?) ";
                        ps.Add(AccessDb.P("@p1", "%" + filtro + "%"));
                        ps.Add(AccessDb.P("@p2", "%" + filtro + "%"));
                    }

                    var sql =
                        "SELECT TOP 2000 " +
                        "A.Id, A.Codigo, A.Descripcion, Nz(A.Marca,'') AS Marca, Nz(A.Familia,'') AS Familia, " +
                        "Nz(C.Ubicacion,'') AS Ubicacion, " +
                        "Nz(A.Stock,0) AS Stock, Nz(A.StockMin,0) AS Min, Nz(A.StockMax,0) AS Max, " +
                        "Nz(A.PrecioCoste,0) AS Coste, Nz(A.PrecioVenta,0) AS Pvp, " +
                        "Nz(C.PrecioReposicion, Nz(A.PrecioCoste,0)) AS Reposicion, " +
                        "A.Activo " +
                        "FROM (R_Articulos A LEFT JOIN R_ArticulosCfg C ON A.Id=C.ArticuloId) " +
                        where +
                        "ORDER BY A.Codigo";

                    _grid.DataSource = db.Query(sql, ps.ToArray());
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Recambios - Artículos",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
