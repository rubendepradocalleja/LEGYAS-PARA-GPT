using System;
using System.Data;
using System.Windows.Forms;
using Legyas.Core;
using LEGYAS.Data;

namespace Legyas.Recambios
{
    public partial class RecambiosPreciosConsolidadosForm : LegyasModuleForm
    {
        private TextBox _txtFiltro;

        public RecambiosPreciosConsolidadosForm()
        {
            InitializeComponent();

            btnAccion.Click -= BtnAccionProxy_Click;
            btnAccion.Click += BtnAccionProxy_Click;
            btnAccion.Text = "Refrescar";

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

            Controls.Add(top);
            top.BringToFront();

            dgv.ReadOnly = true;
            dgv.AllowUserToAddRows = false;
            dgv.AllowUserToDeleteRows = false;
            dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgv.MultiSelect = false;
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

                    var dt = db.Query(
                        "SELECT TOP 3000 Referencia, Descripcion, Stock, PrecioCoste, PrecioVenta, IvaPct, DtoPct " +
                        "FROM R_Articulos " +
                        "WHERE EmpresaId=? AND (Referencia LIKE ? OR Descripcion LIKE ?) " +
                        "ORDER BY Referencia",
                        AccessDb.P("@p1", EmpresaId),
                        AccessDb.P("@p2", like),
                        AccessDb.P("@p3", like)
                    );

                    // columna calculada (PVP con IVA)
                    if (!dt.Columns.Contains("PvpIva"))
                        dt.Columns.Add("PvpIva", typeof(decimal));

                    foreach (DataRow r in dt.Rows)
                    {
                        var pvp = ToDec(r, "PrecioVenta");
                        var iva = ToDec(r, "IvaPct");
                        var dto = ToDec(r, "DtoPct");

                        var neto = pvp * (1m - (dto / 100m));
                        var pvpIva = neto * (1m + (iva / 100m));
                        r["PvpIva"] = Decimal.Round(pvpIva, 2);
                    }

                    dgv.DataSource = dt;

                    try { dgv.Columns["PvpIva"].HeaderText = "PVP (IVA)"; } catch { }
                    try { dgv.Columns["PrecioCoste"].HeaderText = "Coste"; } catch { }
                    try { dgv.Columns["PrecioVenta"].HeaderText = "PVP"; } catch { }
                    try { dgv.Columns["IvaPct"].HeaderText = "IVA%"; } catch { }
                    try { dgv.Columns["DtoPct"].HeaderText = "Dto%"; } catch { }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Precios consolidados", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void EnsureSchema(AccessDb db)
        {
            try { db.ExecuteNonQuery("ALTER TABLE R_Articulos ADD COLUMN Stock DOUBLE"); } catch { }
            try { db.ExecuteNonQuery("ALTER TABLE R_Articulos ADD COLUMN PrecioCoste CURRENCY"); } catch { }
            try { db.ExecuteNonQuery("ALTER TABLE R_Articulos ADD COLUMN PrecioVenta CURRENCY"); } catch { }
            try { db.ExecuteNonQuery("ALTER TABLE R_Articulos ADD COLUMN IvaPct DOUBLE"); } catch { }
            try { db.ExecuteNonQuery("ALTER TABLE R_Articulos ADD COLUMN DtoPct DOUBLE"); } catch { }
        }

        private static decimal ToDec(DataRow r, string col)
        {
            if (!r.Table.Columns.Contains(col) || r[col] == DBNull.Value) return 0m;
            decimal n; decimal.TryParse(Convert.ToString(r[col]), out n);
            return n;
        }
    }
}
