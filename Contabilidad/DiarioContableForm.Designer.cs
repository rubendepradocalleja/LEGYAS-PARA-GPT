// DiarioContableForm.Designer.cs
namespace LEGYAS
{
    partial class DiarioContableForm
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
            this.btnIvaSoportado = new System.Windows.Forms.Button();
            this.btnIvaRepercutido = new System.Windows.Forms.Button();
            this.btnRegenerarSaldos = new System.Windows.Forms.Button();
            this.btnPlanCuentas = new System.Windows.Forms.Button();
            this.btnAsientoManual = new System.Windows.Forms.Button();
            this.lblTotal = new System.Windows.Forms.Label();
            this.btnCerrar = new System.Windows.Forms.Button();
            this.btnAbrir = new System.Windows.Forms.Button();
            this.btnBuscar = new System.Windows.Forms.Button();
            this.txtBuscar = new System.Windows.Forms.TextBox();
            this.dtpHasta = new System.Windows.Forms.DateTimePicker();
            this.lblHasta = new System.Windows.Forms.Label();
            this.dtpDesde = new System.Windows.Forms.DateTimePicker();
            this.lblDesde = new System.Windows.Forms.Label();
            this.btnSemana = new System.Windows.Forms.Button();
            this.btnHoy = new System.Windows.Forms.Button();
            this.dgvDiario = new System.Windows.Forms.DataGridView();
            this.panelTop.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvDiario)).BeginInit();
            this.SuspendLayout();
            // 
            // panelTop
            // 
            this.panelTop.Controls.Add(this.btnIvaSoportado);
            this.panelTop.Controls.Add(this.btnIvaRepercutido);
            this.panelTop.Controls.Add(this.btnRegenerarSaldos);
            this.panelTop.Controls.Add(this.btnPlanCuentas);
            this.panelTop.Controls.Add(this.btnAsientoManual);
            this.panelTop.Controls.Add(this.lblTotal);
            this.panelTop.Controls.Add(this.btnCerrar);
            this.panelTop.Controls.Add(this.btnAbrir);
            this.panelTop.Controls.Add(this.btnBuscar);
            this.panelTop.Controls.Add(this.txtBuscar);
            this.panelTop.Controls.Add(this.dtpHasta);
            this.panelTop.Controls.Add(this.lblHasta);
            this.panelTop.Controls.Add(this.dtpDesde);
            this.panelTop.Controls.Add(this.lblDesde);
            this.panelTop.Controls.Add(this.btnSemana);
            this.panelTop.Controls.Add(this.btnHoy);
            this.panelTop.Dock = System.Windows.Forms.DockStyle.Top;
            this.panelTop.Location = new System.Drawing.Point(0, 0);
            this.panelTop.Name = "panelTop";
            this.panelTop.Size = new System.Drawing.Size(1472, 81);
            this.panelTop.TabIndex = 2;
            // 
            // btnIvaSoportado
            // 
            this.btnIvaSoportado.Anchor = System.Windows.Forms.AnchorStyles.Right;
            this.btnIvaSoportado.Location = new System.Drawing.Point(2477, 45);
            this.btnIvaSoportado.Name = "btnIvaSoportado";
            this.btnIvaSoportado.Size = new System.Drawing.Size(126, 28);
            this.btnIvaSoportado.TabIndex = 15;
            this.btnIvaSoportado.Text = "IVA soportado";
            this.btnIvaSoportado.UseVisualStyleBackColor = true;
            // 
            // btnIvaRepercutido
            // 
            this.btnIvaRepercutido.Anchor = System.Windows.Forms.AnchorStyles.Right;
            this.btnIvaRepercutido.Location = new System.Drawing.Point(2345, 45);
            this.btnIvaRepercutido.Name = "btnIvaRepercutido";
            this.btnIvaRepercutido.Size = new System.Drawing.Size(126, 28);
            this.btnIvaRepercutido.TabIndex = 14;
            this.btnIvaRepercutido.Text = "IVA repercutido";
            this.btnIvaRepercutido.UseVisualStyleBackColor = true;
            // 
            // btnRegenerarSaldos
            // 
            this.btnRegenerarSaldos.Location = new System.Drawing.Point(743, 42);
            this.btnRegenerarSaldos.Name = "btnRegenerarSaldos";
            this.btnRegenerarSaldos.Size = new System.Drawing.Size(139, 28);
            this.btnRegenerarSaldos.TabIndex = 13;
            this.btnRegenerarSaldos.Text = "Regenerar saldos";
            this.btnRegenerarSaldos.UseVisualStyleBackColor = true;
            // 
            // btnPlanCuentas
            // 
            this.btnPlanCuentas.Location = new System.Drawing.Point(617, 42);
            this.btnPlanCuentas.Name = "btnPlanCuentas";
            this.btnPlanCuentas.Size = new System.Drawing.Size(119, 28);
            this.btnPlanCuentas.TabIndex = 12;
            this.btnPlanCuentas.Text = "Plan cuentas";
            this.btnPlanCuentas.UseVisualStyleBackColor = true;
            // 
            // btnAsientoManual
            // 
            this.btnAsientoManual.Location = new System.Drawing.Point(485, 42);
            this.btnAsientoManual.Name = "btnAsientoManual";
            this.btnAsientoManual.Size = new System.Drawing.Size(126, 28);
            this.btnAsientoManual.TabIndex = 11;
            this.btnAsientoManual.Text = "Asiento manual";
            this.btnAsientoManual.UseVisualStyleBackColor = true;
            // 
            // lblTotal
            // 
            this.lblTotal.AutoSize = true;
            this.lblTotal.Location = new System.Drawing.Point(14, 47);
            this.lblTotal.Name = "lblTotal";
            this.lblTotal.Size = new System.Drawing.Size(60, 16);
            this.lblTotal.TabIndex = 10;
            this.lblTotal.Text = "Líneas: 0";
            // 
            // btnCerrar
            // 
            this.btnCerrar.Anchor = System.Windows.Forms.AnchorStyles.Right;
            this.btnCerrar.Location = new System.Drawing.Point(2610, 12);
            this.btnCerrar.Name = "btnCerrar";
            this.btnCerrar.Size = new System.Drawing.Size(91, 28);
            this.btnCerrar.TabIndex = 9;
            this.btnCerrar.Text = "Cerrar";
            this.btnCerrar.UseVisualStyleBackColor = true;
            // 
            // btnAbrir
            // 
            this.btnAbrir.Location = new System.Drawing.Point(951, 9);
            this.btnAbrir.Name = "btnAbrir";
            this.btnAbrir.Size = new System.Drawing.Size(80, 28);
            this.btnAbrir.TabIndex = 8;
            this.btnAbrir.Text = "Abrir";
            this.btnAbrir.UseVisualStyleBackColor = true;
            // 
            // btnBuscar
            // 
            this.btnBuscar.Location = new System.Drawing.Point(864, 9);
            this.btnBuscar.Name = "btnBuscar";
            this.btnBuscar.Size = new System.Drawing.Size(80, 28);
            this.btnBuscar.TabIndex = 7;
            this.btnBuscar.Text = "Buscar";
            this.btnBuscar.UseVisualStyleBackColor = true;
            // 
            // txtBuscar
            // 
            this.txtBuscar.Location = new System.Drawing.Point(485, 11);
            this.txtBuscar.Name = "txtBuscar";
            this.txtBuscar.Size = new System.Drawing.Size(372, 22);
            this.txtBuscar.TabIndex = 6;
            // 
            // dtpHasta
            // 
            this.dtpHasta.Format = System.Windows.Forms.DateTimePickerFormat.Short;
            this.dtpHasta.Location = new System.Drawing.Point(309, 11);
            this.dtpHasta.Name = "dtpHasta";
            this.dtpHasta.Size = new System.Drawing.Size(125, 22);
            this.dtpHasta.TabIndex = 3;
            // 
            // lblHasta
            // 
            this.lblHasta.AutoSize = true;
            this.lblHasta.Location = new System.Drawing.Point(258, 14);
            this.lblHasta.Name = "lblHasta";
            this.lblHasta.Size = new System.Drawing.Size(46, 16);
            this.lblHasta.TabIndex = 2;
            this.lblHasta.Text = "Hasta:";
            // 
            // dtpDesde
            // 
            this.dtpDesde.Format = System.Windows.Forms.DateTimePickerFormat.Short;
            this.dtpDesde.Location = new System.Drawing.Point(105, 11);
            this.dtpDesde.Name = "dtpDesde";
            this.dtpDesde.Size = new System.Drawing.Size(125, 22);
            this.dtpDesde.TabIndex = 1;
            // 
            // lblDesde
            // 
            this.lblDesde.AutoSize = true;
            this.lblDesde.Location = new System.Drawing.Point(14, 14);
            this.lblDesde.Name = "lblDesde";
            this.lblDesde.Size = new System.Drawing.Size(51, 16);
            this.lblDesde.TabIndex = 0;
            this.lblDesde.Text = "Desde:";
            // 
            // btnSemana
            // 
            this.btnSemana.Location = new System.Drawing.Point(441, 9);
            this.btnSemana.Name = "btnSemana";
            this.btnSemana.Size = new System.Drawing.Size(37, 28);
            this.btnSemana.TabIndex = 5;
            this.btnSemana.Text = "S";
            this.btnSemana.UseVisualStyleBackColor = true;
            this.btnSemana.Click += new System.EventHandler(this.btnSemana_Click);
            // 
            // btnHoy
            // 
            this.btnHoy.Location = new System.Drawing.Point(398, 9);
            this.btnHoy.Name = "btnHoy";
            this.btnHoy.Size = new System.Drawing.Size(37, 28);
            this.btnHoy.TabIndex = 4;
            this.btnHoy.Text = "H";
            this.btnHoy.UseVisualStyleBackColor = true;
            // 
            // dgvDiario
            // 
            this.dgvDiario.AllowUserToAddRows = false;
            this.dgvDiario.AllowUserToDeleteRows = false;
            this.dgvDiario.ColumnHeadersHeight = 29;
            this.dgvDiario.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvDiario.Location = new System.Drawing.Point(0, 81);
            this.dgvDiario.MultiSelect = false;
            this.dgvDiario.Name = "dgvDiario";
            this.dgvDiario.ReadOnly = true;
            this.dgvDiario.RowHeadersVisible = false;
            this.dgvDiario.RowHeadersWidth = 51;
            this.dgvDiario.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvDiario.Size = new System.Drawing.Size(1472, 644);
            this.dgvDiario.TabIndex = 1;
            // 
            // DiarioContableForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1472, 725);
            this.Controls.Add(this.dgvDiario);
            this.Controls.Add(this.panelTop);
            this.Name = "DiarioContableForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Diario contable";
            this.panelTop.ResumeLayout(false);
            this.panelTop.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvDiario)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel panelTop;
        private System.Windows.Forms.Label lblTotal;
        private System.Windows.Forms.Button btnCerrar;
        private System.Windows.Forms.Button btnAbrir;
        private System.Windows.Forms.Button btnBuscar;
        private System.Windows.Forms.TextBox txtBuscar;
        private System.Windows.Forms.DateTimePicker dtpHasta;
        private System.Windows.Forms.Label lblHasta;
        private System.Windows.Forms.DateTimePicker dtpDesde;
        private System.Windows.Forms.Label lblDesde;
        private System.Windows.Forms.Button btnSemana;
        private System.Windows.Forms.Button btnHoy;
        private System.Windows.Forms.DataGridView dgvDiario;
        private System.Windows.Forms.Button btnAsientoManual;
        private System.Windows.Forms.Button btnPlanCuentas;
        private System.Windows.Forms.Button btnRegenerarSaldos;
        private System.Windows.Forms.Button btnIvaRepercutido;
        private System.Windows.Forms.Button btnIvaSoportado;
    }
}
