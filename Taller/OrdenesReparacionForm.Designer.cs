// Archivo: Taller/OrdenesReparacionForm.Designer.cs
// Reemplaza tu Taller/OrdenesReparacionForm.Designer.cs por ESTE.

using System.Windows.Forms;

namespace LEGYAS.Taller
{
    partial class OrdenesReparacionForm
    {
        private Label lblTitulo;
        private Label lblEmpresa;
        private TextBox txtBuscar;
        private Button btnBuscar;
        private Label lblEstado;
        private Label lblKey;
        private SplitContainer split;
        private DataGridView gridOrdenes;
        private DataGridView gridLineas;
        private Label lblLineas;

        private void InitializeComponent()
        {
            lblTitulo = new Label();
            lblEmpresa = new Label();
            txtBuscar = new TextBox();
            btnBuscar = new Button();
            lblEstado = new Label();
            lblKey = new Label();
            split = new SplitContainer();
            gridOrdenes = new DataGridView();
            gridLineas = new DataGridView();
            lblLineas = new Label();

            SuspendLayout();

            lblTitulo.AutoSize = true;
            lblTitulo.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold);
            lblTitulo.Location = new System.Drawing.Point(16, 12);
            lblTitulo.Text = "Taller - Órdenes de reparación (REAL)";

            lblEmpresa.AutoSize = true;
            lblEmpresa.Location = new System.Drawing.Point(18, 42);
            lblEmpresa.Text = "Empresa: -";

            txtBuscar.Location = new System.Drawing.Point(18, 68);
            txtBuscar.Width = 260;
            txtBuscar.KeyDown += txtBuscar_KeyDown;

            btnBuscar.Location = new System.Drawing.Point(288, 66);
            btnBuscar.Text = "Buscar";
            btnBuscar.Click += btnBuscar_Click;

            lblKey.AutoSize = true;
            lblKey.Location = new System.Drawing.Point(380, 70);
            lblKey.Text = "Clave detectada: -";

            lblEstado.AutoSize = true;
            lblEstado.Location = new System.Drawing.Point(18, 96);
            lblEstado.Text = "Estado: -";

            split.Location = new System.Drawing.Point(18, 124);
            split.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            split.Width = 1100;
            split.Height = 540;
            split.Orientation = Orientation.Vertical;
            split.SplitterDistance = 650;

            gridOrdenes.Dock = DockStyle.Fill;
            gridOrdenes.ReadOnly = true;
            gridOrdenes.AllowUserToAddRows = false;
            gridOrdenes.AllowUserToDeleteRows = false;
            gridOrdenes.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            gridOrdenes.SelectionChanged += gridOrdenes_SelectionChanged;

            split.Panel1.Controls.Add(gridOrdenes);

            // Panel2: líneas + label
            lblLineas.Dock = DockStyle.Top;
            lblLineas.Height = 22;
            lblLineas.Text = "Líneas: -";

            gridLineas.Dock = DockStyle.Fill;
            gridLineas.ReadOnly = true;
            gridLineas.AllowUserToAddRows = false;
            gridLineas.AllowUserToDeleteRows = false;
            gridLineas.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            split.Panel2.Controls.Add(gridLineas);
            split.Panel2.Controls.Add(lblLineas);

            Controls.Add(lblTitulo);
            Controls.Add(lblEmpresa);
            Controls.Add(txtBuscar);
            Controls.Add(btnBuscar);
            Controls.Add(lblKey);
            Controls.Add(lblEstado);
            Controls.Add(split);

            Text = "OrdenesReparacionForm";
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new System.Drawing.Size(1140, 700);

            Load += OrdenesReparacionForm_Load;

            ResumeLayout(false);
            PerformLayout();
        }
    }
}
