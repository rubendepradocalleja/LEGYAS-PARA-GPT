using System;
using System.Windows.Forms;

namespace LEGYAS
{
    public partial class ReprogramarActuacionForm : Form
    {
        private readonly int _empresaId;      // Se mantiene por compatibilidad con el constructor, aunque aquí no se use.
        private readonly string _empresaCodigo;
        private readonly int _expedienteId;

        public ReprogramarActuacionForm(int empresaId, string empresaCodigo, int expedienteId)
        {
            _empresaId = empresaId;
            _empresaCodigo = empresaCodigo ?? string.Empty;
            _expedienteId = expedienteId;

            InitializeComponent();

            btnGuardar.Click += (s, e) => Guardar();
            btnCancelar.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            dtpFecha.Value = DateTime.Today;
        }

        private void Guardar()
        {
            DateTime fecha = dtpFecha.Value.Date;
            string texto = (txtActuacion.Text ?? "").Trim();

            if (string.IsNullOrWhiteSpace(texto))
            {
                MessageBox.Show("Debe indicar una actuación.", "Reprogramar",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Firma REAL en vuestro DbHelper:
            // UpdateExpedienteProxima(int id, DateTime? fechaProxima, string proximaActuacion)
            DbHelper.UpdateExpedienteProxima(_expedienteId, fecha, texto);

            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
