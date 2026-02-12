using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace LEGYAS.Facturacion
{
    partial class EnviosFiscalesForm
    {
        private IContainer components = null;

        private TabControl tab;
        private TabPage tabSii;
        private TabPage tabTbai;
        private TabPage tabLroe;

        private DataGridView dgvSii;
        private DataGridView dgvTbai;
        private DataGridView dgvLroe;

        private Button btnSiiRefrescar;
        private Button btnSiiReintentar;
        private Button btnSiiMarcarEnviado;
        private Button btnSiiVerDetalle;
        private Button btnSiiVerLogs;

        private Button btnTbaiRefrescar;
        private Button btnTbaiReintentar;
        private Button btnTbaiMarcarEnviado;
        private Button btnTbaiVerDetalle;
        private Button btnTbaiVerLogs;

        private Button btnLroeRefrescar;
        private Button btnLroeExportar;
        private Button btnLroeVerDetalle;
        private Button btnLroeVerLogs;

        // Barra superior (operativa rápida)
        private Panel pnlTop;
        private Button btnProcesarTodo;
        private Button btnRefrescarTodo;
        private Button btnCancelar;
        private Button btnUltimosErrores;
        private Button btnSoporte;
        private Label lblEstado;
        private ProgressBar prg;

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
            this.tab = new System.Windows.Forms.TabControl();
            this.tabSii = new System.Windows.Forms.TabPage();
            this.btnSiiRefrescar = new System.Windows.Forms.Button();
            this.btnSiiReintentar = new System.Windows.Forms.Button();
            this.btnSiiMarcarEnviado = new System.Windows.Forms.Button();
            this.btnSiiVerDetalle = new System.Windows.Forms.Button();
            this.btnSiiVerLogs = new System.Windows.Forms.Button();
            this.dgvSii = new System.Windows.Forms.DataGridView();
            this.tabTbai = new System.Windows.Forms.TabPage();
            this.btnTbaiRefrescar = new System.Windows.Forms.Button();
            this.btnTbaiReintentar = new System.Windows.Forms.Button();
            this.btnTbaiMarcarEnviado = new System.Windows.Forms.Button();
            this.btnTbaiVerDetalle = new System.Windows.Forms.Button();
            this.btnTbaiVerLogs = new System.Windows.Forms.Button();
            this.dgvTbai = new System.Windows.Forms.DataGridView();
            this.tabLroe = new System.Windows.Forms.TabPage();
            this.btnLroeRefrescar = new System.Windows.Forms.Button();
            this.btnLroeExportar = new System.Windows.Forms.Button();
            this.btnLroeVerDetalle = new System.Windows.Forms.Button();
            this.btnLroeVerLogs = new System.Windows.Forms.Button();
            this.dgvLroe = new System.Windows.Forms.DataGridView();
            this.pnlTop = new System.Windows.Forms.Panel();
            this.btnProcesarTodo = new System.Windows.Forms.Button();
            this.btnRefrescarTodo = new System.Windows.Forms.Button();
            this.btnCancelar = new System.Windows.Forms.Button();
            this.btnUltimosErrores = new System.Windows.Forms.Button();
            this.btnSoporte = new System.Windows.Forms.Button();
            this.prg = new System.Windows.Forms.ProgressBar();
            this.lblEstado = new System.Windows.Forms.Label();
            this.tab.SuspendLayout();
            this.tabSii.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvSii)).BeginInit();
            this.tabTbai.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvTbai)).BeginInit();
            this.tabLroe.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvLroe)).BeginInit();
            this.pnlTop.SuspendLayout();
            this.SuspendLayout();
            // 
            // pnlTop
            // 
            this.pnlTop.BackColor = System.Drawing.SystemColors.Control;
            this.pnlTop.Controls.Add(this.btnProcesarTodo);
            this.pnlTop.Controls.Add(this.btnRefrescarTodo);
            this.pnlTop.Controls.Add(this.btnCancelar);
            this.pnlTop.Controls.Add(this.btnUltimosErrores);
            this.pnlTop.Controls.Add(this.btnSoporte);
            this.pnlTop.Controls.Add(this.prg);
            this.pnlTop.Controls.Add(this.lblEstado);
            this.pnlTop.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlTop.Location = new System.Drawing.Point(0, 0);
            this.pnlTop.Name = "pnlTop";
            this.pnlTop.Padding = new System.Windows.Forms.Padding(8);
            this.pnlTop.Size = new System.Drawing.Size(980, 44);
            this.pnlTop.TabIndex = 0;
            // 
            // btnProcesarTodo
            // 
            this.btnProcesarTodo.Location = new System.Drawing.Point(8, 8);
            this.btnProcesarTodo.Name = "btnProcesarTodo";
            this.btnProcesarTodo.Size = new System.Drawing.Size(130, 28);
            this.btnProcesarTodo.TabIndex = 0;
            this.btnProcesarTodo.Text = "Procesar TODO";
            // 
            // btnRefrescarTodo
            // 
            this.btnRefrescarTodo.Location = new System.Drawing.Point(146, 8);
            this.btnRefrescarTodo.Name = "btnRefrescarTodo";
            this.btnRefrescarTodo.Size = new System.Drawing.Size(130, 28);
            this.btnRefrescarTodo.TabIndex = 1;
            this.btnRefrescarTodo.Text = "Refrescar TODO";
            // 
            // btnCancelar
            // 
            this.btnCancelar.Location = new System.Drawing.Point(284, 8);
            this.btnCancelar.Name = "btnCancelar";
            this.btnCancelar.Size = new System.Drawing.Size(90, 28);
            this.btnCancelar.TabIndex = 2;
            this.btnCancelar.Text = "Cancelar";
            this.btnCancelar.Enabled = false;
            // 
            // btnUltimosErrores
            // 
            this.btnUltimosErrores.Location = new System.Drawing.Point(380, 8);
            this.btnUltimosErrores.Name = "btnUltimosErrores";
            this.btnUltimosErrores.Size = new System.Drawing.Size(140, 28);
            this.btnUltimosErrores.TabIndex = 3;
            this.btnUltimosErrores.Text = "Últimos errores";
            // 
            // btnSoporte
            // 
            this.btnSoporte.Location = new System.Drawing.Point(520, 8);
            this.btnSoporte.Name = "btnSoporte";
            this.btnSoporte.Size = new System.Drawing.Size(110, 28);
            this.btnSoporte.TabIndex = 3;
            this.btnSoporte.Text = "Soporte";
            this.btnSoporte.UseVisualStyleBackColor = true;

            // 
            // prg
            // 
            this.prg.Location = new System.Drawing.Point(532, 13);
            this.prg.Name = "prg";
            this.prg.Size = new System.Drawing.Size(180, 18);
            this.prg.Style = System.Windows.Forms.ProgressBarStyle.Blocks;
            this.prg.TabIndex = 4;
            this.prg.Visible = false;
            // 
            // lblEstado
            // 
            this.lblEstado.Location = new System.Drawing.Point(720, 8);
            this.lblEstado.Name = "lblEstado";
            this.lblEstado.Size = new System.Drawing.Size(250, 28);
            this.lblEstado.TabIndex = 5;
            this.lblEstado.Text = "Listo.";
            this.lblEstado.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // tab
            // 
            this.tab.Controls.Add(this.tabSii);
            this.tab.Controls.Add(this.tabTbai);
            this.tab.Controls.Add(this.tabLroe);
            this.tab.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tab.Location = new System.Drawing.Point(0, 44);
            this.tab.Name = "tab";
            this.tab.SelectedIndex = 0;
            this.tab.Size = new System.Drawing.Size(980, 576);
            this.tab.TabIndex = 1;
            // 
            // tabSii
            // 
            this.tabSii.Controls.Add(this.btnSiiRefrescar);
            this.tabSii.Controls.Add(this.btnSiiReintentar);
            this.tabSii.Controls.Add(this.btnSiiMarcarEnviado);
            this.tabSii.Controls.Add(this.btnSiiVerDetalle);
            this.tabSii.Controls.Add(this.btnSiiVerLogs);
            this.tabSii.Controls.Add(this.dgvSii);
            this.tabSii.Location = new System.Drawing.Point(4, 25);
            this.tabSii.Name = "tabSii";
            this.tabSii.Size = new System.Drawing.Size(972, 547);
            this.tabSii.TabIndex = 0;
            this.tabSii.Text = "SII";
            this.tabSii.UseVisualStyleBackColor = true;
            // 
            // btnSiiRefrescar
            // 
            this.btnSiiRefrescar.Location = new System.Drawing.Point(10, 17);
            this.btnSiiRefrescar.Name = "btnSiiRefrescar";
            this.btnSiiRefrescar.Size = new System.Drawing.Size(100, 30);
            this.btnSiiRefrescar.TabIndex = 0;
            this.btnSiiRefrescar.Text = "Refrescar";
            // 
            // btnSiiReintentar
            // 
            this.btnSiiReintentar.Location = new System.Drawing.Point(124, 17);
            this.btnSiiReintentar.Name = "btnSiiReintentar";
            this.btnSiiReintentar.Size = new System.Drawing.Size(100, 30);
            this.btnSiiReintentar.TabIndex = 1;
            this.btnSiiReintentar.Text = "Reintentar";
            // 
            // btnSiiMarcarEnviado
            // 
            this.btnSiiMarcarEnviado.Location = new System.Drawing.Point(234, 17);
            this.btnSiiMarcarEnviado.Name = "btnSiiMarcarEnviado";
            this.btnSiiMarcarEnviado.Size = new System.Drawing.Size(120, 30);
            this.btnSiiMarcarEnviado.TabIndex = 2;
            this.btnSiiMarcarEnviado.Text = "Marcar enviado";
            // 
            // btnSiiVerDetalle
            // 
            this.btnSiiVerDetalle.Location = new System.Drawing.Point(360, 17);
            this.btnSiiVerDetalle.Name = "btnSiiVerDetalle";
            this.btnSiiVerDetalle.Size = new System.Drawing.Size(100, 30);
            this.btnSiiVerDetalle.TabIndex = 3;
            this.btnSiiVerDetalle.Text = "Detalle";
            // 
            // btnSiiVerLogs
            // 
            this.btnSiiVerLogs.Location = new System.Drawing.Point(470, 17);
            this.btnSiiVerLogs.Name = "btnSiiVerLogs";
            this.btnSiiVerLogs.Size = new System.Drawing.Size(100, 30);
            this.btnSiiVerLogs.TabIndex = 4;
            this.btnSiiVerLogs.Text = "Ver LOG";
            // 
            // dgvSii
            // 
            this.dgvSii.AllowUserToAddRows = false;
            this.dgvSii.AllowUserToDeleteRows = false;
            this.dgvSii.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.dgvSii.ColumnHeadersHeight = 29;
            this.dgvSii.Location = new System.Drawing.Point(10, 55);
            this.dgvSii.MultiSelect = false;
            this.dgvSii.Name = "dgvSii";
            this.dgvSii.ReadOnly = true;
            this.dgvSii.RowHeadersWidth = 51;
            this.dgvSii.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvSii.Size = new System.Drawing.Size(952, 482);
            this.dgvSii.TabIndex = 5;
            // 
            // tabTbai
            // 
            this.tabTbai.Controls.Add(this.btnTbaiRefrescar);
            this.tabTbai.Controls.Add(this.btnTbaiReintentar);
            this.tabTbai.Controls.Add(this.btnTbaiMarcarEnviado);
            this.tabTbai.Controls.Add(this.btnTbaiVerDetalle);
            this.tabTbai.Controls.Add(this.btnTbaiVerLogs);
            this.tabTbai.Controls.Add(this.dgvTbai);
            this.tabTbai.Location = new System.Drawing.Point(4, 25);
            this.tabTbai.Name = "tabTbai";
            this.tabTbai.Size = new System.Drawing.Size(972, 547);
            this.tabTbai.TabIndex = 1;
            this.tabTbai.Text = "TicketBAI";
            this.tabTbai.UseVisualStyleBackColor = true;
            // 
            // btnTbaiRefrescar
            // 
            this.btnTbaiRefrescar.Location = new System.Drawing.Point(10, 17);
            this.btnTbaiRefrescar.Name = "btnTbaiRefrescar";
            this.btnTbaiRefrescar.Size = new System.Drawing.Size(100, 30);
            this.btnTbaiRefrescar.TabIndex = 0;
            this.btnTbaiRefrescar.Text = "Refrescar";
            // 
            // btnTbaiReintentar
            // 
            this.btnTbaiReintentar.Location = new System.Drawing.Point(124, 17);
            this.btnTbaiReintentar.Name = "btnTbaiReintentar";
            this.btnTbaiReintentar.Size = new System.Drawing.Size(100, 30);
            this.btnTbaiReintentar.TabIndex = 1;
            this.btnTbaiReintentar.Text = "Reintentar";
            // 
            // btnTbaiMarcarEnviado
            // 
            this.btnTbaiMarcarEnviado.Location = new System.Drawing.Point(234, 17);
            this.btnTbaiMarcarEnviado.Name = "btnTbaiMarcarEnviado";
            this.btnTbaiMarcarEnviado.Size = new System.Drawing.Size(120, 30);
            this.btnTbaiMarcarEnviado.TabIndex = 2;
            this.btnTbaiMarcarEnviado.Text = "Marcar enviado";
            // 
            // btnTbaiVerDetalle
            // 
            this.btnTbaiVerDetalle.Location = new System.Drawing.Point(360, 17);
            this.btnTbaiVerDetalle.Name = "btnTbaiVerDetalle";
            this.btnTbaiVerDetalle.Size = new System.Drawing.Size(100, 30);
            this.btnTbaiVerDetalle.TabIndex = 3;
            this.btnTbaiVerDetalle.Text = "Detalle";
            // 
            // btnTbaiVerLogs
            // 
            this.btnTbaiVerLogs.Location = new System.Drawing.Point(470, 17);
            this.btnTbaiVerLogs.Name = "btnTbaiVerLogs";
            this.btnTbaiVerLogs.Size = new System.Drawing.Size(100, 30);
            this.btnTbaiVerLogs.TabIndex = 4;
            this.btnTbaiVerLogs.Text = "Ver LOG";
            // 
            // dgvTbai
            // 
            this.dgvTbai.AllowUserToAddRows = false;
            this.dgvTbai.AllowUserToDeleteRows = false;
            this.dgvTbai.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.dgvTbai.ColumnHeadersHeight = 29;
            this.dgvTbai.Location = new System.Drawing.Point(10, 55);
            this.dgvTbai.MultiSelect = false;
            this.dgvTbai.Name = "dgvTbai";
            this.dgvTbai.ReadOnly = true;
            this.dgvTbai.RowHeadersWidth = 51;
            this.dgvTbai.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvTbai.Size = new System.Drawing.Size(952, 482);
            this.dgvTbai.TabIndex = 5;
            // 
            // tabLroe
            // 
            this.tabLroe.Controls.Add(this.btnLroeRefrescar);
            this.tabLroe.Controls.Add(this.btnLroeExportar);
            this.tabLroe.Controls.Add(this.btnLroeVerDetalle);
            this.tabLroe.Controls.Add(this.btnLroeVerLogs);
            this.tabLroe.Controls.Add(this.dgvLroe);
            this.tabLroe.Location = new System.Drawing.Point(4, 25);
            this.tabLroe.Name = "tabLroe";
            this.tabLroe.Size = new System.Drawing.Size(972, 547);
            this.tabLroe.TabIndex = 2;
            this.tabLroe.Text = "LROE";
            this.tabLroe.UseVisualStyleBackColor = true;
            // 
            // btnLroeRefrescar
            // 
            this.btnLroeRefrescar.Location = new System.Drawing.Point(10, 17);
            this.btnLroeRefrescar.Name = "btnLroeRefrescar";
            this.btnLroeRefrescar.Size = new System.Drawing.Size(100, 30);
            this.btnLroeRefrescar.TabIndex = 0;
            this.btnLroeRefrescar.Text = "Refrescar";
            // 
            // btnLroeExportar
            // 
            this.btnLroeExportar.Location = new System.Drawing.Point(124, 17);
            this.btnLroeExportar.Name = "btnLroeExportar";
            this.btnLroeExportar.Size = new System.Drawing.Size(100, 30);
            this.btnLroeExportar.TabIndex = 1;
            this.btnLroeExportar.Text = "Exportar";
            // 
            // btnLroeVerDetalle
            // 
            this.btnLroeVerDetalle.Location = new System.Drawing.Point(234, 17);
            this.btnLroeVerDetalle.Name = "btnLroeVerDetalle";
            this.btnLroeVerDetalle.Size = new System.Drawing.Size(100, 30);
            this.btnLroeVerDetalle.TabIndex = 2;
            this.btnLroeVerDetalle.Text = "Detalle";
            // 
            // btnLroeVerLogs
            // 
            this.btnLroeVerLogs.Location = new System.Drawing.Point(344, 17);
            this.btnLroeVerLogs.Name = "btnLroeVerLogs";
            this.btnLroeVerLogs.Size = new System.Drawing.Size(100, 30);
            this.btnLroeVerLogs.TabIndex = 3;
            this.btnLroeVerLogs.Text = "Ver LOG";
            // 
            // dgvLroe
            // 
            this.dgvLroe.AllowUserToAddRows = false;
            this.dgvLroe.AllowUserToDeleteRows = false;
            this.dgvLroe.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.dgvLroe.ColumnHeadersHeight = 29;
            this.dgvLroe.Location = new System.Drawing.Point(10, 55);
            this.dgvLroe.MultiSelect = false;
            this.dgvLroe.Name = "dgvLroe";
            this.dgvLroe.ReadOnly = true;
            this.dgvLroe.RowHeadersWidth = 51;
            this.dgvLroe.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvLroe.Size = new System.Drawing.Size(952, 482);
            this.dgvLroe.TabIndex = 4;
            // 
            // EnviosFiscalesForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(980, 620);
            this.Controls.Add(this.tab);
            this.Controls.Add(this.pnlTop);
            this.Name = "EnviosFiscalesForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Envíos fiscales";
            this.tab.ResumeLayout(false);
            this.tabSii.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvSii)).EndInit();
            this.tabTbai.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvTbai)).EndInit();
            this.tabLroe.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvLroe)).EndInit();
            this.pnlTop.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion
    }
}
