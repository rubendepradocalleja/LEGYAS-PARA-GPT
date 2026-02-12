using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace LEGYAS.Facturacion
{
    partial class UltimosErroresFiscalesForm
    {
        private IContainer components = null;

        private DataGridView dgv;
        private Button btnRefrescar;
        private Button btnVerDetalle;
        private Button btnReintentar;
        private Button btnReintentarTodo;
        private Button btnExportarTxt;
        private Button btnCopiarFila;
        private Button btnAbrirLog;
        private Label lblInfo;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
                components.Dispose();
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.dgv = new System.Windows.Forms.DataGridView();
            this.btnRefrescar = new System.Windows.Forms.Button();
            this.btnVerDetalle = new System.Windows.Forms.Button();
            this.btnReintentar = new System.Windows.Forms.Button();
            this.btnReintentarTodo = new System.Windows.Forms.Button();
            this.btnExportarTxt = new System.Windows.Forms.Button();
            this.btnCopiarFila = new System.Windows.Forms.Button();
            this.btnAbrirLog = new System.Windows.Forms.Button();
            this.lblInfo = new System.Windows.Forms.Label();
            ((System.ComponentModel.ISupportInitialize)(this.dgv)).BeginInit();
            this.SuspendLayout();
            // 
            // dgv
            // 
            this.dgv.AllowUserToAddRows = false;
            this.dgv.AllowUserToDeleteRows = false;
            this.dgv.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.dgv.ColumnHeadersHeight = 29;
            this.dgv.Location = new System.Drawing.Point(12, 52);
            this.dgv.MultiSelect = false;
            this.dgv.Name = "dgv";
            this.dgv.ReadOnly = true;
            this.dgv.RowHeadersWidth = 51;
            this.dgv.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgv.Size = new System.Drawing.Size(1160, 560);
            this.dgv.TabIndex = 0;
            // 
            // btnRefrescar
            // 
            this.btnRefrescar.Location = new System.Drawing.Point(12, 12);
            this.btnRefrescar.Name = "btnRefrescar";
            this.btnRefrescar.Size = new System.Drawing.Size(100, 30);
            this.btnRefrescar.TabIndex = 1;
            this.btnRefrescar.Text = "Refrescar";
            this.btnRefrescar.UseVisualStyleBackColor = true;
            // 
            // btnVerDetalle
            // 
            this.btnVerDetalle.Location = new System.Drawing.Point(120, 12);
            this.btnVerDetalle.Name = "btnVerDetalle";
            this.btnVerDetalle.Size = new System.Drawing.Size(110, 30);
            this.btnVerDetalle.TabIndex = 2;
            this.btnVerDetalle.Text = "Detalle";

            this.btnVerDetalle.UseVisualStyleBackColor = true;
            // 
            // btnReintentar
            // 
            this.btnReintentar.Location = new System.Drawing.Point(238, 12);
            this.btnReintentar.Name = "btnReintentar";
            this.btnReintentar.Size = new System.Drawing.Size(100, 30);
            this.btnReintentar.TabIndex = 3;
            this.btnReintentar.Text = "Reintentar";
            this.btnReintentar.UseVisualStyleBackColor = true;
            // 
            // btnReintentarTodo
            // 
            this.btnReintentarTodo.Location = new System.Drawing.Point(346, 12);
            this.btnReintentarTodo.Name = "btnReintentarTodo";
            this.btnReintentarTodo.Size = new System.Drawing.Size(140, 30);
            this.btnReintentarTodo.TabIndex = 4;
            this.btnReintentarTodo.Text = "Reintentar TODO";
            this.btnReintentarTodo.UseVisualStyleBackColor = true;
            // 
            // btnExportarTxt
            // 
            this.btnExportarTxt.Location = new System.Drawing.Point(494, 12);
            this.btnExportarTxt.Name = "btnExportarTxt";
            this.btnExportarTxt.Size = new System.Drawing.Size(120, 30);
            this.btnExportarTxt.TabIndex = 5;
            this.btnExportarTxt.Text = "Exportar TXT";
            this.btnExportarTxt.UseVisualStyleBackColor = true;
            // 
            // btnCopiarFila
            // 
            this.btnCopiarFila.Location = new System.Drawing.Point(622, 12);
            this.btnCopiarFila.Name = "btnCopiarFila";
            this.btnCopiarFila.Size = new System.Drawing.Size(110, 30);
            this.btnCopiarFila.TabIndex = 6;
            this.btnCopiarFila.Text = "Copiar fila";
            this.btnCopiarFila.UseVisualStyleBackColor = true;
            // 
            // btnAbrirLog
            // 
            this.btnAbrirLog.Location = new System.Drawing.Point(740, 12);
            this.btnAbrirLog.Name = "btnAbrirLog";
            this.btnAbrirLog.Size = new System.Drawing.Size(110, 30);
            this.btnAbrirLog.TabIndex = 7;
            this.btnAbrirLog.Text = "Abrir LOG";
            this.btnAbrirLog.UseVisualStyleBackColor = true;
            // 
            // lblInfo
            // 
            this.lblInfo.AutoSize = true;
            this.lblInfo.Location = new System.Drawing.Point(12, 52);
            this.lblInfo.Name = "lblInfo";
            this.lblInfo.Size = new System.Drawing.Size(46, 16);
            this.lblInfo.TabIndex = 8;
            this.lblInfo.Text = "Listo.";
            this.lblInfo.Visible = false;
            // 
            // UltimosErroresFiscalesForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1184, 624);
            this.Controls.Add(this.btnAbrirLog);
            this.Controls.Add(this.lblInfo);
            this.Controls.Add(this.btnCopiarFila);
            this.Controls.Add(this.btnExportarTxt);
            this.Controls.Add(this.btnReintentarTodo);
            this.Controls.Add(this.btnReintentar);
            this.Controls.Add(this.btnVerDetalle);
            this.Controls.Add(this.btnRefrescar);
            this.Controls.Add(this.dgv);
            this.Name = "UltimosErroresFiscalesForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Últimos errores fiscales";
            ((System.ComponentModel.ISupportInitialize)(this.dgv)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion
    }
}
