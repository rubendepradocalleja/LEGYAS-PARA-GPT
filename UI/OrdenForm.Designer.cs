namespace LEGYAS.UI
{
    partial class OrdenForm
    {
        private System.ComponentModel.IContainer components = null;

        private System.Windows.Forms.Label lblIdOrden;
        private System.Windows.Forms.TextBox txtIdOrden;
        private System.Windows.Forms.Label lblFecha;
        private System.Windows.Forms.DateTimePicker dtpFecha;

        private System.Windows.Forms.Label lblCliente;
        private System.Windows.Forms.TextBox txtIdCliente;
        private System.Windows.Forms.Button btnSelCliente;

        private System.Windows.Forms.Label lblVehiculo;
        private System.Windows.Forms.TextBox txtIdVehiculo;
        private System.Windows.Forms.Button btnSelVehiculo;

        private System.Windows.Forms.Label lblEstado;
        private System.Windows.Forms.ComboBox cmbEstado;

        private System.Windows.Forms.DataGridView gridLineas;

        private System.Windows.Forms.TextBox txtObservaciones;
        private System.Windows.Forms.Label lblObs;

        private System.Windows.Forms.Button btnAddTexto;
        private System.Windows.Forms.Button btnAddMO;
        private System.Windows.Forms.Button btnAddPieza;
        private System.Windows.Forms.Button btnEliminarLinea;

        private System.Windows.Forms.Label lblTotalMOt;
        private System.Windows.Forms.Label lblTotalMatt;
        private System.Windows.Forms.Label lblTotalt;

        private System.Windows.Forms.Label lblTotalMO;
        private System.Windows.Forms.Label lblTotalMat;
        private System.Windows.Forms.Label lblTotal;

        private System.Windows.Forms.Button btnGuardar;
        private System.Windows.Forms.Button btnCancelar;
        private System.Windows.Forms.Button btnFacturar;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.lblIdOrden = new System.Windows.Forms.Label();
            this.txtIdOrden = new System.Windows.Forms.TextBox();
            this.lblFecha = new System.Windows.Forms.Label();
            this.dtpFecha = new System.Windows.Forms.DateTimePicker();

            this.lblCliente = new System.Windows.Forms.Label();
            this.txtIdCliente = new System.Windows.Forms.TextBox();
            this.btnSelCliente = new System.Windows.Forms.Button();

            this.lblVehiculo = new System.Windows.Forms.Label();
            this.txtIdVehiculo = new System.Windows.Forms.TextBox();
            this.btnSelVehiculo = new System.Windows.Forms.Button();

            this.lblEstado = new System.Windows.Forms.Label();
            this.cmbEstado = new System.Windows.Forms.ComboBox();

            this.gridLineas = new System.Windows.Forms.DataGridView();

            this.txtObservaciones = new System.Windows.Forms.TextBox();
            this.lblObs = new System.Windows.Forms.Label();

            this.btnAddTexto = new System.Windows.Forms.Button();
            this.btnAddMO = new System.Windows.Forms.Button();
            this.btnAddPieza = new System.Windows.Forms.Button();
            this.btnEliminarLinea = new System.Windows.Forms.Button();

            this.lblTotalMOt = new System.Windows.Forms.Label();
            this.lblTotalMatt = new System.Windows.Forms.Label();
            this.lblTotalt = new System.Windows.Forms.Label();

            this.lblTotalMO = new System.Windows.Forms.Label();
            this.lblTotalMat = new System.Windows.Forms.Label();
            this.lblTotal = new System.Windows.Forms.Label();

            this.btnGuardar = new System.Windows.Forms.Button();
            this.btnCancelar = new System.Windows.Forms.Button();
            this.btnFacturar = new System.Windows.Forms.Button();

            ((System.ComponentModel.ISupportInitialize)(this.gridLineas)).BeginInit();
            this.SuspendLayout();

            // IDOrden
            this.lblIdOrden.AutoSize = true;
            this.lblIdOrden.Location = new System.Drawing.Point(12, 12);
            this.lblIdOrden.Text = "IDOrden";

            this.txtIdOrden.Location = new System.Drawing.Point(70, 9);
            this.txtIdOrden.ReadOnly = true;
            this.txtIdOrden.Size = new System.Drawing.Size(110, 23);

            // Fecha
            this.lblFecha.AutoSize = true;
            this.lblFecha.Location = new System.Drawing.Point(200, 12);
            this.lblFecha.Text = "Fecha";

            this.dtpFecha.Location = new System.Drawing.Point(250, 9);
            this.dtpFecha.Size = new System.Drawing.Size(220, 23);

            // Cliente
            this.lblCliente.AutoSize = true;
            this.lblCliente.Location = new System.Drawing.Point(12, 42);
            this.lblCliente.Text = "Cliente";

            this.txtIdCliente.Location = new System.Drawing.Point(70, 39);
            this.txtIdCliente.Size = new System.Drawing.Size(110, 23);

            this.btnSelCliente.Location = new System.Drawing.Point(186, 38);
            this.btnSelCliente.Size = new System.Drawing.Size(30, 25);
            this.btnSelCliente.Text = "...";

            // Vehículo
            this.lblVehiculo.AutoSize = true;
            this.lblVehiculo.Location = new System.Drawing.Point(230, 42);
            this.lblVehiculo.Text = "Vehículo";

            this.txtIdVehiculo.Location = new System.Drawing.Point(290, 39);
            this.txtIdVehiculo.Size = new System.Drawing.Size(110, 23);

            this.btnSelVehiculo.Location = new System.Drawing.Point(406, 38);
            this.btnSelVehiculo.Size = new System.Drawing.Size(30, 25);
            this.btnSelVehiculo.Text = "...";

            // Estado
            this.lblEstado.AutoSize = true;
            this.lblEstado.Location = new System.Drawing.Point(450, 42);
            this.lblEstado.Text = "Estado";

            this.cmbEstado.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbEstado.Location = new System.Drawing.Point(500, 39);
            this.cmbEstado.Size = new System.Drawing.Size(180, 23);

            // Grid
            this.gridLineas.Location = new System.Drawing.Point(12, 78);
            this.gridLineas.Size = new System.Drawing.Size(960, 340);

            // Botones líneas
            this.btnAddTexto.Location = new System.Drawing.Point(12, 428);
            this.btnAddTexto.Size = new System.Drawing.Size(110, 28);
            this.btnAddTexto.Text = "+ Texto";

            this.btnAddMO.Location = new System.Drawing.Point(128, 428);
            this.btnAddMO.Size = new System.Drawing.Size(110, 28);
            this.btnAddMO.Text = "+ Mano Obra";

            this.btnAddPieza.Location = new System.Drawing.Point(244, 428);
            this.btnAddPieza.Size = new System.Drawing.Size(110, 28);
            this.btnAddPieza.Text = "+ Pieza";

            this.btnEliminarLinea.Location = new System.Drawing.Point(360, 428);
            this.btnEliminarLinea.Size = new System.Drawing.Size(110, 28);
            this.btnEliminarLinea.Text = "Eliminar línea";

            // Observaciones
            this.lblObs.AutoSize = true;
            this.lblObs.Location = new System.Drawing.Point(12, 468);
            this.lblObs.Text = "Observaciones";

            this.txtObservaciones.Location = new System.Drawing.Point(12, 490);
            this.txtObservaciones.Multiline = true;
            this.txtObservaciones.Size = new System.Drawing.Size(960, 70);

            // Totales
            this.lblTotalMOt.AutoSize = true;
            this.lblTotalMOt.Location = new System.Drawing.Point(12, 570);
            this.lblTotalMOt.Text = "Total MO:";

            this.lblTotalMO.AutoSize = true;
            this.lblTotalMO.Location = new System.Drawing.Point(80, 570);
            this.lblTotalMO.Text = "0.00";

            this.lblTotalMatt.AutoSize = true;
            this.lblTotalMatt.Location = new System.Drawing.Point(160, 570);
            this.lblTotalMatt.Text = "Total Mat:";

            this.lblTotalMat.AutoSize = true;
            this.lblTotalMat.Location = new System.Drawing.Point(235, 570);
            this.lblTotalMat.Text = "0.00";

            this.lblTotalt.AutoSize = true;
            this.lblTotalt.Location = new System.Drawing.Point(320, 570);
            this.lblTotalt.Text = "TOTAL:";

            this.lblTotal.AutoSize = true;
            this.lblTotal.Location = new System.Drawing.Point(370, 570);
            this.lblTotal.Text = "0.00";

            // Guardar / Facturar / Cancelar
            this.btnGuardar.Location = new System.Drawing.Point(667, 565);
            this.btnGuardar.Size = new System.Drawing.Size(95, 30);
            this.btnGuardar.Text = "Guardar";

            this.btnFacturar.Location = new System.Drawing.Point(772, 565);
            this.btnFacturar.Size = new System.Drawing.Size(95, 30);
            this.btnFacturar.Text = "Facturar";

            this.btnCancelar.Location = new System.Drawing.Point(877, 565);
            this.btnCancelar.Size = new System.Drawing.Size(95, 30);
            this.btnCancelar.Text = "Cancelar";

            // Form
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(984, 611);

            this.Controls.Add(this.lblIdOrden);
            this.Controls.Add(this.txtIdOrden);
            this.Controls.Add(this.lblFecha);
            this.Controls.Add(this.dtpFecha);

            this.Controls.Add(this.lblCliente);
            this.Controls.Add(this.txtIdCliente);
            this.Controls.Add(this.btnSelCliente);

            this.Controls.Add(this.lblVehiculo);
            this.Controls.Add(this.txtIdVehiculo);
            this.Controls.Add(this.btnSelVehiculo);

            this.Controls.Add(this.lblEstado);
            this.Controls.Add(this.cmbEstado);

            this.Controls.Add(this.gridLineas);

            this.Controls.Add(this.btnAddTexto);
            this.Controls.Add(this.btnAddMO);
            this.Controls.Add(this.btnAddPieza);
            this.Controls.Add(this.btnEliminarLinea);

            this.Controls.Add(this.lblObs);
            this.Controls.Add(this.txtObservaciones);

            this.Controls.Add(this.lblTotalMOt);
            this.Controls.Add(this.lblTotalMO);
            this.Controls.Add(this.lblTotalMatt);
            this.Controls.Add(this.lblTotalMat);
            this.Controls.Add(this.lblTotalt);
            this.Controls.Add(this.lblTotal);

            this.Controls.Add(this.btnGuardar);
            this.Controls.Add(this.btnFacturar);
            this.Controls.Add(this.btnCancelar);

            this.Name = "OrdenForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Orden de Reparación";

            ((System.ComponentModel.ISupportInitialize)(this.gridLineas)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}
