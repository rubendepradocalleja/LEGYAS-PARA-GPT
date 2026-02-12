using System;
using System.Drawing;
using System.Windows.Forms;

namespace LEGYAS.Legacy
{
    // OJO: partial por si lo creaste como WinForms Form (con Designer). Si NO hay Designer, también compila.
    public partial class NotImplementedFeatureForm : Form
    {
        public NotImplementedFeatureForm(string vb6Form, string caption, string suggestedForm, int score)
        {
            // Si existe InitializeComponent (por Designer), no molesta llamarlo:
            // (si no existe, comenta esta línea)
            // InitializeComponent();

            Text = "Pendiente de implementar";
            StartPosition = FormStartPosition.CenterParent;
            Width = 900;
            Height = 400;

            var title = new Label
            {
                AutoSize = false,
                Dock = DockStyle.Top,
                Height = 60,
                Font = new Font(FontFamily.GenericSansSerif, 14, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(16, 16, 16, 0),
                Text = "Función del VBSIR pendiente en LEGYAS"
            };

            var box = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Font = new Font(FontFamily.GenericMonospace, 10),
                Text =
                    "VB6 Form:       " + vb6Form + Environment.NewLine +
                    "Caption:        " + caption + Environment.NewLine + Environment.NewLine +
                    "Sugerencia LEGYAS: " + suggestedForm + Environment.NewLine +
                    "Score:            " + score + Environment.NewLine + Environment.NewLine +
                    "Acción:" + Environment.NewLine +
                    "- Crear el formulario/caso de uso en LEGYAS." + Environment.NewLine +
                    "- Conectar BBDD y operaciones." + Environment.NewLine +
                    "- Validar flujos (alta/modificación/búsqueda/listados/impresiones)."
            };

            var close = new Button
            {
                Text = "Cerrar",
                Dock = DockStyle.Bottom,
                Height = 44
            };
            close.Click += (s, e) => Close();

            Controls.Add(box);
            Controls.Add(close);
            Controls.Add(title);
        }
    }
}
