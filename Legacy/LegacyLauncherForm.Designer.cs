namespace LEGYAS.Legacy
{
    partial class LegacyLauncherForm
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.TextBox txtBuscar;
        private System.Windows.Forms.ComboBox cmbModulo;
        private System.Windows.Forms.DataGridView grid;
        private System.Windows.Forms.Label lblInfo;
        private System.Windows.Forms.Label lblCount;
        private System.Windows.Forms.Button btnAbrir;
        private System.Windows.Forms.Button btnRefrescar;
        private System.Windows.Forms.Label lblBuscar;
        private System.Windows.Forms.Label lblModulo;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
                components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.txtBuscar = new System.Windows.Forms.TextBox();
            this.cmbModulo = new System.Windows.Forms.ComboBox();
            this.grid = new System.Windows.Forms.DataGridView();
            this.lblInfo = new System.Windows.Forms.Label();
            this.lblCount = new System.Windows.Forms.Label();
            this.btnAbrir = new System.Windows.Forms.Button();
            this.btnRefrescar = new System.Windows.Forms.Button();
            this.lblBuscar = new System.Windows.Forms.Label();
            this.lblModulo = new System.Windows.Forms.Label();

            ((System.ComponentModel.ISupportInitialize)(this.grid)).BeginInit();
            this.SuspendLayout();

            this.lblBuscar.AutoSize = true;
            this.lblBuscar.Left = 12;
            this.lblBuscar.Top = 14;
            this.lblBuscar.Text = "Buscar:";

            this.txtBuscar.Left = 70;
            this.txtBuscar.Top = 10;
            this.txtBuscar.Width = 420;
            this.txtBuscar.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
                        | System.Windows.Forms.AnchorStyles.Right)));
            this.txtBuscar.TextChanged += new System.EventHandler(this.txtBuscar_TextChanged);

            this.lblModulo.AutoSize = true;
            this.lblModulo.Left = 510;
            this.lblModulo.Top = 14;
            this.lblModulo.Anchor = (System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right);
            this.lblModulo.Text = "Módulo:";

            this.cmbModulo.Left = 570;
            this.cmbModulo.Top = 10;
            this.cmbModulo.Width = 220;
            this.cmbModulo.Anchor = (System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right);
            this.cmbModulo.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbModulo.SelectedIndexChanged += new System.EventHandler(this.cmbModulo_SelectedIndexChanged);

            this.btnRefrescar.Left = 800;
            this.btnRefrescar.Top = 9;
            this.btnRefrescar.Width = 90;
            this.btnRefrescar.Anchor = (System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right);
            this.btnRefrescar.Text = "Refrescar";
            this.btnRefrescar.Click += new System.EventHandler(this.btnRefrescar_Click);

            this.btnAbrir.Left = 900;
            this.btnAbrir.Top = 9;
            this.btnAbrir.Width = 90;
            this.btnAbrir.Anchor = (System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right);
            this.btnAbrir.Text = "Abrir";
            this.btnAbrir.Click += new System.EventHandler(this.btnAbrir_Click);

            this.grid.Left = 12;
            this.grid.Top = 45;
            this.grid.Width = 978;
            this.grid.Height = 520;
            this.grid.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
                        | System.Windows.Forms.AnchorStyles.Left)
                        | System.Windows.Forms.AnchorStyles.Right)));
            this.grid.ReadOnly = true;
            this.grid.AllowUserToAddRows = false;
            this.grid.AllowUserToDeleteRows = false;
            this.grid.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.grid.MultiSelect = false;
            this.grid.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.grid.CellDoubleClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.grid_CellDoubleClick);

            this.lblInfo.Left = 12;
            this.lblInfo.Top = 575;
            this.lblInfo.Width = 700;
            this.lblInfo.Anchor = (System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left);
            this.lblInfo.Text = "";

            this.lblCount.Left = 720;
            this.lblCount.Top = 575;
            this.lblCount.Width = 270;
            this.lblCount.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            this.lblCount.Anchor = (System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right);
            this.lblCount.Text = "";

            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1002, 608);
            this.Controls.Add(this.lblBuscar);
            this.Controls.Add(this.txtBuscar);
            this.Controls.Add(this.lblModulo);
            this.Controls.Add(this.cmbModulo);
            this.Controls.Add(this.btnRefrescar);
            this.Controls.Add(this.btnAbrir);
            this.Controls.Add(this.grid);
            this.Controls.Add(this.lblInfo);
            this.Controls.Add(this.lblCount);
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;

            ((System.ComponentModel.ISupportInitialize)(this.grid)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}
