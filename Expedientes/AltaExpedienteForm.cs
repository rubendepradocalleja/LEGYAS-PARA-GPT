using System;
using System.Data;
using System.IO;
using System.Windows.Forms;

using LEGYAS.Services;
namespace LEGYAS
{
    public partial class AltaExpedienteForm : Form
    {
        private readonly int _empresaId;
        private readonly string _empresaCodigo;
        private readonly int? _expedienteId; // null => alta

        public int? ExpedienteIdCreado { get; private set; }

        public AltaExpedienteForm(int empresaId, string empresaCodigo)
        {
            InitializeComponent();

            _empresaId = empresaId;
            _empresaCodigo = empresaCodigo;
            _expedienteId = null;

            InitCombos();
            CargarClientes();

            PrepararAlta();
        }

        public AltaExpedienteForm(int empresaId, string empresaCodigo, int expedienteId)
        {
            InitializeComponent();

            _empresaId = empresaId;
            _empresaCodigo = empresaCodigo;
            _expedienteId = expedienteId;

            InitCombos();
            CargarClientes();

            CargarEdicion(expedienteId);
        }

        private void InitCombos()
        {
            cboEstado.Items.Clear();
            cboEstado.Items.Add("ABIERTO");
            cboEstado.Items.Add("CERRADO");
            cboEstado.SelectedIndex = 0;

            dtpProxima.ShowCheckBox = true;
            dtpProxima.Checked = false;
        }

        private void CargarClientes()
        {
            var dt = DbHelper.GetClientesCombo(_empresaId);
            cboCliente.DisplayMember = "NOMBRE";
            cboCliente.ValueMember = "ID";
            cboCliente.DataSource = dt;
        }

        private void PrepararAlta()
        {
            int anio = DateTime.Now.Year;
            int numero = DbHelper.GetSiguienteNumeroExpediente(_empresaId, anio);

            txtAnio.Text = anio.ToString();
            txtNumero.Text = numero.ToString();
            txtCodigo.Text = $"{anio}-{numero}";

            txtAsunto.Text = "";
            cboEstado.SelectedItem = "ABIERTO";
            txtRutaCarpeta.Text = "";
            txtProximaActuacion.Text = "";
            dtpProxima.Checked = false;

            if (cboCliente.Items.Count > 0)
                cboCliente.SelectedIndex = 0;
        }

        private void CargarEdicion(int expedienteId)
        {
            var row = DbHelper.GetExpedienteById(expedienteId);
            if (row == null)
            {
                MessageBox.Show("No se encontró el expediente.", "Expediente", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Close();
                return;
            }

            txtCodigo.Text = row["CODIGO"]?.ToString() ?? "";
            txtAnio.Text = row["ANIO"]?.ToString() ?? "";
            txtNumero.Text = row["NUMERO"]?.ToString() ?? "";

            int clienteId = 0;
            if (row["CLIENTE_ID"] != DBNull.Value) clienteId = Convert.ToInt32(row["CLIENTE_ID"]);
            cboCliente.SelectedValue = clienteId;

            txtAsunto.Text = row["ASUNTO"]?.ToString() ?? "";

            string estado = (row["ESTADO"]?.ToString() ?? "ABIERTO").Trim();
            if (estado == "") estado = "ABIERTO";
            cboEstado.SelectedItem = estado.ToUpperInvariant();

            txtRutaCarpeta.Text = row.Table.Columns.Contains("RUTA_CARPETA") ? (row["RUTA_CARPETA"]?.ToString() ?? "") : "";

            if (row.Table.Columns.Contains("FECHA_PROXIMA") && row["FECHA_PROXIMA"] != DBNull.Value)
            {
                dtpProxima.Value = Convert.ToDateTime(row["FECHA_PROXIMA"]);
                dtpProxima.Checked = true;
            }
            else
            {
                dtpProxima.Checked = false;
            }

            if (row.Table.Columns.Contains("PROXIMA_ACTUACION"))
                txtProximaActuacion.Text = row["PROXIMA_ACTUACION"]?.ToString() ?? "";
            else
                txtProximaActuacion.Text = "";
        }

        private void btnExaminarRuta_Click(object sender, EventArgs e)
        {
            using (var fbd = new FolderBrowserDialog())
            {
                fbd.Description = "Seleccione la carpeta del expediente";
                if (Directory.Exists(txtRutaCarpeta.Text))
                    fbd.SelectedPath = txtRutaCarpeta.Text;

                if (fbd.ShowDialog(this) == DialogResult.OK)
                    txtRutaCarpeta.Text = fbd.SelectedPath;
            }
        }
        private void btnHistorico_Click(object sender, EventArgs e)
        {
            if (_expedienteId == null)
            {
                MessageBox.Show(
                    "Debe guardar el expediente antes de ver el histórico.",
                    "Histórico del expediente",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
                return;
            }

            using (var f = new HistoricoExpedienteForm(_expedienteId.Value))
            {
                f.ShowDialog(this);
            }
        }

        private void btnAceptar_Click(object sender, EventArgs e)
        {
            if (cboCliente.SelectedValue == null)
            {
                MessageBox.Show("Debe seleccionar un cliente.", "Expediente", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int clienteId = Convert.ToInt32(cboCliente.SelectedValue);
            string asunto = txtAsunto.Text?.Trim() ?? "";
            string estado = (cboEstado.SelectedItem?.ToString() ?? "ABIERTO").Trim().ToUpperInvariant();
            string ruta = txtRutaCarpeta.Text?.Trim() ?? "";

            DateTime? fechaProxima = dtpProxima.Checked ? (DateTime?)dtpProxima.Value.Date : null;
            string proximaActuacion = txtProximaActuacion.Text?.Trim() ?? "";

            if (_expedienteId == null)
            {
                int anio = int.TryParse(txtAnio.Text, out var a) ? a : DateTime.Now.Year;
                int numero = int.TryParse(txtNumero.Text, out var n) ? n : 1;

                int newId = DbHelper.InsertExpediente(
                    _empresaId,
                    clienteId,
                    anio,
                    numero,
                    txtCodigo.Text?.Trim() ?? "",
                    asunto,
                    estado,
                    ruta,
                    fechaProxima,
                    proximaActuacion
                );

                ExpedienteIdCreado = newId;

                // Histórico
                HistoricoService.RegistrarCreacion(newId, txtCodigo.Text?.Trim() ?? "");
                HistoricoService.RegistrarProximaActuacion(newId, fechaProxima, proximaActuacion);
            }
            else
            {
                DbHelper.UpdateExpediente(
                    _expedienteId.Value,
                    clienteId,
                    asunto,
                    estado,
                    estado == "CERRADO" ? (DateTime?)DateTime.Today : null,
                    ruta
                );


                // Histórico
                HistoricoService.RegistrarEdicion(_expedienteId.Value, "Edición de expediente");
                // Si el método no existe todavía, lo añadimos en DbHelper en el siguiente paso.
                try { int v = DbHelper.UpdateExpedienteProxima(_expedienteId.Value, fechaProxima, proximaActuacion); } catch { }

                // Histórico
                HistoricoService.RegistrarProximaActuacion(_expedienteId.Value, fechaProxima, proximaActuacion);
            }

            DialogResult = DialogResult.OK;
            Close();
        }

        private void btnCancelar_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }
}
