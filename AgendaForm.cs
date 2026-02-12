using System;
using System.Data;
using System.Globalization;
using System.Windows.Forms;

namespace LEGYAS
{
    public partial class AgendaForm : Form
    {
        private readonly int _empresaId;
        private readonly string _empresaCodigo;

        public AgendaForm(int empresaId, string empresaCodigo)
        {
            _empresaId = empresaId;
            _empresaCodigo = empresaCodigo ?? string.Empty;

            InitializeComponent();

            // Defaults
            chkSemana.Checked = true;
            chkSoloAbiertos.Checked = true;
            chkSoloVencidos.Checked = false;

            // Events
            calAgenda.DateSelected += (s, e) => Cargar();
            chkSemana.CheckedChanged += (s, e) => Cargar();
            chkSoloAbiertos.CheckedChanged += (s, e) => Cargar();
            chkSoloVencidos.CheckedChanged += (s, e) => Cargar();

            btnHoy.Click += (s, e) => { calAgenda.SetDate(DateTime.Today); Cargar(); };
            btnMes.Click += (s, e) => { chkSemana.Checked = false; Cargar(); };

            btnAbrir.Click += (s, e) => AbrirSeleccion();
            btnHecho.Click += (s, e) => MarcarHechoSeleccion();
            btnReprogramar.Click += (s, e) => ReprogramarSeleccion();
            btnCerrar.Click += (s, e) => Close();

            dgvAgenda.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex >= 0) AbrirSeleccion();
            };

            // Enter abre el expediente
            dgvAgenda.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    AbrirSeleccion();
                }
            };

            // Colores por urgencia
            dgvAgenda.CellFormatting += dgvAgenda_CellFormatting;

            Load += (s, e) => Cargar();
        }

        private void Cargar()
        {
            var selected = calAgenda.SelectionStart.Date;

            DateTime desde = selected;
            DateTime hasta = selected;

            if (chkSemana.Checked)
            {
                int diff = (7 + (selected.DayOfWeek - DayOfWeek.Monday)) % 7;
                desde = selected.AddDays(-diff);
                hasta = desde.AddDays(6);
            }
            else
            {
                // Vista "Mes": usamos el día seleccionado como referencia de mes
                // Si el usuario quiere solo día, puede marcar semana y seleccionar un día; por ahora mes = no semana
                desde = new DateTime(selected.Year, selected.Month, 1);
                hasta = desde.AddMonths(1).AddDays(-1);
            }

            DataTable dt = DbHelper.GetExpedientesPendientes(
                _empresaId,
                "",                        // texto/búsqueda
                chkSoloVencidos.Checked,    // soloVencidos
                chkSoloAbiertos.Checked,
                desde,
                hasta
            );

            dgvAgenda.DataSource = dt;

            if (dgvAgenda.Columns.Contains("ID"))
                dgvAgenda.Columns["ID"].Visible = false;

            if (chkSemana.Checked)
                lblRango.Text = $"Semana: {desde:dd/MM/yyyy} - {hasta:dd/MM/yyyy}";
            else
                lblRango.Text = $"Mes: {desde:MM/yyyy}";
        }

        private void dgvAgenda_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            try
            {
                if (e.RowIndex < 0) return;
                if (!(dgvAgenda.Rows[e.RowIndex].DataBoundItem is DataRowView drv)) return;

                DateTime? fecha = TryGetFechaProxima(drv.Row);
                if (!fecha.HasValue) return;

                var row = dgvAgenda.Rows[e.RowIndex];
                DateTime hoy = DateTime.Today;

                row.DefaultCellStyle.BackColor = System.Drawing.Color.Empty;
                row.DefaultCellStyle.ForeColor = System.Drawing.Color.Empty;

                if (fecha.Value.Date < hoy)
                    row.DefaultCellStyle.BackColor = System.Drawing.Color.MistyRose;      // vencido
                else if (fecha.Value.Date == hoy)
                    row.DefaultCellStyle.BackColor = System.Drawing.Color.LemonChiffon;  // hoy
                else
                    row.DefaultCellStyle.BackColor = System.Drawing.Color.Honeydew;      // futuro
            }
            catch { }
        }

        private DateTime? TryGetFechaProxima(DataRow row)
        {
            if (row?.Table?.Columns == null) return null;

            string[] candidatos = new[]
            {
                "FECHA_PROXIMA",
                "FechaProxima",
                "FECHA",
                "Fecha",
                "PROXIMA_FECHA",
                "Fecha_Proxima"
            };

            foreach (var name in candidatos)
            {
                if (row.Table.Columns.Contains(name))
                    return ToNullableDate(row[name]);
            }

            foreach (DataColumn col in row.Table.Columns)
            {
                string n = (col.ColumnName ?? "").ToUpperInvariant();
                if (n.Contains("PROX") || n.Contains("PROXIMA"))
                {
                    var dt = ToNullableDate(row[col]);
                    if (dt.HasValue) return dt;
                }
            }

            foreach (DataColumn col in row.Table.Columns)
            {
                var dt = ToNullableDate(row[col]);
                if (dt.HasValue) return dt;
            }

            return null;
        }

        private DateTime? ToNullableDate(object value)
        {
            if (value == null || value == DBNull.Value) return null;
            if (value is DateTime d) return d;

            string s = Convert.ToString(value)?.Trim();
            if (string.IsNullOrWhiteSpace(s)) return null;

            DateTime parsed;
            if (DateTime.TryParse(s, CultureInfo.GetCultureInfo("es-ES"), DateTimeStyles.None, out parsed))
                return parsed;

            if (DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
                return parsed;

            return null;
        }

        private int? GetSelExpedienteId()
        {
            if (dgvAgenda.CurrentRow == null) return null;

            if (dgvAgenda.CurrentRow.DataBoundItem is DataRowView drv)
            {
                if (drv.Row.Table.Columns.Contains("ID"))
                    return Convert.ToInt32(drv.Row["ID"]);
            }

            if (dgvAgenda.Columns.Contains("ID"))
            {
                var val = dgvAgenda.CurrentRow.Cells["ID"].Value;
                if (val != null && val != DBNull.Value)
                    return Convert.ToInt32(val);
            }

            return null;
        }

        private void AbrirSeleccion()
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

        private void MarcarHechoSeleccion()
        {
            var id = GetSelExpedienteId();
            if (!id.HasValue) return;

            if (MessageBox.Show("¿Marcar la actuación como hecha? Esto limpiará la próxima actuación del expediente.",
                    "Agenda", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            DbHelper.MarcarPendienteHecho(id.Value);
            Cargar();
        }

        private void ReprogramarSeleccion()
        {
            var id = GetSelExpedienteId();
            if (!id.HasValue) return;

            using (var f = new ReprogramarActuacionForm(_empresaId, _empresaCodigo, id.Value))
            {
                f.StartPosition = FormStartPosition.CenterParent;
                if (f.ShowDialog(this) == DialogResult.OK)
                    Cargar();
            }
        }
    }
}
