using System;
using System.Windows.Forms;
using LEGYAS.Security;
using LEGYAS.Updates;

namespace LEGYAS
{
    public partial class MainForm
    {
        private Button _btnActualizaciones;

        /// <summary>
        /// Añade botón "Actualizaciones" a la barra lateral (pnlNav).
        /// Llamar desde InitRuntime() después de InstallVbsirHubs().
        /// </summary>
        private void InstallActualizacionesNav()
        {
            if (pnlNav == null) return;

            _btnActualizaciones = new Button
            {
                Height = 40,
                Dock = DockStyle.Top,
                Text = "⬇  Actualizaciones",
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft,
                FlatStyle = FlatStyle.Standard,
                Tag = "MOD.ACTUALIZACIONES"
            };

            // Lo ponemos debajo del bloque de módulos (después de los hubs)
            pnlNav.Controls.Add(_btnActualizaciones);
            pnlNav.Controls.SetChildIndex(_btnActualizaciones, 5);

            _btnActualizaciones.Click += (s, e) =>
            {
                var f = new ActualizacionesForm();
                f.TopLevel = false;
                f.FormBorderStyle = FormBorderStyle.None;
                f.Dock = DockStyle.Fill;
                ShowInHost(f);
                UiPermissionApplier.Apply(f);
            };

            UiPermissionApplier.Apply(_btnActualizaciones);
        }
    }
}
