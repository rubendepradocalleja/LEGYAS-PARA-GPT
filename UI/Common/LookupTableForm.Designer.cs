namespace LEGYAS.UI.Common
{
    partial class LookupTableForm
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.TextBox txtBuscar;
        private System.Windows.Forms.Button btnBuscar;
        private System.Windows.Forms.DataGridView grid;
        private System.Windows.Forms.Button btnAceptar;
        private System.Windows.Forms.Button btnCancelar;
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
            this.grid = new System.Windows.Forms.DataGridView();
            this.btnAceptar = new System.Windows.Forms.Button();
            this.btnCancelar = new System.Windows.Forms.Button();
            this.lblEstado = new System.Windows.Forms.Label();
            ((System.ComponentModel.ISupportInitialize)(this.grid)).BeginInit();
            this.SuspendLayout();

            this.txtBuscar.Location = new System.Drawing.Point(12, 12);
            this.txtBuscar.Size = new System.Drawing.Size(300, 23);

            this.btnBuscar.Location = new System.Drawing.Point(318, 11);
            this.btnBuscar.Size = new System.Drawing.Size(85, 25);
            this.btnBuscar.Text = "Buscar";

            this.grid.Location = new System.Drawing.Point(12, 45);
            this.grid.Size = new System.Drawing.Size(860, 420);
            this.grid.ReadOnly = true;
            this.grid.AllowUserToAddRows = false;
            this.grid.AllowUserToDeleteRows = false;
            this.grid.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;

            this.btnAceptar.Location = new System.Drawing.Point(696, 475);
            this.btnAceptar.Size = new System.Drawing.Size(85, 28);
            this.btnAceptar.Text = "Aceptar";

            this.btnCancelar.Location = new System.Drawing.Point(787, 475);
            this.btnCancelar.Size = new System.Drawing.Size(85, 28);
            this.btnCancelar.Text = "Cancelar";

            this.lblEstado.AutoSize = true;
            this.lblEstado.Location = new System.Drawing.Point(12, 482);
            this.lblEstado.Text = "Registros: 0";

            this.ClientSize = new System.Drawing.Size(884, 511);
            this.Controls.Add(this.txtBuscar);
            this.Controls.Add(this.btnBuscar);
            this.Controls.Add(this.grid);
            this.Controls.Add(this.btnAceptar);
            this.Controls.Add(this.btnCancelar);
            this.Controls.Add(this.lblEstado);
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Seleccionar";

            ((System.ComponentModel.ISupportInitialize)(this.grid)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}
