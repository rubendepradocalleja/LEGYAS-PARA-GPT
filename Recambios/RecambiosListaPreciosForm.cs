using System;
using System.Data;
using System.Linq;
using System.Windows.Forms;
using System.Data.OleDb;
using Legyas.Core;
using LEGYAS.Data;

namespace Legyas.Recambios
{
    public partial class RecambiosListaPreciosForm : LegyasModuleForm
    {
        private TextBox _txtFiltro;
        private Button _btnGuardar;
        private DataTable _dt;

        public RecambiosListaPreciosForm()
        {
            InitializeComponent();

            // Evitar depender de btnAccion_Click (puede estar en stubs)
            btnAccion.Click -= BtnAccionProxy_Click;
            btnAccion.Click += BtnAccionProxy_Click;
            btnAccion.Text = "Refrescar";

            _btnGuardar = new Button { Text = "Guardar cambios", Width = 140 };
            _btnGuardar.Click += (s, e) => GuardarCambios();

            _txtFiltro = new TextBox { Width = 280 };
            _txtFiltro.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) Refrescar(); };

            var top = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 44,
                Padding = new Padding(8),
                WrapContents = false,
                AutoScroll = true
            };
            top.Controls.Add(new Label { Text = "Filtro:", AutoSize = true, Padding = new Padding(0, 9, 6, 0) });
            top.Controls.Add(_txtFiltro);
            top.Controls.Add(_btnGuardar);

            Controls.Add(top);
            top.BringToFront();

            dgv.ReadOnly = false;
            dgv.AllowUserToAddRows = false;
            dgv.AllowUserToDeleteRows = false;
            dgv.SelectionMode = DataGridViewSelectionMode.CellSelect;
            dgv.MultiSelect = true;
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            Load += (s, e) => Refrescar();
        }

        protected override void OnEmpresaChanged()
        {
            try { lblEmpresa.Text = $"Empresa: {EmpresaCodigo} - {EmpresaNombre} (ID={EmpresaId})"; } catch { }
            Refrescar();
        }

        private void BtnAccionProxy_Click(object sender, EventArgs e) => Refrescar();

        public override void Refrescar()
        {
            if (EmpresaId <= 0) return;

            var path = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(path)) return;

            try
            {
                using (var db = new AccessDb(path))
                {
                    EnsureSchema(db);

                    var filtro = (_txtFiltro?.Text ?? "").Trim();
                    var like = "%" + filtro + "%";

                    _dt = db.Query(
                        "SELECT TOP 2000 Id, Referencia, Descripcion, Stock, PrecioCoste, PrecioVenta, IvaPct, DtoPct " +
                        "FROM R_Articulos " +
                        "WHERE EmpresaId=? AND (Referencia LIKE ? OR Descripcion LIKE ?) " +
                        "ORDER BY Referencia",
                        AccessDb.P("@p1", EmpresaId),
                        AccessDb.P("@p2", like),
                        AccessDb.P("@p3", like)
                    );

                    dgv.DataSource = _dt;

                    // Columnas y formato
                    SetReadOnly("Id", true);
                    SetReadOnly("Referencia", true);
                    SetReadOnly("Descripcion", true);
                    SetReadOnly("Stock", true);

                    dgv.Columns["PrecioCoste"].HeaderText = "Coste";
                    dgv.Columns["PrecioVenta"].HeaderText = "PVP";
                    dgv.Columns["IvaPct"].HeaderText = "IVA%";
                    dgv.Columns["DtoPct"].HeaderText = "Dto%";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Lista de precios", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void GuardarCambios()
        {
            if (_dt == null) return;
            if (EmpresaId <= 0) return;

            var path = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(path)) return;

            try
            {
                var changed = _dt.GetChanges();
                if (changed == null || changed.Rows.Count == 0)
                {
                    MessageBox.Show(this, "No hay cambios.", "Lista de precios", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                using (var db = new AccessDb(path))
                {
                    EnsureSchema(db);

                    foreach (DataRow r in changed.Rows)
                    {
                        var id = ToLong(r, "Id");
                        if (id <= 0) continue;

                        db.ExecuteNonQuery(
                            "UPDATE R_Articulos SET PrecioCoste=?, PrecioVenta=?, IvaPct=?, DtoPct=? WHERE Id=? AND EmpresaId=?",
                            AccessDb.P("@c", ToDec(r, "PrecioCoste")),
                            AccessDb.P("@v", ToDec(r, "PrecioVenta")),
                            AccessDb.P("@i", ToDec(r, "IvaPct")),
                            AccessDb.P("@d", ToDec(r, "DtoPct")),
                            AccessDb.P("@id", id),
                            AccessDb.P("@e", EmpresaId)
                        );
                    }
                }

                _dt.AcceptChanges();
                MessageBox.Show(this, "Cambios guardados.", "Lista de precios", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Refrescar();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Guardar cambios", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void EnsureSchema(AccessDb db)
        {
            // R_Articulos: asegurar columnas usadas
            try { db.ExecuteNonQuery("ALTER TABLE R_Articulos ADD COLUMN Stock DOUBLE"); } catch { }
            try { db.ExecuteNonQuery("ALTER TABLE R_Articulos ADD COLUMN PrecioCoste CURRENCY"); } catch { }
            try { db.ExecuteNonQuery("ALTER TABLE R_Articulos ADD COLUMN PrecioVenta CURRENCY"); } catch { }
            try { db.ExecuteNonQuery("ALTER TABLE R_Articulos ADD COLUMN IvaPct DOUBLE"); } catch { }
            try { db.ExecuteNonQuery("ALTER TABLE R_Articulos ADD COLUMN DtoPct DOUBLE"); } catch { }
        }

        private void SetReadOnly(string col, bool ro)
        {
            try
            {
                if (dgv.Columns.Contains(col))
                    dgv.Columns[col].ReadOnly = ro;
            }
            catch { }
        }

        private static long ToLong(DataRow r, string col)
        {
            if (!r.Table.Columns.Contains(col) || r[col] == DBNull.Value) return 0;
            long n; long.TryParse(Convert.ToString(r[col]), out n);
            return n;
        }

        private static decimal ToDec(DataRow r, string col)
        {
            if (!r.Table.Columns.Contains(col) || r[col] == DBNull.Value) return 0m;
            decimal n; decimal.TryParse(Convert.ToString(r[col]), out n);
            return n;
        }
    }
}
