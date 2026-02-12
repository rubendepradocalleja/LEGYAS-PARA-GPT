using System;
using System.Data;
using System.Windows.Forms;

namespace LEGYAS
{
    public partial class HistoricoExpedienteForm : Form
    {
        private readonly int _expedienteId;

        public HistoricoExpedienteForm(int expedienteId)
        {
            InitializeComponent();
            _expedienteId = expedienteId;
            this.Load += HistoricoExpedienteForm_Load;
        }

        private void HistoricoExpedienteForm_Load(object sender, EventArgs e)
        {
            DbHelper.EnsureTablaExpedienteEventos();
            Cargar();
        }

        private void Cargar()
        {
            DataTable dt = DbHelper.GetEventosExpediente(_expedienteId);
            dgv.DataSource = dt;

            if (dgv.Columns.Contains("ID")) dgv.Columns["ID"].Visible = false;

            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgv.MultiSelect = false;
            dgv.ReadOnly = true;
            dgv.AllowUserToAddRows = false;
            dgv.AllowUserToDeleteRows = false;
        }

        private void btnRefrescar_Click(object sender, EventArgs e) => Cargar();

        private void btnCopiar_Click(object sender, EventArgs e)
        {
            try
            {
                if (dgv.CurrentRow == null) return;
                var drv = dgv.CurrentRow.DataBoundItem as DataRowView;
                if (drv == null) return;

                string fecha = drv.Row["FECHA"] == DBNull.Value ? "" : Convert.ToDateTime(drv.Row["FECHA"]).ToString("dd/MM/yyyy HH:mm");
                string usuario = drv.Row["USUARIO"]?.ToString() ?? "";
                string tipo = drv.Row["TIPO"]?.ToString() ?? "";
                string desc = drv.Row["DESCRIPCION"]?.ToString() ?? "";

                Clipboard.SetText(fecha + "\t" + usuario + "\t" + tipo + "\t" + desc);
            }
            catch { }
        }

        private void btnCerrar_Click(object sender, EventArgs e) => this.Close();
    }
}
