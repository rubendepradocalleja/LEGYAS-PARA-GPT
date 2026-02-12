namespace LEGYAS.Facturacion
{
    partial class RectificarFacturaForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
                components.Dispose();
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.lblTitulo = new System.Windows.Forms.Label();
            this.groupFactura = new System.Windows.Forms.GroupBox();
            this.tableFactura = new System.Windows.Forms.TableLayoutPanel();
            this.lblFacturaId = new System.Windows.Forms.Label();
            this.txtFacturaId = new System.Windows.Forms.TextBox();
            this.lblNumeroTexto = new System.Windows.Forms.Label();
            this.lblNumeroTextoValue = new System.Windows.Forms.Label();
            this.lblEstado = new System.Windows.Forms.Label();
            this.lblEstadoValue = new System.Windows.Forms.Label();
            this.lblFecha = new System.Windows.Forms.Label();
            this.lblFechaValue = new System.Windows.Forms.Label();
            this.lblCliente = new System.Windows.Forms.Label();
            this.lblClienteValue = new System.Windows.Forms.Label();
            this.lblNif = new System.Windows.Forms.Label();
            this.lblNifValue = new System.Windows.Forms.Label();
            this.lblTotal = new System.Windows.Forms.Label();
            this.lblTotalValue = new System.Windows.Forms.Label();
            this.groupMotivo = new System.Windows.Forms.GroupBox();
            this.txtMotivo = new System.Windows.Forms.TextBox();
            this.lblAviso = new System.Windows.Forms.Label();
            this.panelButtons = new System.Windows.Forms.Panel();
            this.btnCrearYEmitir = new System.Windows.Forms.Button();
            this.btnCrear = new System.Windows.Forms.Button();
            this.btnCancelar = new System.Windows.Forms.Button();
            this.groupFactura.SuspendLayout();
            this.tableFactura.SuspendLayout();
            this.groupMotivo.SuspendLayout();
            this.panelButtons.SuspendLayout();
            this.SuspendLayout();
            // 
            // lblTitulo
            // 
            this.lblTitulo.AutoSize = true;
            this.lblTitulo.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold);
            this.lblTitulo.Location = new System.Drawing.Point(12, 9);
            this.lblTitulo.Name = "lblTitulo";
            this.lblTitulo.Size = new System.Drawing.Size(319, 21);
            this.lblTitulo.TabIndex = 0;
            this.lblTitulo.Text = "Rectificar factura (Rectificativa total)";
            // 
            // groupFactura
            // 
            this.groupFactura.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.groupFactura.Controls.Add(this.tableFactura);
            this.groupFactura.Location = new System.Drawing.Point(12, 41);
            this.groupFactura.Name = "groupFactura";
            this.groupFactura.Size = new System.Drawing.Size(760, 170);
            this.groupFactura.TabIndex = 1;
            this.groupFactura.TabStop = false;
            this.groupFactura.Text = "Factura original";
            // 
            // tableFactura
            // 
            this.tableFactura.ColumnCount = 4;
            this.tableFactura.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 120F));
            this.tableFactura.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tableFactura.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 120F));
            this.tableFactura.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tableFactura.Controls.Add(this.lblFacturaId, 0, 0);
            this.tableFactura.Controls.Add(this.txtFacturaId, 1, 0);
            this.tableFactura.Controls.Add(this.lblNumeroTexto, 2, 0);
            this.tableFactura.Controls.Add(this.lblNumeroTextoValue, 3, 0);
            this.tableFactura.Controls.Add(this.lblEstado, 0, 1);
            this.tableFactura.Controls.Add(this.lblEstadoValue, 1, 1);
            this.tableFactura.Controls.Add(this.lblFecha, 2, 1);
            this.tableFactura.Controls.Add(this.lblFechaValue, 3, 1);
            this.tableFactura.Controls.Add(this.lblCliente, 0, 2);
            this.tableFactura.Controls.Add(this.lblClienteValue, 1, 2);
            this.tableFactura.Controls.Add(this.lblNif, 2, 2);
            this.tableFactura.Controls.Add(this.lblNifValue, 3, 2);
            this.tableFactura.Controls.Add(this.lblTotal, 0, 3);
            this.tableFactura.Controls.Add(this.lblTotalValue, 1, 3);
            this.tableFactura.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tableFactura.Location = new System.Drawing.Point(3, 19);
            this.tableFactura.Name = "tableFactura";
            this.tableFactura.RowCount = 4;
            this.tableFactura.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 34F));
            this.tableFactura.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 34F));
            this.tableFactura.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 34F));
            this.tableFactura.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 34F));
            this.tableFactura.Size = new System.Drawing.Size(754, 148);
            this.tableFactura.TabIndex = 0;
            // 
            // lblFacturaId
            // 
            this.lblFacturaId.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblFacturaId.AutoSize = true;
            this.lblFacturaId.Location = new System.Drawing.Point(3, 9);
            this.lblFacturaId.Name = "lblFacturaId";
            this.lblFacturaId.Size = new System.Drawing.Size(63, 15);
            this.lblFacturaId.TabIndex = 0;
            this.lblFacturaId.Text = "Factura ID:";
            // 
            // txtFacturaId
            // 
            this.txtFacturaId.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.txtFacturaId.Location = new System.Drawing.Point(123, 5);
            this.txtFacturaId.Name = "txtFacturaId";
            this.txtFacturaId.ReadOnly = true;
            this.txtFacturaId.Size = new System.Drawing.Size(251, 23);
            this.txtFacturaId.TabIndex = 1;
            // 
            // lblNumeroTexto
            // 
            this.lblNumeroTexto.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblNumeroTexto.AutoSize = true;
            this.lblNumeroTexto.Location = new System.Drawing.Point(380, 9);
            this.lblNumeroTexto.Name = "lblNumeroTexto";
            this.lblNumeroTexto.Size = new System.Drawing.Size(54, 15);
            this.lblNumeroTexto.TabIndex = 2;
            this.lblNumeroTexto.Text = "Número:";
            // 
            // lblNumeroTextoValue
            // 
            this.lblNumeroTextoValue.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblNumeroTextoValue.AutoSize = true;
            this.lblNumeroTextoValue.Location = new System.Drawing.Point(503, 9);
            this.lblNumeroTextoValue.Name = "lblNumeroTextoValue";
            this.lblNumeroTextoValue.Size = new System.Drawing.Size(12, 15);
            this.lblNumeroTextoValue.TabIndex = 3;
            this.lblNumeroTextoValue.Text = "-";
            // 
            // lblEstado
            // 
            this.lblEstado.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblEstado.AutoSize = true;
            this.lblEstado.Location = new System.Drawing.Point(3, 43);
            this.lblEstado.Name = "lblEstado";
            this.lblEstado.Size = new System.Drawing.Size(45, 15);
            this.lblEstado.TabIndex = 4;
            this.lblEstado.Text = "Estado:";
            // 
            // lblEstadoValue
            // 
            this.lblEstadoValue.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblEstadoValue.AutoSize = true;
            this.lblEstadoValue.Location = new System.Drawing.Point(123, 43);
            this.lblEstadoValue.Name = "lblEstadoValue";
            this.lblEstadoValue.Size = new System.Drawing.Size(12, 15);
            this.lblEstadoValue.TabIndex = 5;
            this.lblEstadoValue.Text = "-";
            // 
            // lblFecha
            // 
            this.lblFecha.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblFecha.AutoSize = true;
            this.lblFecha.Location = new System.Drawing.Point(380, 43);
            this.lblFecha.Name = "lblFecha";
            this.lblFecha.Size = new System.Drawing.Size(41, 15);
            this.lblFecha.TabIndex = 6;
            this.lblFecha.Text = "Fecha:";
            // 
            // lblFechaValue
            // 
            this.lblFechaValue.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblFechaValue.AutoSize = true;
            this.lblFechaValue.Location = new System.Drawing.Point(503, 43);
            this.lblFechaValue.Name = "lblFechaValue";
            this.lblFechaValue.Size = new System.Drawing.Size(12, 15);
            this.lblFechaValue.TabIndex = 7;
            this.lblFechaValue.Text = "-";
            // 
            // lblCliente
            // 
            this.lblCliente.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblCliente.AutoSize = true;
            this.lblCliente.Location = new System.Drawing.Point(3, 77);
            this.lblCliente.Name = "lblCliente";
            this.lblCliente.Size = new System.Drawing.Size(47, 15);
            this.lblCliente.TabIndex = 8;
            this.lblCliente.Text = "Cliente:";
            // 
            // lblClienteValue
            // 
            this.lblClienteValue.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblClienteValue.AutoSize = true;
            this.lblClienteValue.Location = new System.Drawing.Point(123, 77);
            this.lblClienteValue.Name = "lblClienteValue";
            this.lblClienteValue.Size = new System.Drawing.Size(12, 15);
            this.lblClienteValue.TabIndex = 9;
            this.lblClienteValue.Text = "-";
            // 
            // lblNif
            // 
            this.lblNif.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblNif.AutoSize = true;
            this.lblNif.Location = new System.Drawing.Point(380, 77);
            this.lblNif.Name = "lblNif";
            this.lblNif.Size = new System.Drawing.Size(28, 15);
            this.lblNif.TabIndex = 10;
            this.lblNif.Text = "NIF:";
            // 
            // lblNifValue
            // 
            this.lblNifValue.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblNifValue.AutoSize = true;
            this.lblNifValue.Location = new System.Drawing.Point(503, 77);
            this.lblNifValue.Name = "lblNifValue";
            this.lblNifValue.Size = new System.Drawing.Size(12, 15);
            this.lblNifValue.TabIndex = 11;
            this.lblNifValue.Text = "-";
            // 
            // lblTotal
            // 
            this.lblTotal.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblTotal.AutoSize = true;
            this.lblTotal.Location = new System.Drawing.Point(3, 111);
            this.lblTotal.Name = "lblTotal";
            this.lblTotal.Size = new System.Drawing.Size(35, 15);
            this.lblTotal.TabIndex = 12;
            this.lblTotal.Text = "Total:";
            // 
            // lblTotalValue
            // 
            this.lblTotalValue.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lblTotalValue.AutoSize = true;
            this.lblTotalValue.Location = new System.Drawing.Point(123, 111);
            this.lblTotalValue.Name = "lblTotalValue";
            this.lblTotalValue.Size = new System.Drawing.Size(12, 15);
            this.lblTotalValue.TabIndex = 13;
            this.lblTotalValue.Text = "-";
            // 
            // groupMotivo
            // 
            this.groupMotivo.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.groupMotivo.Controls.Add(this.txtMotivo);
            this.groupMotivo.Location = new System.Drawing.Point(12, 220);
            this.groupMotivo.Name = "groupMotivo";
            this.groupMotivo.Size = new System.Drawing.Size(760, 96);
            this.groupMotivo.TabIndex = 2;
            this.groupMotivo.TabStop = false;
            this.groupMotivo.Text = "Motivo (obligatorio)";
            // 
            // txtMotivo
            // 
            this.txtMotivo.Dock = System.Windows.Forms.DockStyle.Fill;
            this.txtMotivo.Location = new System.Drawing.Point(3, 19);
            this.txtMotivo.Multiline = true;
            this.txtMotivo.Name = "txtMotivo";
            this.txtMotivo.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txtMotivo.Size = new System.Drawing.Size(754, 74);
            this.txtMotivo.TabIndex = 0;
            // 
            // lblAviso
            // 
            this.lblAviso.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.lblAviso.Location = new System.Drawing.Point(12, 323);
            this.lblAviso.Name = "lblAviso";
            this.lblAviso.Size = new System.Drawing.Size(760, 40);
            this.lblAviso.TabIndex = 3;
            this.lblAviso.Text = "-";
            // 
            // panelButtons
            // 
            this.panelButtons.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.panelButtons.Controls.Add(this.btnCancelar);
            this.panelButtons.Controls.Add(this.btnCrear);
            this.panelButtons.Controls.Add(this.btnCrearYEmitir);
            this.panelButtons.Location = new System.Drawing.Point(12, 369);
            this.panelButtons.Name = "panelButtons";
            this.panelButtons.Size = new System.Drawing.Size(760, 50);
            this.panelButtons.TabIndex = 4;
            // 
            // btnCrearYEmitir
            // 
            this.btnCrearYEmitir.Anchor = System.Windows.Forms.AnchorStyles.Right;
            this.btnCrearYEmitir.Location = new System.Drawing.Point(404, 12);
            this.btnCrearYEmitir.Name = "btnCrearYEmitir";
            this.btnCrearYEmitir.Size = new System.Drawing.Size(140, 26);
            this.btnCrearYEmitir.TabIndex = 0;
            this.btnCrearYEmitir.Text = "Crear y emitir";
            this.btnCrearYEmitir.UseVisualStyleBackColor = true;
            this.btnCrearYEmitir.Click += new System.EventHandler(this.btnCrearYEmitir_Click);
            // 
            // btnCrear
            // 
            this.btnCrear.Anchor = System.Windows.Forms.AnchorStyles.Right;
            this.btnCrear.Location = new System.Drawing.Point(550, 12);
            this.btnCrear.Name = "btnCrear";
            this.btnCrear.Size = new System.Drawing.Size(115, 26);
            this.btnCrear.TabIndex = 1;
            this.btnCrear.Text = "Crear borrador";
            this.btnCrear.UseVisualStyleBackColor = true;
            this.btnCrear.Click += new System.EventHandler(this.btnCrear_Click);
            // 
            // btnCancelar
            // 
            this.btnCancelar.Anchor = System.Windows.Forms.AnchorStyles.Right;
            this.btnCancelar.Location = new System.Drawing.Point(671, 12);
            this.btnCancelar.Name = "btnCancelar";
            this.btnCancelar.Size = new System.Drawing.Size(79, 26);
            this.btnCancelar.TabIndex = 2;
            this.btnCancelar.Text = "Cancelar";
            this.btnCancelar.UseVisualStyleBackColor = true;
            this.btnCancelar.Click += new System.EventHandler(this.btnCancelar_Click);
            // 
            // RectificarFacturaForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(784, 431);
            this.Controls.Add(this.panelButtons);
            this.Controls.Add(this.lblAviso);
            this.Controls.Add(this.groupMotivo);
            this.Controls.Add(this.groupFactura);
            this.Controls.Add(this.lblTitulo);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "RectificarFacturaForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Rectificar factura";
            this.groupFactura.ResumeLayout(false);
            this.tableFactura.ResumeLayout(false);
            this.tableFactura.PerformLayout();
            this.groupMotivo.ResumeLayout(false);
            this.groupMotivo.PerformLayout();
            this.panelButtons.ResumeLayout(false);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Label lblTitulo;
        private System.Windows.Forms.GroupBox groupFactura;
        private System.Windows.Forms.TableLayoutPanel tableFactura;
        private System.Windows.Forms.Label lblFacturaId;
        private System.Windows.Forms.TextBox txtFacturaId;
        private System.Windows.Forms.Label lblNumeroTexto;
        private System.Windows.Forms.Label lblNumeroTextoValue;
        private System.Windows.Forms.Label lblEstado;
        private System.Windows.Forms.Label lblEstadoValue;
        private System.Windows.Forms.Label lblFecha;
        private System.Windows.Forms.Label lblFechaValue;
        private System.Windows.Forms.Label lblCliente;
        private System.Windows.Forms.Label lblClienteValue;
        private System.Windows.Forms.Label lblNif;
        private System.Windows.Forms.Label lblNifValue;
        private System.Windows.Forms.Label lblTotal;
        private System.Windows.Forms.Label lblTotalValue;
        private System.Windows.Forms.GroupBox groupMotivo;
        private System.Windows.Forms.TextBox txtMotivo;
        private System.Windows.Forms.Label lblAviso;
        private System.Windows.Forms.Panel panelButtons;
        private System.Windows.Forms.Button btnCrearYEmitir;
        private System.Windows.Forms.Button btnCrear;
        private System.Windows.Forms.Button btnCancelar;
    }
}
