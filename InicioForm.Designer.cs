namespace LEGYAS
{
    partial class InicioForm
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
            this.pnlTop = new System.Windows.Forms.Panel();
            this.lblEmpresa = new System.Windows.Forms.Label();
            this.btnRefrescar = new System.Windows.Forms.Button();
            this.table = new System.Windows.Forms.TableLayoutPanel();
            this.grpPendientes = new System.Windows.Forms.GroupBox();
            this.lblPendientesInfo = new System.Windows.Forms.Label();
            this.dgvPendientes = new System.Windows.Forms.DataGridView();
            this.grpAgenda = new System.Windows.Forms.GroupBox();
            this.lblAgendaInfo = new System.Windows.Forms.Label();
            this.dgvAgenda = new System.Windows.Forms.DataGridView();
            this.grpFacturas = new System.Windows.Forms.GroupBox();
            this.lblFacturasInfo = new System.Windows.Forms.Label();
            this.dgvFacturas = new System.Windows.Forms.DataGridView();
            this.grpDocs = new System.Windows.Forms.GroupBox();
            this.lblDocsInfo = new System.Windows.Forms.Label();
            this.dgvDocs = new System.Windows.Forms.DataGridView();
            this.pnlTop.SuspendLayout();
            this.table.SuspendLayout();
            this.grpPendientes.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvPendientes)).BeginInit();
            this.grpAgenda.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvAgenda)).BeginInit();
            this.grpFacturas.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvFacturas)).BeginInit();
            this.grpDocs.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvDocs)).BeginInit();
            this.SuspendLayout();
            // 
            // pnlTop
            // 
            this.pnlTop.BackColor = System.Drawing.Color.White;
            this.pnlTop.Controls.Add(this.lblEmpresa);
            this.pnlTop.Controls.Add(this.btnRefrescar);
            this.pnlTop.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlTop.Location = new System.Drawing.Point(0, 0);
            this.pnlTop.Name = "pnlTop";
            this.pnlTop.Padding = new System.Windows.Forms.Padding(12, 10, 12, 10);
            this.pnlTop.Size = new System.Drawing.Size(1100, 52);
            this.pnlTop.TabIndex = 0;
            // 
            // lblEmpresa
            // 
            this.lblEmpresa.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblEmpresa.ForeColor = System.Drawing.Color.DimGray;
            this.lblEmpresa.Location = new System.Drawing.Point(12, 10);
            this.lblEmpresa.Name = "lblEmpresa";
            this.lblEmpresa.Size = new System.Drawing.Size(956, 32);
            this.lblEmpresa.TabIndex = 1;
            this.lblEmpresa.Text = "Empresa: (no seleccionada)";
            this.lblEmpresa.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // btnRefrescar
            // 
            this.btnRefrescar.Dock = System.Windows.Forms.DockStyle.Right;
            this.btnRefrescar.FlatAppearance.BorderColor = System.Drawing.Color.Gainsboro;
            this.btnRefrescar.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnRefrescar.Location = new System.Drawing.Point(968, 10);
            this.btnRefrescar.Name = "btnRefrescar";
            this.btnRefrescar.Size = new System.Drawing.Size(120, 32);
            this.btnRefrescar.TabIndex = 0;
            this.btnRefrescar.Text = "Refrescar";
            this.btnRefrescar.UseVisualStyleBackColor = true;
            // 
            // table
            // 
            this.table.ColumnCount = 2;
            this.table.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.table.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.table.Controls.Add(this.grpPendientes, 0, 0);
            this.table.Controls.Add(this.grpAgenda, 1, 0);
            this.table.Controls.Add(this.grpFacturas, 0, 1);
            this.table.Controls.Add(this.grpDocs, 1, 1);
            this.table.Dock = System.Windows.Forms.DockStyle.Fill;
            this.table.Location = new System.Drawing.Point(0, 52);
            this.table.Name = "table";
            this.table.Padding = new System.Windows.Forms.Padding(10);
            this.table.RowCount = 2;
            this.table.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 55F));
            this.table.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 45F));
            this.table.Size = new System.Drawing.Size(1100, 648);
            this.table.TabIndex = 1;
            // 
            // grpPendientes
            // 
            this.grpPendientes.Controls.Add(this.dgvPendientes);
            this.grpPendientes.Controls.Add(this.lblPendientesInfo);
            this.grpPendientes.Dock = System.Windows.Forms.DockStyle.Fill;
            this.grpPendientes.Location = new System.Drawing.Point(13, 13);
            this.grpPendientes.Name = "grpPendientes";
            this.grpPendientes.Padding = new System.Windows.Forms.Padding(10, 10, 10, 12);
            this.grpPendientes.Size = new System.Drawing.Size(534, 336);
            this.grpPendientes.TabIndex = 0;
            this.grpPendientes.TabStop = false;
            this.grpPendientes.Text = "Pendientes";
            // 
            // lblPendientesInfo
            // 
            this.lblPendientesInfo.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblPendientesInfo.ForeColor = System.Drawing.Color.DimGray;
            this.lblPendientesInfo.Location = new System.Drawing.Point(10, 30);
            this.lblPendientesInfo.Name = "lblPendientesInfo";
            this.lblPendientesInfo.Size = new System.Drawing.Size(514, 20);
            this.lblPendientesInfo.TabIndex = 0;
            this.lblPendientesInfo.Text = "—";
            // 
            // dgvPendientes
            // 
            this.dgvPendientes.AllowUserToAddRows = false;
            this.dgvPendientes.AllowUserToDeleteRows = false;
            this.dgvPendientes.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvPendientes.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvPendientes.Location = new System.Drawing.Point(10, 50);
            this.dgvPendientes.MultiSelect = false;
            this.dgvPendientes.Name = "dgvPendientes";
            this.dgvPendientes.ReadOnly = true;
            this.dgvPendientes.RowHeadersVisible = false;
            this.dgvPendientes.RowTemplate.Height = 24;
            this.dgvPendientes.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvPendientes.Size = new System.Drawing.Size(514, 274);
            this.dgvPendientes.TabIndex = 1;
            // 
            // grpAgenda
            // 
            this.grpAgenda.Controls.Add(this.dgvAgenda);
            this.grpAgenda.Controls.Add(this.lblAgendaInfo);
            this.grpAgenda.Dock = System.Windows.Forms.DockStyle.Fill;
            this.grpAgenda.Location = new System.Drawing.Point(553, 13);
            this.grpAgenda.Name = "grpAgenda";
            this.grpAgenda.Padding = new System.Windows.Forms.Padding(10, 10, 10, 12);
            this.grpAgenda.Size = new System.Drawing.Size(534, 336);
            this.grpAgenda.TabIndex = 1;
            this.grpAgenda.TabStop = false;
            this.grpAgenda.Text = "Agenda (7 días)";
            // 
            // lblAgendaInfo
            // 
            this.lblAgendaInfo.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblAgendaInfo.ForeColor = System.Drawing.Color.DimGray;
            this.lblAgendaInfo.Location = new System.Drawing.Point(10, 30);
            this.lblAgendaInfo.Name = "lblAgendaInfo";
            this.lblAgendaInfo.Size = new System.Drawing.Size(514, 20);
            this.lblAgendaInfo.TabIndex = 0;
            this.lblAgendaInfo.Text = "—";
            // 
            // dgvAgenda
            // 
            this.dgvAgenda.AllowUserToAddRows = false;
            this.dgvAgenda.AllowUserToDeleteRows = false;
            this.dgvAgenda.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvAgenda.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvAgenda.Location = new System.Drawing.Point(10, 50);
            this.dgvAgenda.MultiSelect = false;
            this.dgvAgenda.Name = "dgvAgenda";
            this.dgvAgenda.ReadOnly = true;
            this.dgvAgenda.RowHeadersVisible = false;
            this.dgvAgenda.RowTemplate.Height = 24;
            this.dgvAgenda.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvAgenda.Size = new System.Drawing.Size(514, 274);
            this.dgvAgenda.TabIndex = 1;
            // 
            // grpFacturas
            // 
            this.grpFacturas.Controls.Add(this.dgvFacturas);
            this.grpFacturas.Controls.Add(this.lblFacturasInfo);
            this.grpFacturas.Dock = System.Windows.Forms.DockStyle.Fill;
            this.grpFacturas.Location = new System.Drawing.Point(13, 355);
            this.grpFacturas.Name = "grpFacturas";
            this.grpFacturas.Padding = new System.Windows.Forms.Padding(10, 10, 10, 12);
            this.grpFacturas.Size = new System.Drawing.Size(534, 280);
            this.grpFacturas.TabIndex = 2;
            this.grpFacturas.TabStop = false;
            this.grpFacturas.Text = "Facturas recientes";
            // 
            // lblFacturasInfo
            // 
            this.lblFacturasInfo.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblFacturasInfo.ForeColor = System.Drawing.Color.DimGray;
            this.lblFacturasInfo.Location = new System.Drawing.Point(10, 30);
            this.lblFacturasInfo.Name = "lblFacturasInfo";
            this.lblFacturasInfo.Size = new System.Drawing.Size(514, 20);
            this.lblFacturasInfo.TabIndex = 0;
            this.lblFacturasInfo.Text = "—";
            // 
            // dgvFacturas
            // 
            this.dgvFacturas.AllowUserToAddRows = false;
            this.dgvFacturas.AllowUserToDeleteRows = false;
            this.dgvFacturas.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvFacturas.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvFacturas.Location = new System.Drawing.Point(10, 50);
            this.dgvFacturas.MultiSelect = false;
            this.dgvFacturas.Name = "dgvFacturas";
            this.dgvFacturas.ReadOnly = true;
            this.dgvFacturas.RowHeadersVisible = false;
            this.dgvFacturas.RowTemplate.Height = 24;
            this.dgvFacturas.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvFacturas.Size = new System.Drawing.Size(514, 218);
            this.dgvFacturas.TabIndex = 1;
            // 
            // grpDocs
            // 
            this.grpDocs.Controls.Add(this.dgvDocs);
            this.grpDocs.Controls.Add(this.lblDocsInfo);
            this.grpDocs.Dock = System.Windows.Forms.DockStyle.Fill;
            this.grpDocs.Location = new System.Drawing.Point(553, 355);
            this.grpDocs.Name = "grpDocs";
            this.grpDocs.Padding = new System.Windows.Forms.Padding(10, 10, 10, 12);
            this.grpDocs.Size = new System.Drawing.Size(534, 280);
            this.grpDocs.TabIndex = 3;
            this.grpDocs.TabStop = false;
            this.grpDocs.Text = "Documentos recientes";
            // 
            // lblDocsInfo
            // 
            this.lblDocsInfo.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblDocsInfo.ForeColor = System.Drawing.Color.DimGray;
            this.lblDocsInfo.Location = new System.Drawing.Point(10, 30);
            this.lblDocsInfo.Name = "lblDocsInfo";
            this.lblDocsInfo.Size = new System.Drawing.Size(514, 20);
            this.lblDocsInfo.TabIndex = 0;
            this.lblDocsInfo.Text = "—";
            // 
            // dgvDocs
            // 
            this.dgvDocs.AllowUserToAddRows = false;
            this.dgvDocs.AllowUserToDeleteRows = false;
            this.dgvDocs.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvDocs.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvDocs.Location = new System.Drawing.Point(10, 50);
            this.dgvDocs.MultiSelect = false;
            this.dgvDocs.Name = "dgvDocs";
            this.dgvDocs.ReadOnly = true;
            this.dgvDocs.RowHeadersVisible = false;
            this.dgvDocs.RowTemplate.Height = 24;
            this.dgvDocs.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvDocs.Size = new System.Drawing.Size(514, 218);
            this.dgvDocs.TabIndex = 1;
            // 
            // InicioForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Controls.Add(this.table);
            this.Controls.Add(this.pnlTop);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.Name = "InicioForm";
            this.Text = "Inicio";
            this.pnlTop.ResumeLayout(false);
            this.table.ResumeLayout(false);
            this.grpPendientes.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvPendientes)).EndInit();
            this.grpAgenda.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvAgenda)).EndInit();
            this.grpFacturas.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvFacturas)).EndInit();
            this.grpDocs.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvDocs)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel pnlTop;
        private System.Windows.Forms.Label lblEmpresa;
        private System.Windows.Forms.Button btnRefrescar;
        private System.Windows.Forms.TableLayoutPanel table;
        private System.Windows.Forms.GroupBox grpPendientes;
        private System.Windows.Forms.Label lblPendientesInfo;
        private System.Windows.Forms.DataGridView dgvPendientes;
        private System.Windows.Forms.GroupBox grpAgenda;
        private System.Windows.Forms.Label lblAgendaInfo;
        private System.Windows.Forms.DataGridView dgvAgenda;
        private System.Windows.Forms.GroupBox grpFacturas;
        private System.Windows.Forms.Label lblFacturasInfo;
        private System.Windows.Forms.DataGridView dgvFacturas;
        private System.Windows.Forms.GroupBox grpDocs;
        private System.Windows.Forms.Label lblDocsInfo;
        private System.Windows.Forms.DataGridView dgvDocs;
    }
}
