using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace LEGYAS.Utils
{
    public static class CueBanner
    {
        private const int EM_SETCUEBANNER = 0x1501;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        public static void Set(TextBox textBox, string cue)
        {
            if (textBox == null) return;

            try
            {
                if (!textBox.IsHandleCreated)
                {
                    textBox.HandleCreated += (s, e) => Apply(textBox, cue);
                    return;
                }

                Apply(textBox, cue);
            }
            catch { }
        }

        private static void Apply(TextBox tb, string cue)
        {
            // wParam=1 => se ve también con foco
            SendMessage(tb.Handle, EM_SETCUEBANNER, (IntPtr)1, cue ?? "");
        }
    }
}
