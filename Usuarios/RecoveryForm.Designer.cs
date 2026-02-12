namespace LEGYAS
{
    partial class RecoveryForm
    {
        private System.ComponentModel.IContainer components = null;

        private System.Windows.Forms.Label lblTitulo;
        private System.Windows.Forms.Label lblInfo;
        private System.Windows.Forms.Label lblCodigo;
        private System.Windows.Forms.TextBox txtCodigo;
        private System.Windows.Forms.Button btnVerificar;

        private System.Windows.Forms.Panel pnlReset;
        private System.Windows.Forms.Label lblUsuario;
        private System.Windows.Forms.ComboBox cboUsuario;
        private System.Windows.Forms.Label lblNueva1;
        private System.Windows.Forms.TextBox txtNueva1;
        private System.Windows.Forms.Label lblNueva2;
        private System.Windows.Forms.TextBox txtNueva2;
        private System.Windows.Forms.Button btnReset;

        private System.Windows.Forms.Button btnCerrar;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
                components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.lblTitulo = new System.Windows.Forms.Label();
            this.lblInfo = new System.Windows.Forms.Label();
            this.lblCodigo = new System.Windows.Forms.Label();
            this.txtCodigo = new System.Windows.Forms.TextBox();
            this.btnVerificar = new System.Windows.Forms.Button();
            this.pnlReset = new System.Windows.Forms.Panel();
            this.lblUsuario = new System.Windows.Forms.Label();
            this.cboUsuario = new System.Windows.Forms.ComboBox();
            this.lblNueva1 = new System.Windows.Forms.Label();
            this.txtNueva1 = new System.Windows.Forms.TextBox();
            this.lblNueva2 = new System.Windows.Forms.Label();
            this.txtNueva2 = new System.Windows.Forms.TextBox();
            this.btnReset = new System.Windows.Forms.Button();
            this.btnCerrar = new System.Windows.Forms.Button();
            this.pnlReset.SuspendLayout();
            this.SuspendLayout();
            // 
            // lblTitulo
            // 
            this.lblTitulo.AutoSize = true;
            this.lblTitulo.Font = new System.Drawing.Font("Segoe UI", 11F, System.Drawing.FontStyle.Bold);
            this.lblTitulo.Location = new System.Drawing.Point(16, 14);
            this.lblTitulo.Name = "lblTitulo";
            this.lblTitulo.Size = new System.Drawing.Size(252, 20);
            this.lblTitulo.TabIndex = 0;
            this.lblTitulo.Text = "Recuperación (código maestro)";
            // 
            // lblInfo
            // 
            this.lblInfo.Location = new System.Drawing.Point(17, 40);
            this.lblInfo.Name = "lblInfo";
            this.lblInfo.Size = new System.Drawing.Size(520, 34);
            this.lblInfo.TabIndex = 1;
            this.lblInfo.Text = "-";
            // 
            // lblCodigo
            // 
            this.lblCodigo.AutoSize = true;
            this.lblCodigo.Location = new System.Drawing.Point(17, 82);
            this.lblCodigo.Name = "lblCodigo";
            this.lblCodigo.Size = new System.Drawing.Size(150, 15);
            this.lblCodigo.TabIndex = 2;
            this.lblCodigo.Text = "Código de recuperación:";
            // 
            // txtCodigo
            // 
            this.txtCodigo.Location = new System.Drawing.Point(173, 78);
            this.txtCodigo.Name = "txtCodigo";
            this.txtCodigo.PasswordChar = '●';
            this.txtCodigo.Size = new System.Drawing.Size(230, 23);
            this.txtCodigo.TabIndex = 3;
            // 
            // btnVerificar
            // 
            this.btnVerificar.Location = new System.Drawing.Point(409, 77);
            this.btnVerificar.Name = "btnVerificar";
            this.btnVerificar.Size = new System.Drawing.Size(90, 25);
            this.btnVerificar.TabIndex = 4;
            this.btnVerificar.Text = "Verificar";
            this.btnVerificar.UseVisualStyleBackColor = true;
            this.btnVerificar.Click += new System.EventHandler(this.btnVerificar_Click);
            // 
            // pnlReset
            // 
            this.pnlReset.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.pnlReset.Controls.Add(this.btnReset);
            this.pnlReset.Controls.Add(this.txtNueva2);
            this.pnlReset.Controls.Add(this.lblNueva2);
            this.pnlReset.Controls.Add(this.txtNueva1);
            this.pnlReset.Controls.Add(this.lblNueva1);
            this.pnlReset.Controls.Add(this.cboUsuario);
            this.pnlReset.Controls.Add(this.lblUsuario);
            this.pnlReset.Location = new System.Drawing.Point(20, 116);
            this.pnlReset.Name = "pnlReset";
            this.pnlReset.Size = new System.Drawing.Size(517, 145);
            this.pnlReset.TabIndex = 5;
            // 
            // lblUsuario
            // 
            this.lblUsuario.AutoSize = true;
            this.lblUsuario.Location = new System.Drawing.Point(12, 14);
            this.lblUsuario.Name = "lblUsuario";
            this.lblUsuario.Size = new System.Drawing.Size(51, 15);
            this.lblUsuario.TabIndex = 0;
            this.lblUsuario.Text = "Usuario:";
            // 
            // cboUsuario
            // 
            this.cboUsuario.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboUsuario.FormattingEnabled = true;
            this.cboUsuario.Location = new System.Drawing.Point(140, 10);
            this.cboUsuario.Name = "cboUsuario";
            this.cboUsuario.Size = new System.Drawing.Size(250, 23);
            this.cboUsuario.TabIndex = 1;
            // 
            // lblNueva1
            // 
            this.lblNueva1.AutoSize = true;
            this.lblNueva1.Location = new System.Drawing.Point(12, 52);
            this.lblNueva1.Name = "lblNueva1";
            this.lblNueva1.Size = new System.Drawing.Size(106, 15);
            this.lblNueva1.TabIndex = 2;
            this.lblNueva1.Text = "Nueva contraseña:";
            // 
            // txtNueva1
            // 
            this.txtNueva1.Location = new System.Drawing.Point(140, 48);
            this.txtNueva1.Name = "txtNueva1";
            this.txtNueva1.PasswordChar = '●';
            this.txtNueva1.Size = new System.Drawing.Size(250, 23);
            this.txtNueva1.TabIndex = 3;
            // 
            // lblNueva2
            // 
            this.lblNueva2.AutoSize = true;
            this.lblNueva2.Location = new System.Drawing.Point(12, 86);
            this.lblNueva2.Name = "lblNueva2";
            this.lblNueva2.Size = new System.Drawing.Size(121, 15);
            this.lblNueva2.TabIndex = 4;
            this.lblNueva2.Text = "Repetir contraseña:";
            // 
            // txtNueva2
            // 
            this.txtNueva2.Location = new System.Drawing.Point(140, 82);
            this.txtNueva2.Name = "txtNueva2";
            this.txtNueva2.PasswordChar = '●';
            this.txtNueva2.Size = new System.Drawing.Size(250, 23);
            this.txtNueva2.TabIndex = 5;
            // 
            // btnReset
            // 
            this.btnReset.Location = new System.Drawing.Point(400, 108);
            this.btnReset.Name = "btnReset";
            this.btnReset.Size = new System.Drawing.Size(102, 28);
            this.btnReset.TabIndex = 6;
            this.btnReset.Text = "Resetear";
            this.btnReset.UseVisualStyleBackColor = true;
            this.btnReset.Click += new System.EventHandler(this.btnReset_Click);
            // 
            // btnCerrar
            // 
            this.btnCerrar.Location = new System.Drawing.Point(447, 270);
            this.btnCerrar.Name = "btnCerrar";
            this.btnCerrar.Size = new System.Drawing.Size(90, 28);
            this.btnCerrar.TabIndex = 6;
            this.btnCerrar.Text = "Cerrar";
            this.btnCerrar.UseVisualStyleBackColor = true;
            this.btnCerrar.Click += new System.EventHandler(this.btnCerrar_Click);
            // 
            // RecoveryForm
            // 
            this.AcceptButton = this.btnVerificar;
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(560, 312);
            this.Controls.Add(this.btnCerrar);
            this.Controls.Add(this.pnlReset);
            this.Controls.Add(this.btnVerificar);
            this.Controls.Add(this.txtCodigo);
            this.Controls.Add(this.lblCodigo);
            this.Controls.Add(this.lblInfo);
            this.Controls.Add(this.lblTitulo);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "RecoveryForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Recuperación";
            this.pnlReset.ResumeLayout(false);
            this.pnlReset.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}
