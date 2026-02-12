using System.Windows.Forms;

namespace Legyas.Recambios
{
    partial class RecambiosBajaGlobalArticulosForm
    {
        private Label lblTitulo;
        private Label lblEmpresa;
        private Button btnAccion;
        private DataGridView dgv;

        private void InitializeComponent()
        {
            lblTitulo = new Label();
            lblEmpresa = new Label();
            btnAccion = new Button();
            dgv = new DataGridView();

            SuspendLayout();

            lblTitulo.AutoSize = true;
            lblTitulo.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold);
            lblTitulo.Location = new System.Drawing.Point(16, 12);
            lblTitulo.Text = "Recambios - Baja global de artículos";

            lblEmpresa.AutoSize = true;
            lblEmpresa.Location = new System.Drawing.Point(18, 42);
            lblEmpresa.Text = "Empresa: -";

            btnAccion.Location = new System.Drawing.Point(18, 68);
            btnAccion.Text = "Acción";
            btnAccion.Click += btnAccion_Click;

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
            Controls.Add(btnAccion);
            Controls.Add(dgv);

            Text = "RecambiosBajaGlobalArticulosForm";
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new System.Drawing.Size(960, 650);

            ResumeLayout(false);
            PerformLayout();
        }
    }
}