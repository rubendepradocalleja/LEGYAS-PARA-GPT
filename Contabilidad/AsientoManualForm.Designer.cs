// AsientoManualForm.Designer.cs
namespace LEGYAS
{
    partial class AsientoManualForm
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
            this.panelTop = new System.Windows.Forms.Panel();
            this.lblCuadreLabel = new System.Windows.Forms.Label();
            this.lblCuadre = new System.Windows.Forms.Label();
            this.lblHaberLabel = new System.Windows.Forms.Label();
            this.lblHaber = new System.Windows.Forms.Label();
            this.lblDebeLabel = new System.Windows.Forms.Label();
            this.lblDebe = new System.Windows.Forms.Label();
            this.txtConcepto = new System.Windows.Forms.TextBox();
            this.lblConcepto = new System.Windows.Forms.Label();
            this.dtFecha = new System.Windows.Forms.DateTimePicker();
            this.lblFecha = new System.Windows.Forms.Label();
            this.grid = new System.Windows.Forms.DataGridView();
            this.panelBottom = new System.Windows.Forms.Panel();
            this.btnCancelar = new System.Windows.Forms.Button();
            this.btnGuardar = new System.Windows.Forms.Button();
            this.panelTop.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.grid)).BeginInit();
            this.panelBottom.SuspendLayout();
            this.SuspendLayout();
            // 
            // panelTop
            // 
            this.panelTop.Controls.Add(this.lblCuadreLabel);
            this.panelTop.Controls.Add(this.lblCuadre);
            this.panelTop.Controls.Add(this.lblHaberLabel);
            this.panelTop.Controls.Add(this.lblHaber);
            this.panelTop.Controls.Add(this.lblDebeLabel);
            this.panelTop.Controls.Add(this.lblDebe);
            this.panelTop.Controls.Add(this.txtConcepto);
            this.panelTop.Controls.Add(this.lblConcepto);
            this.panelTop.Controls.Add(this.dtFecha);
            this.panelTop.Controls.Add(this.lblFecha);
            this.panelTop.Dock = System.Windows.Forms.DockStyle.Top;
            this.panelTop.Height = 64;
            this.panelTop.Name = "panelTop";
            // 
            // lblCuadreLabel
            // 
            this.lblCuadreLabel.AutoSize = true;
            this.lblCuadreLabel.Location = new System.Drawing.Point(646, 40);
            this.lblCuadreLabel.Name = "lblCuadreLabel";
            this.lblCuadreLabel.Size = new System.Drawing.Size(49, 15);
            this.lblCuadreLabel.TabIndex = 9;
            this.lblCuadreLabel.Text = "Cuadre:";
            // 
            // lblCuadre
            // 
            this.lblCuadre.AutoSize = true;
            this.lblCuadre.Location = new System.Drawing.Point(701, 40);
            this.lblCuadre.Name = "lblCuadre";
            this.lblCuadre.Size = new System.Drawing.Size(28, 15);
            this.lblCuadre.TabIndex = 8;
            this.lblCuadre.Text = "0.00";
            // 
            // lblHaberLabel
            // 
            this.lblHaberLabel.AutoSize = true;
            this.lblHaberLabel.Location = new System.Drawing.Point(488, 40);
            this.lblHaberLabel.Name = "lblHaberLabel";
            this.lblHaberLabel.Size = new System.Drawing.Size(43, 15);
            this.lblHaberLabel.TabIndex = 7;
            this.lblHaberLabel.Text = "Haber:";
            // 
            // lblHaber
            // 
            this.lblHaber.AutoSize = true;
            this.lblHaber.Location = new System.Drawing.Point(537, 40);
            this.lblHaber.Name = "lblHaber";
            this.lblHaber.Size = new System.Drawing.Size(28, 15);
            this.lblHaber.TabIndex = 6;
            this.lblHaber.Text = "0.00";
            // 
            // lblDebeLabel
            // 
            this.lblDebeLabel.AutoSize = true;
            this.lblDebeLabel.Location = new System.Drawing.Point(336, 40);
            this.lblDebeLabel.Name = "lblDebeLabel";
            this.lblDebeLabel.Size = new System.Drawing.Size(37, 15);
            this.lblDebeLabel.TabIndex = 5;
            this.lblDebeLabel.Text = "Debe:";
            // 
            // lblDebe
            // 
            this.lblDebe.AutoSize = true;
            this.lblDebe.Location = new System.Drawing.Point(379, 40);
            this.lblDebe.Name = "lblDebe";
            this.lblDebe.Size = new System.Drawing.Size(28, 15);
            this.lblDebe.TabIndex = 4;
            this.lblDebe.Text = "0.00";
            // 
            // txtConcepto
            // 
            this.txtConcepto.Location = new System.Drawing.Point(336, 10);
            this.txtConcepto.Name = "txtConcepto";
            this.txtConcepto.Size = new System.Drawing.Size(393, 23);
            this.txtConcepto.TabIndex = 3;
            // 
            // lblConcepto
            // 
            this.lblConcepto.AutoSize = true;
            this.lblConcepto.Location = new System.Drawing.Point(270, 13);
            this.lblConcepto.Name = "lblConcepto";
            this.lblConcepto.Size = new System.Drawing.Size(60, 15);
            this.lblConcepto.TabIndex = 2;
            this.lblConcepto.Text = "Concepto:";
            // 
            // dtFecha
            // 
            this.dtFecha.Format = System.Windows.Forms.DateTimePickerFormat.Short;
            this.dtFecha.Location = new System.Drawing.Point(57, 10);
            this.dtFecha.Name = "dtFecha";
            this.dtFecha.Size = new System.Drawing.Size(110, 23);
            this.dtFecha.TabIndex = 1;
            // 
            // lblFecha
            // 
            this.lblFecha.AutoSize = true;
            this.lblFecha.Location = new System.Drawing.Point(12, 13);
            this.lblFecha.Name = "lblFecha";
            this.lblFecha.Size = new System.Drawing.Size(39, 15);
            this.lblFecha.TabIndex = 0;
            this.lblFecha.Text = "Fecha:";
            // 
            // grid
            // 
            this.grid.Dock = System.Windows.Forms.DockStyle.Fill;
            this.grid.Location = new System.Drawing.Point(0, 64);
            this.grid.Name = "grid";
            this.grid.RowHeadersVisible = false;
            this.grid.Size = new System.Drawing.Size(800, 356);
            this.grid.TabIndex = 1;
            // 
            // panelBottom
            // 
            this.panelBottom.Controls.Add(this.btnCancelar);
            this.panelBottom.Controls.Add(this.btnGuardar);
            this.panelBottom.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.panelBottom.Height = 44;
            this.panelBottom.Name = "panelBottom";
            // 
            // btnCancelar
            // 
            this.btnCancelar.Anchor = System.Windows.Forms.AnchorStyles.Right;
            this.btnCancelar.Location = new System.Drawing.Point(708, 8);
            this.btnCancelar.Name = "btnCancelar";
            this.btnCancelar.Size = new System.Drawing.Size(80, 28);
            this.btnCancelar.TabIndex = 1;
            this.btnCancelar.Text = "Cancelar";
            this.btnCancelar.UseVisualStyleBackColor = true;
            // 
            // btnGuardar
            // 
            this.btnGuardar.Anchor = System.Windows.Forms.AnchorStyles.Right;
            this.btnGuardar.Location = new System.Drawing.Point(622, 8);
            this.btnGuardar.Name = "btnGuardar";
            this.btnGuardar.Size = new System.Drawing.Size(80, 28);
            this.btnGuardar.TabIndex = 0;
            this.btnGuardar.Text = "Guardar";
            this.btnGuardar.UseVisualStyleBackColor = true;
            // 
            // AsientoManualForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(800, 464);
            this.Controls.Add(this.grid);
            this.Controls.Add(this.panelBottom);
            this.Controls.Add(this.panelTop);
            this.Name = "AsientoManualForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Asiento manual";
            this.panelTop.ResumeLayout(false);
            this.panelTop.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.grid)).EndInit();
            this.panelBottom.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel panelTop;
        private System.Windows.Forms.TextBox txtConcepto;
        private System.Windows.Forms.Label lblConcepto;
        private System.Windows.Forms.DateTimePicker dtFecha;
        private System.Windows.Forms.Label lblFecha;
        private System.Windows.Forms.DataGridView grid;
        private System.Windows.Forms.Panel panelBottom;
        private System.Windows.Forms.Button btnCancelar;
        private System.Windows.Forms.Button btnGuardar;
        private System.Windows.Forms.Label lblDebeLabel;
        private System.Windows.Forms.Label lblDebe;
        private System.Windows.Forms.Label lblHaberLabel;
        private System.Windows.Forms.Label lblHaber;
        private System.Windows.Forms.Label lblCuadreLabel;
        private System.Windows.Forms.Label lblCuadre;
    }
}
