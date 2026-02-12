// BloqueoUIService.cs
using System;
using System.Windows.Forms;

namespace LEGYAS.Services
{
    public static class BloqueoUIService
    {
        public static void SetEnabled(Control control, bool enabled)
        {
            if (control == null) return;
            control.Enabled = enabled;
        }

        public static void SetReadOnly(DataGridView grid, bool readOnly)
        {
            if (grid == null) return;
            grid.ReadOnly = readOnly;
            grid.AllowUserToAddRows = !readOnly;
            grid.AllowUserToDeleteRows = !readOnly;
        }

        public static void SetText(Control control, string text)
        {
            if (control == null) return;
            control.Text = text ?? "";
        }

        public static void ShowBloqueo(Form owner, string mensaje)
        {
            if (owner == null) owner = Form.ActiveForm;
            MessageBox.Show(owner, mensaje, "Bloqueo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
