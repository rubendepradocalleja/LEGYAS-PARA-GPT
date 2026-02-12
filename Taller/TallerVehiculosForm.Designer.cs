// Archivo: Taller/TallerVehiculosForm.Designer.cs
// FIX: Se elimina PlaceholderText (no disponible en WinForms .NET Framework / versiones antiguas).
using System.Windows.Forms;

namespace Legyas.Taller
{
    partial class TallerVehiculosForm
    {
        private Label lblTitulo;
        private Label lblEmpresa;
        private TextBox txtFiltro;
        private Button btnBuscar;
        private DataGridView dgv;

        private void InitializeComponent()
        {
            lblTitulo = new Label();
            lblEmpresa = new Label();
            txtFiltro = new TextBox();
            btnBuscar = new Button();
            dgv = new DataGridView();

            SuspendLayout();

            lblTitulo.AutoSize = true;
            lblTitulo.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold);
            lblTitulo.Location = new System.Drawing.Point(16, 12);
            lblTitulo.Text = "Taller - Vehículos";

            lblEmpresa.AutoSize = true;
            lblEmpresa.Location = new System.Drawing.Point(18, 42);
            lblEmpresa.Text = "Empresa: -";

            txtFiltro.Location = new System.Drawing.Point(18, 68);
            txtFiltro.Width = 320;
            // Si quieres un placeholder compatible:
            // - O bien pones un Label al lado: "Buscar (matrícula, bastidor, cliente...)"
            // - O bien implementamos un Watermark con eventos Enter/Leave (te lo hago en el siguiente paso)

            btnBuscar.Location = new System.Drawing.Point(350, 66);
            btnBuscar.Text = "Buscar";
            btnBuscar.Click += btnBuscar_Click;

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
            Controls.Add(txtFiltro);
            Controls.Add(btnBuscar);
            Controls.Add(dgv);

            Text = "TallerVehiculosForm";
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new System.Drawing.Size(960, 650);

            ResumeLayout(false);
            PerformLayout();
        }
    }
}
