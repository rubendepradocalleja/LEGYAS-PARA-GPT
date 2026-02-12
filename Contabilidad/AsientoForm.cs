using System;
using System.Data;
using System.Windows.Forms;

namespace LEGYAS
{
    public partial class AsientoForm : Form
    {
        private readonly int _empresaId;
        private readonly string _empresaCodigo;
        private readonly long _asientoId;

        public AsientoForm(int empresaId, string empresaCodigo, long asientoId)
        {
            _empresaId = empresaId;
            _empresaCodigo = empresaCodigo ?? "";
            _asientoId = asientoId;

            InitializeComponent();

            btnCerrar.Click += (s, e) => Close();
            Load += (s, e) => Cargar();
        }

        private void Cargar()
        {
            var dt = DbHelper.ExecuteQuery("SAMOA.MDB",
                "SELECT TOP 1 * FROM CT_ASIENTOS WHERE EMPRESA_ID=? AND ID=?",
                new System.Data.OleDb.OleDbParameter("@EMP", System.Data.OleDb.OleDbType.Integer) { Value = _empresaId },
                new System.Data.OleDb.OleDbParameter("@ID", System.Data.OleDb.OleDbType.Integer) { Value = (int)_asientoId }
            );

            if (dt.Rows.Count == 0)
            {
                MessageBox.Show("Asiento no encontrado.", "Asiento", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                Close();
                return;
            }

            var r = dt.Rows[0];
            lblNumero.Text = Convert.ToString(r["NUMERO"]);
            lblFecha.Text = Convert.ToDateTime(r["FECHA"]).ToString("dd/MM/yyyy");
            lblConcepto.Text = Convert.ToString(r["CONCEPTO"]);

            DataTable ap = DbHelper.GetCtApuntesByAsiento(_empresaId, _asientoId);
            dgvApuntes.DataSource = ap;

            if (dgvApuntes.Columns.Contains("ID")) dgvApuntes.Columns["ID"].Visible = false;
            if (dgvApuntes.Columns.Contains("ASIENTO_ID")) dgvApuntes.Columns["ASIENTO_ID"].Visible = false;

            decimal totalDebe = 0m, totalHaber = 0m;
            foreach (DataRow row in ap.Rows)
            {
                totalDebe += row["DEBE"] == DBNull.Value ? 0m : Convert.ToDecimal(row["DEBE"]);
                totalHaber += row["HABER"] == DBNull.Value ? 0m : Convert.ToDecimal(row["HABER"]);
            }

            lblDebe.Text = totalDebe.ToString("0.00");
            lblHaber.Text = totalHaber.ToString("0.00");
        }
    }
}
