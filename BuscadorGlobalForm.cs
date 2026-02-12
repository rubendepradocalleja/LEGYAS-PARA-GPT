using System;
using System.Data;
using System.Windows.Forms;

namespace LEGYAS
{
    public partial class BuscadorGlobalForm : Form
    {
        private readonly int _empresaId;
        private readonly string _empresaCodigo;

        public BuscadorGlobalForm(int empresaId, string empresaCodigo)
        {
            InitializeComponent();
            _empresaId = empresaId;
            _empresaCodigo = empresaCodigo;

            txtBuscar.TextChanged += (s, e) => Buscar();
            dgv.DoubleClick += dgv_DoubleClick;
        }

        private void Buscar()
        {
            if (string.IsNullOrWhiteSpace(txtBuscar.Text))
            {
                dgv.DataSource = null;
                return;
            }

            // Firma real en tu DbHelper:
            // BusquedaGlobal(int empresaId, string termino, bool incluirCerradosExpedientes)
            // Para un buscador global, lo normal es incluir cerrados = true.
            DataTable dt = DbHelper.BusquedaGlobal(_empresaId, txtBuscar.Text, true);

            dgv.DataSource = dt;

            if (dgv.Columns.Contains("ITEM_ID"))
                dgv.Columns["ITEM_ID"].Visible = false;

            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgv.ReadOnly = true;
            dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        }

        private void dgv_DoubleClick(object sender, EventArgs e)
        {
            if (dgv.CurrentRow == null) return;
            var drv = dgv.CurrentRow.DataBoundItem as DataRowView;
            if (drv == null) return;

            string tipo = drv.Row["TIPO"].ToString();
            int id = Convert.ToInt32(drv.Row["ITEM_ID"]);

            if (tipo == "EXPEDIENTE")
            {
                using (var f = new AltaExpedienteForm(_empresaId, _empresaCodigo, id))
                    f.ShowDialog(this);
            }
            else if (tipo == "CLIENTE")
            {
                DataRow cliente = DbHelper.GetClienteByIdRow(id);
                using (var f = new AltaClienteForm(_empresaId, cliente))
                    f.ShowDialog(this);
            }
        }
    }
}
