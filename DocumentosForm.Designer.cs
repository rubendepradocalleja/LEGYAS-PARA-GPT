namespace LEGYAS
{
    partial class DocumentosForm
    {
        private System.ComponentModel.IContainer components = null;

        private System.Windows.Forms.Label lblTitulo;
        private System.Windows.Forms.Label lblRutaCaption;
        private System.Windows.Forms.Label lblRuta;

        private System.Windows.Forms.DataGridView dgvDocs;

        private System.Windows.Forms.Panel panelBottom;
        private System.Windows.Forms.Button btnNuevo;
        private System.Windows.Forms.Button btnAbrir;
        private System.Windows.Forms.Button btnAbrirCarpeta;
        private System.Windows.Forms.Button btnEliminar;
        private System.Windows.Forms.Button btnCerrar;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.lblTitulo = new System.Windows.Forms.Label();
            this.lblRutaCaption = new System.Windows.Forms.Label();
            this.lblRuta = new System.Windows.Forms.Label();
            this.dgvDocs = new System.Windows.Forms.DataGridView();
            this.panelBottom = new System.Windows.Forms.Panel();
            this.btnCerrar = new System.Windows.Forms.Button();
            this.btnEliminar = new System.Windows.Forms.Button();
            this.btnAbrirCarpeta = new System.Windows.Forms.Button();
            this.btnAbrir = new System.Windows.Forms.Button();
            this.btnNuevo = new System.Windows.Forms.Button();
            this.btnDesdePlantilla = new System.Windows.Forms.Button();
            ((System.ComponentModel.ISupportInitialize)(this.dgvDocs)).BeginInit();
            this.panelBottom.SuspendLayout();
            this.SuspendLayout();
            // 
            // lblTitulo
            // 
            this.lblTitulo.AutoSize = true;
            this.lblTitulo.Font = new System.Drawing.Font("Segoe UI", 11F, System.Drawing.FontStyle.Bold);
            this.lblTitulo.Location = new System.Drawing.Point(16, 13);
            this.lblTitulo.Name = "lblTitulo";
            this.lblTitulo.Size = new System.Drawing.Size(125, 25);
            this.lblTitulo.TabIndex = 0;
            this.lblTitulo.Text = "Documentos";
            // 
            // lblRutaCaption
            // 
            this.lblRutaCaption.AutoSize = true;
            this.lblRutaCaption.Location = new System.Drawing.Point(18, 45);
            this.lblRutaCaption.Name = "lblRutaCaption";
            this.lblRutaCaption.Size = new System.Drawing.Size(38, 16);
            this.lblRutaCaption.TabIndex = 1;
            this.lblRutaCaption.Text = "Ruta:";
            // 
            // lblRuta
            // 
            this.lblRuta.Location = new System.Drawing.Point(67, 45);
            this.lblRuta.Name = "lblRuta";
            this.lblRuta.Size = new System.Drawing.Size(1029, 16);
            this.lblRuta.TabIndex = 2;
            this.lblRuta.Text = "-";
            // 
            // dgvDocs
            // 
            this.dgvDocs.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvDocs.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.dgvDocs.Location = new System.Drawing.Point(0, 138);
            this.dgvDocs.Name = "dgvDocs";
            this.dgvDocs.RowHeadersWidth = 51;
            this.dgvDocs.Size = new System.Drawing.Size(1120, 491);
            this.dgvDocs.TabIndex = 3;
            this.dgvDocs.CellDoubleClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvDocs_CellDoubleClick);
            // 
            // panelBottom
            // 
            this.panelBottom.Controls.Add(this.btnCerrar);
            this.panelBottom.Controls.Add(this.btnEliminar);
            this.panelBottom.Controls.Add(this.btnAbrirCarpeta);
            this.panelBottom.Controls.Add(this.btnAbrir);
            this.panelBottom.Controls.Add(this.btnNuevo);
            this.panelBottom.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.panelBottom.Location = new System.Drawing.Point(0, 74);
            this.panelBottom.Name = "panelBottom";
            this.panelBottom.Size = new System.Drawing.Size(1120, 64);
            this.panelBottom.TabIndex = 4;
            // 
            // btnCerrar
            // 
            this.btnCerrar.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnCerrar.Location = new System.Drawing.Point(1003, 17);
            this.btnCerrar.Name = "btnCerrar";
            this.btnCerrar.Size = new System.Drawing.Size(103, 32);
            this.btnCerrar.TabIndex = 4;
            this.btnCerrar.Text = "Cerrar";
            this.btnCerrar.UseVisualStyleBackColor = true;
            this.btnCerrar.Click += new System.EventHandler(this.btnCerrar_Click);
            // 
            // btnEliminar
            // 
            this.btnEliminar.Location = new System.Drawing.Point(377, 17);
            this.btnEliminar.Name = "btnEliminar";
            this.btnEliminar.Size = new System.Drawing.Size(103, 32);
            this.btnEliminar.TabIndex = 3;
            this.btnEliminar.Text = "Eliminar";
            this.btnEliminar.UseVisualStyleBackColor = true;
            this.btnEliminar.Click += new System.EventHandler(this.btnEliminar_Click);
            // 
            // btnAbrirCarpeta
            // 
            this.btnAbrirCarpeta.Location = new System.Drawing.Point(233, 17);
            this.btnAbrirCarpeta.Name = "btnAbrirCarpeta";
            this.btnAbrirCarpeta.Size = new System.Drawing.Size(137, 32);
            this.btnAbrirCarpeta.TabIndex = 2;
            this.btnAbrirCarpeta.Text = "Carpeta";
            this.btnAbrirCarpeta.UseVisualStyleBackColor = true;
            this.btnAbrirCarpeta.Click += new System.EventHandler(this.btnAbrirCarpeta_Click);
            // 
            // btnAbrir
            // 
            this.btnAbrir.Location = new System.Drawing.Point(123, 17);
            this.btnAbrir.Name = "btnAbrir";
            this.btnAbrir.Size = new System.Drawing.Size(103, 32);
            this.btnAbrir.TabIndex = 1;
            this.btnAbrir.Text = "Abrir";
            this.btnAbrir.UseVisualStyleBackColor = true;
            this.btnAbrir.Click += new System.EventHandler(this.btnAbrir_Click);
            // 
            // btnNuevo
            // 
            this.btnNuevo.Location = new System.Drawing.Point(14, 17);
            this.btnNuevo.Name = "btnNuevo";
            this.btnNuevo.Size = new System.Drawing.Size(103, 32);
            this.btnNuevo.TabIndex = 0;
            this.btnNuevo.Text = "Añadir";
            this.btnNuevo.UseVisualStyleBackColor = true;
            this.btnNuevo.Click += new System.EventHandler(this.btnNuevo_Click);
            // 
            // btnDesdePlantilla
            // 
            this.btnDesdePlantilla.Location = new System.Drawing.Point(147, 10);
            this.btnDesdePlantilla.Name = "btnDesdePlantilla";
            this.btnDesdePlantilla.Size = new System.Drawing.Size(292, 32);
            this.btnDesdePlantilla.TabIndex = 5;
            this.btnDesdePlantilla.Text = "\"Añadir Desde plantilla\"";
            this.btnDesdePlantilla.UseVisualStyleBackColor = true;
            this.btnDesdePlantilla.Click += new System.EventHandler(this.btnDesdePlantilla_Click);
            // 
            // DocumentosForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1120, 629);
            this.Controls.Add(this.btnDesdePlantilla);
            this.Controls.Add(this.panelBottom);
            this.Controls.Add(this.dgvDocs);
            this.Controls.Add(this.lblRuta);
            this.Controls.Add(this.lblRutaCaption);
            this.Controls.Add(this.lblTitulo);
            this.Name = "DocumentosForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Documentos";
            ((System.ComponentModel.ISupportInitialize)(this.dgvDocs)).EndInit();
            this.panelBottom.ResumeLayout(false);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        private System.Windows.Forms.Button btnDesdePlantilla;
    }
}
