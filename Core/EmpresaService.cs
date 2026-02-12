using System;
using System.Data;
using System.Data.OleDb;

namespace LEGYAS.Core
{
    /// <summary>
    /// Servicio de empresas alineado con el master real en SAMOA.MDB:
    /// - Tabla: EMPRESAS
    /// - Empresa activa: CONFIG(EMPRESA_ACTIVA_ID)
    /// </summary>
    public static class EmpresaService
    {
        private const string DB = "SAMOA.MDB";
        private const string KEY_EMPRESA_ACTIVA = "EMPRESA_ACTIVA_ID";

        public static DataTable GetEmpresas()
        {
            // Asegura esquema master (por si este servicio se usa aislado)
            try { DbHelper.EnsureTablaEmpresas(); } catch { }

            // Nota: incluimos RUTA_DATOS si existe; si no, Access la ignora en SELECT? No.
            // Para no romper en esquemas antiguos, hacemos fallback.
            try
            {
                return DbHelper.ExecuteQuery(DB,
                    "SELECT Id, Codigo, Nombre, Activa, RUTA_DATOS FROM EMPRESAS ORDER BY Codigo");
            }
            catch
            {
                return DbHelper.ExecuteQuery(DB,
                    "SELECT Id, Codigo, Nombre, Activa FROM EMPRESAS ORDER BY Codigo");
            }
        }

        public static long CreateEmpresa(string codigo, string nombre, bool activa, string rutaDatos = "")
        {
            try { DbHelper.EnsureTablaEmpresas(); } catch { }

            codigo = (codigo ?? "").Trim();
            nombre = (nombre ?? "").Trim();
            rutaDatos = (rutaDatos ?? "").Trim();

            // Insert con/sin RUTA_DATOS según exista
            try
            {
                DbHelper.ExecuteNonQuery(DB,
                    "INSERT INTO EMPRESAS (Codigo, Nombre, Activa, RUTA_DATOS) VALUES (?,?,?,?)",
                    new OleDbParameter("@p1", codigo),
                    new OleDbParameter("@p2", nombre),
                    new OleDbParameter("@p3", activa),
                    new OleDbParameter("@p4", rutaDatos)
                );
            }
            catch
            {
                DbHelper.ExecuteNonQuery(DB,
                    "INSERT INTO EMPRESAS (Codigo, Nombre, Activa) VALUES (?,?,?)",
                    new OleDbParameter("@p1", codigo),
                    new OleDbParameter("@p2", nombre),
                    new OleDbParameter("@p3", activa)
                );
            }

            var dt = DbHelper.ExecuteQuery(DB, "SELECT MAX(Id) AS Id FROM EMPRESAS");
            if (dt.Rows.Count == 1 && dt.Rows[0]["Id"] != DBNull.Value)
                return Convert.ToInt64(dt.Rows[0]["Id"]);

            return 1;
        }

        public static void UpdateEmpresa(long id, string codigo, string nombre, bool activa, string rutaDatos = "")
        {
            try { DbHelper.EnsureTablaEmpresas(); } catch { }

            codigo = (codigo ?? "").Trim();
            nombre = (nombre ?? "").Trim();
            rutaDatos = (rutaDatos ?? "").Trim();

            try
            {
                DbHelper.ExecuteNonQuery(DB,
                    "UPDATE EMPRESAS SET Codigo=?, Nombre=?, Activa=?, RUTA_DATOS=? WHERE Id=?",
                    new OleDbParameter("@p1", codigo),
                    new OleDbParameter("@p2", nombre),
                    new OleDbParameter("@p3", activa),
                    new OleDbParameter("@p4", rutaDatos),
                    new OleDbParameter("@p5", id)
                );
            }
            catch
            {
                DbHelper.ExecuteNonQuery(DB,
                    "UPDATE EMPRESAS SET Codigo=?, Nombre=?, Activa=? WHERE Id=?",
                    new OleDbParameter("@p1", codigo),
                    new OleDbParameter("@p2", nombre),
                    new OleDbParameter("@p3", activa),
                    new OleDbParameter("@p4", id)
                );
            }
        }

        public static long GetCurrentEmpresaId()
        {
            try { DbHelper.EnsureTablaConfig(); } catch { }

            try
            {
                var v = (DbHelper.GetConfig(KEY_EMPRESA_ACTIVA) ?? "").Trim();
                long id;
                if (long.TryParse(v, out id) && id > 0) return id;
            }
            catch { }

            return 1;
        }

        public static void SetCurrentEmpresaId(long empresaId)
        {
            if (empresaId <= 0) empresaId = 1;

            try { DbHelper.EnsureTablaConfig(); } catch { }

            try
            {
                DbHelper.SetConfig(KEY_EMPRESA_ACTIVA, empresaId.ToString());
            }
            catch { }

            try
            {
                EmpresaContext.SetEmpresa(empresaId);
            }
            catch { }
        }
    }
}
