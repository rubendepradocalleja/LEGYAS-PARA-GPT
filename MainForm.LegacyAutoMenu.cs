using System;
using System.Windows.Forms;
using LEGYAS.Legacy;

namespace LEGYAS
{
    public partial class MainForm
    {
        private bool _legacyAutoMenuInstalled;

        /// <summary>
        /// Inserta un menú "VBSIR" completo generado desde pendientes_legacy.csv.
        /// Llamar 1 vez en el constructor (después de InitializeComponent) o en Shown.
        /// </summary>
        private void InstallLegacyAutoMenu()
        {
            if (_legacyAutoMenuInstalled) return;
            _legacyAutoMenuInstalled = true;

            try
            {
                LegacyMenuAutoBuilder.InstallInto(
                    menuStrip1,
                    f => ShowInHost(f),
                    this,
                    "VBSIR",
                    -1
                );
            }
            catch (Exception ex)
            {
                MessageBox.Show("InstallLegacyAutoMenu: " + ex.Message,
                    "LEGYAS", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
