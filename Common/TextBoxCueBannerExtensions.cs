using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace LEGYAS.Common
{
    /// <summary>
    /// Placeholder compatible con WinForms .NET Framework (Cue Banner).
    /// Sustituye a TextBox.PlaceholderText (no existe en net48).
    /// </summary>
    public static class TextBoxCueBannerExtensions
    {
        private const int EM_SETCUEBANNER = 0x1501;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        public static void SetCueBanner(this TextBox tb, string text)
        {
            if (tb == null) return;

            try
            {
                if (tb.IsHandleCreated)
                {
                    SendMessage(tb.Handle, EM_SETCUEBANNER, new IntPtr(1), text ?? "");
                    return;
                }

                tb.HandleCreated += (s, e) =>
                {
                    try { SendMessage(tb.Handle, EM_SETCUEBANNER, new IntPtr(1), text ?? ""); } catch { }
                };
            }
            catch { }
        }
    }
}
