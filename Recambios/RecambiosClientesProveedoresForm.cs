using System;
using System.Data;
using System.Windows.Forms;
using Legyas.Core;
using LEGYAS.Data;

namespace Legyas.Recambios
{
    public partial class RecambiosClientesProveedoresForm : LegyasModuleForm
    {
        private ComboBox _cmbTipo;
        private TextBox _txtFiltro;
        private Button _btnGestionar;

        public RecambiosClientesProveedoresForm()
        {
            InitializeComponent();

            // No dependemos de btnAccion_Click (puede estar en stubs). Solo añadimos el nuestro.
            btnAccion.Click -= BtnAccionProxy_Click;
            btnAccion.Click += BtnAccionProxy_Click;
            btnAccion.Text = "Refrescar";

            _cmbTipo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };
            _cmbTipo.Items.AddRange(new object[] { "CLIENTES", "PROVEEDORES" });
            _cmbTipo.SelectedIndex = 0;
            _cmbTipo.SelectedIndexChanged += (s, e) => Refrescar();

            _txtFiltro = new TextBox { Width = 260 };
            _txtFiltro.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) Refrescar(); };

            _btnGestionar = new Button { Text = "Gestionar", Width = 120 };
            _btnGestionar.Click += (s, e) => AbrirGestion();

            var top = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 44,
                Padding = new Padding(8),
                WrapContents = false,
                AutoScroll = true
            };
            top.Controls.Add(new Label { Text = "Tipo:", AutoSize = true, Padding = new Padding(0, 9, 6, 0) });
            top.Controls.Add(_cmbTipo);
            top.Controls.Add(new Label { Text = "Filtro:", AutoSize = true, Padding = new Padding(12, 9, 6, 0) });
            top.Controls.Add(_txtFiltro);
            top.Controls.Add(_btnGestionar);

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
            var path = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(path)) return;

            try
            {
                using (var db = new AccessDb(path))
                {
                    var filtro = (_txtFiltro?.Text ?? "").Trim();
                    var like = "%" + filtro + "%";

                    DataTable dt;

                    if (_cmbTipo == null || _cmbTipo.SelectedIndex == 0)
                    {
                        dt = db.Query(
                            "SELECT TOP 500 ID, CODIGO, NOMBRE, CIF, TELEFONO, EMAIL, DIRECCION " +
                            "FROM CLIENTES " +
                            "WHERE EMPRESA_ID=? AND (NOMBRE LIKE ? OR CIF LIKE ? OR CODIGO LIKE ?) " +
                            "ORDER BY NOMBRE",
                            AccessDb.P("@p1", EmpresaId),
                            AccessDb.P("@p2", like),
                            AccessDb.P("@p3", like),
                            AccessDb.P("@p4", like)
                        );
                    }
                    else
                    {
                        dt = db.Query(
                            "SELECT TOP 500 ID, CODIGO, NOMBRE, CIF, TELEFONO, EMAIL, DIRECCION " +
                            "FROM PROVEEDORES " +
                            "WHERE EMPRESA_ID=? AND (NOMBRE LIKE ? OR CIF LIKE ? OR CODIGO LIKE ?) " +
                            "ORDER BY NOMBRE",
                            AccessDb.P("@p1", EmpresaId),
                            AccessDb.P("@p2", like),
                            AccessDb.P("@p3", like),
                            AccessDb.P("@p4", like)
                        );
                    }

                    dgv.DataSource = dt;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Clientes/Proveedores", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void AbrirGestion()
        {
            try
            {
                if (EmpresaId <= 0)
                {
                    MessageBox.Show(this, "Selecciona una empresa primero.", "LEGYAS",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                if (_cmbTipo == null || _cmbTipo.SelectedIndex == 0)
                {
                    using (var f = new LEGYAS.ClientesForm(EmpresaId))
                        f.ShowDialog(this);
                }
                else
                {
                    using (var f = new LEGYAS.ProveedoresForm(EmpresaId))
                        f.ShowDialog(this);
                }

                Refrescar();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Gestionar", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
