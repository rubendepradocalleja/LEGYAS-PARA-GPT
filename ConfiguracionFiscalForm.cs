using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using FiscalEmpresaConfig = LEGYAS.Facturacion.FiscalConfigService.FiscalEmpresaConfig;

namespace LEGYAS.Facturacion
{
    public partial class ConfiguracionFiscalForm : Form
    {
        private readonly int _empresaId;
        private readonly FiscalConfigService _svc;
        private FiscalEmpresaConfig _cfg;

        // Controles añadidos runtime (sin tocar Designer)
        private CheckBox chkSiiActivo;
        private ComboBox cmbSiiTerritorio;

        private CheckBox chkTbaiActivo;
        private TextBox txtTbaiLicencia, txtTbaiSwNombre, txtTbaiSwVersion, txtTbaiSwNumInst, txtTbaiSwNifDes, txtTbaiSwNombreDes;
        private TextBox txtTbaiPolicyUrl, txtTbaiPolicyHashB64, txtTbaiPolicyHashAlg, txtTbaiPolicyQualifierUrl;

        private TabPage tabSif;
        private CheckBox chkSifActivo;
        private TextBox txtSifCertPath, txtSifCertPass;
        private Button btnSifBuscarCert;

        public ConfiguracionFiscalForm(int empresaId)
        {
            _empresaId = empresaId;
            _svc = new FiscalConfigService();

            InitializeComponent();

            // Combos base
            if (cmbSiiEntorno.Items.Count == 0)
            {
                cmbSiiEntorno.Items.Add("PRUEBAS");
                cmbSiiEntorno.Items.Add("PRODUCCION");
            }
            if (cmbTbaiEntorno.Items.Count == 0)
            {
                cmbTbaiEntorno.Items.Add("PRUEBAS");
                cmbTbaiEntorno.Items.Add("PRODUCCION");
            }
            if (cmbTbaiTerritorio.Items.Count == 0)
            {
                cmbTbaiTerritorio.Items.Add("ARABA");
                cmbTbaiTerritorio.Items.Add("BIZKAIA");
                cmbTbaiTerritorio.Items.Add("GIPUZKOA");
                cmbTbaiTerritorio.Items.Add("NAVARRA");
            }

            BuildRuntimeUi();

            this.Load += (_, __) => LoadConfig();

            btnSiiBuscarCert.Click += (_, __) => BrowseCertificate(txtSiiCertPath);
            btnTbaiBuscarCert.Click += (_, __) => BrowseCertificate(txtTbaiCertPath);
            btnLroeBuscarRuta.Click += (_, __) => BrowseFolder(txtLroeRutaExport);

            if (btnSifBuscarCert != null)
                btnSifBuscarCert.Click += (_, __) => BrowseCertificate(txtSifCertPath);

            btnGuardar.Click += (_, __) =>
            {
                try
                {
                    SaveConfig();
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, "Guardar configuración fiscal", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };

            btnCancelar.Click += (_, __) =>
            {
                this.DialogResult = DialogResult.Cancel;
                this.Close();
            };
        }

        private void BuildRuntimeUi()
        {
            // =======================
            // SII: grupo avanzado
            // =======================
            var grpSiiAdv = new GroupBox
            {
                Text = "SII (avanzado)",
                Left = 10,
                Top = 110,
                Width = 726,
                Height = 90
            };
            tabSii.Controls.Add(grpSiiAdv);

            chkSiiActivo = new CheckBox
            {
                Text = "Activar SII",
                Left = 14,
                Top = 25,
                AutoSize = true
            };
            grpSiiAdv.Controls.Add(chkSiiActivo);

            var lblTerr = new Label
            {
                Text = "Territorio:",
                Left = 14,
                Top = 55,
                AutoSize = true
            };
            grpSiiAdv.Controls.Add(lblTerr);

            cmbSiiTerritorio = new ComboBox
            {
                Left = 110,
                Top = 51,
                Width = 200,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cmbSiiTerritorio.Items.Add("COMUN");
            cmbSiiTerritorio.Items.Add("BIZKAIA");
            cmbSiiTerritorio.Items.Add("GIPUZKOA");
            cmbSiiTerritorio.Items.Add("ARABA");
            grpSiiAdv.Controls.Add(cmbSiiTerritorio);

            // =======================
            // TBAI: grupo avanzado
            // =======================
            var grpTbaiAdv = new GroupBox
            {
                Text = "TicketBAI (software/policy)",
                Left = 10,
                Top = 110,
                Width = 726,
                Height = 190
            };
            tabTbai.Controls.Add(grpTbaiAdv);

            chkTbaiActivo = new CheckBox { Text = "Activar TicketBAI", Left = 14, Top = 25, AutoSize = true };
            grpTbaiAdv.Controls.Add(chkTbaiActivo);

            int xL = 14, xF = 110, y = 55, dy = 24;

            grpTbaiAdv.Controls.Add(new Label { Text = "Licencia:", Left = xL, Top = y + 4, AutoSize = true });
            txtTbaiLicencia = new TextBox { Left = xF, Top = y, Width = 250 };
            grpTbaiAdv.Controls.Add(txtTbaiLicencia);

            grpTbaiAdv.Controls.Add(new Label { Text = "Software nombre:", Left = 380, Top = y + 4, AutoSize = true });
            txtTbaiSwNombre = new TextBox { Left = 490, Top = y, Width = 210 };
            grpTbaiAdv.Controls.Add(txtTbaiSwNombre);

            y += dy;
            grpTbaiAdv.Controls.Add(new Label { Text = "Software versión:", Left = xL, Top = y + 4, AutoSize = true });
            txtTbaiSwVersion = new TextBox { Left = xF, Top = y, Width = 250 };
            grpTbaiAdv.Controls.Add(txtTbaiSwVersion);

            grpTbaiAdv.Controls.Add(new Label { Text = "Nº instalación:", Left = 380, Top = y + 4, AutoSize = true });
            txtTbaiSwNumInst = new TextBox { Left = 490, Top = y, Width = 210 };
            grpTbaiAdv.Controls.Add(txtTbaiSwNumInst);

            y += dy;
            grpTbaiAdv.Controls.Add(new Label { Text = "NIF desarrollador:", Left = xL, Top = y + 4, AutoSize = true });
            txtTbaiSwNifDes = new TextBox { Left = xF, Top = y, Width = 250 };
            grpTbaiAdv.Controls.Add(txtTbaiSwNifDes);

            grpTbaiAdv.Controls.Add(new Label { Text = "Nombre desarrollador:", Left = 380, Top = y + 4, AutoSize = true });
            txtTbaiSwNombreDes = new TextBox { Left = 490, Top = y, Width = 210 };
            grpTbaiAdv.Controls.Add(txtTbaiSwNombreDes);

            y += dy;
            grpTbaiAdv.Controls.Add(new Label { Text = "Policy URL:", Left = xL, Top = y + 4, AutoSize = true });
            txtTbaiPolicyUrl = new TextBox { Left = xF, Top = y, Width = 590 };
            grpTbaiAdv.Controls.Add(txtTbaiPolicyUrl);

            y += dy;
            grpTbaiAdv.Controls.Add(new Label { Text = "Policy hash (b64):", Left = xL, Top = y + 4, AutoSize = true });
            txtTbaiPolicyHashB64 = new TextBox { Left = xF, Top = y, Width = 590 };
            grpTbaiAdv.Controls.Add(txtTbaiPolicyHashB64);

            y += dy;
            grpTbaiAdv.Controls.Add(new Label { Text = "Policy hash alg:", Left = xL, Top = y + 4, AutoSize = true });
            txtTbaiPolicyHashAlg = new TextBox { Left = xF, Top = y, Width = 590 };
            grpTbaiAdv.Controls.Add(txtTbaiPolicyHashAlg);

            y += dy;
            grpTbaiAdv.Controls.Add(new Label { Text = "Policy qualifier URL:", Left = xL, Top = y + 4, AutoSize = true });
            txtTbaiPolicyQualifierUrl = new TextBox { Left = xF, Top = y, Width = 590 };
            grpTbaiAdv.Controls.Add(txtTbaiPolicyQualifierUrl);

            // =======================
            // SIF: tab nueva
            // =======================
            tabSif = new TabPage { Text = "SIF" };
            tabMain.TabPages.Add(tabSif);

            var grpSif = new GroupBox
            {
                Text = "SIF (configuración)",
                Left = 10,
                Top = 10,
                Width = 726,
                Height = 120
            };
            tabSif.Controls.Add(grpSif);

            chkSifActivo = new CheckBox { Text = "Activar SIF", Left = 14, Top = 25, AutoSize = true };
            grpSif.Controls.Add(chkSifActivo);

            grpSif.Controls.Add(new Label { Text = "Certificado:", Left = 14, Top = 55, AutoSize = true });
            txtSifCertPath = new TextBox { Left = 110, Top = 51, Width = 525 };
            grpSif.Controls.Add(txtSifCertPath);

            btnSifBuscarCert = new Button { Text = "Examinar", Left = 641, Top = 49, Width = 75 };
            grpSif.Controls.Add(btnSifBuscarCert);

            grpSif.Controls.Add(new Label { Text = "Password:", Left = 14, Top = 85, AutoSize = true });
            txtSifCertPass = new TextBox { Left = 110, Top = 81, Width = 250, UseSystemPasswordChar = true };
            grpSif.Controls.Add(txtSifCertPass);
        }

        private void LoadConfig()
        {
            _cfg = _svc.GetOrCreate(_empresaId);

            // SII base
            SelectComboValue(cmbSiiEntorno, _cfg.SiiEntorno, "PRUEBAS");
            txtSiiCertPath.Text = _cfg.SiiCertRuta ?? "";
            txtSiiCertPass.Text = _cfg.SiiCertPassword ?? "";

            // SII avanzado
            chkSiiActivo.Checked = _cfg.SiiActivo;
            SelectComboValue(cmbSiiTerritorio, _cfg.SiiTerritorio, "COMUN");

            // TicketBAI base
            SelectComboValue(cmbTbaiEntorno, _cfg.TbaiEntorno, "PRUEBAS");
            SelectComboValue(cmbTbaiTerritorio, _cfg.TbaiTerritorio, "BIZKAIA");
            txtTbaiCertPath.Text = _cfg.TbaiCertRuta ?? "";
            txtTbaiCertPass.Text = _cfg.TbaiCertPassword ?? "";

            // TicketBAI avanzado
            chkTbaiActivo.Checked = _cfg.TbaiActivo;
            txtTbaiLicencia.Text = _cfg.TbaiLicencia ?? "";
            txtTbaiSwNombre.Text = _cfg.TbaiSwNombre ?? "LEGYAS";
            txtTbaiSwVersion.Text = _cfg.TbaiSwVersion ?? "1.0";
            txtTbaiSwNumInst.Text = _cfg.TbaiSwNumInst ?? "1";
            txtTbaiSwNifDes.Text = _cfg.TbaiSwNifDes ?? "";
            txtTbaiSwNombreDes.Text = _cfg.TbaiSwNombreDes ?? "";
            txtTbaiPolicyUrl.Text = _cfg.TbaiPolicyUrl ?? "http://ticketbai.eus/politicafirma";
            txtTbaiPolicyHashB64.Text = _cfg.TbaiPolicyHashB64 ?? "";
            txtTbaiPolicyHashAlg.Text = _cfg.TbaiPolicyHashAlg ?? "http://www.w3.org/2001/04/xmlenc#sha256";
            txtTbaiPolicyQualifierUrl.Text = _cfg.TbaiPolicyQualifierUrl ?? "";

            // LROE
            txtLroeRutaExport.Text = _cfg.LroeRutaExport ?? "";

            // SIF
            if (chkSifActivo != null) chkSifActivo.Checked = _cfg.SifActivo;
            if (txtSifCertPath != null) txtSifCertPath.Text = _cfg.SifCertRuta ?? "";
            if (txtSifCertPass != null) txtSifCertPass.Text = _cfg.SifCertPassword ?? "";
        }

        private void SaveConfig()
        {
            if (_cfg == null) _cfg = new FiscalEmpresaConfig { EmpresaId = _empresaId };

            // Flags
            _cfg.SiiActivo = chkSiiActivo != null && chkSiiActivo.Checked;
            _cfg.TbaiActivo = chkTbaiActivo != null && chkTbaiActivo.Checked;
            _cfg.SifActivo = chkSifActivo != null && chkSifActivo.Checked;

            // SII
            _cfg.SiiEntorno = (cmbSiiEntorno.SelectedItem?.ToString() ?? "PRUEBAS").Trim();
            _cfg.SiiTerritorio = (cmbSiiTerritorio?.SelectedItem?.ToString() ?? _cfg.SiiTerritorio ?? "COMUN").Trim();
            _cfg.SiiCertRuta = (txtSiiCertPath.Text ?? "").Trim();
            _cfg.SiiCertPassword = (txtSiiCertPass.Text ?? "").Trim();

            // TicketBAI
            _cfg.TbaiEntorno = (cmbTbaiEntorno.SelectedItem?.ToString() ?? "PRUEBAS").Trim();
            _cfg.TbaiTerritorio = (cmbTbaiTerritorio.SelectedItem?.ToString() ?? "BIZKAIA").Trim();
            _cfg.TbaiCertRuta = (txtTbaiCertPath.Text ?? "").Trim();
            _cfg.TbaiCertPassword = (txtTbaiCertPass.Text ?? "").Trim();

            _cfg.TbaiLicencia = (txtTbaiLicencia?.Text ?? "").Trim();
            _cfg.TbaiSwNombre = (txtTbaiSwNombre?.Text ?? "LEGYAS").Trim();
            _cfg.TbaiSwVersion = (txtTbaiSwVersion?.Text ?? "1.0").Trim();
            _cfg.TbaiSwNumInst = (txtTbaiSwNumInst?.Text ?? "1").Trim();
            _cfg.TbaiSwNifDes = (txtTbaiSwNifDes?.Text ?? "").Trim();
            _cfg.TbaiSwNombreDes = (txtTbaiSwNombreDes?.Text ?? "").Trim();

            _cfg.TbaiPolicyUrl = (txtTbaiPolicyUrl?.Text ?? "http://ticketbai.eus/politicafirma").Trim();
            _cfg.TbaiPolicyHashB64 = (txtTbaiPolicyHashB64?.Text ?? "").Trim();
            _cfg.TbaiPolicyHashAlg = (txtTbaiPolicyHashAlg?.Text ?? "http://www.w3.org/2001/04/xmlenc#sha256").Trim();
            _cfg.TbaiPolicyQualifierUrl = (txtTbaiPolicyQualifierUrl?.Text ?? "").Trim();

            // LROE
            _cfg.LroeRutaExport = (txtLroeRutaExport.Text ?? "").Trim();

            // SIF
            _cfg.SifCertRuta = (txtSifCertPath?.Text ?? "").Trim();
            _cfg.SifCertPassword = (txtSifCertPass?.Text ?? "").Trim();

            _svc.Save(_cfg);
        }

        private static void SelectComboValue(ComboBox combo, string value, string fallback)
        {
            if (combo == null) return;

            var v = string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();

            for (int i = 0; i < combo.Items.Count; i++)
            {
                if (string.Equals(combo.Items[i]?.ToString(), v, StringComparison.OrdinalIgnoreCase))
                {
                    combo.SelectedIndex = i;
                    return;
                }
            }

            combo.Items.Add(v);
            combo.SelectedItem = v;
        }

        private void BrowseCertificate(TextBox target)
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Title = "Seleccionar certificado";
                ofd.Filter = "Certificado (*.pfx;*.p12)|*.pfx;*.p12|Todos (*.*)|*.*";
                ofd.CheckFileExists = true;

                if (!string.IsNullOrWhiteSpace(target.Text))
                {
                    try
                    {
                        var dir = Path.GetDirectoryName(target.Text);
                        if (!string.IsNullOrWhiteSpace(dir) && Directory.Exists(dir))
                            ofd.InitialDirectory = dir;
                    }
                    catch { }
                }

                if (ofd.ShowDialog(this) == DialogResult.OK)
                    target.Text = ofd.FileName;
            }
        }

        private void BrowseFolder(TextBox target)
        {
            using (var fbd = new FolderBrowserDialog())
            {
                fbd.Description = "Seleccionar carpeta";
                if (Directory.Exists(target.Text))
                    fbd.SelectedPath = target.Text;

                if (fbd.ShowDialog(this) == DialogResult.OK)
                    target.Text = fbd.SelectedPath;
            }
        }
    }
}
