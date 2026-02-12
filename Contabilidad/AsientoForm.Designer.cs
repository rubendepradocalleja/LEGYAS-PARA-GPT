namespace LEGYAS
{
    partial class AsientoForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.lblTitulo = new System.Windows.Forms.Label();
            this.lblNumeroT = new System.Windows.Forms.Label();
            this.lblFechaT = new System.Windows.Forms.Label();
            this.lblConceptoT = new System.Windows.Forms.Label();
            this.lblNumero = new System.Windows.Forms.Label();
            this.lblFecha = new System.Windows.Forms.Label();
            this.lblConcepto = new System.Windows.Forms.Label();
            this.dgvApuntes = new System.Windows.Forms.DataGridView();
            this.btnCerrar = new System.Windows.Forms.Button();
            this.lblDebeT = new System.Windows.Forms.Label();
            this.lblHaberT = new System.Windows.Forms.Label();
            this.lblDebe = new System.Windows.Forms.Label();
            this.lblHaber = new System.Windows.Forms.Label();
            ((System.ComponentModel.ISupportInitialize)(this.dgvApuntes)).BeginInit();
            this.SuspendLayout();
            // 
            // lblTitulo
            // 
            this.lblTitulo.AutoSize = true;
            this.lblTitulo.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold);
            this.lblTitulo.Location = new System.Drawing.Point(12, 9);
            this.lblTitulo.Name = "lblTitulo";
            this.lblTitulo.Size = new System.Drawing.Size(78, 28);
            this.lblTitulo.TabIndex = 0;
            this.lblTitulo.Text = "Asiento";
            // 
            // lblNumeroT
            // 
            this.lblNumeroT.AutoSize = true;
            this.lblNumeroT.Location = new System.Drawing.Point(14, 48);
            this.lblNumeroT.Name = "lblNumeroT";
            this.lblNumeroT.Size = new System.Drawing.Size(64, 20);
            this.lblNumeroT.TabIndex = 1;
            this.lblNumeroT.Text = "Número:";
            // 
            // lblFechaT
            // 
            this.lblFechaT.AutoSize = true;
            this.lblFechaT.Location = new System.Drawing.Point(220, 48);
            this.lblFechaT.Name = "lblFechaT";
            this.lblFechaT.Size = new System.Drawing.Size(48, 20);
            this.lblFechaT.TabIndex = 2;
            this.lblFechaT.Text = "Fecha:";
            // 
            // lblConceptoT
            // 
            this.lblConceptoT.AutoSize = true;
            this.lblConceptoT.Location = new System.Drawing.Point(14, 76);
            this.lblConceptoT.Name = "lblConceptoT";
            this.lblConceptoT.Size = new System.Drawing.Size(73, 20);
            this.lblConceptoT.TabIndex = 3;
            this.lblConceptoT.Text = "Concepto:";
            // 
            // lblNumero
            // 
            this.lblNumero.AutoSize = true;
            this.lblNumero.Location = new System.Drawing.Point(84, 48);
            this.lblNumero.Name = "lblNumero";
            this.lblNumero.Size = new System.Drawing.Size(0, 20);
            this.lblNumero.TabIndex = 4;
            // 
            // lblFecha
            // 
            this.lblFecha.AutoSize = true;
            this.lblFecha.Location = new System.Drawing.Point(274, 48);
            this.lblFecha.Name = "lblFecha";
            this.lblFecha.Size = new System.Drawing.Size(0, 20);
            this.lblFecha.TabIndex = 5;
            // 
            // lblConcepto
            // 
            this.lblConcepto.AutoSize = true;
            this.lblConcepto.Location = new System.Drawing.Point(93, 76);
            this.lblConcepto.Name = "lblConcepto";
            this.lblConcepto.Size = new System.Drawing.Size(0, 20);
            this.lblConcepto.TabIndex = 6;
            // 
            // dgvApuntes
            // 
            this.dgvApuntes.AllowUserToAddRows = false;
            this.dgvApuntes.AllowUserToDeleteRows = false;
            this.dgvApuntes.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvApuntes.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvApuntes.Location = new System.Drawing.Point(12, 109);
            this.dgvApuntes.MultiSelect = false;
            this.dgvApuntes.Name = "dgvApuntes";
            this.dgvApuntes.ReadOnly = true;
            this.dgvApuntes.RowHeadersWidth = 51;
            this.dgvApuntes.RowTemplate.Height = 29;
            this.dgvApuntes.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvApuntes.Size = new System.Drawing.Size(960, 380);
            this.dgvApuntes.TabIndex = 7;
            // 
            // btnCerrar
            // 
            this.btnCerrar.Location = new System.Drawing.Point(897, 505);
            this.btnCerrar.Name = "btnCerrar";
            this.btnCerrar.Size = new System.Drawing.Size(75, 29);
            this.btnCerrar.TabIndex = 12;
            this.btnCerrar.Text = "Cerrar";
            this.btnCerrar.UseVisualStyleBackColor = true;
            // 
            // lblDebeT
            // 
            this.lblDebeT.AutoSize = true;
            this.lblDebeT.Location = new System.Drawing.Point(12, 509);
            this.lblDebeT.Name = "lblDebeT";
            this.lblDebeT.Size = new System.Drawing.Size(45, 20);
            this.lblDebeT.TabIndex = 8;
            this.lblDebeT.Text = "Debe:";
            // 
            // lblHaberT
            // 
            this.lblHaberT.AutoSize = true;
            this.lblHaberT.Location = new System.Drawing.Point(220, 509);
            this.lblHaberT.Name = "lblHaberT";
            this.lblHaberT.Size = new System.Drawing.Size(52, 20);
            this.lblHaberT.TabIndex = 10;
            this.lblHaberT.Text = "Haber:";
            // 
            // lblDebe
            // 
            this.lblDebe.AutoSize = true;
            this.lblDebe.Location = new System.Drawing.Point(63, 509);
            this.lblDebe.Name = "lblDebe";
            this.lblDebe.Size = new System.Drawing.Size(0, 20);
            this.lblDebe.TabIndex = 9;
            // 
            // lblHaber
            // 
            this.lblHaber.AutoSize = true;
            this.lblHaber.Location = new System.Drawing.Point(278, 509);
            this.lblHaber.Name = "lblHaber";
            this.lblHaber.Size = new System.Drawing.Size(0, 20);
            this.lblHaber.TabIndex = 11;
            // 
            // AsientoForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(984, 546);
            this.Controls.Add(this.lblHaber);
            this.Controls.Add(this.lblHaberT);
            this.Controls.Add(this.lblDebe);
            this.Controls.Add(this.lblDebeT);
            this.Controls.Add(this.btnCerrar);
            this.Controls.Add(this.dgvApuntes);
            this.Controls.Add(this.lblConcepto);
            this.Controls.Add(this.lblFecha);
            this.Controls.Add(this.lblNumero);
            this.Controls.Add(this.lblConceptoT);
            this.Controls.Add(this.lblFechaT);
            this.Controls.Add(this.lblNumeroT);
            this.Controls.Add(this.lblTitulo);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "AsientoForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Asiento";
            ((System.ComponentModel.ISupportInitialize)(this.dgvApuntes)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Label lblTitulo;
        private System.Windows.Forms.Label lblNumeroT;
        private System.Windows.Forms.Label lblFechaT;
        private System.Windows.Forms.Label lblConceptoT;
        private System.Windows.Forms.Label lblNumero;
        private System.Windows.Forms.Label lblFecha;
        private System.Windows.Forms.Label lblConcepto;
        private System.Windows.Forms.DataGridView dgvApuntes;
        private System.Windows.Forms.Button btnCerrar;
        private System.Windows.Forms.Label lblDebeT;
        private System.Windows.Forms.Label lblDebe;
        private System.Windows.Forms.Label lblHaberT;
        private System.Windows.Forms.Label lblHaber;
    }
}
