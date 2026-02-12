namespace LEGYAS
{
    partial class BackupForm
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
            this.lblTitulo = new System.Windows.Forms.Label();
            this.lblSamoa = new System.Windows.Forms.Label();
            this.txtSamoa = new System.Windows.Forms.TextBox();
            this.btnSelSamoa = new System.Windows.Forms.Button();
            this.lblBdparam = new System.Windows.Forms.Label();
            this.txtBdparam = new System.Windows.Forms.TextBox();
            this.btnSelBdparam = new System.Windows.Forms.Button();
            this.lblDestino = new System.Windows.Forms.Label();
            this.txtDestino = new System.Windows.Forms.TextBox();
            this.btnSelDestino = new System.Windows.Forms.Button();
            this.btnCrearBackup = new System.Windows.Forms.Button();
            this.btnCerrar = new System.Windows.Forms.Button();
            this.txtLog = new System.Windows.Forms.TextBox();
            this.lblLog = new System.Windows.Forms.Label();
            this.SuspendLayout();
            // 
            // lblTitulo
            // 
            this.lblTitulo.AutoSize = true;
            this.lblTitulo.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold);
            this.lblTitulo.Location = new System.Drawing.Point(18, 11);
            this.lblTitulo.Name = "lblTitulo";
            this.lblTitulo.Size = new System.Drawing.Size(202, 28);
            this.lblTitulo.TabIndex = 0;
            this.lblTitulo.Text = "Copias de seguridad";
            // 
            // lblSamoa
            // 
            this.lblSamoa.AutoSize = true;
            this.lblSamoa.Location = new System.Drawing.Point(20, 45);
            this.lblSamoa.Name = "lblSamoa";
            this.lblSamoa.Size = new System.Drawing.Size(88, 16);
            this.lblSamoa.TabIndex = 1;
            this.lblSamoa.Text = "SAMOA.MDB";
            // 
            // txtSamoa
            // 
            this.txtSamoa.Location = new System.Drawing.Point(20, 63);
            this.txtSamoa.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.txtSamoa.Name = "txtSamoa";
            this.txtSamoa.Size = new System.Drawing.Size(700, 22);
            this.txtSamoa.TabIndex = 2;
            // 
            // btnSelSamoa
            // 
            this.btnSelSamoa.Location = new System.Drawing.Point(728, 63);
            this.btnSelSamoa.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnSelSamoa.Name = "btnSelSamoa";
            this.btnSelSamoa.Size = new System.Drawing.Size(43, 22);
            this.btnSelSamoa.TabIndex = 3;
            this.btnSelSamoa.Text = "...";
            this.btnSelSamoa.UseVisualStyleBackColor = true;
            // 
            // lblBdparam
            // 
            this.lblBdparam.AutoSize = true;
            this.lblBdparam.Location = new System.Drawing.Point(20, 94);
            this.lblBdparam.Name = "lblBdparam";
            this.lblBdparam.Size = new System.Drawing.Size(107, 16);
            this.lblBdparam.TabIndex = 4;
            this.lblBdparam.Text = "BDPARAM.MDB";
            // 
            // txtBdparam
            // 
            this.txtBdparam.Location = new System.Drawing.Point(20, 113);
            this.txtBdparam.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.txtBdparam.Name = "txtBdparam";
            this.txtBdparam.Size = new System.Drawing.Size(700, 22);
            this.txtBdparam.TabIndex = 5;
            // 
            // btnSelBdparam
            // 
            this.btnSelBdparam.Location = new System.Drawing.Point(728, 113);
            this.btnSelBdparam.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnSelBdparam.Name = "btnSelBdparam";
            this.btnSelBdparam.Size = new System.Drawing.Size(43, 22);
            this.btnSelBdparam.TabIndex = 6;
            this.btnSelBdparam.Text = "...";
            this.btnSelBdparam.UseVisualStyleBackColor = true;
            // 
            // lblDestino
            // 
            this.lblDestino.AutoSize = true;
            this.lblDestino.Location = new System.Drawing.Point(20, 144);
            this.lblDestino.Name = "lblDestino";
            this.lblDestino.Size = new System.Drawing.Size(157, 16);
            this.lblDestino.TabIndex = 7;
            this.lblDestino.Text = "Carpeta destino backups";
            // 
            // txtDestino
            // 
            this.txtDestino.Location = new System.Drawing.Point(20, 162);
            this.txtDestino.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.txtDestino.Name = "txtDestino";
            this.txtDestino.Size = new System.Drawing.Size(700, 22);
            this.txtDestino.TabIndex = 8;
            // 
            // btnSelDestino
            // 
            this.btnSelDestino.Location = new System.Drawing.Point(728, 162);
            this.btnSelDestino.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnSelDestino.Name = "btnSelDestino";
            this.btnSelDestino.Size = new System.Drawing.Size(43, 22);
            this.btnSelDestino.TabIndex = 9;
            this.btnSelDestino.Text = "...";
            this.btnSelDestino.UseVisualStyleBackColor = true;
            // 
            // btnCrearBackup
            // 
            this.btnCrearBackup.Location = new System.Drawing.Point(20, 198);
            this.btnCrearBackup.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnCrearBackup.Name = "btnCrearBackup";
            this.btnCrearBackup.Size = new System.Drawing.Size(180, 27);
            this.btnCrearBackup.TabIndex = 10;
            this.btnCrearBackup.Text = "Crear copia ahora";
            this.btnCrearBackup.UseVisualStyleBackColor = true;
            // 
            // btnCerrar
            // 
            this.btnCerrar.Location = new System.Drawing.Point(580, 198);
            this.btnCerrar.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnCerrar.Name = "btnCerrar";
            this.btnCerrar.Size = new System.Drawing.Size(180, 27);
            this.btnCerrar.TabIndex = 11;
            this.btnCerrar.Text = "Cerrar";
            this.btnCerrar.UseVisualStyleBackColor = true;
            // 
            // txtLog
            // 
            this.txtLog.Location = new System.Drawing.Point(20, 260);
            this.txtLog.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.txtLog.Multiline = true;
            this.txtLog.Name = "txtLog";
            this.txtLog.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txtLog.Size = new System.Drawing.Size(740, 145);
            this.txtLog.TabIndex = 13;
            // 
            // lblLog
            // 
            this.lblLog.AutoSize = true;
            this.lblLog.Location = new System.Drawing.Point(20, 242);
            this.lblLog.Name = "lblLog";
            this.lblLog.Size = new System.Drawing.Size(30, 16);
            this.lblLog.TabIndex = 12;
            this.lblLog.Text = "Log";
            // 
            // BackupForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(825, 425);
            this.Controls.Add(this.txtLog);
            this.Controls.Add(this.lblLog);
            this.Controls.Add(this.btnCerrar);
            this.Controls.Add(this.btnCrearBackup);
            this.Controls.Add(this.btnSelDestino);
            this.Controls.Add(this.txtDestino);
            this.Controls.Add(this.lblDestino);
            this.Controls.Add(this.btnSelBdparam);
            this.Controls.Add(this.txtBdparam);
            this.Controls.Add(this.lblBdparam);
            this.Controls.Add(this.btnSelSamoa);
            this.Controls.Add(this.txtSamoa);
            this.Controls.Add(this.lblSamoa);
            this.Controls.Add(this.lblTitulo);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "BackupForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Copias de seguridad";
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Label lblTitulo;
        private System.Windows.Forms.Label lblSamoa;
        private System.Windows.Forms.TextBox txtSamoa;
        private System.Windows.Forms.Button btnSelSamoa;
        private System.Windows.Forms.Label lblBdparam;
        private System.Windows.Forms.TextBox txtBdparam;
        private System.Windows.Forms.Button btnSelBdparam;
        private System.Windows.Forms.Label lblDestino;
        private System.Windows.Forms.TextBox txtDestino;
        private System.Windows.Forms.Button btnSelDestino;
        private System.Windows.Forms.Button btnCrearBackup;
        private System.Windows.Forms.Button btnCerrar;
        private System.Windows.Forms.TextBox txtLog;
        private System.Windows.Forms.Label lblLog;
    }
}
