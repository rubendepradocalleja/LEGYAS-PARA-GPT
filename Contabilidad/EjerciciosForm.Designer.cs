using System.Drawing;
using System.Windows.Forms;

namespace LEGYAS
{
    partial class EjerciciosForm
    {
        private System.ComponentModel.IContainer components = null;

        private DataGridView gridEjercicios;
        private DataGridViewTextBoxColumn colAnio;
        private DataGridViewTextBoxColumn colInicio;
        private DataGridViewTextBoxColumn colFin;
        private DataGridViewTextBoxColumn colAuto;
        private DataGridViewTextBoxColumn colEstado;

        private Button btnRefrescar;

        private GroupBox grpAbrir;
        private NumericUpDown nudAnio;
        private DateTimePicker dtpInicio;
        private DateTimePicker dtpFin;
        private Label lblAnio;
        private Label lblInicio;
        private Label lblFin;
        private CheckBox chkGenerarApertura;
        private Button btnAbrir;

        private GroupBox grpCerrar;
        private Button btnReversoCierre;
        private Button btnDeshacerCierre;
        private Button btnHuella;
        private Button btnCierreCadena;
        private Button btnCierreCompleto;
        private Button btnCerrar;

        private GroupBox grpBloqueo;
        private Label lblBloqueoActual;
        private DateTimePicker dtpBloquearHasta;
        private TextBox txtMotivo;
        private TextBox txtUsuario;
        private Label lblBloquearHasta;
        private Label lblMotivo;
        private Label lblUsuario;
        private Button btnBloquear;

