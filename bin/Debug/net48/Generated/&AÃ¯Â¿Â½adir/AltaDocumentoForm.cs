// AUTO-GENERADO por LegacyScaffolder (LEGYAS)
// Fecha: 2026-01-12 17:51:02
//
// Siguiente paso:
// - Implementar lógica en AltaDocumentoFormService
// - Implementar acceso a datos en AltaDocumentoFormRepository
// - Aplicar SQL de EnsureSchema si procede

using System;
using System.Windows.Forms;

namespace LEGYAS.Generated._AA_A_A_adir
{
    public sealed class AltaDocumentoForm : Form
    {
        private readonly Label _lbl;
        private readonly Button _btnOk;

        public AltaDocumentoForm()
        {
            Text = "&AÃ¯Â¿Â½adir";
            StartPosition = FormStartPosition.CenterParent;
            Width = 900;
            Height = 600;

            _lbl = new Label();
            _lbl.Dock = DockStyle.Fill;
            _lbl.Padding = new Padding(16);
            _lbl.Font = new System.Drawing.Font("Segoe UI", 11F);
            _lbl.Text =
                "✅ Scaffold generado (aún sin lógica real)." + Environment.NewLine +
                "Módulo: &AÃ¯Â¿Â½adir" + Environment.NewLine +
                "Estado legacy: Pendiente" + Environment.NewLine +
                "Clase: AltaDocumentoForm" + Environment.NewLine +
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
