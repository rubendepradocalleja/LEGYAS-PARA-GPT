using System;
using System.Data;
using System.Windows.Forms;

namespace LEGYAS
{
    public partial class DiarioForm : Form
    {
        private readonly int _empresaId;
        private readonly string _empresaCodigo;

        public DiarioForm(int empresaId, string empresaCodigo)
        {
            _empresaId = empresaId;
            _empresaCodigo = empresaCodigo ?? string.Empty;

            InitializeComponent();

            dtpDesde.Value = DateTime.Today;
            dtpHasta.Value = DateTime.Today;
            chkSoloEmpresa.Checked = true;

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
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    Cargar();
                }
            };

            dgvDiario.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex >= 0) AbrirExpedienteSeleccion();
            };
            dgvDiario.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    AbrirExpedienteSeleccion();
                }
            };

            btnAbrir.Click += (s, e) => AbrirExpedienteSeleccion();
            btnCerrar.Click += (s, e) => Close();

            Load += (s, e) => Cargar();
        }

        private void Cargar()
        {
            DateTime desde = dtpDesde.Value.Date;
            DateTime hasta = dtpHasta.Value.Date;

            if (hasta < desde)
            {
                var tmp = desde;
                desde = hasta;
                hasta = tmp;
                dtpDesde.Value = desde;
                dtpHasta.Value = hasta;
            }

            int? empresa = chkSoloEmpresa.Checked ? (int?)_empresaId : null;
            string texto = (txtBuscar.Text ?? "").Trim();

            DataTable dt = DbHelper.GetDiarioEventos(desde, hasta, empresa, texto);

            dgvDiario.DataSource = dt;

            // Ajustes visuales
            Ocultar("ID");
            Ocultar("EMPRESA_ID");
            Ocultar("EXPEDIENTE_ID");

            Renombrar("FECHA", "Fecha");
            Renombrar("USUARIO", "Usuario");
            Renombrar("TIPO", "Tipo");
            Renombrar("DESCRIPCION", "Descripción");
            Renombrar("ANIO", "Año");
            Renombrar("NUMERO", "Nº");
            Renombrar("CLIENTE", "Cliente");

            lblTotal.Text = $"Registros: {dgvDiario.Rows.Count}";
        }

        private void Ocultar(string col)
        {
            if (dgvDiario.Columns.Contains(col))
                dgvDiario.Columns[col].Visible = false;
        }

        private void Renombrar(string col, string header)
        {
            if (dgvDiario.Columns.Contains(col))
                dgvDiario.Columns[col].HeaderText = header;
        }

        private int? GetSelExpedienteId()
        {
            if (dgvDiario.CurrentRow == null) return null;

            if (dgvDiario.Columns.Contains("EXPEDIENTE_ID"))
            {
                var val = dgvDiario.CurrentRow.Cells["EXPEDIENTE_ID"].Value;
                if (val != null && val != DBNull.Value)
                    return Convert.ToInt32(val);
            }
            return null;
        }

        private void AbrirExpedienteSeleccion()
        {
            var id = GetSelExpedienteId();
            if (!id.HasValue) return;

            using (var f = new AltaExpedienteForm(_empresaId, _empresaCodigo, id.Value))
            {
                f.StartPosition = FormStartPosition.CenterParent;
                f.ShowDialog(this);
            }

            Cargar();
        }
    }
}
