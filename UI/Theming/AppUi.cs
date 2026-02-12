using System;
using System.Drawing;
using System.Windows.Forms;

namespace LEGYAS.UI.Theming
{
    /// <summary>
    /// Estilo común para toda la app (WinForms).
    /// Objetivo: que todos los formularios (especialmente en /Taller) se vean coherentes.
    /// Compatible C# 7.3.
    /// </summary>
    public static class AppUi
    {
        /// <summary>
        /// Aplica configuración visual común a un Form.
        /// No fija colores agresivos: se apoya en el tema del sistema.
        /// </summary>
        public static void Apply(Form f)
        {
            if (f == null) return;

            // DPI / escalado
            f.AutoScaleMode = AutoScaleMode.Font;

            // Fuente base coherente (sin forzar tamaños raros)
            // Si ya trae una fuente en Designer, respetamos salvo que sea muy pequeña.
            try
            {
                if (f.Font == null || f.Font.Size < 9f)
                    f.Font = SystemFonts.MessageBoxFont;
            }
            catch
            {
                // Ignorar
            }

            // StartPosition por defecto (si no se ha tocado)
            if (f.StartPosition == FormStartPosition.WindowsDefaultLocation)
                f.StartPosition = FormStartPosition.CenterParent;

            // Mejor UX
            f.KeyPreview = true;
            f.MinimumSize = new Size(Math.Max(f.MinimumSize.Width, 420), Math.Max(f.MinimumSize.Height, 300));
        }
    }
}
