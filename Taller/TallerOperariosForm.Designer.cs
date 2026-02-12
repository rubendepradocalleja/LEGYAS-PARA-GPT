// Archivo: Taller/TallerOperariosForm.Designer.cs
using System.Windows.Forms;

namespace Legyas.Taller
{
    partial class TallerOperariosForm
    {
        private Label lblTitulo;
        private Label lblEmpresa;
        private Button btnNuevo;
        private DataGridView dgv;

        private void InitializeComponent()
        {
            lblTitulo = new Label();
            lblEmpresa = new Label();
            btnNuevo = new Button();
            dgv = new DataGridView();

            SuspendLayout();

            lblTitulo.AutoSize = true;
            lblTitulo.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold);
            lblTitulo.Location = new System.Drawing.Point(16, 12);
            lblTitulo.Text = "Taller - Operarios";

            lblEmpresa.AutoSize = true;
            lblEmpresa.Location = new System.Drawing.Point(18, 42);
            lblEmpresa.Text = "Empresa: -";

            btnNuevo.Location = new System.Drawing.Point(18, 68);
            btnNuevo.Text = "Nuevo operario";
            btnNuevo.Click += btnNuevo_Click;

            dgv.Location = new System.Drawing.Point(18, 104);
            dgv.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            dgv.Width = 900;
            dgv.Height = 520;
            dgv.AllowUserToAddRows = false;
            dgv.AllowUserToDeleteRows = false;
            dgv.ReadOnly = true;
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            Controls.Add(lblTitulo);
            Controls.Add(lblEmpresa);
            Controls.Add(btnNuevo);
            Controls.Add(dgv);

            Text = "TallerOperariosForm";
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new System.Drawing.Size(960, 650);

            ResumeLayout(false);
            PerformLayout();
        }
    }
}
