using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace LEGYAS.Facturacion
{
    partial class SupportCenterForm
    {
        private IContainer components = null;

        private TextBox txtDiag;
        private Button btnDiagnostico;
        private Button btnCopiarDiag;
        private GroupBox grpExportar;
        private Button btnExportarErrores;
        private Button btnExportarLogs;
        private Button btnExportarAuditoria;
        private Label lblNota;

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
            this.txtDiag = new System.Windows.Forms.TextBox();
            this.btnDiagnostico = new System.Windows.Forms.Button();
            this.btnCopiarDiag = new System.Windows.Forms.Button();
            this.grpExportar = new System.Windows.Forms.GroupBox();
            this.btnExportarErrores = new System.Windows.Forms.Button();
            this.btnExportarLogs = new System.Windows.Forms.Button();
            this.btnExportarAuditoria = new System.Windows.Forms.Button();
            this.lblNota = new System.Windows.Forms.Label();
            this.grpExportar.SuspendLayout();
            this.SuspendLayout();
            // 
            // txtDiag
            // 
            this.txtDiag.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.txtDiag.Location = new System.Drawing.Point(12, 52);
            this.txtDiag.Multiline = true;
            this.txtDiag.Name = "txtDiag";
            this.txtDiag.ReadOnly = true;
            this.txtDiag.ScrollBars = System.Windows.Forms.ScrollBars.Both;
            this.txtDiag.Size = new System.Drawing.Size(860, 360);
            this.txtDiag.TabIndex = 0;
            this.txtDiag.WordWrap = false;
            // 
            // btnDiagnostico
            // 
            this.btnDiagnostico.Location = new System.Drawing.Point(12, 12);
            this.btnDiagnostico.Name = "btnDiagnostico";
            this.btnDiagnostico.Size = new System.Drawing.Size(150, 30);
            this.btnDiagnostico.TabIndex = 1;
            this.btnDiagnostico.Text = "Refrescar diagnóstico";
            this.btnDiagnostico.UseVisualStyleBackColor = true;
            // 
            // btnCopiarDiag
            // 
            this.btnCopiarDiag.Location = new System.Drawing.Point(170, 12);
            this.btnCopiarDiag.Name = "btnCopiarDiag";
            this.btnCopiarDiag.Size = new System.Drawing.Size(130, 30);
            this.btnCopiarDiag.TabIndex = 2;
            this.btnCopiarDiag.Text = "Copiar";
            this.btnCopiarDiag.UseVisualStyleBackColor = true;
            // 
            // grpExportar
            // 
            this.grpExportar.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.grpExportar.Controls.Add(this.btnExportarAuditoria);
            this.grpExportar.Controls.Add(this.btnExportarLogs);
            this.grpExportar.Controls.Add(this.btnExportarErrores);
            this.grpExportar.Location = new System.Drawing.Point(12, 420);
            this.grpExportar.Name = "grpExportar";
            this.grpExportar.Size = new System.Drawing.Size(860, 70);
            this.grpExportar.TabIndex = 3;
            this.grpExportar.TabStop = false;
            this.grpExportar.Text = "Exportación rápida (para soporte)";
            // 
            // btnExportarErrores
            // 
            this.btnExportarErrores.Location = new System.Drawing.Point(12, 26);
            this.btnExportarErrores.Name = "btnExportarErrores";
            this.btnExportarErrores.Size = new System.Drawing.Size(160, 30);
            this.btnExportarErrores.TabIndex = 0;
            this.btnExportarErrores.Text = "Exportar errores";
            this.btnExportarErrores.UseVisualStyleBackColor = true;
            // 
            // btnExportarLogs
            // 
            this.btnExportarLogs.Location = new System.Drawing.Point(182, 26);
            this.btnExportarLogs.Name = "btnExportarLogs";
            this.btnExportarLogs.Size = new System.Drawing.Size(160, 30);
            this.btnExportarLogs.TabIndex = 1;
            this.btnExportarLogs.Text = "Exportar logs";
            this.btnExportarLogs.UseVisualStyleBackColor = true;
            // 
            // btnExportarAuditoria
            // 
            this.btnExportarAuditoria.Location = new System.Drawing.Point(352, 26);
            this.btnExportarAuditoria.Name = "btnExportarAuditoria";
            this.btnExportarAuditoria.Size = new System.Drawing.Size(160, 30);
            this.btnExportarAuditoria.TabIndex = 2;
            this.btnExportarAuditoria.Text = "Exportar auditoría";
            this.btnExportarAuditoria.UseVisualStyleBackColor = true;
            // 
            // lblNota
            // 
            this.lblNota.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.lblNota.Location = new System.Drawing.Point(12, 496);
            this.lblNota.Name = "lblNota";
            this.lblNota.Size = new System.Drawing.Size(860, 40);
            this.lblNota.TabIndex = 4;
            this.lblNota.Text = "Nota: Exporta a TXT para enviarlo al soporte. No incluye datos personales salvo lo que ya exista en los mensajes/payload.";
            // 
            // SupportCenterForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(884, 545);
            this.Controls.Add(this.lblNota);
            this.Controls.Add(this.grpExportar);
            this.Controls.Add(this.btnCopiarDiag);
            this.Controls.Add(this.btnDiagnostico);
            this.Controls.Add(this.txtDiag);
            this.Name = "SupportCenterForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Centro de soporte";
            this.grpExportar.ResumeLayout(false);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion
    }
}
