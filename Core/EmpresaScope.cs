using System;
using System.Data.OleDb;

namespace LEGYAS.Core
{
    public static class EmpresaScope
    {
        public static int EmpresaIdSafe
        {
            get
            {
                try
                {
                    int current = AppStateCompat.GetEmpresaIdSafe();
                    if (current > 0) return current;

                    int id = ReadEmpresaActivaIdFromConfig();
                    if (id <= 0) id = 1;

                    AppStateCompat.TrySetEmpresaId(id);
                    TryWriteEmpresaActivaIdToConfig(id);
                    return id;
                }
                catch
                {
                    AppStateCompat.TrySetEmpresaId(1);
                    return 1;
                }
            }
        }

        private static int ReadEmpresaActivaIdFromConfig()
        {
            try
            {
                using (var cn = DbHelper.OpenConnection("SAMOA.MDB"))
                using (var cmd = cn.CreateCommand())
                {
                    cmd.CommandText = "SELECT Valor FROM CONFIG WHERE Clave='EMPRESA_ACTIVA_ID'";
                    object v = cmd.ExecuteScalar();
                    int n;
                    if (v == null || v == DBNull.Value) return 0;
                    if (int.TryParse(Convert.ToString(v), out n)) return n;
                    return 0;
                }
            }
            catch { return 0; }
        }

        private static void TryWriteEmpresaActivaIdToConfig(int id)
        {
            try
            {
                using (var cn = DbHelper.OpenConnection("SAMOA.MDB"))
                using (var cmd = cn.CreateCommand())
                {
                    cmd.CommandText = "UPDATE CONFIG SET Valor=? WHERE Clave='EMPRESA_ACTIVA_ID'";
                    cmd.Parameters.Add(new OleDbParameter("@p1", id.ToString()));
                    int rows = cmd.ExecuteNonQuery();

                    if (rows <= 0)
                    {
                        cmd.Parameters.Clear();
                        cmd.CommandText = "INSERT INTO CONFIG (Clave, Valor) VALUES ('EMPRESA_ACTIVA_ID', ?)";
                        cmd.Parameters.Add(new OleDbParameter("@p1", id.ToString()));
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch { }
        }
    }
}
