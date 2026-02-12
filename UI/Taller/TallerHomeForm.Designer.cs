namespace LEGYAS.UI.Taller
{
    partial class TallerHomeForm
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Label lblTitulo;
        private System.Windows.Forms.GroupBox grpTaller;
        private System.Windows.Forms.Button btnOrdenes;
        private System.Windows.Forms.Button btnClientes;
        private System.Windows.Forms.Button btnVehiculos;
        private System.Windows.Forms.Button btnArticulos;
        private System.Windows.Forms.Button btnProveedores;
        private System.Windows.Forms.Button btnExplorador;
        private System.Windows.Forms.Button btnCerrar;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.lblTitulo = new System.Windows.Forms.Label();
            this.grpTaller = new System.Windows.Forms.GroupBox();
            this.btnOrdenes = new System.Windows.Forms.Button();
            this.btnClientes = new System.Windows.Forms.Button();
            this.btnVehiculos = new System.Windows.Forms.Button();
            this.btnArticulos = new System.Windows.Forms.Button();
            this.btnProveedores = new System.Windows.Forms.Button();
            this.btnExplorador = new System.Windows.Forms.Button();
            this.btnCerrar = new System.Windows.Forms.Button();
            this.grpTaller.SuspendLayout();
            this.SuspendLayout();

            // lblTitulo
            this.lblTitulo.AutoSize = true;
            this.lblTitulo.Location = new System.Drawing.Point(12, 12);
            this.lblTitulo.Size = new System.Drawing.Size(264, 15);
            this.lblTitulo.Text = "Taller - Suite (Órdenes + Catálogos + Soporte)";

            // grpTaller
            this.grpTaller.Location = new System.Drawing.Point(12, 40);
            this.grpTaller.Size = new System.Drawing.Size(460, 270);
            this.grpTaller.Text = "Módulos";

            // btnOrdenes
            this.btnOrdenes.Location = new System.Drawing.Point(18, 30);
            this.btnOrdenes.Size = new System.Drawing.Size(200, 34);
            this.btnOrdenes.Text = "Órdenes de reparación";

            // btnClientes
            this.btnClientes.Location = new System.Drawing.Point(18, 70);
            this.btnClientes.Size = new System.Drawing.Size(200, 34);
            this.btnClientes.Text = "Clientes";

            // btnVehiculos
            this.btnVehiculos.Location = new System.Drawing.Point(18, 110);
            this.btnVehiculos.Size = new System.Drawing.Size(200, 34);
            this.btnVehiculos.Text = "Vehículos";

            // btnArticulos
            this.btnArticulos.Location = new System.Drawing.Point(18, 150);
            this.btnArticulos.Size = new System.Drawing.Size(200, 34);
            this.btnArticulos.Text = "Artículos / Recambios";

            // btnProveedores
            this.btnProveedores.Location = new System.Drawing.Point(18, 190);
            this.btnProveedores.Size = new System.Drawing.Size(200, 34);
            this.btnProveedores.Text = "Proveedores";

            // btnExplorador
            this.btnExplorador.Location = new System.Drawing.Point(18, 230);
            this.btnExplorador.Size = new System.Drawing.Size(200, 34);
            this.btnExplorador.Text = "Explorador BD (Soporte)";

            // btnCerrar
            this.btnCerrar.Location = new System.Drawing.Point(372, 320);
            this.btnCerrar.Size = new System.Drawing.Size(100, 30);
            this.btnCerrar.Text = "Cerrar";

            this.grpTaller.Controls.Add(this.btnOrdenes);
            this.grpTaller.Controls.Add(this.btnClientes);
            this.grpTaller.Controls.Add(this.btnVehiculos);
            this.grpTaller.Controls.Add(this.btnArticulos);
            this.grpTaller.Controls.Add(this.btnProveedores);
            this.grpTaller.Controls.Add(this.btnExplorador);

            // Form
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(484, 361);
            this.Controls.Add(this.lblTitulo);
            this.Controls.Add(this.grpTaller);
            this.Controls.Add(this.btnCerrar);
            this.Name = "TallerHomeForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Taller";
            this.grpTaller.ResumeLayout(false);
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}
