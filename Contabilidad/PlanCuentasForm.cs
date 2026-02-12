// PlanCuentasForm.cs
using System;
using System.Data;
using System.Windows.Forms;

namespace LEGYAS
{
    public partial class PlanCuentasForm : Form
    {
        private readonly int _empresaId;
        private readonly string _empresaCodigo;

        public PlanCuentasForm(int empresaId, string empresaCodigo)
        {
            _empresaId = empresaId;
            _empresaCodigo = empresaCodigo ?? "";
            InitializeComponent();

            ContabilidadService.Ensure(_empresaId);

            btnBuscar.Click += (s, e) => Cargar();
            btnCerrar.Click += (s, e) => Close();

            Shown += (s, e) => Cargar();
        }

        private void Cargar()
        {
            DataTable dt = ContabilidadService.GetPlanCuentas(_empresaId, txtBuscar.Text);
            grid.DataSource = dt;

            if (grid.Columns.Contains("ID")) grid.Columns["ID"].Visible = false;

            try { grid.AutoResizeColumns(); } catch { }
        }
    }
}
