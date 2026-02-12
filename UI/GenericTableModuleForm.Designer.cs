// Archivo: UI/GenericTableModuleForm.Designer.cs

using System.Windows.Forms;

namespace LEGYAS.UI
{
    partial class GenericTableModuleForm
    {
        private Label lblTitulo;
        private Label lblEmpresa;
        private Label lblMeta;
        private TextBox txtBuscar;
        private Button btnBuscar;
        private Button btnNuevo;
        private Button btnEditar;
        private Button btnBorrar;
        private Label lblEstado;
        private DataGridView grid;

        private void InitializeComponent()
        {
            lblTitulo = new Label();
            lblEmpresa = new Label();
            lblMeta = new Label();
            txtBuscar = new TextBox();
            btnBuscar = new Button();
            btnNuevo = new Button();
            btnEditar = new Button();
            btnBorrar = new Button();
            lblEstado = new Label();
            grid = new DataGridView();

            SuspendLayout();

            lblTitulo.AutoSize = true;
            lblTitulo.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold);
            lblTitulo.Location = new System.Drawing.Point(16, 12);
            lblTitulo.Text = "Tabla";

            lblEmpresa.AutoSize = true;
            lblEmpresa.Location = new System.Drawing.Point(18, 42);
            lblEmpresa.Text = "Empresa: -";

            lblMeta.AutoSize = true;
            lblMeta.Location = new System.Drawing.Point(18, 62);
            lblMeta.Text = "Tabla/Vista: -";

            txtBuscar.Location = new System.Drawing.Point(18, 86);
            txtBuscar.Width = 260;

            btnBuscar.Location = new System.Drawing.Point(288, 84);
            btnBuscar.Text = "Buscar";

            btnNuevo.Location = new System.Drawing.Point(380, 84);
            btnNuevo.Text = "Nuevo";

            btnEditar.Location = new System.Drawing.Point(470, 84);
            btnEditar.Text = "Editar";

            btnBorrar.Location = new System.Drawing.Point(560, 84);
            btnBorrar.Text = "Borrar";

            lblEstado.AutoSize = true;
            lblEstado.Location = new System.Drawing.Point(18, 116);
            lblEstado.Text = "Estado: -";

            grid.Location = new System.Drawing.Point(18, 142);
            grid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            grid.Width = 1100;
            grid.Height = 520;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            Controls.Add(lblTitulo);
            Controls.Add(lblEmpresa);
            Controls.Add(lblMeta);
            Controls.Add(txtBuscar);
            Controls.Add(btnBuscar);
            Controls.Add(btnNuevo);
            Controls.Add(btnEditar);
            Controls.Add(btnBorrar);
            Controls.Add(lblEstado);
            Controls.Add(grid);

            Text = "GenericTableModuleForm";
            this.AutoScaleMode = AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1140, 700);

            Load += GenericTableModuleForm_Load;

            ResumeLayout(false);
            PerformLayout();
        }
    }
}
