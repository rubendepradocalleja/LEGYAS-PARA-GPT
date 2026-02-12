using System;
using System.Windows.Forms;

namespace LEGYAS.Legacy
{
    /// <summary>
    /// Placeholder rápido: muestra información de un form VB6 pendiente.
    ///
    /// IMPORTANTE:
    /// Este Form está marcado como 'partial' para no chocar si existe
    /// un archivo LegacyPlaceholderForm.Designer.cs (generado por VS).
    /// </summary>
    public partial class LegacyPlaceholderForm : Form
    {
        private TextBox _txt;

        // Constructor "compat": si tu otro partial (Designer) tiene InitializeComponent(),
        // puedes descomentar la llamada o dejarla dentro del try.
        public LegacyPlaceholderForm(string vb6Form, string caption, string module, string suggestedForm, string score, string status)
        {
            try
            {
                // Si existe por Designer, esto montará controles.
                InitializeComponent();
            }
            catch
            {
                // Si no existe, no pasa nada.
            }

            Text = "Pendiente: " + (caption ?? vb6Form ?? "");
            Width = 760;
            Height = 460;
            StartPosition = FormStartPosition.CenterParent;

            // Si el Designer ya creó un TextBox llamado txtInfo, úsalo.
            // Si no, creamos el nuestro.
            var designerTxt = FindTextBox("txtInfo");
            _txt = designerTxt ?? new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Both,
                Dock = DockStyle.Fill,
                Font = new System.Drawing.Font("Consolas", 10F)
            };

            if (designerTxt == null)
                Controls.Add(_txt);

            _txt.Text =
                "VB6_Form:      " + (vb6Form ?? "") + Environment.NewLine +
                "Caption:       " + (caption ?? "") + Environment.NewLine +
                "Module:        " + (module ?? "") + Environment.NewLine +
                "SuggestedForm: " + (suggestedForm ?? "") + Environment.NewLine +
                "Score:         " + (score ?? "") + Environment.NewLine +
                "Status:        " + (status ?? "") + Environment.NewLine +
                Environment.NewLine +
                "Siguiente paso:" + Environment.NewLine +
                " - Elegimos el módulo y generamos el esqueleto completo (Form + Service + Repo + DB)." + Environment.NewLine +
                " - Marcamos como Implementado y regeneramos el CSV.";
        }

        private TextBox FindTextBox(string name)
        {
            try
            {
                var found = Controls.Find(name, true);
                if (found != null && found.Length > 0)
                    return found[0] as TextBox;
            }
            catch { }
            return null;
        }
    }
}
