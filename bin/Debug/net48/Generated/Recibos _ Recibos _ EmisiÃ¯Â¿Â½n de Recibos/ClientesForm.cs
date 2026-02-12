// AUTO-GENERADO por LegacyScaffolder (LEGYAS)
// Fecha: 2026-01-12 17:50:58
//
// Siguiente paso:
// - Implementar lógica en ClientesFormService
// - Implementar acceso a datos en ClientesFormRepository
// - Aplicar SQL de EnsureSchema si procede

using System;
using System.Windows.Forms;

namespace LEGYAS.Generated.Recibos___Recibos___EmisiA_A_A_n_de_Recibos
{
    public sealed class ClientesForm : Form
    {
        private readonly Label _lbl;
        private readonly Button _btnOk;

        public ClientesForm()
        {
            Text = "Recibos \\ Recibos \\ EmisiÃ¯Â¿Â½n de Recibos";
            StartPosition = FormStartPosition.CenterParent;
            Width = 900;
            Height = 600;

            _lbl = new Label();
            _lbl.Dock = DockStyle.Fill;
            _lbl.Padding = new Padding(16);
            _lbl.Font = new System.Drawing.Font("Segoe UI", 11F);
            _lbl.Text =
                "✅ Scaffold generado (aún sin lógica real)." + Environment.NewLine +
                "Módulo: Recibos \\ Recibos \\ EmisiÃ¯Â¿Â½n de Recibos" + Environment.NewLine +
                "Estado legacy: Pendiente" + Environment.NewLine +
                "Clase: ClientesForm" + Environment.NewLine +
                Environment.NewLine +
                "Implementa ahora: Service + Repository + EnsureSchema.";

            _btnOk = new Button();
            _btnOk.Text = "Cerrar";
            _btnOk.Dock = DockStyle.Bottom;
            _btnOk.Height = 44;
            _btnOk.Click += (s, e) => Close();

            Controls.Add(_lbl);
            Controls.Add(_btnOk);
        }
    }
}
