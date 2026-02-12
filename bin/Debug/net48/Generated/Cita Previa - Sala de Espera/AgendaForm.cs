// AUTO-GENERADO por LegacyScaffolder (LEGYAS)
// Fecha: 2026-01-12 17:50:56
//
// Siguiente paso:
// - Implementar lógica en AgendaFormService
// - Implementar acceso a datos en AgendaFormRepository
// - Aplicar SQL de EnsureSchema si procede

using System;
using System.Windows.Forms;

namespace LEGYAS.Generated.Cita_Previa___Sala_de_Espera
{
    public sealed class AgendaForm : Form
    {
        private readonly Label _lbl;
        private readonly Button _btnOk;

        public AgendaForm()
        {
            Text = "Cita Previa - Sala de Espera";
            StartPosition = FormStartPosition.CenterParent;
            Width = 900;
            Height = 600;

            _lbl = new Label();
            _lbl.Dock = DockStyle.Fill;
            _lbl.Padding = new Padding(16);
            _lbl.Font = new System.Drawing.Font("Segoe UI", 11F);
            _lbl.Text =
                "✅ Scaffold generado (aún sin lógica real)." + Environment.NewLine +
                "Módulo: Cita Previa - Sala de Espera" + Environment.NewLine +
                "Estado legacy: Pendiente" + Environment.NewLine +
                "Clase: AgendaForm" + Environment.NewLine +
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
