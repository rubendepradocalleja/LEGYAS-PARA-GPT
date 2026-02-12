// DiarioContableForm.cs
using System;
using System.Data;
using System.Windows.Forms;

namespace LEGYAS
{
    public partial class DiarioContableForm : Form
    {
        private readonly int _empresaId;
        private readonly string _empresaCodigo;

        // ✅ Overload para llamadas antiguas: new DiarioContableForm(empresaId)
        public DiarioContableForm(int empresaId) : this(empresaId, "")
        {
        }

        public DiarioContableForm(int empresaId, string empresaCodigo)
        {
            _empresaId = empresaId;
            _empresaCodigo = empresaCodigo ?? "";

            InitializeComponent();

            // Asegura esquema contable
            ContabilidadService.Ensure(_empresaId);

            // Defaults
            dtpDesde.Value = new DateTime(DateTime.Today.Year, 1, 1);
            dtpHasta.Value = DateTime.Today;

            // Acciones rápidas
            btnHoy.Click += (s, e) =>
            {
                dtpDesde.Value = DateTime.Today;
                dtpHasta.Value = DateTime.Today;
                Cargar();
            };

            btnSemana.Click += (s, e) =>
            {
                DateTime hoy = DateTime.Today;
                int diff = (7 + (hoy.DayOfWeek - DayOfWeek.Monday)) % 7;
                DateTime lunes = hoy.AddDays(-diff);
                dtpDesde.Value = lunes;
                dtpHasta.Value = lunes.AddDays(6);
                Cargar();
            };

            btnBuscar.Click += (s, e) => Cargar();
            txtBuscar.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    Cargar();
                }
            };

            dgvDiario.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvDiario.MultiSelect = false;
            dgvDiario.ReadOnly = true;

            btnAbrir.Click += (s, e) => AbrirAsientoSeleccionado();

            btnAsientoManual.Click += (s, e) =>
            {
                using (var f = new AsientoManualForm(_empresaId, _empresaCodigo))
                {
                    if (f.ShowDialog(this) == DialogResult.OK)
                        Cargar();
                }
            };

            btnPlanCuentas.Click += (s, e) =>
            {
                using (var f = new PlanCuentasForm(_empresaId, _empresaCodigo))
                    f.ShowDialog(this);
            };

            btnIvaRepercutido.Click += (s, e) =>
            {
                using (var f = new IvaListadoForm(_empresaId, true))
                    f.ShowDialog(this);
            };

            btnIvaSoportado.Click += (s, e) =>
            {
                using (var f = new IvaListadoForm(_empresaId, false))
                    f.ShowDialog(this);
            };

            btnRegenerarSaldos.Click += (s, e) =>
            {
                if (MessageBox.Show(this,
                        "Esto recalcula los saldos del plan contable desde los apuntes.\n\n¿Continuar?",
                        "Regenerar saldos",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question) != DialogResult.Yes)
                    return;

                try
                {
                    ContabilidadService.RegenerarSaldos(_empresaId);
                    MessageBox.Show(this, "Saldos regenerados.", "Contabilidad", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, "Error regenerando saldos", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };

            btnCerrar.Click += (s, e) => Close();

            Shown += (s, e) => Cargar();
        }

        private void Cargar()
        {
            DataTable dt = ContabilidadService.GetDiario(_empresaId, dtpDesde.Value.Date, dtpHasta.Value.Date, txtBuscar.Text);
            dgvDiario.DataSource = dt;

            if (dgvDiario.Columns.Contains("APUNTE_ID")) dgvDiario.Columns["APUNTE_ID"].Visible = false;
            if (dgvDiario.Columns.Contains("CONFIRMADO")) dgvDiario.Columns["CONFIRMADO"].Visible = false;
            if (dgvDiario.Columns.Contains("ASIENTO_ID")) dgvDiario.Columns["ASIENTO_ID"].Visible = false;
            if (dgvDiario.Columns.Contains("CLIENTE_ID")) dgvDiario.Columns["CLIENTE_ID"].Visible = false;
            if (dgvDiario.Columns.Contains("PROVEEDOR_ID")) dgvDiario.Columns["PROVEEDOR_ID"].Visible = false;
            if (dgvDiario.Columns.Contains("FACTURA_ID")) dgvDiario.Columns["FACTURA_ID"].Visible = false;

            try { dgvDiario.AutoResizeColumns(); } catch { }

            lblTotal.Text = $"Líneas: {dt.Rows.Count}";
        }

        private void AbrirAsientoSeleccionado()
        {
            if (dgvDiario.CurrentRow == null) return;

            // Intentamos localizar ASIENTO_ID (viene en el diario)
            object v = null;
            if (dgvDiario.Columns.Contains("ASIENTO_ID"))
                v = dgvDiario.CurrentRow.Cells["ASIENTO_ID"].Value;

            if (v == null || v == DBNull.Value) return;

            long asientoId;
            try { asientoId = Convert.ToInt64(v); }
            catch { return; }

            // Por ahora: mostramos el id. (Luego hacemos visor de asiento.)
            MessageBox.Show(this, "Asiento ID: " + asientoId, "Asiento", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void btnSemana_Click(object sender, EventArgs e)
        {

        }
    }
}
