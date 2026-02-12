using System;
using System.Drawing;
using System.Windows.Forms;
using LEGYAS.Core;

namespace LEGYAS.UI.Vbsir
{
    // IMPORTANTE: partial porque existe DiagramaOrganicoForm.Designer.cs
    public partial class DiagramaOrganicoForm : Form
    {
        private PictureBox _pic;
        private Label _lbl;

        public DiagramaOrganicoForm()
        {
            Text = "Diagrama Orgánico";
            Width = 1200;
            Height = 800;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Load += (s, e) => LoadImage();
        }

        private void BuildUi()
        {
            _pic = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.White
            };

            _lbl = new Label
            {
                Dock = DockStyle.Top,
                Height = 36,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(8, 0, 8, 0),
                Text = "Imagen no encontrada. Copia el fichero a /Images/Diagrama Organico.png"
            };

            Controls.Add(_pic);
            Controls.Add(_lbl);
        }

        private void LoadImage()
        {
            AppPaths.EnsureImagesDir();

            var img =
                ImageLoader.TryLoad("Diagrama Organico.png") ??
                ImageLoader.TryLoad("DiagramaOrganico.png") ??
                ImageLoader.TryLoad("Diagrama Organico.jpg") ??
                ImageLoader.TryLoad("DiagramaOrganico.jpg");

            if (img != null)
            {
                _pic.Image = img;
                _lbl.Text = "DIAGRAMA ORGÁNICO";
            }
        }
    }
}
