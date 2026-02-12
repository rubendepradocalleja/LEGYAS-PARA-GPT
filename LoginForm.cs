using System;
using System.Data;
using System.Data.OleDb;
using System.Threading;
using System.Windows.Forms;
using LEGYAS.Security;
using LEGYAS.Services;

namespace LEGYAS
{
    public partial class LoginForm : Form
    {
        public int UsuarioId { get; private set; }
        public string UsuarioLogin { get; private set; } = "";
        public string UsuarioNombre { get; private set; } = "";
        public string UsuarioRol { get; private set; } = "USER";

        private const string FIRST_RUN_HINT_KEY = "FIRST_RUN_HINT_SHOWN";
        private const string DEFAULT_ADMIN_USER = "admin";
        private const string DEFAULT_ADMIN_PASS = "admin123";
        private const string DEFAULT_RECOVERY_CODE = "2";

        public LoginForm()
        {
            InitializeComponent();

            this.Load += LoginForm_Load;
            txtUsuario.KeyDown += TxtUsuario_KeyDown;
            txtPassword.KeyDown += TxtPassword_KeyDown;
        }

        private void LoginForm_Load(object sender, EventArgs e)
        {
            // Seguridad base
            DbHelper.EnsureTablaUsuarios();
            DbHelper.CrearAdminSiNoExiste();

            // Onboarding (solo 1 vez)
            TryShowFirstRunHint();

            txtUsuario.Text = (txtUsuario.Text ?? "").Trim();
            if (string.IsNullOrWhiteSpace(txtUsuario.Text))
                txtUsuario.Text = DEFAULT_ADMIN_USER;

            txtPassword.Text = "";

            txtUsuario.Focus();
            txtUsuario.SelectAll();
        }

        private void TryShowFirstRunHint()
        {
            try
            {
                DbHelper.EnsureTablaConfig();
                var alreadyShown = (DbHelper.GetConfig(FIRST_RUN_HINT_KEY) ?? "").Trim();
                if (alreadyShown == "1") return;

                // Solo lo mostramos si realmente estamos en “primera vez”:
                // - Existe 1 usuario
                // - Es admin
                var dtCount = DbHelper.ExecuteQuery("SAMOA.MDB", "SELECT COUNT(*) AS N FROM USUARIOS");
                var n = 0;
                if (dtCount.Rows.Count > 0 && dtCount.Rows[0]["N"] != DBNull.Value)
                    int.TryParse(Convert.ToString(dtCount.Rows[0]["N"]), out n);

                if (n != 1) return;

                var dtUser = DbHelper.ExecuteQuery("SAMOA.MDB",
                    "SELECT TOP 1 USUARIO, ULTIMO_LOGIN, FECHA_ALTA FROM USUARIOS ORDER BY ID");

                if (dtUser.Rows.Count == 0) return;

                var u = Convert.ToString(dtUser.Rows[0]["USUARIO"] ?? "")?.Trim();
                if (!string.Equals(u, DEFAULT_ADMIN_USER, StringComparison.OrdinalIgnoreCase))
                    return;

                // Si no hay recovery code (BDPARAM no trae REC), inicializamos el clásico "2"
                DbHelper.EnsureRecoveryCodeInicializado();
                var hadRecovery = DbHelper.HayRecoveryCode();
                if (!hadRecovery)
                {
                    DbHelper.SetRecoveryCode(DEFAULT_RECOVERY_CODE);
                }

                var recText = hadRecovery
                    ? "ya estaba configurado (no se ha cambiado)"
                    : DEFAULT_RECOVERY_CODE;

                MessageBox.Show(
                    "PRIMER INICIO - CREDENCIALES INICIALES\n\n" +
                    $"Usuario: {DEFAULT_ADMIN_USER}\n" +
                    $"Contraseña: {DEFAULT_ADMIN_PASS}\n\n" +
                    $"Código de recuperación: {recText}\n\n" +
                    "Recomendación:\n" +
                    "- Entra con admin y cambia la contraseña.\n" +
                    "- Guarda el código de recuperación (botón 'Recuperación' en esta pantalla).",
                    "LEGYAS - Primer inicio",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );

                DbHelper.SetConfig(FIRST_RUN_HINT_KEY, "1");
            }
            catch
            {
                // Nunca bloqueamos el login por el hint
            }
        }

        private void TxtUsuario_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                txtPassword.Focus();
                txtPassword.SelectAll();
            }
        }

        private void TxtPassword_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                btnEntrar.PerformClick();
            }
        }

        private void btnEntrar_Click(object sender, EventArgs e)
        {
            // Fuerza "commit" del textbox (algunos entornos/IME se ponen tontos con AcceptButton)
            this.ActiveControl = btnEntrar;

            string u = (txtUsuario.Text ?? "").Trim();
            string p = txtPassword.Text ?? "";

            if (string.IsNullOrWhiteSpace(u) || string.IsNullOrWhiteSpace(p))
            {
                MessageBox.Show("Introduce usuario y contraseña.", "Login",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // 1º intento
            DataRow row = DbHelper.TryLogin(u, p);

            // Workaround: en algunos equipos (IME/latencia) el primer intento puede fallar “en frío”.
            // Reintentamos una sola vez de forma transparente.
            if (row == null)
            {
                Application.DoEvents();
                Thread.Sleep(30);
                row = DbHelper.TryLogin(u, p);
            }

            if (row == null)
            {
                MessageBox.Show("Usuario/contraseña incorrectos o usuario inactivo.", "Login",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                txtPassword.Clear();
                txtPassword.Focus();
                return;
            }

            UsuarioId = Convert.ToInt32(row["ID"]);
            UsuarioLogin = row["USUARIO"] != DBNull.Value ? row["USUARIO"].ToString() : "";
            UsuarioNombre = row.Table.Columns.Contains("NOMBRE") && row["NOMBRE"] != DBNull.Value
                ? row["NOMBRE"].ToString()
                : "";

            if (string.IsNullOrWhiteSpace(UsuarioNombre))
                UsuarioNombre = UsuarioLogin;

            UsuarioRol = row.Table.Columns.Contains("ROL") && row["ROL"] != DBNull.Value
                ? row["ROL"].ToString()
                : "USER";

            if (string.IsNullOrWhiteSpace(UsuarioRol))
                UsuarioRol = "USER";

            UsuarioRol = UsuarioRol.Trim().ToUpperInvariant();

            Session.Login(UsuarioId, UsuarioLogin, UsuarioNombre, UsuarioRol);

            // Histórico: guardar usuario actual para registrar eventos
            HistoricoService.UsuarioActual = UsuarioLogin;

            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void btnSalir_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        private void btnRecuperacion_Click(object sender, EventArgs e)
        {
            using (var f = new RecoveryForm())
            {
                f.ShowDialog(this);
            }
        }

        private void label1_Click(object sender, EventArgs e)
        {
            // opcional
        }
    }
}
