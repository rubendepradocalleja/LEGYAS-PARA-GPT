// Tools/CierreFinalForm.cs
using System;
using System.Windows.Forms;

namespace LEGYAS.Tools
{
    public partial class CierreFinalForm : Form
    {
        private TextBox _txt;
        private Button _btnRun;

        public CierreFinalForm()
        {
            Text = "CIERRE 100% (Diagnóstico + Reparación)";
            Width = 980;
            Height = 560;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
        }

        private void BuildUi()
        {
            var top = new Panel { Dock = DockStyle.Top, Height = 52 };
            Controls.Add(top);

            _btnRun = new Button { Left = 12, Top = 12, Width = 240, Height = 28, Text = "EJECUTAR CIERRE 100%" };
            _btnRun.Click += (s, e) => Run();

            var lbl = new Label
            {
                Left = 270,
                Top = 16,
                AutoSize = true,
                Text = "Atajos: Ctrl+Shift+F12 (este), Ctrl+Shift+F11 (Fiscal Worker)"
            };

            top.Controls.Add(_btnRun);
            top.Controls.Add(lbl);

            _txt = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Both
            };
            Controls.Add(_txt);
        }

        private void Run()
        {
            _btnRun.Enabled = false;
            Append("Ejecutando...");

            try
            {
                CierreFinalService.RunAll(Append);
                Append("OK.");
            }
            catch (Exception ex)
            {
                Append("ERROR: " + ex.Message);
            }
            finally
            {
                _btnRun.Enabled = true;
            }
        }

        private void Append(string s)
        {
            if (IsDisposed) return;

            if (InvokeRequired)
            {
                BeginInvoke(new Action<string>(Append), s);
                return;
            }

            _txt.AppendText(DateTime.Now.ToString("HH:mm:ss") + " " + s + Environment.NewLine);
        }
    }
}
