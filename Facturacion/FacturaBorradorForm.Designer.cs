namespace LEGYAS.Facturacion
{
    partial class FacturaBorradorForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.lblSerie = new System.Windows.Forms.Label();
            this.txtSerie = new System.Windows.Forms.TextBox();
            this.lblFecha = new System.Windows.Forms.Label();
            this.dtFecha = new System.Windows.Forms.DateTimePicker();
            this.lblClienteId = new System.Windows.Forms.Label();
            this.txtClienteId = new System.Windows.Forms.TextBox();
            this.lblClienteNombre = new System.Windows.Forms.Label();
            this.txtClienteNombre = new System.Windows.Forms.TextBox();
            this.lblObs = new System.Windows.Forms.Label();
            this.txtObs = new System.Windows.Forms.TextBox();
            this.gridLineas = new System.Windows.Forms.DataGridView();
            this.btnAgregarLinea = new System.Windows.Forms.Button();
            this.btnQuitarLinea = new System.Windows.Forms.Button();
            this.groupTotales = new System.Windows.Forms.GroupBox();
            this.lblTotal = new System.Windows.Forms.Label();
            this.lblIva = new System.Windows.Forms.Label();
            this.lblBase = new System.Windows.Forms.Label();
            this.lblTotalT = new System.Windows.Forms.Label();
            this.lblIvaT = new System.Windows.Forms.Label();
            this.lblBaseT = new System.Windows.Forms.Label();
            this.btnGuardar = new System.Windows.Forms.Button();
            this.btnCancelar = new System.Windows.Forms.Button();
            ((System.ComponentModel.ISupportInitialize)(this.gridLineas)).BeginInit();
            this.groupTotales.SuspendLayout();
            this.SuspendLayout();
            // 
            // lblSerie
            // 
            this.lblSerie.AutoSize = true;
            this.lblSerie.Location = new System.Drawing.Point(16, 18);
            this.lblSerie.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.lblSerie.Name = "lblSerie";
            this.lblSerie.Size = new System.Drawing.Size(42, 16);
            this.lblSerie.TabIndex = 0;
            this.lblSerie.Text = "Serie:";
            // 
            // txtSerie
            // 
            this.txtSerie.Location = new System.Drawing.Point(69, 15);
            this.txtSerie.Margin = new System.Windows.Forms.Padding(4);
            this.txtSerie.Name = "txtSerie";
            this.txtSerie.Size = new System.Drawing.Size(84, 22);
            this.txtSerie.TabIndex = 1;
            // 
            // lblFecha
            // 
            this.lblFecha.AutoSize = true;
            this.lblFecha.Location = new System.Drawing.Point(176, 18);
            this.lblFecha.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.lblFecha.Name = "lblFecha";
            this.lblFecha.Size = new System.Drawing.Size(48, 16);
            this.lblFecha.TabIndex = 2;
            this.lblFecha.Text = "Fecha:";
            // 
            // dtFecha
            // 
            this.dtFecha.Format = System.Windows.Forms.DateTimePickerFormat.Short;
            this.dtFecha.Location = new System.Drawing.Point(237, 15);
            this.dtFecha.Margin = new System.Windows.Forms.Padding(4);
            this.dtFecha.Name = "dtFecha";
            this.dtFecha.Size = new System.Drawing.Size(145, 22);
            this.dtFecha.TabIndex = 3;
            // 
            // lblClienteId
            // 
            this.lblClienteId.AutoSize = true;
            this.lblClienteId.Location = new System.Drawing.Point(16, 54);
            this.lblClienteId.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.lblClienteId.Name = "lblClienteId";
            this.lblClienteId.Size = new System.Drawing.Size(67, 16);
            this.lblClienteId.TabIndex = 4;
            this.lblClienteId.Text = "Cliente ID:";
            // 
            // txtClienteId
            // 
            this.txtClienteId.Location = new System.Drawing.Point(101, 50);
            this.txtClienteId.Margin = new System.Windows.Forms.Padding(4);
            this.txtClienteId.Name = "txtClienteId";
            this.txtClienteId.Size = new System.Drawing.Size(105, 22);
            this.txtClienteId.TabIndex = 5;
            // 
            // lblClienteNombre
            // 
            this.lblClienteNombre.AutoSize = true;
            this.lblClienteNombre.Location = new System.Drawing.Point(216, 54);
            this.lblClienteNombre.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.lblClienteNombre.Name = "lblClienteNombre";
            this.lblClienteNombre.Size = new System.Drawing.Size(98, 16);
            this.lblClienteNombre.TabIndex = 6;
            this.lblClienteNombre.Text = "Nombre Fiscal:";
            // 
            // txtClienteNombre
            // 
            this.txtClienteNombre.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.txtClienteNombre.Location = new System.Drawing.Point(322, 50);
            this.txtClienteNombre.Margin = new System.Windows.Forms.Padding(4);
            this.txtClienteNombre.Name = "txtClienteNombre";
            this.txtClienteNombre.Size = new System.Drawing.Size(828, 22);
            this.txtClienteNombre.TabIndex = 7;
            // 
            // lblObs
            // 
            this.lblObs.AutoSize = true;
            this.lblObs.Location = new System.Drawing.Point(16, 90);
            this.lblObs.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.lblObs.Name = "lblObs";
            this.lblObs.Size = new System.Drawing.Size(102, 16);
            this.lblObs.TabIndex = 8;
            this.lblObs.Text = "Observaciones:";
            // 
            // txtObs
            // 
            this.txtObs.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.txtObs.Location = new System.Drawing.Point(132, 86);
            this.txtObs.Margin = new System.Windows.Forms.Padding(4);
            this.txtObs.Name = "txtObs";
            this.txtObs.Size = new System.Drawing.Size(1018, 22);
            this.txtObs.TabIndex = 9;
            // 
            // gridLineas
            // 
            this.gridLineas.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.gridLineas.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.gridLineas.Location = new System.Drawing.Point(20, 118);
            this.gridLineas.Margin = new System.Windows.Forms.Padding(4);
            this.gridLineas.Name = "gridLineas";
            this.gridLineas.RowHeadersVisible = false;
            this.gridLineas.RowHeadersWidth = 51;
            this.gridLineas.Size = new System.Drawing.Size(1131, 409);
            this.gridLineas.TabIndex = 10;
            this.gridLineas.CellEndEdit += new System.Windows.Forms.DataGridViewCellEventHandler(this.gridLineas_CellEndEdit);
            // 
            // btnAgregarLinea
            // 
            this.btnAgregarLinea.Location = new System.Drawing.Point(20, 534);
            this.btnAgregarLinea.Margin = new System.Windows.Forms.Padding(4);
            this.btnAgregarLinea.Name = "btnAgregarLinea";
            this.btnAgregarLinea.Size = new System.Drawing.Size(128, 28);
            this.btnAgregarLinea.TabIndex = 11;
            this.btnAgregarLinea.Text = "+ Línea";
            this.btnAgregarLinea.UseVisualStyleBackColor = true;
            this.btnAgregarLinea.Click += new System.EventHandler(this.btnAgregarLinea_Click);
            // 
            // btnQuitarLinea
            // 
            this.btnQuitarLinea.Location = new System.Drawing.Point(156, 534);
            this.btnQuitarLinea.Margin = new System.Windows.Forms.Padding(4);
            this.btnQuitarLinea.Name = "btnQuitarLinea";
            this.btnQuitarLinea.Size = new System.Drawing.Size(128, 28);
            this.btnQuitarLinea.TabIndex = 12;
            this.btnQuitarLinea.Text = "- Línea";
            this.btnQuitarLinea.UseVisualStyleBackColor = true;
            this.btnQuitarLinea.Click += new System.EventHandler(this.btnQuitarLinea_Click);
            // 
            // groupTotales
            // 
            this.groupTotales.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this.groupTotales.Controls.Add(this.lblTotal);
            this.groupTotales.Controls.Add(this.lblIva);
            this.groupTotales.Controls.Add(this.lblBase);
            this.groupTotales.Controls.Add(this.lblTotalT);
            this.groupTotales.Controls.Add(this.lblIvaT);
            this.groupTotales.Controls.Add(this.lblBaseT);
            this.groupTotales.Location = new System.Drawing.Point(699, 534);
            this.groupTotales.Margin = new System.Windows.Forms.Padding(4);
            this.groupTotales.Name = "groupTotales";
            this.groupTotales.Padding = new System.Windows.Forms.Padding(4);
            this.groupTotales.Size = new System.Drawing.Size(452, 86);
            this.groupTotales.TabIndex = 13;
            this.groupTotales.TabStop = false;
            this.groupTotales.Text = "Totales";
            // 
            // lblTotal
            // 
            this.lblTotal.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Bold);
            this.lblTotal.Location = new System.Drawing.Point(315, 54);
            this.lblTotal.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.lblTotal.Name = "lblTotal";
            this.lblTotal.Size = new System.Drawing.Size(123, 18);
            this.lblTotal.TabIndex = 5;
            this.lblTotal.Text = "0,00";
            this.lblTotal.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // lblIva
            // 
            this.lblIva.Location = new System.Drawing.Point(315, 34);
            this.lblIva.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.lblIva.Name = "lblIva";
            this.lblIva.Size = new System.Drawing.Size(123, 16);
            this.lblIva.TabIndex = 4;
            this.lblIva.Text = "0,00";
            this.lblIva.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // lblBase
            // 
            this.lblBase.Location = new System.Drawing.Point(315, 16);
            this.lblBase.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.lblBase.Name = "lblBase";
            this.lblBase.Size = new System.Drawing.Size(123, 16);
            this.lblBase.TabIndex = 3;
            this.lblBase.Text = "0,00";
            this.lblBase.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // lblTotalT
            // 
            this.lblTotalT.AutoSize = true;
            this.lblTotalT.Location = new System.Drawing.Point(8, 54);
            this.lblTotalT.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.lblTotalT.Name = "lblTotalT";
            this.lblTotalT.Size = new System.Drawing.Size(41, 16);
            this.lblTotalT.TabIndex = 2;
            this.lblTotalT.Text = "Total:";
            // 
            // lblIvaT
            // 
            this.lblIvaT.AutoSize = true;
            this.lblIvaT.Location = new System.Drawing.Point(8, 34);
            this.lblIvaT.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.lblIvaT.Name = "lblIvaT";
            this.lblIvaT.Size = new System.Drawing.Size(31, 16);
            this.lblIvaT.TabIndex = 1;
            this.lblIvaT.Text = "IVA:";
            // 
            // lblBaseT
            // 
            this.lblBaseT.AutoSize = true;
            this.lblBaseT.Location = new System.Drawing.Point(8, 16);
            this.lblBaseT.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.lblBaseT.Name = "lblBaseT";
            this.lblBaseT.Size = new System.Drawing.Size(42, 16);
            this.lblBaseT.TabIndex = 0;
            this.lblBaseT.Text = "Base:";
            // 
            // btnGuardar
            // 
            this.btnGuardar.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.btnGuardar.Location = new System.Drawing.Point(20, 592);
            this.btnGuardar.Margin = new System.Windows.Forms.Padding(4);
            this.btnGuardar.Name = "btnGuardar";
            this.btnGuardar.Size = new System.Drawing.Size(128, 28);
            this.btnGuardar.TabIndex = 14;
            this.btnGuardar.Text = "Guardar";
            this.btnGuardar.UseVisualStyleBackColor = true;
            this.btnGuardar.Click += new System.EventHandler(this.btnGuardar_Click);
            // 
            // btnCancelar
            // 
            this.btnCancelar.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.btnCancelar.Location = new System.Drawing.Point(156, 592);
            this.btnCancelar.Margin = new System.Windows.Forms.Padding(4);
            this.btnCancelar.Name = "btnCancelar";
            this.btnCancelar.Size = new System.Drawing.Size(128, 28);
            this.btnCancelar.TabIndex = 15;
            this.btnCancelar.Text = "Cancelar";
            this.btnCancelar.UseVisualStyleBackColor = true;
            this.btnCancelar.Click += new System.EventHandler(this.btnCancelar_Click);
            // 
            // FacturaBorradorForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1167, 635);
            this.Controls.Add(this.btnCancelar);
            this.Controls.Add(this.btnGuardar);
            this.Controls.Add(this.groupTotales);
            this.Controls.Add(this.btnQuitarLinea);
            this.Controls.Add(this.btnAgregarLinea);
            this.Controls.Add(this.gridLineas);
            this.Controls.Add(this.txtObs);
            this.Controls.Add(this.lblObs);
            this.Controls.Add(this.txtClienteNombre);
            this.Controls.Add(this.lblClienteNombre);
            this.Controls.Add(this.txtClienteId);
            this.Controls.Add(this.lblClienteId);
            this.Controls.Add(this.dtFecha);
            this.Controls.Add(this.lblFecha);
            this.Controls.Add(this.txtSerie);
            this.Controls.Add(this.lblSerie);
            this.Margin = new System.Windows.Forms.Padding(4);
            this.Name = "FacturaBorradorForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Factura (Borrador)";
            this.Load += new System.EventHandler(this.FacturaBorradorForm_Load);
            ((System.ComponentModel.ISupportInitialize)(this.gridLineas)).EndInit();
            this.groupTotales.ResumeLayout(false);
            this.groupTotales.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Label lblSerie;
        private System.Windows.Forms.TextBox txtSerie;
        private System.Windows.Forms.Label lblFecha;
        private System.Windows.Forms.DateTimePicker dtFecha;
        private System.Windows.Forms.Label lblClienteId;
        private System.Windows.Forms.TextBox txtClienteId;
        private System.Windows.Forms.Label lblClienteNombre;
        private System.Windows.Forms.TextBox txtClienteNombre;
        private System.Windows.Forms.Label lblObs;
        private System.Windows.Forms.TextBox txtObs;
        private System.Windows.Forms.DataGridView gridLineas;
        private System.Windows.Forms.Button btnAgregarLinea;
        private System.Windows.Forms.Button btnQuitarLinea;
        private System.Windows.Forms.GroupBox groupTotales;
        private System.Windows.Forms.Label lblTotal;
        private System.Windows.Forms.Label lblIva;
        private System.Windows.Forms.Label lblBase;
        private System.Windows.Forms.Label lblTotalT;
        private System.Windows.Forms.Label lblIvaT;
        private System.Windows.Forms.Label lblBaseT;
        private System.Windows.Forms.Button btnGuardar;
        private System.Windows.Forms.Button btnCancelar;
    }
}
