using System;
using System.Windows.Forms;
using System.Data.OleDb;

namespace LEGYAS.Core.Onboarding
{
    public static class FirstRunService
    {
        /// <summary>
        /// Muestra info de credenciales iniciales UNA VEZ (P0 del documento).
        /// No depende de tocar LoginForm.
        /// </summary>
        public static void ShowFirstRunInfoOnce(IWin32Window owner)
        {
            try
            {
                EnsureConfigTable();

                if (GetConfig("FIRST_RUN_DONE") == "1")
                    return;

                MessageBox.Show(owner,
                    "Primer arranque:\r\n\r\n" +
                    "Usuario inicial: admin\r\n" +
                    "Contraseña por defecto: admin123\r\n\r\n" +
                    "Recomendación: cambiar contraseña en cuanto entres.",
                    "LEGYAS - Credenciales iniciales",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                SetConfig("FIRST_RUN_DONE", "1");
            }
            catch
            {
                // No romper arranque
            }
        }

        private static void EnsureConfigTable()
        {
            using (var cn = DbHelper.OpenConnection("SAMOA.MDB"))
            using (var cmd = cn.CreateCommand())
            {
                try
                {
                    cmd.CommandText = "SELECT COUNT(*) FROM CONFIG";
                    cmd.ExecuteScalar();
                }
                catch
                {
                    cmd.CommandText = "CREATE TABLE CONFIG (Clave TEXT(80) PRIMARY KEY, Valor TEXT(255))";
                    cmd.ExecuteNonQuery();
                }
            }
        }

        private static string GetConfig(string clave)
        {
            using (var cn = DbHelper.OpenConnection("SAMOA.MDB"))
            using (var cmd = cn.CreateCommand())
            {
                cmd.CommandText = "SELECT Valor FROM CONFIG WHERE Clave=?";
                cmd.Parameters.Add(new OleDbParameter("@p1", clave));
                object v = cmd.ExecuteScalar();
                return (v == null || v == DBNull.Value) ? "" : Convert.ToString(v) ?? "";
            }
        }

        private static void SetConfig(string clave, string valor)
        {
            using (var cn = DbHelper.OpenConnection("SAMOA.MDB"))
            using (var cmd = cn.CreateCommand())
            {
                cmd.CommandText = "UPDATE CONFIG SET Valor=? WHERE Clave=?";
                cmd.Parameters.Add(new OleDbParameter("@p1", valor));
                cmd.Parameters.Add(new OleDbParameter("@p2", clave));
                int rows = cmd.ExecuteNonQuery();
                if (rows <= 0)
                {
                    cmd.Parameters.Clear();
                    cmd.CommandText = "INSERT INTO CONFIG (Clave, Valor) VALUES (?,?)";
                    cmd.Parameters.Add(new OleDbParameter("@p1", clave));
                    cmd.Parameters.Add(new OleDbParameter("@p2", valor));
                    cmd.ExecuteNonQuery();
                }
            }
        }
    }
}
