// AUTO-GENERADO por LegacyScaffolder (LEGYAS)
// Fecha: 2026-01-12 17:50:55
//
// Siguiente paso:
// - Implementar lógica en AltaDocumentoFormService
// - Implementar acceso a datos en AltaDocumentoFormRepository
// - Aplicar SQL de EnsureSchema si procede

using System;
using System.Windows.Forms;

namespace LEGYAS.Generated.VbSir_____C_o_n_t_r_a_t_o___U_s_u_a_r_i_o
{
    public sealed class AltaDocumentoForm : Form
    {
        private readonly Label _lbl;
        private readonly Button _btnOk;

        public AltaDocumentoForm()
        {
            Text = "VbSir  -  C o n t r a t o   U s u a r i o";
            StartPosition = FormStartPosition.CenterParent;
            Width = 900;
            Height = 600;

            _lbl = new Label();
            _lbl.Dock = DockStyle.Fill;
            _lbl.Padding = new Padding(16);
            _lbl.Font = new System.Drawing.Font("Segoe UI", 11F);
            _lbl.Text =
                "✅ Scaffold generado (aún sin lógica real)." + Environment.NewLine +
                "Módulo: VbSir  -  C o n t r a t o   U s u a r i o" + Environment.NewLine +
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
