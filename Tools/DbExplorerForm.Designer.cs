// Archivo: Tools/DbExplorerForm.Designer.cs
// FIX: namespace 'LEGYAS.Tools'
using System.Windows.Forms;

namespace LEGYAS.Tools
{
    partial class DbExplorerForm
    {
        private Label lblTitulo;
        private Label lblEmpresa;
        private TextBox txtRuta;
        private Button btnSeleccionar;
        private Label lblEstado;
        private TextBox txtBuscarTabla;
        private Button btnBuscarTabla;
        private ListBox lstTablas;
        private ListBox lstColumnas;
        private DataGridView gridPreview;
        private SplitContainer split;
        private SplitContainer splitRight;

        private void InitializeComponent()
        {
            lblTitulo = new Label();
            lblEmpresa = new Label();
            txtRuta = new TextBox();
            btnSeleccionar = new Button();
            lblEstado = new Label();
            txtBuscarTabla = new TextBox();
            btnBuscarTabla = new Button();
            lstTablas = new ListBox();
            lstColumnas = new ListBox();
            gridPreview = new DataGridView();
            split = new SplitContainer();
            splitRight = new SplitContainer();

            SuspendLayout();

            lblTitulo.AutoSize = true;
            lblTitulo.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold);
            lblTitulo.Location = new System.Drawing.Point(16, 12);
            lblTitulo.Text = "Tools - Explorador BD (MDB/ACCDB)";

            lblEmpresa.AutoSize = true;
            lblEmpresa.Location = new System.Drawing.Point(18, 42);
            lblEmpresa.Text = "Empresa: -";

            txtRuta.Location = new System.Drawing.Point(18, 68);
            txtRuta.Width = 650;
            txtRuta.ReadOnly = true;

            btnSeleccionar.Location = new System.Drawing.Point(680, 66);
            btnSeleccionar.Width = 120;
            btnSeleccionar.Text = "Seleccionar...";
            btnSeleccionar.Click += btnSeleccionar_Click;

            lblEstado.AutoSize = true;
            lblEstado.Location = new System.Drawing.Point(18, 96);
            lblEstado.Text = "Estado: -";

            txtBuscarTabla.Location = new System.Drawing.Point(18, 118);
            txtBuscarTabla.Width = 260;

            btnBuscarTabla.Location = new System.Drawing.Point(290, 116);
            btnBuscarTabla.Text = "Buscar tabla";
            btnBuscarTabla.Click += btnBuscarTabla_Click;

            split.Location = new System.Drawing.Point(18, 150);
            split.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            split.Width = 1100;
            split.Height = 520;
            split.Orientation = Orientation.Vertical;
            split.SplitterDistance = 320;

            lstTablas.Dock = DockStyle.Fill;
            lstTablas.SelectedIndexChanged += lstTablas_SelectedIndexChanged;
            split.Panel1.Controls.Add(lstTablas);

            splitRight.Dock = DockStyle.Fill;
            splitRight.Orientation = Orientation.Horizontal;
            splitRight.SplitterDistance = 180;

            lstColumnas.Dock = DockStyle.Fill;
            splitRight.Panel1.Controls.Add(lstColumnas);

            gridPreview.Dock = DockStyle.Fill;
            gridPreview.ReadOnly = true;
            gridPreview.AllowUserToAddRows = false;
            gridPreview.AllowUserToDeleteRows = false;
            gridPreview.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            splitRight.Panel2.Controls.Add(gridPreview);

            split.Panel2.Controls.Add(splitRight);

            Controls.Add(lblTitulo);
            Controls.Add(lblEmpresa);
            Controls.Add(txtRuta);
            Controls.Add(btnSeleccionar);
            Controls.Add(lblEstado);
            Controls.Add(txtBuscarTabla);
            Controls.Add(btnBuscarTabla);
            Controls.Add(split);

            Text = "DbExplorerForm";
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new System.Drawing.Size(1140, 700);

            ResumeLayout(false);
            PerformLayout();
        }
    }
}
