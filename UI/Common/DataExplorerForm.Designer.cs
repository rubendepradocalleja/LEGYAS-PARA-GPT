namespace LEGYAS.UI.Common
{
    partial class DataExplorerForm
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Label lblTitle;
        private System.Windows.Forms.TextBox txtFilter;
        private System.Windows.Forms.Button btnReload;
        private System.Windows.Forms.ListBox lstTables;
        private System.Windows.Forms.Label lblPk;
        private System.Windows.Forms.TextBox txtPk;
        private System.Windows.Forms.DataGridView gridCols;
        private System.Windows.Forms.DataGridView gridSample;
        private System.Windows.Forms.Button btnOpenCrud;
        private System.Windows.Forms.Button btnClose;
        private System.Windows.Forms.Label lblStatus;
        private System.Windows.Forms.SplitContainer splitMain;
        private System.Windows.Forms.SplitContainer splitRight;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.lblTitle = new System.Windows.Forms.Label();
            this.txtFilter = new System.Windows.Forms.TextBox();
            this.btnReload = new System.Windows.Forms.Button();
            this.lstTables = new System.Windows.Forms.ListBox();
            this.lblPk = new System.Windows.Forms.Label();
            this.txtPk = new System.Windows.Forms.TextBox();
            this.gridCols = new System.Windows.Forms.DataGridView();
            this.gridSample = new System.Windows.Forms.DataGridView();
            this.btnOpenCrud = new System.Windows.Forms.Button();
            this.btnClose = new System.Windows.Forms.Button();
            this.lblStatus = new System.Windows.Forms.Label();
            this.splitMain = new System.Windows.Forms.SplitContainer();
            this.splitRight = new System.Windows.Forms.SplitContainer();
            ((System.ComponentModel.ISupportInitialize)(this.gridCols)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.gridSample)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.splitMain)).BeginInit();
            this.splitMain.Panel1.SuspendLayout();
            this.splitMain.Panel2.SuspendLayout();
            this.splitMain.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.splitRight)).BeginInit();
            this.splitRight.Panel1.SuspendLayout();
            this.splitRight.Panel2.SuspendLayout();
            this.splitRight.SuspendLayout();
            this.SuspendLayout();
            // 
            // lblTitle
            // 
            this.lblTitle.AutoSize = true;
            this.lblTitle.Location = new System.Drawing.Point(14, 16);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Size = new System.Drawing.Size(202, 20);
            this.lblTitle.TabIndex = 0;
            this.lblTitle.Text = "Explorador de Base de Datos";
            // 
            // txtFilter
            // 
            this.txtFilter.Location = new System.Drawing.Point(14, 45);
            this.txtFilter.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.txtFilter.Name = "txtFilter";
            this.txtFilter.Size = new System.Drawing.Size(239, 27);
            this.txtFilter.TabIndex = 1;
            // 
            // btnReload
            // 
            this.btnReload.Location = new System.Drawing.Point(261, 44);
            this.btnReload.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.btnReload.Name = "btnReload";
            this.btnReload.Size = new System.Drawing.Size(91, 34);
            this.btnReload.TabIndex = 2;
            this.btnReload.Text = "Recargar";
            // 
            // lstTables
            // 
            this.lstTables.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lstTables.ItemHeight = 20;
            this.lstTables.Location = new System.Drawing.Point(0, 0);
            this.lstTables.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.lstTables.Name = "lstTables";
            this.lstTables.Size = new System.Drawing.Size(285, 746);
            this.lstTables.TabIndex = 0;
            // 
            // lblPk
            // 
            this.lblPk.AutoSize = true;
            this.lblPk.Location = new System.Drawing.Point(7, 8);
            this.lblPk.Name = "lblPk";
            this.lblPk.Size = new System.Drawing.Size(29, 20);
            this.lblPk.TabIndex = 0;
            this.lblPk.Text = "PK:";
            // 
            // txtPk
            // 
            this.txtPk.Location = new System.Drawing.Point(39, 4);
            this.txtPk.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.txtPk.Name = "txtPk";
            this.txtPk.ReadOnly = true;
            this.txtPk.Size = new System.Drawing.Size(251, 27);
            this.txtPk.TabIndex = 1;
            // 
            // gridCols
            // 
            this.gridCols.AllowUserToAddRows = false;
            this.gridCols.AllowUserToDeleteRows = false;
            this.gridCols.ColumnHeadersHeight = 29;
            this.gridCols.Location = new System.Drawing.Point(7, 42);
            this.gridCols.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.gridCols.Name = "gridCols";
            this.gridCols.ReadOnly = true;
            this.gridCols.RowHeadersWidth = 51;
            this.gridCols.Size = new System.Drawing.Size(901, 240);
            this.gridCols.TabIndex = 2;
            // 
            // gridSample
            // 
            this.gridSample.AllowUserToAddRows = false;
            this.gridSample.AllowUserToDeleteRows = false;
            this.gridSample.ColumnHeadersHeight = 29;
            this.gridSample.Dock = System.Windows.Forms.DockStyle.Fill;
            this.gridSample.Location = new System.Drawing.Point(0, 0);
            this.gridSample.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.gridSample.Name = "gridSample";
            this.gridSample.ReadOnly = true;
            this.gridSample.RowHeadersWidth = 51;
            this.gridSample.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.gridSample.Size = new System.Drawing.Size(921, 212);
            this.gridSample.TabIndex = 0;
            // 
            // btnOpenCrud
            // 
            this.btnOpenCrud.Location = new System.Drawing.Point(359, 44);
            this.btnOpenCrud.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.btnOpenCrud.Name = "btnOpenCrud";
            this.btnOpenCrud.Size = new System.Drawing.Size(137, 34);
            this.btnOpenCrud.TabIndex = 3;
            this.btnOpenCrud.Text = "Abrir CRUD";
            // 
            // btnClose
            // 
            this.btnClose.Location = new System.Drawing.Point(503, 44);
            this.btnClose.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.btnClose.Name = "btnClose";
            this.btnClose.Size = new System.Drawing.Size(91, 34);
            this.btnClose.TabIndex = 4;
            this.btnClose.Text = "Cerrar";
            // 
            // lblStatus
            // 
            this.lblStatus.AutoSize = true;
            this.lblStatus.Location = new System.Drawing.Point(14, 846);
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.Size = new System.Drawing.Size(40, 20);
            this.lblStatus.TabIndex = 6;
            this.lblStatus.Text = "Listo";
            // 
            // splitMain
            // 
            this.splitMain.Location = new System.Drawing.Point(14, 86);
            this.splitMain.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.splitMain.Name = "splitMain";
            // 
            // splitMain.Panel1
            // 
            this.splitMain.Panel1.Controls.Add(this.lstTables);
            // 
            // splitMain.Panel2
            // 
            this.splitMain.Panel2.Controls.Add(this.splitRight);
            this.splitMain.Size = new System.Drawing.Size(1211, 746);
            this.splitMain.SplitterDistance = 285;
            this.splitMain.SplitterWidth = 5;
            this.splitMain.TabIndex = 5;
            // 
            // splitRight
            // 
            this.splitRight.Dock = System.Windows.Forms.DockStyle.Fill;
            this.splitRight.Location = new System.Drawing.Point(0, 0);
            this.splitRight.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.splitRight.Name = "splitRight";
            this.splitRight.Orientation = System.Windows.Forms.Orientation.Horizontal;
            // 
            // splitRight.Panel1
            // 
            this.splitRight.Panel1.Controls.Add(this.lblPk);
            this.splitRight.Panel1.Controls.Add(this.txtPk);
            this.splitRight.Panel1.Controls.Add(this.gridCols);
            // 
            // splitRight.Panel2
            // 
            this.splitRight.Panel2.Controls.Add(this.gridSample);
            this.splitRight.Size = new System.Drawing.Size(921, 746);
            this.splitRight.SplitterDistance = 529;
            this.splitRight.SplitterWidth = 5;
            this.splitRight.TabIndex = 0;
            // 
            // DataExplorerForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1239, 881);
            this.Controls.Add(this.lblTitle);
            this.Controls.Add(this.txtFilter);
            this.Controls.Add(this.btnReload);
            this.Controls.Add(this.btnOpenCrud);
            this.Controls.Add(this.btnClose);
            this.Controls.Add(this.splitMain);
            this.Controls.Add(this.lblStatus);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.KeyPreview = true;
            this.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.MinimumSize = new System.Drawing.Size(420, 300);
            this.Name = "DataExplorerForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Explorador BD";
            ((System.ComponentModel.ISupportInitialize)(this.gridCols)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.gridSample)).EndInit();
            this.splitMain.Panel1.ResumeLayout(false);
            this.splitMain.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.splitMain)).EndInit();
            this.splitMain.ResumeLayout(false);
            this.splitRight.Panel1.ResumeLayout(false);
            this.splitRight.Panel1.PerformLayout();
            this.splitRight.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.splitRight)).EndInit();
            this.splitRight.ResumeLayout(false);
            this.ResumeLayout(false);
            this.PerformLayout();

        }
    }
}
