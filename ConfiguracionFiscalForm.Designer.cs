namespace LEGYAS.Facturacion
{
    partial class ConfiguracionFiscalForm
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
            this.tabMain = new System.Windows.Forms.TabControl();
            this.tabSii = new System.Windows.Forms.TabPage();
            this.grpSii = new System.Windows.Forms.GroupBox();
            this.lblSiiEntorno = new System.Windows.Forms.Label();
            this.cmbSiiEntorno = new System.Windows.Forms.ComboBox();
            this.lblSiiCert = new System.Windows.Forms.Label();
            this.txtSiiCertPath = new System.Windows.Forms.TextBox();
            this.btnSiiBuscarCert = new System.Windows.Forms.Button();
            this.lblSiiPass = new System.Windows.Forms.Label();
            this.txtSiiCertPass = new System.Windows.Forms.TextBox();

            this.tabTbai = new System.Windows.Forms.TabPage();
            this.grpTbai = new System.Windows.Forms.GroupBox();
            this.lblTbaiEntorno = new System.Windows.Forms.Label();
            this.cmbTbaiEntorno = new System.Windows.Forms.ComboBox();
            this.lblTbaiTerritorio = new System.Windows.Forms.Label();
            this.cmbTbaiTerritorio = new System.Windows.Forms.ComboBox();
            this.lblTbaiCert = new System.Windows.Forms.Label();
            this.txtTbaiCertPath = new System.Windows.Forms.TextBox();
            this.btnTbaiBuscarCert = new System.Windows.Forms.Button();
            this.lblTbaiPass = new System.Windows.Forms.Label();
            this.txtTbaiCertPass = new System.Windows.Forms.TextBox();

            this.tabLroe = new System.Windows.Forms.TabPage();
            this.grpLroe = new System.Windows.Forms.GroupBox();
            this.lblLroeRuta = new System.Windows.Forms.Label();
            this.txtLroeRutaExport = new System.Windows.Forms.TextBox();
            this.btnLroeBuscarRuta = new System.Windows.Forms.Button();

            this.btnGuardar = new System.Windows.Forms.Button();
            this.btnCancelar = new System.Windows.Forms.Button();

            this.tabMain.SuspendLayout();
            this.tabSii.SuspendLayout();
            this.grpSii.SuspendLayout();
            this.tabTbai.SuspendLayout();
            this.grpTbai.SuspendLayout();
            this.tabLroe.SuspendLayout();
            this.grpLroe.SuspendLayout();
            this.SuspendLayout();

            // 
            // ConfiguracionFiscalForm
            // 
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(780, 420);
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Configuración fiscal por empresa";
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;

            // 
            // tabMain
            // 
            this.tabMain.Controls.Add(this.tabSii);
            this.tabMain.Controls.Add(this.tabTbai);
            this.tabMain.Controls.Add(this.tabLroe);
            this.tabMain.Location = new System.Drawing.Point(12, 12);
            this.tabMain.Name = "tabMain";
            this.tabMain.SelectedIndex = 0;
            this.tabMain.Size = new System.Drawing.Size(756, 346);
            this.tabMain.TabIndex = 0;

            // 
            // tabSii
            // 
            this.tabSii.Controls.Add(this.grpSii);
            this.tabSii.Location = new System.Drawing.Point(4, 22);
            this.tabSii.Name = "tabSii";
            this.tabSii.Padding = new System.Windows.Forms.Padding(3);
            this.tabSii.Size = new System.Drawing.Size(748, 320);
            this.tabSii.TabIndex = 0;
            this.tabSii.Text = "SII";
            this.tabSii.UseVisualStyleBackColor = true;

            // 
            // grpSii
            // 
            this.grpSii.Controls.Add(this.lblSiiEntorno);
            this.grpSii.Controls.Add(this.cmbSiiEntorno);
            this.grpSii.Controls.Add(this.lblSiiCert);
            this.grpSii.Controls.Add(this.txtSiiCertPath);
            this.grpSii.Controls.Add(this.btnSiiBuscarCert);
            this.grpSii.Controls.Add(this.lblSiiPass);
            this.grpSii.Controls.Add(this.txtSiiCertPass);
            this.grpSii.Location = new System.Drawing.Point(10, 10);
            this.grpSii.Name = "grpSii";
            this.grpSii.Size = new System.Drawing.Size(726, 120);
            this.grpSii.TabIndex = 0;
            this.grpSii.TabStop = false;
            this.grpSii.Text = "SII (AEAT)";

            // lblSiiEntorno
            this.lblSiiEntorno.AutoSize = true;
            this.lblSiiEntorno.Location = new System.Drawing.Point(14, 26);
            this.lblSiiEntorno.Name = "lblSiiEntorno";
            this.lblSiiEntorno.Size = new System.Drawing.Size(47, 13);
            this.lblSiiEntorno.TabIndex = 0;
            this.lblSiiEntorno.Text = "Entorno:";

            // cmbSiiEntorno
            this.cmbSiiEntorno.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbSiiEntorno.FormattingEnabled = true;
            this.cmbSiiEntorno.Items.AddRange(new object[] { "PRUEBAS", "PRODUCCION" });
            this.cmbSiiEntorno.Location = new System.Drawing.Point(90, 22);
            this.cmbSiiEntorno.Name = "cmbSiiEntorno";
            this.cmbSiiEntorno.Size = new System.Drawing.Size(150, 21);
            this.cmbSiiEntorno.TabIndex = 1;

            // lblSiiCert
            this.lblSiiCert.AutoSize = true;
            this.lblSiiCert.Location = new System.Drawing.Point(14, 54);
            this.lblSiiCert.Name = "lblSiiCert";
            this.lblSiiCert.Size = new System.Drawing.Size(67, 13);
            this.lblSiiCert.TabIndex = 2;
            this.lblSiiCert.Text = "Certificado:";

            // txtSiiCertPath
            this.txtSiiCertPath.Location = new System.Drawing.Point(90, 50);
            this.txtSiiCertPath.Name = "txtSiiCertPath";
            this.txtSiiCertPath.Size = new System.Drawing.Size(545, 20);
            this.txtSiiCertPath.TabIndex = 3;

            // btnSiiBuscarCert
            this.btnSiiBuscarCert.Location = new System.Drawing.Point(641, 48);
            this.btnSiiBuscarCert.Name = "btnSiiBuscarCert";
            this.btnSiiBuscarCert.Size = new System.Drawing.Size(75, 23);
            this.btnSiiBuscarCert.TabIndex = 4;
            this.btnSiiBuscarCert.Text = "Examinar";
            this.btnSiiBuscarCert.UseVisualStyleBackColor = true;

            // lblSiiPass
            this.lblSiiPass.AutoSize = true;
            this.lblSiiPass.Location = new System.Drawing.Point(14, 82);
            this.lblSiiPass.Name = "lblSiiPass";
            this.lblSiiPass.Size = new System.Drawing.Size(64, 13);
            this.lblSiiPass.TabIndex = 5;
            this.lblSiiPass.Text = "Password:";

            // txtSiiCertPass
            this.txtSiiCertPass.Location = new System.Drawing.Point(90, 78);
            this.txtSiiCertPass.Name = "txtSiiCertPass";
            this.txtSiiCertPass.PasswordChar = '*';
            this.txtSiiCertPass.Size = new System.Drawing.Size(150, 20);
            this.txtSiiCertPass.TabIndex = 6;

            // 
            // tabTbai
            // 
            this.tabTbai.Controls.Add(this.grpTbai);
            this.tabTbai.Location = new System.Drawing.Point(4, 22);
            this.tabTbai.Name = "tabTbai";
            this.tabTbai.Padding = new System.Windows.Forms.Padding(3);
            this.tabTbai.Size = new System.Drawing.Size(748, 320);
            this.tabTbai.TabIndex = 1;
            this.tabTbai.Text = "TicketBAI";
            this.tabTbai.UseVisualStyleBackColor = true;

            // grpTbai
            this.grpTbai.Controls.Add(this.lblTbaiEntorno);
            this.grpTbai.Controls.Add(this.cmbTbaiEntorno);
            this.grpTbai.Controls.Add(this.lblTbaiTerritorio);
            this.grpTbai.Controls.Add(this.cmbTbaiTerritorio);
            this.grpTbai.Controls.Add(this.lblTbaiCert);
            this.grpTbai.Controls.Add(this.txtTbaiCertPath);
            this.grpTbai.Controls.Add(this.btnTbaiBuscarCert);
            this.grpTbai.Controls.Add(this.lblTbaiPass);
            this.grpTbai.Controls.Add(this.txtTbaiCertPass);
            this.grpTbai.Location = new System.Drawing.Point(10, 10);
            this.grpTbai.Name = "grpTbai";
            this.grpTbai.Size = new System.Drawing.Size(726, 150);
            this.grpTbai.TabIndex = 0;
            this.grpTbai.TabStop = false;
            this.grpTbai.Text = "TicketBAI (forales)";

            // lblTbaiEntorno
            this.lblTbaiEntorno.AutoSize = true;
            this.lblTbaiEntorno.Location = new System.Drawing.Point(14, 26);
            this.lblTbaiEntorno.Name = "lblTbaiEntorno";
            this.lblTbaiEntorno.Size = new System.Drawing.Size(47, 13);
            this.lblTbaiEntorno.TabIndex = 0;
            this.lblTbaiEntorno.Text = "Entorno:";

            // cmbTbaiEntorno
            this.cmbTbaiEntorno.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbTbaiEntorno.FormattingEnabled = true;
            this.cmbTbaiEntorno.Items.AddRange(new object[] { "PRUEBAS", "PRODUCCION" });
            this.cmbTbaiEntorno.Location = new System.Drawing.Point(90, 22);
            this.cmbTbaiEntorno.Name = "cmbTbaiEntorno";
            this.cmbTbaiEntorno.Size = new System.Drawing.Size(150, 21);
            this.cmbTbaiEntorno.TabIndex = 1;

            // lblTbaiTerritorio
            this.lblTbaiTerritorio.AutoSize = true;
            this.lblTbaiTerritorio.Location = new System.Drawing.Point(270, 26);
            this.lblTbaiTerritorio.Name = "lblTbaiTerritorio";
            this.lblTbaiTerritorio.Size = new System.Drawing.Size(54, 13);
            this.lblTbaiTerritorio.TabIndex = 2;
            this.lblTbaiTerritorio.Text = "Territorio:";

            // cmbTbaiTerritorio
            this.cmbTbaiTerritorio.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbTbaiTerritorio.FormattingEnabled = true;
            this.cmbTbaiTerritorio.Items.AddRange(new object[] { "BIZKAIA", "GIPUZKOA", "ARABA", "NAVARRA" });
            this.cmbTbaiTerritorio.Location = new System.Drawing.Point(340, 22);
            this.cmbTbaiTerritorio.Name = "cmbTbaiTerritorio";
            this.cmbTbaiTerritorio.Size = new System.Drawing.Size(150, 21);
            this.cmbTbaiTerritorio.TabIndex = 3;

            // lblTbaiCert
            this.lblTbaiCert.AutoSize = true;
            this.lblTbaiCert.Location = new System.Drawing.Point(14, 58);
            this.lblTbaiCert.Name = "lblTbaiCert";
            this.lblTbaiCert.Size = new System.Drawing.Size(67, 13);
            this.lblTbaiCert.TabIndex = 4;
            this.lblTbaiCert.Text = "Certificado:";

            // txtTbaiCertPath
            this.txtTbaiCertPath.Location = new System.Drawing.Point(90, 54);
            this.txtTbaiCertPath.Name = "txtTbaiCertPath";
            this.txtTbaiCertPath.Size = new System.Drawing.Size(545, 20);
            this.txtTbaiCertPath.TabIndex = 5;

            // btnTbaiBuscarCert
            this.btnTbaiBuscarCert.Location = new System.Drawing.Point(641, 52);
            this.btnTbaiBuscarCert.Name = "btnTbaiBuscarCert";
            this.btnTbaiBuscarCert.Size = new System.Drawing.Size(75, 23);
            this.btnTbaiBuscarCert.TabIndex = 6;
            this.btnTbaiBuscarCert.Text = "Examinar";
            this.btnTbaiBuscarCert.UseVisualStyleBackColor = true;

            // lblTbaiPass
            this.lblTbaiPass.AutoSize = true;
            this.lblTbaiPass.Location = new System.Drawing.Point(14, 88);
            this.lblTbaiPass.Name = "lblTbaiPass";
            this.lblTbaiPass.Size = new System.Drawing.Size(64, 13);
            this.lblTbaiPass.TabIndex = 7;
            this.lblTbaiPass.Text = "Password:";

            // txtTbaiCertPass
            this.txtTbaiCertPass.Location = new System.Drawing.Point(90, 84);
            this.txtTbaiCertPass.Name = "txtTbaiCertPass";
            this.txtTbaiCertPass.PasswordChar = '*';
            this.txtTbaiCertPass.Size = new System.Drawing.Size(150, 20);
            this.txtTbaiCertPass.TabIndex = 8;

            // 
            // tabLroe
            // 
            this.tabLroe.Controls.Add(this.grpLroe);
            this.tabLroe.Location = new System.Drawing.Point(4, 22);
            this.tabLroe.Name = "tabLroe";
            this.tabLroe.Padding = new System.Windows.Forms.Padding(3);
            this.tabLroe.Size = new System.Drawing.Size(748, 320);
            this.tabLroe.TabIndex = 2;
            this.tabLroe.Text = "LROE";
            this.tabLroe.UseVisualStyleBackColor = true;

            // grpLroe
            this.grpLroe.Controls.Add(this.lblLroeRuta);
            this.grpLroe.Controls.Add(this.txtLroeRutaExport);
            this.grpLroe.Controls.Add(this.btnLroeBuscarRuta);
            this.grpLroe.Location = new System.Drawing.Point(10, 10);
            this.grpLroe.Name = "grpLroe";
            this.grpLroe.Size = new System.Drawing.Size(726, 90);
            this.grpLroe.TabIndex = 0;
            this.grpLroe.TabStop = false;
            this.grpLroe.Text = "LROE (Libro Registro)";

            // lblLroeRuta
            this.lblLroeRuta.AutoSize = true;
            this.lblLroeRuta.Location = new System.Drawing.Point(14, 28);
            this.lblLroeRuta.Name = "lblLroeRuta";
            this.lblLroeRuta.Size = new System.Drawing.Size(83, 13);
            this.lblLroeRuta.TabIndex = 0;
            this.lblLroeRuta.Text = "Ruta exportación:";

            // txtLroeRutaExport
            this.txtLroeRutaExport.Location = new System.Drawing.Point(110, 24);
            this.txtLroeRutaExport.Name = "txtLroeRutaExport";
            this.txtLroeRutaExport.Size = new System.Drawing.Size(525, 20);
            this.txtLroeRutaExport.TabIndex = 1;

            // btnLroeBuscarRuta
            this.btnLroeBuscarRuta.Location = new System.Drawing.Point(641, 22);
            this.btnLroeBuscarRuta.Name = "btnLroeBuscarRuta";
            this.btnLroeBuscarRuta.Size = new System.Drawing.Size(75, 23);
            this.btnLroeBuscarRuta.TabIndex = 2;
            this.btnLroeBuscarRuta.Text = "Examinar";
            this.btnLroeBuscarRuta.UseVisualStyleBackColor = true;

            // 
            // btnGuardar
            // 
            this.btnGuardar.Location = new System.Drawing.Point(612, 370);
            this.btnGuardar.Name = "btnGuardar";
            this.btnGuardar.Size = new System.Drawing.Size(75, 28);
            this.btnGuardar.TabIndex = 1;
            this.btnGuardar.Text = "Guardar";
            this.btnGuardar.UseVisualStyleBackColor = true;

            // 
            // btnCancelar
            // 
            this.btnCancelar.Location = new System.Drawing.Point(693, 370);
            this.btnCancelar.Name = "btnCancelar";
            this.btnCancelar.Size = new System.Drawing.Size(75, 28);
            this.btnCancelar.TabIndex = 2;
            this.btnCancelar.Text = "Cancelar";
            this.btnCancelar.UseVisualStyleBackColor = true;

            // Add controls to form
            this.Controls.Add(this.tabMain);
            this.Controls.Add(this.btnGuardar);
            this.Controls.Add(this.btnCancelar);

            this.tabMain.ResumeLayout(false);
            this.tabSii.ResumeLayout(false);
            this.grpSii.ResumeLayout(false);
            this.grpSii.PerformLayout();
            this.tabTbai.ResumeLayout(false);
            this.grpTbai.ResumeLayout(false);
            this.grpTbai.PerformLayout();
            this.tabLroe.ResumeLayout(false);
            this.grpLroe.ResumeLayout(false);
            this.grpLroe.PerformLayout();
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.TabControl tabMain;
        private System.Windows.Forms.TabPage tabSii;
        private System.Windows.Forms.TabPage tabTbai;
        private System.Windows.Forms.TabPage tabLroe;

        private System.Windows.Forms.GroupBox grpSii;
        private System.Windows.Forms.Label lblSiiEntorno;
        private System.Windows.Forms.ComboBox cmbSiiEntorno;
        private System.Windows.Forms.Label lblSiiCert;
        private System.Windows.Forms.TextBox txtSiiCertPath;
        private System.Windows.Forms.Button btnSiiBuscarCert;
        private System.Windows.Forms.Label lblSiiPass;
        private System.Windows.Forms.TextBox txtSiiCertPass;

        private System.Windows.Forms.GroupBox grpTbai;
        private System.Windows.Forms.Label lblTbaiEntorno;
        private System.Windows.Forms.ComboBox cmbTbaiEntorno;
        private System.Windows.Forms.Label lblTbaiTerritorio;
        private System.Windows.Forms.ComboBox cmbTbaiTerritorio;
        private System.Windows.Forms.Label lblTbaiCert;
        private System.Windows.Forms.TextBox txtTbaiCertPath;
        private System.Windows.Forms.Button btnTbaiBuscarCert;
        private System.Windows.Forms.Label lblTbaiPass;
        private System.Windows.Forms.TextBox txtTbaiCertPass;

        private System.Windows.Forms.GroupBox grpLroe;
        private System.Windows.Forms.Label lblLroeRuta;
        private System.Windows.Forms.TextBox txtLroeRutaExport;
        private System.Windows.Forms.Button btnLroeBuscarRuta;

        private System.Windows.Forms.Button btnGuardar;
        private System.Windows.Forms.Button btnCancelar;
    }
}