        private Button btnCerrarVentana;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
                components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.gridEjercicios = new System.Windows.Forms.DataGridView();
            this.colAnio = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colInicio = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colFin = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colAuto = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colEstado = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.btnRefrescar = new System.Windows.Forms.Button();
            this.grpAbrir = new System.Windows.Forms.GroupBox();
            this.lblAnio = new System.Windows.Forms.Label();
            this.lblInicio = new System.Windows.Forms.Label();
            this.lblFin = new System.Windows.Forms.Label();
            this.nudAnio = new System.Windows.Forms.NumericUpDown();
            this.dtpInicio = new System.Windows.Forms.DateTimePicker();
            this.dtpFin = new System.Windows.Forms.DateTimePicker();
            this.chkGenerarApertura = new System.Windows.Forms.CheckBox();
            this.btnAbrir = new System.Windows.Forms.Button();
            this.grpCerrar = new System.Windows.Forms.GroupBox();
            this.btnReversoCierre = new System.Windows.Forms.Button();
            this.btnDeshacerCierre = new System.Windows.Forms.Button();
            this.btnHuella = new System.Windows.Forms.Button();
            this.btnCierreCadena = new System.Windows.Forms.Button();
            this.btnCierreCompleto = new System.Windows.Forms.Button();
            this.btnCerrar = new System.Windows.Forms.Button();
            this.grpBloqueo = new System.Windows.Forms.GroupBox();
            this.lblBloqueoActual = new System.Windows.Forms.Label();
            this.lblBloquearHasta = new System.Windows.Forms.Label();
            this.dtpBloquearHasta = new System.Windows.Forms.DateTimePicker();
            this.lblMotivo = new System.Windows.Forms.Label();
            this.txtMotivo = new System.Windows.Forms.TextBox();
            this.lblUsuario = new System.Windows.Forms.Label();
            this.txtUsuario = new System.Windows.Forms.TextBox();
            this.btnBloquear = new System.Windows.Forms.Button();
            this.btnCerrarVentana = new System.Windows.Forms.Button();
            ((System.ComponentModel.ISupportInitialize)(this.gridEjercicios)).BeginInit();
            this.grpAbrir.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.nudAnio)).BeginInit();
            this.grpCerrar.SuspendLayout();
            this.grpBloqueo.SuspendLayout();
            this.SuspendLayout();
            // 
            // gridEjercicios
            // 
            this.gridEjercicios.AllowUserToAddRows = false;
            this.gridEjercicios.AllowUserToDeleteRows = false;
            this.gridEjercicios.ReadOnly = true;
            this.gridEjercicios.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.gridEjercicios.MultiSelect = false;
            this.gridEjercicios.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.gridEjercicios.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colAnio,
            this.colInicio,
            this.colFin,
            this.colAuto,
            this.colEstado});
            this.gridEjercicios.Location = new System.Drawing.Point(12, 12);
            this.gridEjercicios.Name = "gridEjercicios";
            this.gridEjercicios.Size = new System.Drawing.Size(740, 220);
            this.gridEjercicios.TabIndex = 0;
            // 
            // colAnio
            // 
            this.colAnio.DataPropertyName = "ANIO";
            this.colAnio.HeaderText = "Año";
            this.colAnio.Name = "colAnio";
            // 
            // colInicio
            // 
            this.colInicio.DataPropertyName = "FECHA_INICIO";
            this.colInicio.HeaderText = "Inicio";
            this.colInicio.Name = "colInicio";
            // 
            // colFin
            // 
            this.colFin.DataPropertyName = "FECHA_FIN";
            this.colFin.HeaderText = "Fin";
            this.colFin.Name = "colFin";
            // 
            // colAuto
            // 
            this.colAuto.DataPropertyName = "AUTO_ASIENTOS";
            this.colAuto.HeaderText = "Auto";
            this.colAuto.Name = "colAuto";
            this.colAuto.Width = 60;
            // 
            // 
            // colEstado
            // 
            this.colEstado.DataPropertyName = "ESTADO";
            this.colEstado.HeaderText = "Estado";
            this.colEstado.Name = "colEstado";
            // 
            // btnRefrescar
            // 
            this.btnRefrescar.Location = new System.Drawing.Point(758, 12);
            this.btnRefrescar.Name = "btnRefrescar";
            this.btnRefrescar.Size = new System.Drawing.Size(140, 30);
            this.btnRefrescar.TabIndex = 1;
            this.btnRefrescar.Text = "Refrescar";
            this.btnRefrescar.UseVisualStyleBackColor = true;
            this.btnRefrescar.Click += new System.EventHandler(this.btnRefrescar_Click);
            // 
            // grpAbrir
            // 
            this.grpAbrir.Controls.Add(this.lblAnio);
            this.grpAbrir.Controls.Add(this.nudAnio);
            this.grpAbrir.Controls.Add(this.lblInicio);
            this.grpAbrir.Controls.Add(this.dtpInicio);
            this.grpAbrir.Controls.Add(this.lblFin);
            this.grpAbrir.Controls.Add(this.dtpFin);
            this.grpAbrir.Controls.Add(this.chkGenerarApertura);
            this.grpAbrir.Controls.Add(this.btnAbrir);
            this.grpAbrir.Location = new System.Drawing.Point(12, 242);
            this.grpAbrir.Name = "grpAbrir";
            this.grpAbrir.Size = new System.Drawing.Size(886, 86);
            this.grpAbrir.TabIndex = 2;
            this.grpAbrir.TabStop = false;
            this.grpAbrir.Text = "Abrir ejercicio";
            // 
            // lblAnio
            // 
            this.lblAnio.AutoSize = true;
            this.lblAnio.Location = new System.Drawing.Point(12, 24);
            this.lblAnio.Name = "lblAnio";
            this.lblAnio.Size = new System.Drawing.Size(26, 15);
            this.lblAnio.TabIndex = 0;
            this.lblAnio.Text = "Año";
            // 
            // nudAnio
            // 
            this.nudAnio.Location = new System.Drawing.Point(12, 44);
            this.nudAnio.Maximum = new decimal(new int[] {
            2100,
            0,
            0,
            0});
            this.nudAnio.Minimum = new decimal(new int[] {
            1900,
            0,
            0,
            0});
            this.nudAnio.Name = "nudAnio";
            this.nudAnio.Size = new System.Drawing.Size(90, 23);
            this.nudAnio.TabIndex = 1;
            this.nudAnio.Value = new decimal(new int[] {
            2025,
            0,
            0,
            0});
            // 
            // lblInicio
            // 
            this.lblInicio.AutoSize = true;
            this.lblInicio.Location = new System.Drawing.Point(120, 24);
            this.lblInicio.Name = "lblInicio";
            this.lblInicio.Size = new System.Drawing.Size(34, 15);
            this.lblInicio.TabIndex = 2;
            this.lblInicio.Text = "Inicio";
            // 
            // dtpInicio
            // 
            this.dtpInicio.Format = System.Windows.Forms.DateTimePickerFormat.Short;
            this.dtpInicio.Location = new System.Drawing.Point(120, 44);
            this.dtpInicio.Name = "dtpInicio";
            this.dtpInicio.Size = new System.Drawing.Size(130, 23);
            this.dtpInicio.TabIndex = 3;
            // 
            // lblFin
            // 
            this.lblFin.AutoSize = true;
            this.lblFin.Location = new System.Drawing.Point(268, 24);
            this.lblFin.Name = "lblFin";
            this.lblFin.Size = new System.Drawing.Size(23, 15);
            this.lblFin.TabIndex = 4;
            this.lblFin.Text = "Fin";
            // 
            // dtpFin
            // 
            this.dtpFin.Format = System.Windows.Forms.DateTimePickerFormat.Short;
            this.dtpFin.Location = new System.Drawing.Point(268, 44);
            this.dtpFin.Name = "dtpFin";
            this.dtpFin.Size = new System.Drawing.Size(130, 23);
            this.dtpFin.TabIndex = 5;
            // 
            // chkGenerarApertura
            // 
            this.chkGenerarApertura.AutoSize = true;
            this.chkGenerarApertura.Location = new System.Drawing.Point(420, 46);
            this.chkGenerarApertura.Name = "chkGenerarApertura";
            this.chkGenerarApertura.Size = new System.Drawing.Size(202, 19);
            this.chkGenerarApertura.TabIndex = 6;
            this.chkGenerarApertura.Text = "Generar asiento de apertura";
            this.chkGenerarApertura.UseVisualStyleBackColor = true;
            this.chkGenerarApertura.Checked = true;
            // 
            // btnAbrir
            // 
            this.btnAbrir.Location = new System.Drawing.Point(730, 32);
            this.btnAbrir.Name = "btnAbrir";
            this.btnAbrir.Size = new System.Drawing.Size(140, 40);
            this.btnAbrir.TabIndex = 7;
            this.btnAbrir.Text = "Abrir";
            this.btnAbrir.UseVisualStyleBackColor = true;
            this.btnAbrir.Click += new System.EventHandler(this.btnAbrir_Click);
            // 
            // grpCerrar
            // 
            this.grpCerrar.Controls.Add(this.btnReversoCierre);
            this.grpCerrar.Controls.Add(this.btnDeshacerCierre);
            this.grpCerrar.Controls.Add(this.btnHuella);
            this.grpCerrar.Controls.Add(this.btnCierreCadena);
            this.grpCerrar.Controls.Add(this.btnCierreCompleto);
            this.grpCerrar.Controls.Add(this.btnCerrar);
            this.grpCerrar.Location = new System.Drawing.Point(12, 334);
            this.grpCerrar.Name = "grpCerrar";
            this.grpCerrar.Size = new System.Drawing.Size(886, 70);
            this.grpCerrar.TabIndex = 3;
            this.grpCerrar.TabStop = false;
            this.grpCerrar.Text = "Cerrar ejercicio (seleccionado)";
            // 
            // btnReversoCierre
            // 
            this.btnReversoCierre.Location = new System.Drawing.Point(12, 24);
            this.btnReversoCierre.Name = "btnReversoCierre";
            this.btnReversoCierre.Size = new System.Drawing.Size(140, 34);
            this.btnReversoCierre.TabIndex = 0;
            this.btnReversoCierre.Text = "Reverso cierre";
            this.btnReversoCierre.UseVisualStyleBackColor = true;
            this.btnReversoCierre.Click += new System.EventHandler(this.btnReversoCierre_Click);
            // 
            // btnDeshacerCierre
            // 
            this.btnDeshacerCierre.Location = new System.Drawing.Point(158, 24);
            this.btnDeshacerCierre.Name = "btnDeshacerCierre";
            this.btnDeshacerCierre.Size = new System.Drawing.Size(140, 34);
            this.btnDeshacerCierre.TabIndex = 1;
            this.btnDeshacerCierre.Text = "Deshacer cierre";
            this.btnDeshacerCierre.UseVisualStyleBackColor = true;
            this.btnDeshacerCierre.Click += new System.EventHandler(this.btnDeshacerCierre_Click);
            // 
            // btnHuella
            // 
            this.btnHuella.Location = new System.Drawing.Point(304, 24);
            this.btnHuella.Name = "btnHuella";
            this.btnHuella.Size = new System.Drawing.Size(90, 34);
            this.btnHuella.TabIndex = 2;
            this.btnHuella.Text = "Huella";
            this.btnHuella.UseVisualStyleBackColor = true;
            this.btnHuella.Click += new System.EventHandler(this.btnHuella_Click);
            // 
            // btnCierreCadena
            // 
            this.btnCierreCadena.Location = new System.Drawing.Point(400, 24);
            this.btnCierreCadena.Name = "btnCierreCadena";
            this.btnCierreCadena.Size = new System.Drawing.Size(170, 34);
            this.btnCierreCadena.TabIndex = 3;
            this.btnCierreCadena.Text = "Cierre + Apertura";
            this.btnCierreCadena.UseVisualStyleBackColor = true;
            this.btnCierreCadena.Click += new System.EventHandler(this.btnCierreCadena_Click);
            // 
            // btnCierreCompleto
            // 
            this.btnCierreCompleto.Location = new System.Drawing.Point(576, 24);
            this.btnCierreCompleto.Name = "btnCierreCompleto";
            this.btnCierreCompleto.Size = new System.Drawing.Size(170, 34);
            this.btnCierreCompleto.TabIndex = 4;
            this.btnCierreCompleto.Text = "Cierre completo";
            this.btnCierreCompleto.UseVisualStyleBackColor = true;
            this.btnCierreCompleto.Click += new System.EventHandler(this.btnCierreCompleto_Click);
            // 
            // btnCerrar
            // 
            this.btnCerrar.Location = new System.Drawing.Point(752, 24);
            this.btnCerrar.Name = "btnCerrar";
            this.btnCerrar.Size = new System.Drawing.Size(118, 34);
            this.btnCerrar.TabIndex = 5;
            this.btnCerrar.Text = "Cerrar";
            this.btnCerrar.UseVisualStyleBackColor = true;
            this.btnCerrar.Click += new System.EventHandler(this.btnCerrar_Click);
            // 
            // grpBloqueo
            // 
            this.grpBloqueo.Controls.Add(this.lblBloqueoActual);
            this.grpBloqueo.Controls.Add(this.lblBloquearHasta);
            this.grpBloqueo.Controls.Add(this.dtpBloquearHasta);
            this.grpBloqueo.Controls.Add(this.lblMotivo);
            this.grpBloqueo.Controls.Add(this.txtMotivo);
            this.grpBloqueo.Controls.Add(this.lblUsuario);
            this.grpBloqueo.Controls.Add(this.txtUsuario);
            this.grpBloqueo.Controls.Add(this.btnBloquear);
            this.grpBloqueo.Location = new System.Drawing.Point(12, 410);
            this.grpBloqueo.Name = "grpBloqueo";
            this.grpBloqueo.Size = new System.Drawing.Size(886, 130);
            this.grpBloqueo.TabIndex = 4;
            this.grpBloqueo.TabStop = false;
            this.grpBloqueo.Text = "Bloqueo";
            // 
            // lblBloqueoActual
            // 
            this.lblBloqueoActual.AutoSize = true;
            this.lblBloqueoActual.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point);
            this.lblBloqueoActual.Location = new System.Drawing.Point(12, 24);
            this.lblBloqueoActual.Name = "lblBloqueoActual";
            this.lblBloqueoActual.Size = new System.Drawing.Size(180, 15);
            this.lblBloqueoActual.TabIndex = 0;
            this.lblBloqueoActual.Text = "Bloqueo actual: (cargando)";
            // 
            // lblBloquearHasta
            // 
            this.lblBloquearHasta.AutoSize = true;
            this.lblBloquearHasta.Location = new System.Drawing.Point(12, 54);
            this.lblBloquearHasta.Name = "lblBloquearHasta";
            this.lblBloquearHasta.Size = new System.Drawing.Size(87, 15);
            this.lblBloquearHasta.TabIndex = 1;
            this.lblBloquearHasta.Text = "Bloquear hasta";
            // 
            // dtpBloquearHasta
            // 
            this.dtpBloquearHasta.Format = System.Windows.Forms.DateTimePickerFormat.Short;
            this.dtpBloquearHasta.Location = new System.Drawing.Point(120, 50);
            this.dtpBloquearHasta.Name = "dtpBloquearHasta";
            this.dtpBloquearHasta.Size = new System.Drawing.Size(130, 23);
            this.dtpBloquearHasta.TabIndex = 2;
            // 
            // lblMotivo
            // 
            this.lblMotivo.AutoSize = true;
            this.lblMotivo.Location = new System.Drawing.Point(12, 84);
            this.lblMotivo.Name = "lblMotivo";
            this.lblMotivo.Size = new System.Drawing.Size(45, 15);
            this.lblMotivo.TabIndex = 3;
            this.lblMotivo.Text = "Motivo";
            // 
            // txtMotivo
            // 
            this.txtMotivo.Location = new System.Drawing.Point(120, 80);
            this.txtMotivo.Name = "txtMotivo";
            this.txtMotivo.Size = new System.Drawing.Size(480, 23);
            this.txtMotivo.TabIndex = 4;
            // 
            // lblUsuario
            // 
            this.lblUsuario.AutoSize = true;
            this.lblUsuario.Location = new System.Drawing.Point(620, 84);
            this.lblUsuario.Name = "lblUsuario";
            this.lblUsuario.Size = new System.Drawing.Size(47, 15);
            this.lblUsuario.TabIndex = 5;
            this.lblUsuario.Text = "Usuario";
            // 
            // txtUsuario
            // 
            this.txtUsuario.Location = new System.Drawing.Point(680, 80);
            this.txtUsuario.Name = "txtUsuario";
            this.txtUsuario.Size = new System.Drawing.Size(190, 23);
            this.txtUsuario.TabIndex = 6;
            // 
            // btnBloquear
            // 
            this.btnBloquear.Location = new System.Drawing.Point(730, 44);
            this.btnBloquear.Name = "btnBloquear";
            this.btnBloquear.Size = new System.Drawing.Size(140, 30);
            this.btnBloquear.TabIndex = 7;
            this.btnBloquear.Text = "Guardar bloqueo";
            this.btnBloquear.UseVisualStyleBackColor = true;
            this.btnBloquear.Click += new System.EventHandler(this.btnBloquear_Click);
            // 
            // btnCerrarVentana
            // 
            this.btnCerrarVentana.Location = new System.Drawing.Point(758, 558);
            this.btnCerrarVentana.Name = "btnCerrarVentana";
            this.btnCerrarVentana.Size = new System.Drawing.Size(140, 34);
            this.btnCerrarVentana.TabIndex = 5;
            this.btnCerrarVentana.Text = "Cerrar";
            this.btnCerrarVentana.UseVisualStyleBackColor = true;
            this.btnCerrarVentana.Click += new System.EventHandler(this.btnCerrarVentana_Click);
            // 
            // EjerciciosForm
            // 
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(910, 604);
            this.Controls.Add(this.btnCerrarVentana);
            this.Controls.Add(this.grpBloqueo);
            this.Controls.Add(this.grpCerrar);
            this.Controls.Add(this.grpAbrir);
            this.Controls.Add(this.btnRefrescar);
            this.Controls.Add(this.gridEjercicios);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "EjerciciosForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Ejercicios contables";
            this.Load += new System.EventHandler(this.EjerciciosForm_Load);
            ((System.ComponentModel.ISupportInitialize)(this.gridEjercicios)).EndInit();
            this.grpAbrir.ResumeLayout(false);
            this.grpAbrir.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.nudAnio)).EndInit();
            this.grpCerrar.ResumeLayout(false);
            this.grpBloqueo.ResumeLayout(false);
            this.grpBloqueo.PerformLayout();
            this.ResumeLayout(false);
        }
    }
}
