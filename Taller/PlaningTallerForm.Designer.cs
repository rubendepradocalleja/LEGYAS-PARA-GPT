// Archivo: Taller/PlaningTallerForm.Designer.cs
using System.Windows.Forms;

namespace Legyas.Taller
{
    partial class PlaningTallerForm
    {
        private Label lblTitulo;
        private Label lblEmpresa;
        private ListBox lst;

        private void InitializeComponent()
        {
            lblTitulo = new Label();
            lblEmpresa = new Label();
            lst = new ListBox();

            SuspendLayout();

            lblTitulo.AutoSize = true;
            lblTitulo.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold);
            lblTitulo.Location = new System.Drawing.Point(16, 12);
            lblTitulo.Text = "Taller - Planing";

            lblEmpresa.AutoSize = true;
            lblEmpresa.Location = new System.Drawing.Point(18, 42);
            lblEmpresa.Text = "Empresa: -";

            lst.Location = new System.Drawing.Point(18, 72);
            lst.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            lst.Width = 900;
            lst.Height = 550;

            Controls.Add(lblTitulo);
            Controls.Add(lblEmpresa);
            Controls.Add(lst);

            Text = "PlaningTallerForm";
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new System.Drawing.Size(960, 650);

            ResumeLayout(false);
            PerformLayout();
        }
    }
}
