// AUTO-GENERADO por LegacyScaffolder (LEGYAS)
// Fecha: 2026-01-12 17:50:57
//
// Siguiente paso:
// - Implementar lógica en FacturaBorradorFormService
// - Implementar acceso a datos en FacturaBorradorFormRepository
// - Aplicar SQL de EnsureSchema si procede

using System;
using System.Windows.Forms;

namespace LEGYAS.Generated.Buscar_Documento___Factura
{
    public sealed class FacturaBorradorForm : Form
    {
        private readonly Label _lbl;
        private readonly Button _btnOk;

        public FacturaBorradorForm()
        {
            Text = "Buscar Documento - Factura";
            StartPosition = FormStartPosition.CenterParent;
            Width = 900;
            Height = 600;

            _lbl = new Label();
            _lbl.Dock = DockStyle.Fill;
            _lbl.Padding = new Padding(16);
            _lbl.Font = new System.Drawing.Font("Segoe UI", 11F);
            _lbl.Text =
                "✅ Scaffold generado (aún sin lógica real)." + Environment.NewLine +
                "Módulo: Buscar Documento - Factura" + Environment.NewLine +
                "Estado legacy: Pendiente" + Environment.NewLine +
                "Clase: FacturaBorradorForm" + Environment.NewLine +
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
