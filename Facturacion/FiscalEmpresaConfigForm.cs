using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace LEGYAS.Facturacion
{
    public sealed class FiscalEmpresaConfigForm : Form
    {
        private readonly int _empresaId;

        private CheckBox _chkSii;
        private ComboBox _cmbSiiEntorno;
        private ComboBox _cmbSiiTerritorio;
        private TextBox _txtSiiCert;
        private TextBox _txtSiiPass;

        private CheckBox _chkTbai;
        private ComboBox _cmbTbaiEntorno;
        private ComboBox _cmbTbaiTerr;
        private TextBox _txtTbaiCert;
        private TextBox _txtTbaiPass;

        private TextBox _txtTbaiLicencia;
        private TextBox _txtTbaiSwNombre;
        private TextBox _txtTbaiSwVersion;
        private TextBox _txtTbaiSwNumInst;
        private TextBox _txtTbaiSwNifDes;
        private TextBox _txtTbaiSwNombreDes;

        private TextBox _txtTbaiPolicyUrl;
        private TextBox _txtTbaiPolicyHash;
        private TextBox _txtTbaiPolicyAlg;
        private TextBox _txtTbaiPolicyQual;

        private CheckBox _chkSif;
        private TextBox _txtSifCert;
        private TextBox _txtSifPass;

        private TextBox _txtLroeRuta;
        private Button _btnSave;
        private Button _btnReload;

        public FiscalEmpresaConfigForm(int empresaId)
        {
            _empresaId = empresaId <= 0 ? 1 : empresaId;

            Text = "Configuración fiscal - Empresa " + _empresaId;
            Width = 920;
            Height = 760;
            StartPosition = FormStartPosition.CenterParent;

            BuildUi();
            Shown += (s, e) => LoadCfg();
        }

        private void BuildUi()
        {
            var root = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            Controls.Add(root);

            var y = 16;

            var title = new Label
            {
                Text = "CONFIGURACIÓN FISCAL (SII / TicketBAI / LROE / SIF) — Empresa " + _empresaId,
                Left = 16,
                Top = y,
                Width = 860,
                Height = 22,
                Font = new Font(FontFamily.GenericSansSerif, 11, FontStyle.Bold)
            };
            root.Controls.Add(title);
            y += 34;

            // SII
            _chkSii = new CheckBox { Left = 16, Top = y, Width = 520, Text = "SII activo (solo si esta empresa lo usa)" };
            root.Controls.Add(_chkSii);
            y += 28;

            root.Controls.Add(MkLabel("Entorno SII", 32, y));
            _cmbSiiEntorno = new ComboBox { Left = 160, Top = y - 2, Width = 160, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbSiiEntorno.Items.AddRange(new object[] { "PRUEBAS", "PRODUCCION" });
            root.Controls.Add(_cmbSiiEntorno);

            root.Controls.Add(MkLabel("Territorio SII", 350, y));
            _cmbSiiTerritorio = new ComboBox { Left = 460, Top = y - 2, Width = 160, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbSiiTerritorio.Items.AddRange(new object[] { "COMUN", "BIZKAIA", "GIPUZKOA", "ARABA" });
            root.Controls.Add(_cmbSiiTerritorio);
            y += 30;

            root.Controls.Add(MkLabel("Cert. SII (ruta)", 32, y));
            _txtSiiCert = new TextBox { Left = 160, Top = y - 2, Width = 620 };
            root.Controls.Add(_txtSiiCert);
            var bSiiPick = new Button { Left = 790, Top = y - 3, Width = 90, Text = "Elegir..." };
            bSiiPick.Click += (s, e) => PickFile(_txtSiiCert);
            root.Controls.Add(bSiiPick);
            y += 30;

            root.Controls.Add(MkLabel("Pass SII", 32, y));
            _txtSiiPass = new TextBox { Left = 160, Top = y - 2, Width = 220, UseSystemPasswordChar = true };
            root.Controls.Add(_txtSiiPass);
            y += 40;

            root.Controls.Add(MkSep(y)); y += 16;

            // TicketBAI
            _chkTbai = new CheckBox { Left = 16, Top = y, Width = 640, Text = "TicketBAI activo (según territorio/config)" };
            root.Controls.Add(_chkTbai);
            y += 28;

            root.Controls.Add(MkLabel("Entorno TBAI", 32, y));
            _cmbTbaiEntorno = new ComboBox { Left = 160, Top = y - 2, Width = 160, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbTbaiEntorno.Items.AddRange(new object[] { "PRUEBAS", "PRODUCCION" });
            root.Controls.Add(_cmbTbaiEntorno);

            root.Controls.Add(MkLabel("Territorio", 350, y));
            _cmbTbaiTerr = new ComboBox { Left = 430, Top = y - 2, Width = 160, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbTbaiTerr.Items.AddRange(new object[] { "BIZKAIA", "GIPUZKOA", "ARABA" });
            root.Controls.Add(_cmbTbaiTerr);
            y += 30;

            root.Controls.Add(MkLabel("Cert. TBAI (ruta)", 32, y));
            _txtTbaiCert = new TextBox { Left = 160, Top = y - 2, Width = 620 };
            root.Controls.Add(_txtTbaiCert);
            var bTbaiPick = new Button { Left = 790, Top = y - 3, Width = 90, Text = "Elegir..." };
            bTbaiPick.Click += (s, e) => PickFile(_txtTbaiCert);
            root.Controls.Add(bTbaiPick);
            y += 30;

            root.Controls.Add(MkLabel("Pass TBAI", 32, y));
            _txtTbaiPass = new TextBox { Left = 160, Top = y - 2, Width = 220, UseSystemPasswordChar = true };
            root.Controls.Add(_txtTbaiPass);
            y += 30;

            root.Controls.Add(MkSep(y)); y += 16;

            // Software garante
            root.Controls.Add(MkLabel("Licencia TBAI", 16, y));
            _txtTbaiLicencia = new TextBox { Left = 160, Top = y - 2, Width = 280 };
            root.Controls.Add(_txtTbaiLicencia);

            root.Controls.Add(MkLabel("SW Nombre", 460, y));
            _txtTbaiSwNombre = new TextBox { Left = 540, Top = y - 2, Width = 240 };
            root.Controls.Add(_txtTbaiSwNombre);
            y += 30;

            root.Controls.Add(MkLabel("SW Versión", 16, y));
            _txtTbaiSwVersion = new TextBox { Left = 160, Top = y - 2, Width = 120 };
            root.Controls.Add(_txtTbaiSwVersion);

            root.Controls.Add(MkLabel("Nº Instal.", 300, y));
            _txtTbaiSwNumInst = new TextBox { Left = 380, Top = y - 2, Width = 120 };
            root.Controls.Add(_txtTbaiSwNumInst);
            y += 30;

            root.Controls.Add(MkLabel("NIF Desarroll.", 16, y));
            _txtTbaiSwNifDes = new TextBox { Left = 160, Top = y - 2, Width = 160 };
            root.Controls.Add(_txtTbaiSwNifDes);

            root.Controls.Add(MkLabel("Nombre Desarroll.", 340, y));
            _txtTbaiSwNombreDes = new TextBox { Left = 480, Top = y - 2, Width = 300 };
            root.Controls.Add(_txtTbaiSwNombreDes);
            y += 40;

            root.Controls.Add(MkSep(y)); y += 16;

            // Política firma
            root.Controls.Add(MkLabel("Policy URL", 16, y));
            _txtTbaiPolicyUrl = new TextBox { Left = 160, Top = y - 2, Width = 620 };
            root.Controls.Add(_txtTbaiPolicyUrl);
            y += 30;

            root.Controls.Add(MkLabel("Policy Hash B64", 16, y));
            _txtTbaiPolicyHash = new TextBox { Left = 160, Top = y - 2, Width = 620 };
            root.Controls.Add(_txtTbaiPolicyHash);
            y += 30;

            root.Controls.Add(MkLabel("Policy Alg URI", 16, y));
            _txtTbaiPolicyAlg = new TextBox { Left = 160, Top = y - 2, Width = 620 };
            root.Controls.Add(_txtTbaiPolicyAlg);
            y += 30;

            root.Controls.Add(MkLabel("Qualifier URL", 16, y));
            _txtTbaiPolicyQual = new TextBox { Left = 160, Top = y - 2, Width = 620 };
            root.Controls.Add(_txtTbaiPolicyQual);
            y += 40;

            root.Controls.Add(MkSep(y)); y += 16;

            // LROE
            root.Controls.Add(MkLabel("Ruta export LROE", 16, y));
            _txtLroeRuta = new TextBox { Left = 160, Top = y - 2, Width = 620 };
            root.Controls.Add(_txtLroeRuta);
            var bLroePick = new Button { Left = 790, Top = y - 3, Width = 90, Text = "Carpeta" };
            bLroePick.Click += (s, e) => PickFolder(_txtLroeRuta);
            root.Controls.Add(bLroePick);
            y += 40;

            root.Controls.Add(MkSep(y)); y += 16;

            // SIF
            _chkSif = new CheckBox { Left = 16, Top = y, Width = 520, Text = "SIF / Veri*Factu activo (si aplica)" };
            root.Controls.Add(_chkSif);
            y += 28;

            root.Controls.Add(MkLabel("Cert. SIF (ruta)", 32, y));
            _txtSifCert = new TextBox { Left = 160, Top = y - 2, Width = 620 };
            root.Controls.Add(_txtSifCert);
            var bSifPick = new Button { Left = 790, Top = y - 3, Width = 90, Text = "Elegir..." };
            bSifPick.Click += (s, e) => PickFile(_txtSifCert);
            root.Controls.Add(bSifPick);
            y += 30;

            root.Controls.Add(MkLabel("Pass SIF", 32, y));
            _txtSifPass = new TextBox { Left = 160, Top = y - 2, Width = 220, UseSystemPasswordChar = true };
            root.Controls.Add(_txtSifPass);
            y += 40;

            _btnSave = new Button { Text = "Guardar", Width = 140, Height = 34, Left = 16, Top = y };
            _btnSave.Click += (s, e) => SaveCfg();
            root.Controls.Add(_btnSave);

            _btnReload = new Button { Text = "Recargar", Width = 140, Height = 34, Left = 170, Top = y };
            _btnReload.Click += (s, e) => LoadCfg();
            root.Controls.Add(_btnReload);

            var info = new Label
            {
                Left = 330,
                Top = y + 8,
                Width = 560,
                Height = 40,
                Text = "Tip: activa solo lo que use esta empresa. Para TicketBAI completa Licencia + Datos SW garante."
            };
            root.Controls.Add(info);
        }

        private void LoadCfg()
        {
            try
            {
                var svc = new FiscalConfigService();
                var cfg = svc.GetOrCreate(_empresaId);

                _chkSii.Checked = cfg.SiiActivo;
                _cmbSiiEntorno.SelectedItem = (cfg.SiiEntorno ?? "PRUEBAS").Trim().ToUpperInvariant();
                _cmbSiiTerritorio.SelectedItem = (cfg.SiiTerritorio ?? "COMUN").Trim().ToUpperInvariant();
                _txtSiiCert.Text = cfg.SiiCertRuta ?? "";
                _txtSiiPass.Text = cfg.SiiCertPassword ?? "";

                _chkTbai.Checked = cfg.TbaiActivo;
                _cmbTbaiEntorno.SelectedItem = (cfg.TbaiEntorno ?? "PRUEBAS").Trim().ToUpperInvariant();
                _cmbTbaiTerr.SelectedItem = (cfg.TbaiTerritorio ?? "BIZKAIA").Trim().ToUpperInvariant();
                _txtTbaiCert.Text = cfg.TbaiCertRuta ?? "";
                _txtTbaiPass.Text = cfg.TbaiCertPassword ?? "";

                _txtTbaiLicencia.Text = cfg.TbaiLicencia ?? "";
                _txtTbaiSwNombre.Text = cfg.TbaiSwNombre ?? "LEGYAS";
                _txtTbaiSwVersion.Text = cfg.TbaiSwVersion ?? "1.0";
                _txtTbaiSwNumInst.Text = cfg.TbaiSwNumInst ?? "1";
                _txtTbaiSwNifDes.Text = cfg.TbaiSwNifDes ?? "";
                _txtTbaiSwNombreDes.Text = cfg.TbaiSwNombreDes ?? "";

                _txtTbaiPolicyUrl.Text = cfg.TbaiPolicyUrl ?? "http://ticketbai.eus/politicafirma";
                _txtTbaiPolicyHash.Text = cfg.TbaiPolicyHashB64 ?? "";
                _txtTbaiPolicyAlg.Text = cfg.TbaiPolicyHashAlg ?? "http://www.w3.org/2001/04/xmlenc#sha256";
                _txtTbaiPolicyQual.Text = cfg.TbaiPolicyQualifierUrl ?? "";

                _txtLroeRuta.Text = cfg.LroeRutaExport ?? "";

                _chkSif.Checked = cfg.SifActivo;
                _txtSifCert.Text = cfg.SifCertRuta ?? "";
                _txtSifPass.Text = cfg.SifCertPassword ?? "";
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Error cargando config", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SaveCfg()
        {
            try
            {
                var svc = new FiscalConfigService();
                var cfg = svc.GetOrCreate(_empresaId);

                cfg.SiiActivo = _chkSii.Checked;
                cfg.SiiEntorno = (_cmbSiiEntorno.SelectedItem as string) ?? "PRUEBAS";
                cfg.SiiTerritorio = (_cmbSiiTerritorio.SelectedItem as string) ?? "COMUN";
                cfg.SiiCertRuta = (_txtSiiCert.Text ?? "").Trim();
                cfg.SiiCertPassword = _txtSiiPass.Text ?? "";

                cfg.TbaiActivo = _chkTbai.Checked;
                cfg.TbaiEntorno = (_cmbTbaiEntorno.SelectedItem as string) ?? "PRUEBAS";
                cfg.TbaiTerritorio = (_cmbTbaiTerr.SelectedItem as string) ?? "BIZKAIA";
                cfg.TbaiCertRuta = (_txtTbaiCert.Text ?? "").Trim();
                cfg.TbaiCertPassword = _txtTbaiPass.Text ?? "";

                cfg.TbaiLicencia = (_txtTbaiLicencia.Text ?? "").Trim();
                cfg.TbaiSwNombre = (_txtTbaiSwNombre.Text ?? "LEGYAS").Trim();
                cfg.TbaiSwVersion = (_txtTbaiSwVersion.Text ?? "1.0").Trim();
                cfg.TbaiSwNumInst = (_txtTbaiSwNumInst.Text ?? "1").Trim();
                cfg.TbaiSwNifDes = (_txtTbaiSwNifDes.Text ?? "").Trim();
                cfg.TbaiSwNombreDes = (_txtTbaiSwNombreDes.Text ?? "").Trim();

                cfg.TbaiPolicyUrl = (_txtTbaiPolicyUrl.Text ?? "").Trim();
                cfg.TbaiPolicyHashB64 = (_txtTbaiPolicyHash.Text ?? "").Trim();
                cfg.TbaiPolicyHashAlg = (_txtTbaiPolicyAlg.Text ?? "").Trim();
                cfg.TbaiPolicyQualifierUrl = (_txtTbaiPolicyQual.Text ?? "").Trim();

                cfg.LroeRutaExport = (_txtLroeRuta.Text ?? "").Trim();

                cfg.SifActivo = _chkSif.Checked;
                cfg.SifCertRuta = (_txtSifCert.Text ?? "").Trim();
                cfg.SifCertPassword = _txtSifPass.Text ?? "";

                svc.Save(cfg);

                MessageBox.Show(this, "Configuración guardada.", "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Error guardando config", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static Label MkLabel(string t, int x, int y)
            => new Label { Text = t, Left = x, Top = y + 2, Width = 130, Height = 20 };

        private static Control MkSep(int y)
            => new Label { Left = 16, Top = y, Width = 864, Height = 2, BorderStyle = BorderStyle.Fixed3D };

        private void PickFile(TextBox target)
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Filter = "Certificados (*.pfx;*.p12)|*.pfx;*.p12|Todos|*.*";
                if (!string.IsNullOrWhiteSpace(target.Text) && File.Exists(target.Text))
                    ofd.FileName = target.Text;
                if (ofd.ShowDialog(this) == DialogResult.OK)
                    target.Text = ofd.FileName;
            }
        }

        private void PickFolder(TextBox target)
        {
            using (var fbd = new FolderBrowserDialog())
            {
                if (!string.IsNullOrWhiteSpace(target.Text) && Directory.Exists(target.Text))
                    fbd.SelectedPath = target.Text;
                if (fbd.ShowDialog(this) == DialogResult.OK)
                    target.Text = fbd.SelectedPath;
            }
        }
    }
}
