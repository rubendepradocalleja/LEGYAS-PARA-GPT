using System;
using System.Data.OleDb;
using LEGYAS.Core.Onboarding;

namespace LEGYAS.Core
{
    /// <summary>
    /// Multiempresa "blindada":
    /// - Master en SAMOA: EMPRESAS + CONFIG(EMPRESA_ACTIVA_ID)
    /// - Negocio en BD principal con EmpresaId en TODO (MultiEmpresaEnforcer)
    /// </summary>
    public static class MultiEmpresaBootstrap
    {
        private const string DB = "SAMOA.MDB";
        private const string KEY_EMPRESA_ACTIVA = "EMPRESA_ACTIVA_ID";

        public static void Ensure()
        {
            EnsureMasterTables();
            EnsureAtLeastOneEmpresa();
            EnsureEmpresaActiva();

            // P0: aplicar EmpresaId en tablas de negocio
            MultiEmpresaEnforcer.EnsureAllBusinessTables(EmpresaScope.EmpresaIdSafe);
        }

        private static void EnsureMasterTables()
        {
            using (var cn = DbHelper.OpenConnection(DB))
            using (var cmd = cn.CreateCommand())
            {
                // CONFIG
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

                // EMPRESAS
                try
                {
                    cmd.CommandText = "SELECT COUNT(*) FROM EMPRESAS";
                    cmd.ExecuteScalar();
                }
                catch
                {
                    cmd.CommandText = @"
CREATE TABLE EMPRESAS (
    Id AUTOINCREMENT PRIMARY KEY,
    Codigo TEXT(10),
    Nombre TEXT(120),
    CIF TEXT(15),
    RUTA_DATOS TEXT(255),
    FECHA_ALTA DATETIME,
    Activa YESNO
)";
                    cmd.ExecuteNonQuery();
                }

                // columnas opcionales si ya existía una versión previa
                TryAddColumn(cn, "EMPRESAS", "RUTA_DATOS", "TEXT(255)");
                TryAddColumn(cn, "EMPRESAS", "CIF", "TEXT(15)");
                TryAddColumn(cn, "EMPRESAS", "FECHA_ALTA", "DATETIME");
            }
        }

        private static void EnsureAtLeastOneEmpresa()
        {
            using (var cn = DbHelper.OpenConnection(DB))
            using (var cmd = cn.CreateCommand())
            {
                cmd.CommandText = "SELECT COUNT(*) FROM EMPRESAS";
                int n = Convert.ToInt32(cmd.ExecuteScalar() ?? 0);
                if (n > 0) return;

                cmd.CommandText = "INSERT INTO EMPRESAS (Codigo, Nombre, Activa) VALUES ('001','Empresa 1', True)";
                cmd.ExecuteNonQuery();
            }
        }

        private static void EnsureEmpresaActiva()
        {
            int id = 1;

            try
            {
                using (var cn = DbHelper.OpenConnection(DB))
                {
                    // 1) Leer de CONFIG(EMPRESA_ACTIVA_ID)
                    id = TryGetConfigInt(cn, KEY_EMPRESA_ACTIVA);
                    if (id <= 0)
                    {
                        // 2) Fallback: primera empresa existente
                        id = TryGetFirstEmpresaId(cn);
                        if (id <= 0) id = 1;

                        // Persistimos para que todo el sistema tenga una única verdad
                        TrySetConfig(cn, KEY_EMPRESA_ACTIVA, id.ToString());
                    }

                    // 3) Reflejar en AppState (compat)
                    try { AppStateCompat.TrySetEmpresaId(id); } catch { }

                    // 4) Marcar Activa en EMPRESAS (decorativo/UX)
                    try
                    {
                        using (var cmd = cn.CreateCommand())
                        {
                            cmd.CommandText = "UPDATE EMPRESAS SET Activa=False";
                            cmd.ExecuteNonQuery();

                            cmd.CommandText = "UPDATE EMPRESAS SET Activa=True WHERE Id=?";
                            cmd.Parameters.Clear();
                            cmd.Parameters.Add(new OleDbParameter("@p1", id));
                            cmd.ExecuteNonQuery();
                        }
                    }
                    catch { }
                }
            }
            catch
            {
                // Silencioso: el arranque no debe romperse por el master
            }
        }

        private static int TryGetFirstEmpresaId(OleDbConnection cn)
        {
            try
            {
                using (var cmd = cn.CreateCommand())
                {
                    cmd.CommandText = "SELECT TOP 1 Id FROM EMPRESAS ORDER BY Id";
                    var o = cmd.ExecuteScalar();
                    if (o != null && o != DBNull.Value)
                    {
                        int v;
                        if (int.TryParse(Convert.ToString(o), out v) && v > 0) return v;
                    }
                }
            }
            catch { }
            return 1;
        }

        private static int TryGetConfigInt(OleDbConnection cn, string key)
        {
            try
            {
                using (var cmd = cn.CreateCommand())
                {
                    cmd.CommandText = "SELECT Valor FROM CONFIG WHERE Clave=?";
                    cmd.Parameters.Add(new OleDbParameter("@p1", (key ?? "").Trim()));
                    var o = cmd.ExecuteScalar();
                    if (o == null || o == DBNull.Value) return 0;

                    int v;
                    if (int.TryParse(Convert.ToString(o), out v) && v > 0) return v;
                }
            }
            catch { }
            return 0;
        }

        private static void TrySetConfig(OleDbConnection cn, string key, string value)
        {
            key = (key ?? "").Trim();
            value = (value ?? "").Trim();

            if (key.Length == 0) return;

            try
            {
                // UPSERT simple (Access-friendly)
                using (var cmd = cn.CreateCommand())
                {
                    cmd.CommandText = "UPDATE CONFIG SET Valor=? WHERE Clave=?";
                    cmd.Parameters.Add(new OleDbParameter("@p1", value));
                    cmd.Parameters.Add(new OleDbParameter("@p2", key));
                    int n = 0;
                    try { n = cmd.ExecuteNonQuery(); } catch { n = 0; }

                    if (n <= 0)
                    {
                        cmd.CommandText = "INSERT INTO CONFIG (Clave, Valor) VALUES (?,?)";
                        cmd.Parameters.Clear();
                        cmd.Parameters.Add(new OleDbParameter("@p1", key));
                        cmd.Parameters.Add(new OleDbParameter("@p2", value));
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch { }
        }

        private static void TryAddColumn(OleDbConnection cn, string table, string col, string ddlType)
        {
            try
            {
                using (var cmd = cn.CreateCommand())
                {
                    cmd.CommandText = "SELECT " + col + " FROM " + table + " WHERE 1=0";
                    cmd.ExecuteScalar();
                }
            }
            catch
            {
                try
                {
                    using (var cmd = cn.CreateCommand())
                    {
                        cmd.CommandText = "ALTER TABLE " + table + " ADD COLUMN " + col + " " + ddlType;
                        cmd.ExecuteNonQuery();
                    }
                }
                catch { }
            }
        }
    }
}
