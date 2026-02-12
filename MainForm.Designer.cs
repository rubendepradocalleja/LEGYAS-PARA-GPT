namespace LEGYAS
{
    partial class MainForm
    {
        private System.ComponentModel.IContainer components = null;

        private System.Windows.Forms.MenuStrip menuStrip1;
        private System.Windows.Forms.StatusStrip statusStrip1;
        private System.Windows.Forms.ToolStripStatusLabel toolStripStatusLabelUsuario;
        private System.Windows.Forms.ToolStripStatusLabel toolStripStatusLabelEmpresa;
        private System.Windows.Forms.ToolStripStatusLabel toolStripStatusLabelFecha;

        private System.Windows.Forms.SplitContainer splitMain;
        private System.Windows.Forms.Panel pnlNav;
        private System.Windows.Forms.Panel pnlHost;

        // Nueva navegación
        private System.Windows.Forms.Panel pnlNavHeader;
        private System.Windows.Forms.Label lblNavApp;        private System.Windows.Forms.TextBox txtNavSearch;
        private System.Windows.Forms.TreeView treeNav;

        // Menú
        private System.Windows.Forms.ToolStripMenuItem mnuArchivo;
        private System.Windows.Forms.ToolStripMenuItem mnuArchivoSalir;
        private System.Windows.Forms.ToolStripMenuItem mnuEmpresa;
        private System.Windows.Forms.ToolStripMenuItem mnuEmpresaSeleccionar;
        private System.Windows.Forms.ToolStripMenuItem mnuHerramientas;
        private System.Windows.Forms.ToolStripMenuItem mnuHerramientasBuscador;
        private System.Windows.Forms.ToolStripMenuItem mnuFiscal;
        private System.Windows.Forms.ToolStripMenuItem mnuFiscalConfig;
        private System.Windows.Forms.ToolStripMenuItem mnuFiscalListadoIvaRepercutido;
        private System.Windows.Forms.ToolStripMenuItem mnuFiscalListadoIvaSoportado;
        private System.Windows.Forms.ToolStripMenuItem mnuAdministracion;
        private System.Windows.Forms.ToolStripMenuItem mnuAdministracionUsuarios;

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
            this.components = new System.ComponentModel.Container();

            this.menuStrip1 = new System.Windows.Forms.MenuStrip();
            this.mnuArchivo = new System.Windows.Forms.ToolStripMenuItem();
            this.mnuArchivoSalir = new System.Windows.Forms.ToolStripMenuItem();
            this.mnuEmpresa = new System.Windows.Forms.ToolStripMenuItem();
            this.mnuEmpresaSeleccionar = new System.Windows.Forms.ToolStripMenuItem();
            this.mnuHerramientas = new System.Windows.Forms.ToolStripMenuItem();
            this.mnuHerramientasBuscador = new System.Windows.Forms.ToolStripMenuItem();
            this.mnuFiscal = new System.Windows.Forms.ToolStripMenuItem();
            this.mnuFiscalConfig = new System.Windows.Forms.ToolStripMenuItem();
            this.mnuFiscalListadoIvaRepercutido = new System.Windows.Forms.ToolStripMenuItem();
            this.mnuFiscalListadoIvaSoportado = new System.Windows.Forms.ToolStripMenuItem();
            this.mnuAdministracion = new System.Windows.Forms.ToolStripMenuItem();
            this.mnuAdministracionUsuarios = new System.Windows.Forms.ToolStripMenuItem();

            this.statusStrip1 = new System.Windows.Forms.StatusStrip();
            this.toolStripStatusLabelUsuario = new System.Windows.Forms.ToolStripStatusLabel();
            this.toolStripStatusLabelEmpresa = new System.Windows.Forms.ToolStripStatusLabel();
            this.toolStripStatusLabelFecha = new System.Windows.Forms.ToolStripStatusLabel();

            this.splitMain = new System.Windows.Forms.SplitContainer();
            this.pnlNav = new System.Windows.Forms.Panel();
            this.pnlHost = new System.Windows.Forms.Panel();

            // Nav (nuevo)
            this.pnlNavHeader = new System.Windows.Forms.Panel();
            this.lblNavApp = new System.Windows.Forms.Label();            this.txtNavSearch = new System.Windows.Forms.TextBox();
            this.treeNav = new System.Windows.Forms.TreeView();

            // ---------------- MENU ----------------
            this.menuStrip1.SuspendLayout();
            this.statusStrip1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.splitMain)).BeginInit();
            this.splitMain.Panel1.SuspendLayout();
            this.splitMain.Panel2.SuspendLayout();
            this.splitMain.SuspendLayout();
            this.pnlNav.SuspendLayout();
            this.pnlHost.SuspendLayout();
            this.pnlNavHeader.SuspendLayout();            this.SuspendLayout();

            // MenuStrip
            this.menuStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
                this.mnuArchivo,
                this.mnuEmpresa,
                this.mnuHerramientas,
                this.mnuFiscal,
                this.mnuAdministracion
            });
            this.menuStrip1.Location = new System.Drawing.Point(0, 0);
            this.menuStrip1.Name = "menuStrip1";
            this.menuStrip1.TabIndex = 0;
            this.menuStrip1.Text = "menuStrip1";

            // Archivo
            this.mnuArchivo.Name = "mnuArchivo";
            this.mnuArchivo.Text = "Archivo";
            this.mnuArchivo.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
                this.mnuArchivoSalir
            });

            this.mnuArchivoSalir.Name = "mnuArchivoSalir";
            this.mnuArchivoSalir.Text = "Salir";

            // Empresa
            this.mnuEmpresa.Name = "mnuEmpresa";
            this.mnuEmpresa.Text = "Empresa";
            this.mnuEmpresa.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
                this.mnuEmpresaSeleccionar
            });

            this.mnuEmpresaSeleccionar.Name = "mnuEmpresaSeleccionar";
            this.mnuEmpresaSeleccionar.Text = "Seleccionar";

            // Herramientas
            this.mnuHerramientas.Name = "mnuHerramientas";
            this.mnuHerramientas.Text = "Herramientas";
            this.mnuHerramientas.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
                this.mnuHerramientasBuscador
            });

            this.mnuHerramientasBuscador.Name = "mnuHerramientasBuscador";
            this.mnuHerramientasBuscador.Text = "Buscador";

            // Fiscal
            this.mnuFiscal.Name = "mnuFiscal";
            this.mnuFiscal.Text = "Fiscal";
            this.mnuFiscal.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
                this.mnuFiscalConfig,
                this.mnuFiscalListadoIvaRepercutido,
                this.mnuFiscalListadoIvaSoportado
            });

            this.mnuFiscalConfig.Name = "mnuFiscalConfig";
            this.mnuFiscalConfig.Text = "Configuración";
            this.mnuFiscalListadoIvaRepercutido.Name = "mnuFiscalListadoIvaRepercutido";
            this.mnuFiscalListadoIvaRepercutido.Text = "Listado IVA repercutido";
            this.mnuFiscalListadoIvaSoportado.Name = "mnuFiscalListadoIvaSoportado";
            this.mnuFiscalListadoIvaSoportado.Text = "Listado IVA soportado";

            // Administración
            this.mnuAdministracion.Name = "mnuAdministracion";
            this.mnuAdministracion.Text = "Administración";
            this.mnuAdministracion.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
                this.mnuAdministracionUsuarios
            });

            this.mnuAdministracionUsuarios.Name = "mnuAdministracionUsuarios";
            this.mnuAdministracionUsuarios.Text = "Usuarios";

            // ---------------- STATUS ----------------
            this.statusStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
                this.toolStripStatusLabelUsuario,
                this.toolStripStatusLabelEmpresa,
                this.toolStripStatusLabelFecha
            });
            this.statusStrip1.Location = new System.Drawing.Point(0, 706);
            this.statusStrip1.Name = "statusStrip1";
            this.statusStrip1.TabIndex = 2;
            this.statusStrip1.Text = "statusStrip1";

            this.toolStripStatusLabelUsuario.Name = "toolStripStatusLabelUsuario";
            this.toolStripStatusLabelUsuario.Text = "Usuario: —";

            this.toolStripStatusLabelEmpresa.Name = "toolStripStatusLabelEmpresa";
            this.toolStripStatusLabelEmpresa.Text = "Empresa: (no seleccionada)";

            this.toolStripStatusLabelFecha.Name = "toolStripStatusLabelFecha";
            this.toolStripStatusLabelFecha.Spring = true;
            this.toolStripStatusLabelFecha.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            this.toolStripStatusLabelFecha.Text = "";

            // ---------------- SPLIT ----------------
            this.splitMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.splitMain.Location = new System.Drawing.Point(0, 24);
            this.splitMain.Name = "splitMain";
            this.splitMain.Orientation = System.Windows.Forms.Orientation.Vertical;
            this.splitMain.SplitterDistance = 420;
            this.splitMain.SplitterWidth = 6;

            // Panel1 (Nav)
            this.splitMain.Panel1.Controls.Add(this.pnlNav);

