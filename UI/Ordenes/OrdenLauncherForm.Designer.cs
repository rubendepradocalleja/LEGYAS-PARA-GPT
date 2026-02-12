namespace LEGYAS.UI.Ordenes
{
    partial class OrdenLauncherForm
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.TextBox txtBuscar;
        private System.Windows.Forms.Button btnBuscar;
        private System.Windows.Forms.DataGridView grid;
        private System.Windows.Forms.Button btnNueva;
        private System.Windows.Forms.Button btnAbrir;
        private System.Windows.Forms.Button btnFacturar;
        private System.Windows.Forms.Label lblEstado;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.txtBuscar = new System.Windows.Forms.TextBox();
            this.btnBuscar = new System.Windows.Forms.Button();
            this.btnNueva = new System.Windows.Forms.Button();
            this.btnAbrir = new System.Windows.Forms.Button();
            this.btnFacturar = new System.Windows.Forms.Button();
            this.grid = new System.Windows.Forms.DataGridView();
            this.lblEstado = new System.Windows.Forms.Label();
            ((System.ComponentModel.ISupportInitialize)(this.grid)).BeginInit();
            this.SuspendLayout();

            this.txtBuscar.Location = new System.Drawing.Point(12, 12);
            this.txtBuscar.Size = new System.Drawing.Size(260, 23);

            this.btnBuscar.Location = new System.Drawing.Point(278, 11);
            this.btnBuscar.Size = new System.Drawing.Size(85, 25);
            this.btnBuscar.Text = "Buscar";

            this.btnNueva.Location = new System.Drawing.Point(380, 11);
            this.btnNueva.Size = new System.Drawing.Size(90, 25);
            this.btnNueva.Text = "Nueva";

            this.btnAbrir.Location = new System.Drawing.Point(476, 11);
            this.btnAbrir.Size = new System.Drawing.Size(90, 25);
            this.btnAbrir.Text = "Abrir";

            this.btnFacturar.Location = new System.Drawing.Point(572, 11);
            this.btnFacturar.Size = new System.Drawing.Size(90, 25);
            this.btnFacturar.Text = "Facturar";

            this.grid.Location = new System.Drawing.Point(12, 45);
            this.grid.Size = new System.Drawing.Size(860, 420);
            this.grid.ReadOnly = true;
            this.grid.AllowUserToAddRows = false;
            this.grid.AllowUserToDeleteRows = false;
            this.grid.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;

            this.lblEstado.AutoSize = true;
            this.lblEstado.Location = new System.Drawing.Point(12, 475);
            this.lblEstado.Text = "Registros: 0";

            this.ClientSize = new System.Drawing.Size(884, 501);
            this.Controls.Add(this.txtBuscar);
            this.Controls.Add(this.btnBuscar);
            this.Controls.Add(this.btnNueva);
            this.Controls.Add(this.btnAbrir);
            this.Controls.Add(this.btnFacturar);
            this.Controls.Add(this.grid);
            this.Controls.Add(this.lblEstado);
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Órdenes";

            ((System.ComponentModel.ISupportInitialize)(this.grid)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}
