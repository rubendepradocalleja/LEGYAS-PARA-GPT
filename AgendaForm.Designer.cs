namespace LEGYAS
{
    partial class AgendaForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.calAgenda = new System.Windows.Forms.MonthCalendar();
            this.panelRight = new System.Windows.Forms.Panel();
            this.dgvAgenda = new System.Windows.Forms.DataGridView();
            this.panelTop = new System.Windows.Forms.FlowLayoutPanel();
            this.btnHoy = new System.Windows.Forms.Button();
            this.btnMes = new System.Windows.Forms.Button();
            this.chkSemana = new System.Windows.Forms.CheckBox();
            this.chkSoloAbiertos = new System.Windows.Forms.CheckBox();
            this.chkSoloVencidos = new System.Windows.Forms.CheckBox();
            this.lblRango = new System.Windows.Forms.Label();
            this.btnAbrir = new System.Windows.Forms.Button();
            this.btnHecho = new System.Windows.Forms.Button();
            this.btnReprogramar = new System.Windows.Forms.Button();
            this.btnCerrar = new System.Windows.Forms.Button();
            this.panelRight.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvAgenda)).BeginInit();
            this.panelTop.SuspendLayout();
            this.SuspendLayout();
            // 
            // calAgenda
            // 
            this.calAgenda.CalendarDimensions = new System.Drawing.Size(1, 3);
            this.calAgenda.Dock = System.Windows.Forms.DockStyle.Left;
            this.calAgenda.Location = new System.Drawing.Point(0, 0);
            this.calAgenda.Margin = new System.Windows.Forms.Padding(9, 7, 9, 7);
            this.calAgenda.MaxSelectionCount = 1;
            this.calAgenda.Name = "calAgenda";
            this.calAgenda.TabIndex = 0;
            // 
            // panelRight
            // 
            this.panelRight.Controls.Add(this.dgvAgenda);
            this.panelRight.Controls.Add(this.panelTop);
            this.panelRight.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panelRight.Location = new System.Drawing.Point(220, 0);
            this.panelRight.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.panelRight.Name = "panelRight";
            this.panelRight.Size = new System.Drawing.Size(1229, 604);
            this.panelRight.TabIndex = 1;
            // 
            // dgvAgenda
            // 
            this.dgvAgenda.AllowUserToAddRows = false;
            this.dgvAgenda.AllowUserToDeleteRows = false;
            this.dgvAgenda.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvAgenda.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvAgenda.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvAgenda.Location = new System.Drawing.Point(0, 44);
            this.dgvAgenda.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.dgvAgenda.MultiSelect = false;
            this.dgvAgenda.Name = "dgvAgenda";
            this.dgvAgenda.ReadOnly = true;
            this.dgvAgenda.RowHeadersWidth = 51;
            this.dgvAgenda.RowTemplate.Height = 29;
            this.dgvAgenda.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvAgenda.Size = new System.Drawing.Size(1229, 560);
            this.dgvAgenda.TabIndex = 1;
            // 
            // panelTop
            // 
            this.panelTop.Controls.Add(this.btnHoy);
            this.panelTop.Controls.Add(this.btnMes);
            this.panelTop.Controls.Add(this.chkSemana);
            this.panelTop.Controls.Add(this.chkSoloAbiertos);
            this.panelTop.Controls.Add(this.chkSoloVencidos);
            this.panelTop.Controls.Add(this.lblRango);
            this.panelTop.Controls.Add(this.btnAbrir);
            this.panelTop.Controls.Add(this.btnHecho);
            this.panelTop.Controls.Add(this.btnReprogramar);
            this.panelTop.Controls.Add(this.btnCerrar);
            this.panelTop.Dock = System.Windows.Forms.DockStyle.Top;
            this.panelTop.Location = new System.Drawing.Point(0, 0);
            this.panelTop.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.panelTop.Name = "panelTop";
            this.panelTop.Padding = new System.Windows.Forms.Padding(8, 8, 8, 0);
            this.panelTop.Size = new System.Drawing.Size(1229, 44);
            this.panelTop.TabIndex = 0;
            this.panelTop.WrapContents = false;
            // 
            // btnHoy
            // 
            this.btnHoy.Location = new System.Drawing.Point(11, 10);
            this.btnHoy.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnHoy.Name = "btnHoy";
            this.btnHoy.Size = new System.Drawing.Size(56, 23);
            this.btnHoy.TabIndex = 0;
            this.btnHoy.Text = "HOY";
            this.btnHoy.UseVisualStyleBackColor = true;
            // 
            // btnMes
            // 
            this.btnMes.Location = new System.Drawing.Point(73, 10);
            this.btnMes.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnMes.Name = "btnMes";
            this.btnMes.Size = new System.Drawing.Size(56, 23);
            this.btnMes.TabIndex = 1;
            this.btnMes.Text = "MES";
            this.btnMes.UseVisualStyleBackColor = true;
            // 
            // chkSemana
            // 
            this.chkSemana.AutoSize = true;
            this.chkSemana.Location = new System.Drawing.Point(135, 10);
            this.chkSemana.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.chkSemana.Name = "chkSemana";
            this.chkSemana.Size = new System.Drawing.Size(106, 20);
            this.chkSemana.TabIndex = 2;
            this.chkSemana.Text = "Semana (l-d)";
            this.chkSemana.UseVisualStyleBackColor = true;
            // 
            // chkSoloAbiertos
            // 
            this.chkSoloAbiertos.AutoSize = true;
            this.chkSoloAbiertos.Location = new System.Drawing.Point(247, 10);
            this.chkSoloAbiertos.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.chkSoloAbiertos.Name = "chkSoloAbiertos";
            this.chkSoloAbiertos.Size = new System.Drawing.Size(79, 20);
            this.chkSoloAbiertos.TabIndex = 3;
            this.chkSoloAbiertos.Text = "Abiertos";
            this.chkSoloAbiertos.UseVisualStyleBackColor = true;
            // 
            // chkSoloVencidos
            // 
            this.chkSoloVencidos.AutoSize = true;
            this.chkSoloVencidos.Location = new System.Drawing.Point(332, 10);
            this.chkSoloVencidos.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.chkSoloVencidos.Name = "chkSoloVencidos";
            this.chkSoloVencidos.Size = new System.Drawing.Size(86, 20);
            this.chkSoloVencidos.TabIndex = 4;
            this.chkSoloVencidos.Text = "Vencidos";
            this.chkSoloVencidos.UseVisualStyleBackColor = true;
            // 
            // lblRango
            // 
            this.lblRango.AutoSize = true;
            this.lblRango.Location = new System.Drawing.Point(424, 10);
            this.lblRango.Margin = new System.Windows.Forms.Padding(3, 2, 12, 0);
            this.lblRango.Name = "lblRango";
            this.lblRango.Size = new System.Drawing.Size(0, 16);
            this.lblRango.TabIndex = 10;
            // 
            // btnAbrir
            // 
            this.btnAbrir.Location = new System.Drawing.Point(439, 10);
            this.btnAbrir.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnAbrir.Name = "btnAbrir";
            this.btnAbrir.Size = new System.Drawing.Size(120, 30);
            this.btnAbrir.TabIndex = 5;
            this.btnAbrir.Text = "Abrir";
            this.btnAbrir.UseVisualStyleBackColor = true;
            // 
            // btnHecho
            // 
            this.btnHecho.Location = new System.Drawing.Point(565, 10);
            this.btnHecho.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnHecho.Name = "btnHecho";
            this.btnHecho.Size = new System.Drawing.Size(140, 30);
            this.btnHecho.TabIndex = 6;
            this.btnHecho.Text = "Hecho";
            this.btnHecho.UseVisualStyleBackColor = true;
            // 
            // btnReprogramar
            // 
            this.btnReprogramar.Location = new System.Drawing.Point(711, 10);
            this.btnReprogramar.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnReprogramar.Name = "btnReprogramar";
            this.btnReprogramar.Size = new System.Drawing.Size(120, 30);
            this.btnReprogramar.TabIndex = 7;
            this.btnReprogramar.Text = "Reprogramar";
            this.btnReprogramar.UseVisualStyleBackColor = true;
            // 
            // btnCerrar
            // 
            this.btnCerrar.Location = new System.Drawing.Point(837, 10);
            this.btnCerrar.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnCerrar.Name = "btnCerrar";
            this.btnCerrar.Size = new System.Drawing.Size(75, 30);
            this.btnCerrar.TabIndex = 8;
            this.btnCerrar.Text = "Cerrar";
            this.btnCerrar.UseVisualStyleBackColor = true;
            // 
            // AgendaForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1449, 604);
            this.Controls.Add(this.panelRight);
            this.Controls.Add(this.calAgenda);
            this.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.Name = "AgendaForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Agenda de actuaciones";
            this.panelRight.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvAgenda)).EndInit();
            this.panelTop.ResumeLayout(false);
            this.panelTop.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.MonthCalendar calAgenda;
        private System.Windows.Forms.Panel panelRight;
        private System.Windows.Forms.DataGridView dgvAgenda;
        private System.Windows.Forms.FlowLayoutPanel panelTop;
        private System.Windows.Forms.Button btnHoy;
        private System.Windows.Forms.Button btnMes;
        private System.Windows.Forms.CheckBox chkSemana;
        private System.Windows.Forms.CheckBox chkSoloAbiertos;
        private System.Windows.Forms.CheckBox chkSoloVencidos;
        private System.Windows.Forms.Button btnAbrir;
        private System.Windows.Forms.Button btnHecho;
        private System.Windows.Forms.Button btnReprogramar;
        private System.Windows.Forms.Button btnCerrar;
        private System.Windows.Forms.Label lblRango;
    }
}