// Panel2 (Host)
            this.splitMain.Panel2.Controls.Add(this.pnlHost);

            // pnlNav (contenedor de navegación)
            this.pnlNav.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlNav.Name = "pnlNav";
            this.pnlNav.TabIndex = 0;

            this.pnlNav.Controls.Add(this.treeNav);
            this.pnlNav.Controls.Add(this.txtNavSearch);
            this.pnlNav.Controls.Add(this.pnlNavHeader);

            // pnlHost
            this.pnlHost.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlHost.Name = "pnlHost";
            this.pnlHost.TabIndex = 1;

            // ---------------- NAV HEADER ----------------
            this.pnlNavHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlNavHeader.Height = 64;
            this.pnlNavHeader.Padding = new System.Windows.Forms.Padding(10, 10, 10, 6);
            this.pnlNavHeader.BackColor = System.Drawing.Color.FromArgb(70, 74, 118);

            // lblNavApp
            this.lblNavApp.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblNavApp.Height = 28;
            this.lblNavApp.Text = "LEGYAS";
            this.lblNavApp.ForeColor = System.Drawing.Color.White;
            this.lblNavApp.Font = new System.Drawing.Font(System.Drawing.SystemFonts.MessageBoxFont.FontFamily, 14f, System.Drawing.FontStyle.Bold);
            this.lblNavApp.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;

            // Buttons
            // Search textbox
            this.txtNavSearch.Dock = System.Windows.Forms.DockStyle.Top;
            this.txtNavSearch.Font = new System.Drawing.Font(System.Drawing.SystemFonts.MessageBoxFont.FontFamily, 11f, System.Drawing.FontStyle.Regular);
            this.txtNavSearch.Height = 34;
            this.txtNavSearch.Margin = new System.Windows.Forms.Padding(0);            // Tree
            this.treeNav.Dock = System.Windows.Forms.DockStyle.Fill;
            this.treeNav.HideSelection = false;
            this.treeNav.FullRowSelect = true;
            this.treeNav.Font = new System.Drawing.Font(System.Drawing.SystemFonts.MessageBoxFont.FontFamily, 11f, System.Drawing.FontStyle.Regular);
            this.treeNav.ItemHeight = 26;
            this.treeNav.Name = "treeNav";

            // ---------------- MAIN FORM ----------------
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1220, 728);
            this.Controls.Add(this.splitMain);
            this.Controls.Add(this.statusStrip1);
            this.Controls.Add(this.menuStrip1);

            this.MainMenuStrip = this.menuStrip1;
            this.Name = "MainForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "LEGYAS";
            this.WindowState = System.Windows.Forms.FormWindowState.Maximized;

            this.menuStrip1.ResumeLayout(false);
            this.menuStrip1.PerformLayout();
            this.statusStrip1.ResumeLayout(false);
            this.statusStrip1.PerformLayout();
            this.splitMain.Panel1.ResumeLayout(false);
            this.splitMain.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.splitMain)).EndInit();
            this.splitMain.ResumeLayout(false);
            this.pnlNav.ResumeLayout(false);
            this.pnlHost.ResumeLayout(false);
            this.pnlNavHeader.ResumeLayout(false);            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion
    }
}
