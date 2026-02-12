using System;
using System.Drawing;
using System.Windows.Forms;

namespace LEGYAS.Legacy
{
    internal static class LegacyPrompt
    {
        public static int AskInt(IWin32Window owner, string title, string label, int def, int min, int max)
        {
            using (var f = new Form())
            {
                f.Text = title;
                f.StartPosition = FormStartPosition.CenterParent;
                f.FormBorderStyle = FormBorderStyle.FixedDialog;
                f.MaximizeBox = false;
                f.MinimizeBox = false;
                f.Width = 420;
                f.Height = 170;

                var lbl = new Label { Left = 12, Top = 14, Width = 380, Height = 28, Text = label };
                var num = new NumericUpDown { Left = 12, Top = 50, Width = 120, Minimum = min, Maximum = max, Value = def };
                var ok = new Button { Text = "Aceptar", Left = 210, Top = 88, Width = 90, DialogResult = DialogResult.OK };
                var cancel = new Button { Text = "Cancelar", Left = 304, Top = 88, Width = 90, DialogResult = DialogResult.Cancel };

                f.Controls.Add(lbl);
                f.Controls.Add(num);
                f.Controls.Add(ok);
                f.Controls.Add(cancel);

                f.AcceptButton = ok;
                f.CancelButton = cancel;

                var dr = owner == null ? f.ShowDialog() : f.ShowDialog(owner);
                if (dr != DialogResult.OK) return def;

                return (int)num.Value;
            }
        }
    }
}
