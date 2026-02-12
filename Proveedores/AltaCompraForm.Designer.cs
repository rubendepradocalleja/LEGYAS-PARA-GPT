namespace LEGYAS
{
    partial class AltaCompraForm
    {
        private System.ComponentModel.IContainer components = null;

        private System.Windows.Forms.Label lblNumero;
        private System.Windows.Forms.TextBox txtNumero;
        private System.Windows.Forms.Label lblFecha;
        private System.Windows.Forms.DateTimePicker dtpFecha;

        private System.Windows.Forms.Label lblProveedor;
        private System.Windows.Forms.TextBox txtProveedorNombre;

        private System.Windows.Forms.Label lblCuenta400;
        private System.Windows.Forms.TextBox txtCuenta400;

        private System.Windows.Forms.Label lblCuentaGasto;
        private System.Windows.Forms.TextBox txtCuentaGasto;

        private System.Windows.Forms.Label lblConcepto;
        private System.Windows.Forms.TextBox txtConcepto;

        private System.Windows.Forms.Label lblBase;
        private System.Windows.Forms.TextBox txtBaseImp;

        private System.Windows.Forms.Label lblTipoIva;
        private System.Windows.Forms.TextBox txtTipoIva;

        private System.Windows.Forms.Label lblCuota;
        private System.Windows.Forms.TextBox txtCuotaIva;

        private System.Windows.Forms.Label lblTotal;
        private System.Windows.Forms.TextBox txtTotal;

        private System.Windows.Forms.Label lblEstado;
        private System.Windows.Forms.TextBox txtEstado;

        private System.Windows.Forms.Button btnGuardar;
        private System.Windows.Forms.Button btnCancelar;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
                components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.lblNumero = new System.Windows.Forms.Label();
            this.txtNumero = new System.Windows.Forms.TextBox();
            this.lblFecha = new System.Windows.Forms.Label();
            this.dtpFecha = new System.Windows.Forms.DateTimePicker();
            this.lblProveedor = new System.Windows.Forms.Label();
            this.txtProveedorNombre = new System.Windows.Forms.TextBox();
            this.lblCuenta400 = new System.Windows.Forms.Label();
            this.txtCuenta400 = new System.Windows.Forms.TextBox();
            this.lblCuentaGasto = new System.Windows.Forms.Label();
            this.txtCuentaGasto = new System.Windows.Forms.TextBox();
            this.lblConcepto = new System.Windows.Forms.Label();
            this.txtConcepto = new System.Windows.Forms.TextBox();
            this.lblBase = new System.Windows.Forms.Label();
            this.txtBaseImp = new System.Windows.Forms.TextBox();
            this.lblTipoIva = new System.Windows.Forms.Label();
            this.txtTipoIva = new System.Windows.Forms.TextBox();
            this.lblCuota = new System.Windows.Forms.Label();
            this.txtCuotaIva = new System.Windows.Forms.TextBox();
            this.lblTotal = new System.Windows.Forms.Label();
            this.txtTotal = new System.Windows.Forms.TextBox();
            this.lblEstado = new System.Windows.Forms.Label();
            this.txtEstado = new System.Windows.Forms.TextBox();
            this.btnGuardar = new System.Windows.Forms.Button();
            this.btnCancelar = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // lblNumero
            // 
            this.lblNumero.AutoSize = true;
            this.lblNumero.Location = new System.Drawing.Point(18, 18);
            this.lblNumero.Name = "lblNumero";
            this.lblNumero.Size = new System.Drawing.Size(56, 16);
            this.lblNumero.TabIndex = 0;
            this.lblNumero.Text = "Número:";
            // 
            // txtNumero
            // 
            this.txtNumero.Location = new System.Drawing.Point(110, 15);
            this.txtNumero.Name = "txtNumero";
            this.txtNumero.Size = new System.Drawing.Size(120, 22);
            this.txtNumero.TabIndex = 1;
            // 
            // lblFecha
            // 
            this.lblFecha.AutoSize = true;
            this.lblFecha.Location = new System.Drawing.Point(260, 18);
            this.lblFecha.Name = "lblFecha";
            this.lblFecha.Size = new System.Drawing.Size(45, 16);
            this.lblFecha.TabIndex = 2;
            this.lblFecha.Text = "Fecha:";
            // 
            // dtpFecha
            // 
            this.dtpFecha.Format = System.Windows.Forms.DateTimePickerFormat.Short;
            this.dtpFecha.Location = new System.Drawing.Point(315, 15);
            this.dtpFecha.Name = "dtpFecha";
            this.dtpFecha.Size = new System.Drawing.Size(130, 22);
            this.dtpFecha.TabIndex = 3;
            // 
            // lblProveedor
            // 
            this.lblProveedor.AutoSize = true;
            this.lblProveedor.Location = new System.Drawing.Point(18, 54);
            this.lblProveedor.Name = "lblProveedor";
            this.lblProveedor.Size = new System.Drawing.Size(70, 16);
            this.lblProveedor.TabIndex = 4;
            this.lblProveedor.Text = "Proveedor:";
            // 
            // txtProveedorNombre
            // 
            this.txtProveedorNombre.Location = new System.Drawing.Point(110, 51);
            this.txtProveedorNombre.Name = "txtProveedorNombre";
            this.txtProveedorNombre.Size = new System.Drawing.Size(335, 22);
            this.txtProveedorNombre.TabIndex = 5;
            // 
            // lblCuenta400
            // 
            this.lblCuenta400.AutoSize = true;
            this.lblCuenta400.Location = new System.Drawing.Point(18, 90);
            this.lblCuenta400.Name = "lblCuenta400";
            this.lblCuenta400.Size = new System.Drawing.Size(75, 16);
            this.lblCuenta400.TabIndex = 6;
            this.lblCuenta400.Text = "Cuenta 400:";
            // 
            // txtCuenta400
            // 
            this.txtCuenta400.Location = new System.Drawing.Point(110, 87);
            this.txtCuenta400.Name = "txtCuenta400";
            this.txtCuenta400.Size = new System.Drawing.Size(120, 22);
            this.txtCuenta400.TabIndex = 7;
            // 
            // lblCuentaGasto
            // 
            this.lblCuentaGasto.AutoSize = true;
            this.lblCuentaGasto.Location = new System.Drawing.Point(260, 90);
            this.lblCuentaGasto.Name = "lblCuentaGasto";
            this.lblCuentaGasto.Size = new System.Drawing.Size(87, 16);
            this.lblCuentaGasto.TabIndex = 8;
            this.lblCuentaGasto.Text = "Cuenta gasto:";
            // 
            // txtCuentaGasto
            // 
            this.txtCuentaGasto.Location = new System.Drawing.Point(355, 87);
            this.txtCuentaGasto.Name = "txtCuentaGasto";
            this.txtCuentaGasto.Size = new System.Drawing.Size(90, 22);
            this.txtCuentaGasto.TabIndex = 9;
            // 
            // lblConcepto
            // 
            this.lblConcepto.AutoSize = true;
            this.lblConcepto.Location = new System.Drawing.Point(18, 126);
            this.lblConcepto.Name = "lblConcepto";
            this.lblConcepto.Size = new System.Drawing.Size(68, 16);
            this.lblConcepto.TabIndex = 10;
            this.lblConcepto.Text = "Concepto:";
            // 
            // txtConcepto
            // 
            this.txtConcepto.Location = new System.Drawing.Point(110, 123);
            this.txtConcepto.Name = "txtConcepto";
            this.txtConcepto.Size = new System.Drawing.Size(335, 22);
            this.txtConcepto.TabIndex = 11;
            // 
            // lblBase
            // 
            this.lblBase.AutoSize = true;
            this.lblBase.Location = new System.Drawing.Point(18, 164);
            this.lblBase.Name = "lblBase";
            this.lblBase.Size = new System.Drawing.Size(88, 16);
            this.lblBase.TabIndex = 12;
            this.lblBase.Text = "Base impon.:";
            // 
            // txtBaseImp
            // 
            this.txtBaseImp.Location = new System.Drawing.Point(110, 161);
            this.txtBaseImp.Name = "txtBaseImp";
            this.txtBaseImp.Size = new System.Drawing.Size(120, 22);
            this.txtBaseImp.TabIndex = 13;
            this.txtBaseImp.Text = "0.00";
            // 
            // lblTipoIva
            // 
            this.lblTipoIva.AutoSize = true;
            this.lblTipoIva.Location = new System.Drawing.Point(260, 164);
            this.lblTipoIva.Name = "lblTipoIva";
            this.lblTipoIva.Size = new System.Drawing.Size(58, 16);
            this.lblTipoIva.TabIndex = 14;
            this.lblTipoIva.Text = "Tipo IVA:";
            // 
            // txtTipoIva
            // 
            this.txtTipoIva.Location = new System.Drawing.Point(325, 161);
            this.txtTipoIva.Name = "txtTipoIva";
            this.txtTipoIva.Size = new System.Drawing.Size(50, 22);
            this.txtTipoIva.TabIndex = 15;
            this.txtTipoIva.Text = "21";
            // 
            // lblCuota
            // 
            this.lblCuota.AutoSize = true;
            this.lblCuota.Location = new System.Drawing.Point(18, 200);
            this.lblCuota.Name = "lblCuota";
            this.lblCuota.Size = new System.Drawing.Size(68, 16);
            this.lblCuota.TabIndex = 16;
            this.lblCuota.Text = "Cuota IVA:";
            // 
            // txtCuotaIva
            // 
            this.txtCuotaIva.Location = new System.Drawing.Point(110, 197);
            this.txtCuotaIva.Name = "txtCuotaIva";
            this.txtCuotaIva.ReadOnly = true;
            this.txtCuotaIva.Size = new System.Drawing.Size(120, 22);
            this.txtCuotaIva.TabIndex = 17;
            this.txtCuotaIva.Text = "0.00";
            // 
            // lblTotal
            // 
            this.lblTotal.AutoSize = true;
            this.lblTotal.Location = new System.Drawing.Point(260, 200);
            this.lblTotal.Name = "lblTotal";
            this.lblTotal.Size = new System.Drawing.Size(39, 16);
            this.lblTotal.TabIndex = 18;
            this.lblTotal.Text = "Total:";
            // 
            // txtTotal
            // 
            this.txtTotal.Location = new System.Drawing.Point(315, 197);
            this.txtTotal.Name = "txtTotal";
            this.txtTotal.ReadOnly = true;
            this.txtTotal.Size = new System.Drawing.Size(130, 22);
            this.txtTotal.TabIndex = 19;
            this.txtTotal.Text = "0.00";
            // 
            // lblEstado
            // 
            this.lblEstado.AutoSize = true;
            this.lblEstado.Location = new System.Drawing.Point(18, 236);
            this.lblEstado.Name = "lblEstado";
            this.lblEstado.Size = new System.Drawing.Size(50, 16);
            this.lblEstado.TabIndex = 20;
            this.lblEstado.Text = "Estado:";
            // 
            // txtEstado
            // 
            this.txtEstado.Location = new System.Drawing.Point(110, 233);
            this.txtEstado.Name = "txtEstado";
            this.txtEstado.ReadOnly = true;
            this.txtEstado.Size = new System.Drawing.Size(120, 22);
            this.txtEstado.TabIndex = 21;
            // 
            // btnGuardar
            // 
            this.btnGuardar.Location = new System.Drawing.Point(255, 275);
            this.btnGuardar.Name = "btnGuardar";
            this.btnGuardar.Size = new System.Drawing.Size(92, 30);
            this.btnGuardar.TabIndex = 22;
            this.btnGuardar.Text = "Guardar";
            this.btnGuardar.UseVisualStyleBackColor = true;
            this.btnGuardar.Click += new System.EventHandler(this.btnGuardar_Click);
            // 
            // btnCancelar
            // 
            this.btnCancelar.Location = new System.Drawing.Point(353, 275);
            this.btnCancelar.Name = "btnCancelar";
            this.btnCancelar.Size = new System.Drawing.Size(92, 30);
            this.btnCancelar.TabIndex = 23;
            this.btnCancelar.Text = "Cancelar";
            this.btnCancelar.UseVisualStyleBackColor = true;
            this.btnCancelar.Click += new System.EventHandler(this.btnCancelar_Click);
            // 
            // AltaCompraForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(468, 320);
            this.Controls.Add(this.btnCancelar);
            this.Controls.Add(this.btnGuardar);
            this.Controls.Add(this.txtEstado);
            this.Controls.Add(this.lblEstado);
            this.Controls.Add(this.txtTotal);
            this.Controls.Add(this.lblTotal);
            this.Controls.Add(this.txtCuotaIva);
            this.Controls.Add(this.lblCuota);
            this.Controls.Add(this.txtTipoIva);
            this.Controls.Add(this.lblTipoIva);
            this.Controls.Add(this.txtBaseImp);
            this.Controls.Add(this.lblBase);
            this.Controls.Add(this.txtConcepto);
            this.Controls.Add(this.lblConcepto);
            this.Controls.Add(this.txtCuentaGasto);
            this.Controls.Add(this.lblCuentaGasto);
            this.Controls.Add(this.txtCuenta400);
            this.Controls.Add(this.lblCuenta400);
            this.Controls.Add(this.txtProveedorNombre);
            this.Controls.Add(this.lblProveedor);
            this.Controls.Add(this.dtpFecha);
            this.Controls.Add(this.lblFecha);
            this.Controls.Add(this.txtNumero);
            this.Controls.Add(this.lblNumero);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "AltaCompraForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "AltaCompraForm";
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}
