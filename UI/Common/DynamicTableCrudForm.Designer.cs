namespace LEGYAS.UI.Common
{
    partial class DynamicTableCrudForm
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.TextBox txtBuscar;
        private System.Windows.Forms.Button btnBuscar;
        private System.Windows.Forms.Button btnNuevo;
        private System.Windows.Forms.Button btnEditar;
        private System.Windows.Forms.Button btnEliminar;
        private System.Windows.Forms.Button btnCerrar;
        private System.Windows.Forms.DataGridView grid;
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
            this.btnNuevo = new System.Windows.Forms.Button();
            this.btnEditar = new System.Windows.Forms.Button();
            this.btnEliminar = new System.Windows.Forms.Button();
            this.btnCerrar = new System.Windows.Forms.Button();
            this.grid = new System.Windows.Forms.DataGridView();
            this.lblEstado = new System.Windows.Forms.Label();
            ((System.ComponentModel.ISupportInitialize)(this.grid)).BeginInit();
            this.SuspendLayout();

            this.txtBuscar.Location = new System.Drawing.Point(12, 12);
            this.txtBuscar.Size = new System.Drawing.Size(260, 23);

            this.btnBuscar.Location = new System.Drawing.Point(278, 11);
            this.btnBuscar.Size = new System.Drawing.Size(80, 25);
            this.btnBuscar.Text = "Buscar";

            this.btnNuevo.Location = new System.Drawing.Point(370, 11);
            this.btnNuevo.Size = new System.Drawing.Size(80, 25);
            this.btnNuevo.Text = "Nuevo";

            this.btnEditar.Location = new System.Drawing.Point(456, 11);
            this.btnEditar.Size = new System.Drawing.Size(80, 25);
            this.btnEditar.Text = "Editar";

            this.btnEliminar.Location = new System.Drawing.Point(542, 11);
            this.btnEliminar.Size = new System.Drawing.Size(80, 25);
            this.btnEliminar.Text = "Eliminar";

            this.btnCerrar.Location = new System.Drawing.Point(792, 11);
            this.btnCerrar.Size = new System.Drawing.Size(80, 25);
            this.btnCerrar.Text = "Cerrar";

            this.grid.Location = new System.Drawing.Point(12, 45);
            this.grid.Size = new System.Drawing.Size(860, 420);
            this.grid.ReadOnly = true;
            this.grid.AllowUserToAddRows = false;
            this.grid.AllowUserToDeleteRows = false;
            this.grid.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;

            this.lblEstado.AutoSize = true;
            this.lblEstado.Location = new System.Drawing.Point(12, 475);
            this.lblEstado.Text = "Registros: 0";

            this.ClientSize = new System.Drawing.Size(884, 505);
            this.Controls.Add(this.txtBuscar);
            this.Controls.Add(this.btnBuscar);
            this.Controls.Add(this.btnNuevo);
            this.Controls.Add(this.btnEditar);
            this.Controls.Add(this.btnEliminar);
            this.Controls.Add(this.btnCerrar);
            this.Controls.Add(this.grid);
            this.Controls.Add(this.lblEstado);
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Módulo";

            ((System.ComponentModel.ISupportInitialize)(this.grid)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}
