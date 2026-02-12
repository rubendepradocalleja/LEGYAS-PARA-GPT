using LEGYAS.Data;
using LEGYAS.Security;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.IO;
using System.IO.Compression;
using System.Security;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

namespace LEGYAS
{
    public static class DbHelper
    {
        // Clientes para combo (activos)
        public static System.Data.DataTable GetClientesCombo(int empresaId)
        {
            const string sql = @"
SELECT ID, NOMBRE
FROM CLIENTES
WHERE EMPRESA_ID = ? AND (ACTIVO = True OR ACTIVO IS NULL)
ORDER BY NOMBRE";

            return ExecuteQuery(
                "SAMOA.MDB",
                sql,
                new System.Data.OleDb.OleDbParameter("@EMPRESA_ID", System.Data.OleDb.OleDbType.Integer) { Value = empresaId }
            );
        }
        // Alias de base principal (compatibilidad con servicios que usan "MDB")
        private const string MDB = "SAMOA.MDB";
        // (Eliminado bloque de wrappers duplicados: usar EnsureTablasFacturacion() y EnsureTablaCompras())
        private const string DatabaseFolderName = "Datos";
        private const string EmpresasFolderName = "Empresas";

        // =====================
        // Rutas y conexiones
        // =====================
        // =====================
        // Rutas y conexiones
        // =====================
        private static string BuildPath(string mdbFileName)
        {
            // Legacy: exe\Datos\{mdb}
            string basePath = Application.StartupPath;
            return Path.Combine(basePath, DatabaseFolderName, mdbFileName);
        }

        private static string ResolveSamoaDbPath()
        {
            // 0) Variable de entorno opcional
            try
            {
                var env = Environment.GetEnvironmentVariable("LEGYAS_SAMOA_DB");
                if (!string.IsNullOrWhiteSpace(env) && File.Exists(env)) return env;
            }
            catch { }

            // 1) Misma carpeta que la BD principal seleccionada
            try
            {
                if (LEGYAS.Data.DbSession.IsReady && !string.IsNullOrWhiteSpace(LEGYAS.Data.DbSession.CurrentFilePath))
                {
                    var dir = Path.GetDirectoryName(LEGYAS.Data.DbSession.CurrentFilePath);
                    var p1 = Path.Combine(dir, "SAMOA.MDB");
                    if (File.Exists(p1)) return p1;
                    var p2 = Path.Combine(dir, "SAMOA.mdb");
                    if (File.Exists(p2)) return p2;
                }
            }
            catch { }

            // 2) CommonAppData\LEGYAS\Datos
            try
            {
                var baseDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                    "LEGYAS", "Datos");

                var p1 = Path.Combine(baseDir, "SAMOA.MDB");
                if (File.Exists(p1)) return p1;
                var p2 = Path.Combine(baseDir, "SAMOA.mdb");
                if (File.Exists(p2)) return p2;
            }
            catch { }

            // 3) Rutas legacy (junto al exe)
            try
            {
                var baseDir = AppDomain.CurrentDomain.BaseDirectory;

                var p1 = Path.Combine(baseDir, "Datos", "SAMOA.MDB");
                if (File.Exists(p1)) return p1;
                var p2 = Path.Combine(baseDir, "Datos", "SAMOA.mdb");
                if (File.Exists(p2)) return p2;

                var p3 = Path.Combine(baseDir, "SAMOA.MDB");
                if (File.Exists(p3)) return p3;
                var p4 = Path.Combine(baseDir, "SAMOA.mdb");
                if (File.Exists(p4)) return p4;
            }
            catch { }

            return null;
        }

        /// <summary>
        /// Abre una conexión OleDb.
        /// - Si piden SAMOA.MDB y existe, abre SAMOA.
        /// - Si no, usa DbSession (BD principal).
        /// - Si tampoco, fallback legacy a exe\Datos\{mdb}.
        /// </summary>
        public static OleDbConnection OpenConnection(string fileName)
        {
            // Resolver robusto de rutas:
            // - Si viene un path absoluto => usarlo.
            // - Si pide SAMOA => SamoaDb.Ensure/Resolve.
            // - Si pide BDPARAM => BdParamDb.Ensure/Resolve.
            // - Si viene un nombre relativo => intentar baseDir\Datos y ProgramData\LEGYAS\Datos (y dev subiendo carpetas).
            // - Fallback final: AppDb.ResolveMainDbPath() (compatibilidad)
            string path = null;

            try
            {
                if (!string.IsNullOrWhiteSpace(fileName) && Path.IsPathRooted(fileName))
                {
                    path = fileName;
                }
                else
                {
                    var f = (fileName ?? "").Trim();

                    if (string.IsNullOrWhiteSpace(f))
                    {
                        path = AppDb.ResolveMainDbPath();
                    }
                    else if (f.Equals("SAMOA.MDB", StringComparison.OrdinalIgnoreCase) ||
                             f.Equals("SAMOA.mdb", StringComparison.OrdinalIgnoreCase))
                    {
                        path = SamoaDb.Ensure() ?? SamoaDb.ResolvePath();
                    }
                    else if (f.Equals("BDPARAM.MDB", StringComparison.OrdinalIgnoreCase) ||
                             f.Equals("BDPARAM.mdb", StringComparison.OrdinalIgnoreCase))
                    {
                        path = BdParamDb.Ensure() ?? BdParamDb.ResolvePath();
                    }
                    else
                    {
                        // Intento: baseDir\Datos\<archivo>
                        var baseDir = AppDomain.CurrentDomain.BaseDirectory;
                        var fileOnly = Path.GetFileName(f);
                        var c1 = Path.Combine(baseDir, "Datos", fileOnly);
                        var c2 = Path.Combine(baseDir, fileOnly);

                        if (File.Exists(c1)) path = c1;
                        else if (File.Exists(c2)) path = c2;
                        else
                        {
                            // ProgramData\LEGYAS\Datos
                            var pd = Path.Combine(
                                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                                "LEGYAS", "Datos");
                            var p1 = Path.Combine(pd, fileOnly);
                            if (File.Exists(p1)) path = p1;

                            if (string.IsNullOrWhiteSpace(path))
                            {
                                // Dev: subir carpetas buscando Datos\<archivo>
                                var d = baseDir;
                                for (int i = 0; i < 8; i++)
                                {
                                    var c = Path.Combine(d, "Datos", fileOnly);
                                    if (File.Exists(c)) { path = c; break; }
                                    var parent = Directory.GetParent(d);
                                    if (parent == null) break;
                                    d = parent.FullName;
                                }
                            }
                        }

                        // Fallback final: si no existe, usar BD principal (legacy)
                        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                            path = AppDb.ResolveMainDbPath();
                    }
                }
            }
            catch
            {
                path = AppDb.ResolveMainDbPath();
            }

            var cs = $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={path};Persist Security Info=False;";
            var cn = new OleDbConnection(cs);
            cn.Open();
            return cn;
        }




        /// <summary>
        /// Abre una conexión OleDb con ACE 12.0 a un MDB concreto.
        /// Devuelve la conexión ABIERTA.
        /// </summary>

        public static DataTable ExecuteQuery(string mdbFileName, string sql, params OleDbParameter[] parametros)
        {
            sql = SanitizeJetSql(sql);

            using (var cn = OpenConnection(mdbFileName))
            using (var cmd = new OleDbCommand(sql, cn))
            {
                AddParamsNormalized(cmd, parametros);

                using (var da = new OleDbDataAdapter(cmd))
                {
                    var dt = new DataTable();
                    da.Fill(dt);
                    return dt;
                }
            }
        }
        public static object ExecuteScalar(string mdbFileName, string sql, params OleDbParameter[] parametros)
        {
            sql = SanitizeJetSql(sql);

            using (var cn = OpenConnection(mdbFileName))
            using (var cmd = new OleDbCommand(sql, cn))
            {
                AddParamsNormalized(cmd, parametros);
                return cmd.ExecuteScalar();
            }
        }



        private static string SanitizeJetSql(string sql)
        {
            if (string.IsNullOrEmpty(sql)) return sql;

            // Jet/ACE SQL no admite comentarios con "--". Si han quedado en scripts CREATE/ALTER,
            // provocan "Error de sintaxis en la definición del campo".
            var sb = new System.Text.StringBuilder();
            using (var sr = new System.IO.StringReader(sql))
            {
                string line;
                while ((line = sr.ReadLine()) != null)
                {
                    int idx = line.IndexOf("--", StringComparison.Ordinal);
                    if (idx >= 0)
                        line = line.Substring(0, idx);
                    sb.AppendLine(line);
                }
            }
            return sb.ToString();
        }
        public static int ExecuteNonQuery(string mdbFileName, string sql, params OleDbParameter[] parametros)
        {
            sql = SanitizeJetSql(sql);

            using (var cn = OpenConnection(mdbFileName))
            using (var cmd = new OleDbCommand(sql, cn))
            {
                AddParamsNormalized(cmd, parametros);
                return cmd.ExecuteNonQuery();
            }
        }
        private static void AddParamsNormalized(OleDbCommand cmd, OleDbParameter[] parametros)
        {
            if (parametros == null || parametros.Length == 0) return;

            foreach (var p in parametros)
            {
                if (p == null) continue;
                NormalizeParam(p);
                cmd.Parameters.Add(p);
            }
        }

        private static void NormalizeParam(OleDbParameter p)
        {
            if (p.Value == null) { p.Value = DBNull.Value; return; }
            if (p.Value == DBNull.Value) return;

            // Access LONG = Int32 -> evitamos Int64
            if (p.Value is long l)
            {
                if (l <= int.MaxValue && l >= int.MinValue)
                {
                    p.OleDbType = OleDbType.Integer;
                    p.Value = (int)l;
                }
                else
                {
                    p.OleDbType = OleDbType.Double;
                    p.Value = (double)l;
                }
                return;
            }

            if (p.Value is int) { p.OleDbType = OleDbType.Integer; return; }
            if (p.Value is bool) { p.OleDbType = OleDbType.Boolean; return; }
            if (p.Value is DateTime) { p.OleDbType = OleDbType.Date; return; }
            if (p.Value is decimal) { p.OleDbType = OleDbType.Currency; return; }
            if (p.Value is double) { p.OleDbType = OleDbType.Double; return; }

            if (p.Value is string s)
            {
                p.OleDbType = (s.Length > 255) ? OleDbType.LongVarWChar : OleDbType.VarWChar;
                return;
            }
        }

        public static string GetClave(string tipo)
        {
            const string dbName = "BDPARAM.MDB";
            string sql = "SELECT C_cli FROM CLAVES WHERE C_REC = ?";

            var p = new OleDbParameter("@p1", OleDbType.VarWChar) { Value = tipo };
            DataTable dt = ExecuteQuery(dbName, sql, p);

            if (dt.Rows.Count == 0 || dt.Rows[0][0] == DBNull.Value)
                return string.Empty;

            return dt.Rows[0][0].ToString().Trim();
        }

        // =====================
        // Seguridad / Hash
        // =====================
        public static string HashPassword(string password)
        {
            if (password == null) password = string.Empty;

            using (var sha = SHA256.Create())
            {
                byte[] bytes = Encoding.UTF8.GetBytes(password);
                byte[] hash = sha.ComputeHash(bytes);
                return Convert.ToBase64String(hash);
            }
        }

        // =====================
        // Carpetas por empresa
        // =====================
        public static string GetEmpresasBasePath()
        {
            string basePath = Application.StartupPath;
            string empresasPath = Path.Combine(basePath, EmpresasFolderName);

            if (!Directory.Exists(empresasPath))
                Directory.CreateDirectory(empresasPath);

            return empresasPath;
        }

        public static string GetEmpresaDefaultDataPath(string codigo)
        {
            if (string.IsNullOrWhiteSpace(codigo))
                codigo = "EMPRESA";

            string safeCode = LimpiarNombreCarpeta(codigo.Trim());
            string basePath = GetEmpresasBasePath();
            string empresaPath = Path.Combine(basePath, safeCode);

            if (!Directory.Exists(empresaPath))
                Directory.CreateDirectory(empresaPath);

            return empresaPath;
        }

        private static string LimpiarNombreCarpeta(string nombre)
        {
            foreach (char c in Path.GetInvalidFileNameChars())
                nombre = nombre.Replace(c, '_');
            return nombre;
        }

        // =========================================================
        // CONFIG (estado del programa: empresa activa, etc.)
        // =========================================================
        public static void EnsureTablaConfig()
        {
            using (var cn = OpenConnection("SAMOA.MDB"))
            {
                DataTable schema = cn.GetOleDbSchemaTable(
                    OleDbSchemaGuid.Tables,
                    new object[] { null, null, "CONFIG", "TABLE" });

                if (schema != null && schema.Rows.Count > 0)
                    return;

                string sql = @"
CREATE TABLE CONFIG (
    CLAVE TEXT(50) NOT NULL,
    VALOR TEXT(255),
    CONSTRAINT PK_CONFIG PRIMARY KEY (CLAVE)
)";
                using (var cmd = new OleDbCommand(sql, cn))
                    cmd.ExecuteNonQuery();
            }
        }

        public static string GetConfig(string clave)
        {
            EnsureTablaConfig();

            if (clave == null) clave = string.Empty;
            clave = clave.Trim();

            DataTable dt = ExecuteQuery(
                "SAMOA.MDB",
                "SELECT VALOR FROM CONFIG WHERE CLAVE = ?",
                new OleDbParameter("@CLAVE", OleDbType.VarChar, 50) { Value = clave }
            );

            if (dt.Rows.Count == 0 || dt.Rows[0][0] == DBNull.Value)
                return string.Empty;

            return dt.Rows[0][0].ToString().Trim();
        }

        public static void SetConfig(string clave, string valor)
        {
            EnsureTablaConfig();

            if (clave == null) clave = string.Empty;
            clave = clave.Trim();

            if (valor == null) valor = string.Empty;

            DataTable dt = ExecuteQuery(
                "SAMOA.MDB",
                "SELECT COUNT(*) FROM CONFIG WHERE CLAVE = ?",
                new OleDbParameter("@CLAVE", OleDbType.VarChar, 50) { Value = clave }
            );

            int count = 0;
            if (dt.Rows.Count > 0 && dt.Rows[0][0] != DBNull.Value)
                count = Convert.ToInt32(dt.Rows[0][0]);

            if (count > 0)
            {
                ExecuteNonQuery(
                    "SAMOA.MDB",
                    "UPDATE CONFIG SET VALOR = ? WHERE CLAVE = ?",
                    new OleDbParameter("@VALOR", OleDbType.VarChar, 255) { Value = valor },
                    new OleDbParameter("@CLAVE", OleDbType.VarChar, 50) { Value = clave }
                );
            }
            else
            {
                ExecuteNonQuery(
                    "SAMOA.MDB",
                    "INSERT INTO CONFIG (CLAVE, VALOR) VALUES (?, ?)",
                    new OleDbParameter("@CLAVE", OleDbType.VarChar, 50) { Value = clave },
                    new OleDbParameter("@VALOR", OleDbType.VarChar, 255) { Value = valor }
                );
            }
        }

        public static int? GetEmpresaActivaId()
        {
            string v = GetConfig("EMPRESA_ACTIVA_ID");
            int id;
            if (int.TryParse(v, out id))
                return id;
            return null;
        }

        public static void SetEmpresaActivaId(int idEmpresa)
        {
            SetConfig("EMPRESA_ACTIVA_ID", idEmpresa.ToString());
        }

        // =========================================================
        // EMPRESAS
        // =========================================================
        public static void EnsureTablaEmpresas()
        {
            using (var cn = OpenConnection("SAMOA.MDB"))
            {
                DataTable schema = cn.GetOleDbSchemaTable(
                    OleDbSchemaGuid.Tables,
                    new object[] { null, null, "EMPRESAS", "TABLE" });

                if (schema != null && schema.Rows.Count > 0)
                    return;

                string sql = @"
CREATE TABLE EMPRESAS (
    ID COUNTER CONSTRAINT PK_EMPRESAS PRIMARY KEY,
    CODIGO TEXT(10) NOT NULL,
    NOMBRE TEXT(100) NOT NULL,
    CIF TEXT(15),
    RUTA_DATOS TEXT(255),
    FECHA_ALTA DATETIME,
    ACTIVA YESNO
)";
                using (var cmd = new OleDbCommand(sql, cn))
                    cmd.ExecuteNonQuery();

                using (var cmdIndex = new OleDbCommand("CREATE UNIQUE INDEX UX_EMPRESAS_CODIGO ON EMPRESAS (CODIGO)", cn))
                    cmdIndex.ExecuteNonQuery();
            }
        }

        public static DataTable GetEmpresas()
        {
            EnsureTablaEmpresas();

            const string sql = @"
SELECT ID, CODIGO, NOMBRE, CIF, RUTA_DATOS, FECHA_ALTA, ACTIVA
FROM EMPRESAS
ORDER BY NOMBRE";

            return ExecuteQuery("SAMOA.MDB", sql);
        }

        public static DataRow GetEmpresaById(int id)
        {
            EnsureTablaEmpresas();

            const string sql = @"
SELECT TOP 1 ID, CODIGO, NOMBRE, CIF, RUTA_DATOS, FECHA_ALTA, ACTIVA
FROM EMPRESAS
WHERE ID = ?";

            DataTable dt = ExecuteQuery(
                "SAMOA.MDB",
                sql,
                new OleDbParameter("@ID", OleDbType.Integer) { Value = id }
            );

            if (dt.Rows.Count == 0) return null;
            return dt.Rows[0];
        }

        public static bool ExisteEmpresaPorCodigo(string codigo)
        {
            EnsureTablaEmpresas();

            if (codigo == null) codigo = string.Empty;
            codigo = codigo.Trim();

            DataTable dt = ExecuteQuery(
                "SAMOA.MDB",
                "SELECT COUNT(*) FROM EMPRESAS WHERE CODIGO = ?",
                new OleDbParameter("@CODIGO", OleDbType.VarChar, 10) { Value = codigo }
            );

            if (dt.Rows.Count == 0 || dt.Rows[0][0] == DBNull.Value) return false;
            return Convert.ToInt32(dt.Rows[0][0]) > 0;
        }

        public static int InsertEmpresa(string codigo, string nombre, string cif, string rutaDatos, DateTime fechaAlta, bool activa)
        {
            EnsureTablaEmpresas();

            const string sql = @"
INSERT INTO EMPRESAS (CODIGO, NOMBRE, CIF, RUTA_DATOS, FECHA_ALTA, ACTIVA)
VALUES (?, ?, ?, ?, ?, ?)";

            return ExecuteNonQuery(
                "SAMOA.MDB",
                sql,
                new OleDbParameter("@CODIGO", OleDbType.VarChar, 10) { Value = (object)(codigo ?? string.Empty) },
                new OleDbParameter("@NOMBRE", OleDbType.VarChar, 100) { Value = (object)(nombre ?? string.Empty) },
                new OleDbParameter("@CIF", OleDbType.VarChar, 15) { Value = (object)(cif ?? string.Empty) },
                new OleDbParameter("@RUTA_DATOS", OleDbType.VarChar, 255) { Value = (object)(rutaDatos ?? string.Empty) },
                new OleDbParameter("@FECHA_ALTA", OleDbType.Date) { Value = fechaAlta },
                new OleDbParameter("@ACTIVA", OleDbType.Boolean) { Value = activa }
            );
        }

        public static int UpdateEmpresa(int id, string nombre, string cif, string rutaDatos, bool activa)
        {
            EnsureTablaEmpresas();

            const string sql = @"
UPDATE EMPRESAS
SET NOMBRE = ?, CIF = ?, RUTA_DATOS = ?, ACTIVA = ?
WHERE ID = ?";

            return ExecuteNonQuery(
                "SAMOA.MDB",
                sql,
                new OleDbParameter("@NOMBRE", OleDbType.VarChar, 100) { Value = (object)(nombre ?? string.Empty) },
                new OleDbParameter("@CIF", OleDbType.VarChar, 15) { Value = (object)(cif ?? string.Empty) },
                new OleDbParameter("@RUTA_DATOS", OleDbType.VarChar, 255) { Value = (object)(rutaDatos ?? string.Empty) },
                new OleDbParameter("@ACTIVA", OleDbType.Boolean) { Value = activa },
                new OleDbParameter("@ID", OleDbType.Integer) { Value = id }
            );
        }

        public static int DeleteEmpresa(int id)
        {
            EnsureTablaEmpresas();

            const string sql = "DELETE FROM EMPRESAS WHERE ID = ?";
            return ExecuteNonQuery("SAMOA.MDB", sql, new OleDbParameter("@ID", OleDbType.Integer) { Value = id });
        }

        // =========================================================
        // USUARIOS + CRUD
        // =========================================================
        public static void EnsureTablaUsuarios()
        {
            using (var cn = OpenConnection("SAMOA.MDB"))
            {
                // ¿Existe la tabla?
                DataTable schema = cn.GetOleDbSchemaTable(
                    OleDbSchemaGuid.Tables,
                    new object[] { null, null, "USUARIOS", "TABLE" });

                if (schema == null || schema.Rows.Count == 0)
                {
                    // Tabla nueva (segura): hash + salt + rol
                    string sqlCreate = @"
CREATE TABLE USUARIOS (
    ID COUNTER CONSTRAINT PK_USUARIOS PRIMARY KEY,
    USUARIO TEXT(30) NOT NULL,
    CLAVE_HASH TEXT(255) NOT NULL,
    CLAVE_SALT TEXT(255) NOT NULL,
    ROL TEXT(20) NOT NULL,
    NOMBRE TEXT(80),
    ACTIVO YESNO,
    FECHA_ALTA DATETIME,
    ULTIMO_LOGIN DATETIME
)";
                    using (var cmd = new OleDbCommand(sqlCreate, cn))
                        cmd.ExecuteNonQuery();

                    using (var cmdIndex = new OleDbCommand("CREATE UNIQUE INDEX UX_USUARIOS_USUARIO ON USUARIOS (USUARIO)", cn))
                        cmdIndex.ExecuteNonQuery();

                    // Admin inicial si es la primera vez
                    CrearAdminSiNoExiste();
                    return;
                }

                // Migración suave: si la tabla existe pero faltan columnas
                EnsureUsuarioColumn(cn, "CLAVE_SALT", "TEXT(255)");
                EnsureUsuarioColumn(cn, "ROL", "TEXT(20)");

                // Rol por defecto si viene vacío
                ExecuteNonQuery("SAMOA.MDB",
                    "UPDATE USUARIOS SET ROL = 'USER' WHERE (ROL IS NULL OR ROL = '')");

                // Admin inicial si procede
                CrearAdminSiNoExiste();
            }
        }

        private static void EnsureUsuarioColumn(OleDbConnection cn, string colName, string colTypeAccess)
        {
            DataTable cols = cn.GetOleDbSchemaTable(OleDbSchemaGuid.Columns,
                new object[] { null, null, "USUARIOS", null });

            bool exists = false;
            if (cols != null)
            {
                foreach (DataRow r in cols.Rows)
                {
                    string c = r["COLUMN_NAME"].ToString();
                    if (string.Equals(c, colName, StringComparison.OrdinalIgnoreCase))
                    {
                        exists = true;
                        break;
                    }
                }
            }

            if (exists) return;

            using (var cmd = new OleDbCommand("ALTER TABLE USUARIOS ADD COLUMN " + colName + " " + colTypeAccess, cn))
                cmd.ExecuteNonQuery();
        }

        public static void CrearAdminSiNoExiste()
        {
            // OJO: no llames a EnsureTablaUsuarios() aquí para evitar recursión,
            // pero sí asumimos que ya existe (lo llama el arranque).
            DataTable dt = ExecuteQuery("SAMOA.MDB", "SELECT COUNT(*) FROM USUARIOS");
            int count = (dt.Rows.Count > 0 && dt.Rows[0][0] != DBNull.Value) ? Convert.ToInt32(dt.Rows[0][0]) : 0;
            if (count > 0) return;

            string hash, salt;
            SecurityHelper.CreatePasswordHash("admin123", out hash, out salt);

            ExecuteNonQuery("SAMOA.MDB",
                "INSERT INTO USUARIOS (USUARIO, CLAVE_HASH, CLAVE_SALT, ROL, NOMBRE, ACTIVO, FECHA_ALTA) VALUES (?, ?, ?, ?, ?, ?, ?)",
                new OleDbParameter("@USUARIO", OleDbType.VarChar, 30) { Value = "admin" },
                new OleDbParameter("@CLAVE_HASH", OleDbType.VarChar, 255) { Value = hash },
                new OleDbParameter("@CLAVE_SALT", OleDbType.VarChar, 255) { Value = salt },
                new OleDbParameter("@ROL", OleDbType.VarChar, 20) { Value = "ADMIN" },
                new OleDbParameter("@NOMBRE", OleDbType.VarChar, 80) { Value = "Administrador" },
                new OleDbParameter("@ACTIVO", OleDbType.Boolean) { Value = true },
                new OleDbParameter("@FECHA_ALTA", OleDbType.Date) { Value = DateTime.Now }
            );
        }

        // Login seguro (PBKDF2 + salt). Devuelve DataRow del usuario si OK, o null si falla.
        public static DataRow TryLogin(string usuario, string password)
        {
            EnsureTablaUsuarios();

            const string sql = @"
SELECT TOP 1 ID, USUARIO, NOMBRE, ACTIVO, ROL, CLAVE_HASH, CLAVE_SALT
FROM USUARIOS
WHERE USUARIO = ? AND (ACTIVO = True OR ACTIVO IS NULL)";

            DataTable dt = ExecuteQuery(
                "SAMOA.MDB",
                sql,
                new OleDbParameter("@USUARIO", OleDbType.VarChar, 30) { Value = (object)(usuario ?? string.Empty) }
            );

            if (dt.Rows.Count == 0) return null;

            DataRow row = dt.Rows[0];

            string hash = row["CLAVE_HASH"] != DBNull.Value ? row["CLAVE_HASH"].ToString() : "";
            string salt = (row.Table.Columns.Contains("CLAVE_SALT") && row["CLAVE_SALT"] != DBNull.Value)
                ? row["CLAVE_SALT"].ToString()
                : "";

            // Si no hay salt, viene de versión antigua -> no permitimos login (obliga reset de contraseña)
            if (string.IsNullOrWhiteSpace(salt)) return null;

            bool ok = SecurityHelper.VerifyPassword(password ?? "", hash, salt);
            if (!ok) return null;

            UpdateUltimoLogin(Convert.ToInt32(row["ID"]));
            return row;
        }

        // Inserción segura (password en plano -> PBKDF2)
        public static int InsertUsuarioSeguro(string usuario, string passwordPlano, string nombre, string rol, bool activo)
        {
            EnsureTablaUsuarios();

            if (rol == null) rol = "USER";
            rol = rol.Trim().ToUpperInvariant();
            if (rol != "ADMIN" && rol != "USER") rol = "USER";

            string hash, salt;
            SecurityHelper.CreatePasswordHash(passwordPlano ?? "", out hash, out salt);

            const string sql = @"
INSERT INTO USUARIOS (USUARIO, CLAVE_HASH, CLAVE_SALT, ROL, NOMBRE, ACTIVO, FECHA_ALTA)
VALUES (?, ?, ?, ?, ?, ?, ?)";

            return ExecuteNonQuery(
                "SAMOA.MDB",
                sql,
                new OleDbParameter("@USUARIO", OleDbType.VarChar, 30) { Value = (object)(usuario ?? string.Empty) },
                new OleDbParameter("@CLAVE_HASH", OleDbType.VarChar, 255) { Value = hash },
                new OleDbParameter("@CLAVE_SALT", OleDbType.VarChar, 255) { Value = salt },
                new OleDbParameter("@ROL", OleDbType.VarChar, 20) { Value = rol },
                new OleDbParameter("@NOMBRE", OleDbType.VarChar, 80) { Value = (object)(nombre ?? string.Empty) },
                new OleDbParameter("@ACTIVO", OleDbType.Boolean) { Value = activo },
                new OleDbParameter("@FECHA_ALTA", OleDbType.Date) { Value = DateTime.Now }
            );
        }

        // Cambio de contraseña seguro (password en plano -> PBKDF2)
        public static int UpdatePasswordSeguro(int id, string nuevaPasswordPlano)
        {
            EnsureTablaUsuarios();

            string hash, salt;
            SecurityHelper.CreatePasswordHash(nuevaPasswordPlano ?? "", out hash, out salt);

            const string sql = "UPDATE USUARIOS SET CLAVE_HASH = ?, CLAVE_SALT = ? WHERE ID = ?";

            return ExecuteNonQuery(
                "SAMOA.MDB",
                sql,
                new OleDbParameter("@CLAVE_HASH", OleDbType.VarChar, 255) { Value = hash },
                new OleDbParameter("@CLAVE_SALT", OleDbType.VarChar, 255) { Value = salt },
                new OleDbParameter("@ID", OleDbType.Integer) { Value = id }
            );
        }


        // Wrapper de compatibilidad: si algún módulo antiguo llama UpdatePassword(id, hash),
        // se mantiene el método existente. Para cambiar contraseña con password en plano,
        // usa UpdatePasswordSeguro(id, passwordPlano).
        public static int UpdateUltimoLogin(int idUsuario)
        {
            EnsureTablaUsuarios();

            const string sql = "UPDATE USUARIOS SET ULTIMO_LOGIN = ? WHERE ID = ?";
            return ExecuteNonQuery(
                "SAMOA.MDB",
                sql,
                new OleDbParameter("@ULTIMO_LOGIN", OleDbType.Date) { Value = DateTime.Now },
                new OleDbParameter("@ID", OleDbType.Integer) { Value = idUsuario }
            );
        }

        public static DataTable GetUsuarios()
        {
            EnsureTablaUsuarios();

            const string sql = @"
SELECT ID, USUARIO, NOMBRE, ACTIVO, FECHA_ALTA, ULTIMO_LOGIN
FROM USUARIOS
ORDER BY USUARIO";

            return ExecuteQuery("SAMOA.MDB", sql);
        }

        public static bool ExisteUsuario(string usuario, int? excluirId)
        {
            EnsureTablaUsuarios();

            if (usuario == null) usuario = string.Empty;
            usuario = usuario.Trim();

            string sql = "SELECT COUNT(*) FROM USUARIOS WHERE USUARIO = ?";
            if (excluirId.HasValue)
                sql += " AND ID <> ?";

            var p1 = new OleDbParameter("@USUARIO", OleDbType.VarChar, 30) { Value = usuario };

            DataTable dt;
            if (excluirId.HasValue)
            {
                var p2 = new OleDbParameter("@ID", OleDbType.Integer) { Value = excluirId.Value };
                dt = ExecuteQuery("SAMOA.MDB", sql, p1, p2);
            }
            else
            {
                dt = ExecuteQuery("SAMOA.MDB", sql, p1);
            }

            if (dt.Rows.Count == 0 || dt.Rows[0][0] == DBNull.Value) return false;
            return Convert.ToInt32(dt.Rows[0][0]) > 0;
        }

        public static int InsertUsuario(string usuario, string claveHash, string nombre, bool activo)
        {
            EnsureTablaUsuarios();

            const string sql = @"
INSERT INTO USUARIOS (USUARIO, CLAVE_HASH, NOMBRE, ACTIVO, FECHA_ALTA)
VALUES (?, ?, ?, ?, ?)";

            return ExecuteNonQuery(
                "SAMOA.MDB",
                sql,
                new OleDbParameter("@USUARIO", OleDbType.VarChar, 30) { Value = (object)(usuario ?? string.Empty) },
                new OleDbParameter("@CLAVE_HASH", OleDbType.VarChar, 255) { Value = (object)(claveHash ?? string.Empty) },
                new OleDbParameter("@NOMBRE", OleDbType.VarChar, 80) { Value = (object)(nombre ?? string.Empty) },
                new OleDbParameter("@ACTIVO", OleDbType.Boolean) { Value = activo },
                new OleDbParameter("@FECHA_ALTA", OleDbType.Date) { Value = DateTime.Now }
            );
        }

        public static int UpdateUsuario(int id, string usuario, string nombre, bool activo)
        {
            EnsureTablaUsuarios();

            const string sql = @"
UPDATE USUARIOS
SET USUARIO = ?, NOMBRE = ?, ACTIVO = ?
WHERE ID = ?";

            return ExecuteNonQuery(
                "SAMOA.MDB",
                sql,
                new OleDbParameter("@USUARIO", OleDbType.VarChar, 30) { Value = (object)(usuario ?? string.Empty) },
                new OleDbParameter("@NOMBRE", OleDbType.VarChar, 80) { Value = (object)(nombre ?? string.Empty) },
                new OleDbParameter("@ACTIVO", OleDbType.Boolean) { Value = activo },
                new OleDbParameter("@ID", OleDbType.Integer) { Value = id }
            );
        }

        public static int UpdatePassword(int id, string nuevaClaveHash)
        {
            EnsureTablaUsuarios();

            const string sql = "UPDATE USUARIOS SET CLAVE_HASH = ? WHERE ID = ?";

            return ExecuteNonQuery(
                "SAMOA.MDB",
                sql,
                new OleDbParameter("@CLAVE_HASH", OleDbType.VarChar, 255) { Value = (object)(nuevaClaveHash ?? string.Empty) },
                new OleDbParameter("@ID", OleDbType.Integer) { Value = id }
            );
        }

        public static int DeleteUsuario(int id)
        {
            EnsureTablaUsuarios();

            const string sql = "DELETE FROM USUARIOS WHERE ID = ?";
            return ExecuteNonQuery("SAMOA.MDB", sql, new OleDbParameter("@ID", OleDbType.Integer) { Value = id });
        }

        // =========================================================
        // CLIENTES (por empresa)
        // =========================================================
        private static void EnsureClienteColumn(OleDbConnection cn, string colName, string colTypeAccess)
        {
            DataTable cols = cn.GetOleDbSchemaTable(OleDbSchemaGuid.Columns,
                new object[] { null, null, "CLIENTES", null });

            bool exists = false;
            if (cols != null)
            {
                foreach (DataRow r in cols.Rows)
                {
                    string c = r["COLUMN_NAME"].ToString();
                    if (string.Equals(c, colName, StringComparison.OrdinalIgnoreCase))
                    {
                        exists = true;
                        break;
                    }
                }
            }

            if (exists) return;

            using (var cmd = new OleDbCommand("ALTER TABLE CLIENTES ADD COLUMN " + colName + " " + colTypeAccess, cn))
                cmd.ExecuteNonQuery();
        }

        private static void EnsureProveedorColumn(OleDbConnection cn, string colName, string colTypeAccess)
        {
            DataTable cols = cn.GetOleDbSchemaTable(OleDbSchemaGuid.Columns,
                new object[] { null, null, "PROVEEDORES", null });

            bool exists = false;
            if (cols != null)
            {
                foreach (DataRow r in cols.Rows)
                {
                    string c = r["COLUMN_NAME"].ToString();
                    if (string.Equals(c, colName, StringComparison.OrdinalIgnoreCase))
                    {
                        exists = true;
                        break;
                    }
                }
            }

            if (!exists)
            {
                using (var cmd = new OleDbCommand($"ALTER TABLE PROVEEDORES ADD COLUMN {colName} {colTypeAccess}", cn))
                    cmd.ExecuteNonQuery();
            }
        }

        public static void EnsureTablaProveedores()
        {
            using (var cn = OpenConnection("SAMOA.MDB"))
            {
                DataTable schema = cn.GetOleDbSchemaTable(
                    OleDbSchemaGuid.Tables,
                    new object[] { null, null, "PROVEEDORES", "TABLE" });

                if (schema != null && schema.Rows.Count > 0)
                {
                    // Migración suave (ADD-ONLY): si la tabla ya existe, añadimos la columna CUENTA_400 si falta.
                    EnsureProveedorColumn(cn, "CUENTA_400", "TEXT(20)");
                    return;
                }

                string sql = @"
CREATE TABLE PROVEEDORES (
    ID COUNTER CONSTRAINT PK_PROVEEDORES PRIMARY KEY,
    EMPRESA_ID INTEGER NOT NULL,
    CODIGO TEXT(20),
    NOMBRE TEXT(150) NOT NULL,
    CIF TEXT(20),
    DIRECCION TEXT(255),
    TELEFONO TEXT(30),
    EMAIL TEXT(120),
    CUENTA_400 TEXT(20),
    ACTIVO YESNO,
    FECHA_ALTA DATETIME
)";
                using (var cmd = new OleDbCommand(sql, cn))
                    cmd.ExecuteNonQuery();

                using (var cmdIndex = new OleDbCommand("CREATE INDEX IX_PROVEEDORES_EMPRESA ON PROVEEDORES (EMPRESA_ID)", cn))
                    cmdIndex.ExecuteNonQuery();
            }
        }

        // Compatibilidad con nombres antiguos/typos de forms
        public static void EnsureTablaProveedors() => EnsureTablaProveedores();

        public static DataTable GetProveedores(int empresaId, string filtro)
        {
            EnsureTablaProveedores();

            string term = (filtro ?? "").Trim();
            string like = "%" + term + "%";

            string sql = @"
SELECT
    ID,
    CODIGO,
    CUENTA_400,
    NOMBRE,
    CIF,
    TELEFONO,
    EMAIL,
    ACTIVO,
    FECHA_ALTA
FROM PROVEEDORES
WHERE EMPRESA_ID = ?
  AND (
        ? = '' 
        OR CStr(CODIGO) LIKE ?
        OR NOMBRE LIKE ?
        OR CIF LIKE ?
      )
ORDER BY NOMBRE";

            return ExecuteQuery(
                "SAMOA.MDB",
                sql,
                new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId },
                new OleDbParameter("@TERM_EMPTY", OleDbType.VarChar, 255) { Value = term },
                new OleDbParameter("@CODIGO", OleDbType.VarChar, 255) { Value = like },
                new OleDbParameter("@NOMBRE", OleDbType.VarChar, 255) { Value = like },
                new OleDbParameter("@CIF", OleDbType.VarChar, 255) { Value = like }
            );
        }

        // Compatibilidad con nombres antiguos/typos de forms
        public static DataTable GetProveedors(int empresaId, string filtro) => GetProveedores(empresaId, filtro);

        // =========================================================
        // PROVEEDORES - CRUD (por empresa)
        // =========================================================

        public static DataRow GetProveedorById(int id)
        {
            EnsureTablaProveedores();

            const string sql = @"
SELECT TOP 1 *
FROM PROVEEDORES
WHERE ID = ?";

            DataTable dt = ExecuteQuery(
                "SAMOA.MDB",
                sql,
                new OleDbParameter("@ID", OleDbType.Integer) { Value = id }
            );

            if (dt.Rows.Count == 0) return null;
            return dt.Rows[0];
        }

        public static int InsertProveedor(
            int empresaId,
            string codigo,
            string nombre,
            string cif,
            string direccion,
            string telefono,
            string email,
            string cuenta400,
            bool activo)
        {
            EnsureTablaProveedores();

            const string sql = @"
INSERT INTO PROVEEDORES
(EMPRESA_ID, CODIGO, NOMBRE, CIF, DIRECCION, TELEFONO, EMAIL, CUENTA_400, ACTIVO, FECHA_ALTA)
VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?)";

            return ExecuteNonQuery(
                "SAMOA.MDB",
                sql,
                new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId },
                new OleDbParameter("@CODIGO", OleDbType.VarChar, 20) { Value = (object)(codigo ?? string.Empty) },
                new OleDbParameter("@NOMBRE", OleDbType.VarChar, 150) { Value = (object)(nombre ?? string.Empty) },
                new OleDbParameter("@CIF", OleDbType.VarChar, 20) { Value = (object)(cif ?? string.Empty) },
                new OleDbParameter("@DIRECCION", OleDbType.VarChar, 255) { Value = (object)(direccion ?? string.Empty) },
                new OleDbParameter("@TELEFONO", OleDbType.VarChar, 30) { Value = (object)(telefono ?? string.Empty) },
                new OleDbParameter("@EMAIL", OleDbType.VarChar, 120) { Value = (object)(email ?? string.Empty) },
                new OleDbParameter("@CUENTA_400", OleDbType.VarChar, 20) { Value = (object)(cuenta400 ?? string.Empty) },
                new OleDbParameter("@ACTIVO", OleDbType.Boolean) { Value = activo },
                new OleDbParameter("@FECHA_ALTA", OleDbType.Date) { Value = DateTime.Now }
            );
        }

        public static int UpdateProveedor(
            int id,
            string codigo,
            string nombre,
            string cif,
            string direccion,
            string telefono,
            string email,
            string cuenta400,
            bool activo)
        {
            EnsureTablaProveedores();

            const string sql = @"
UPDATE PROVEEDORES
SET CODIGO = ?, NOMBRE = ?, CIF = ?, DIRECCION = ?, TELEFONO = ?, EMAIL = ?, CUENTA_400 = ?, ACTIVO = ?
WHERE ID = ?";

            return ExecuteNonQuery(
                "SAMOA.MDB",
                sql,
                new OleDbParameter("@CODIGO", OleDbType.VarChar, 20) { Value = (object)(codigo ?? string.Empty) },
                new OleDbParameter("@NOMBRE", OleDbType.VarChar, 150) { Value = (object)(nombre ?? string.Empty) },
                new OleDbParameter("@CIF", OleDbType.VarChar, 20) { Value = (object)(cif ?? string.Empty) },
                new OleDbParameter("@DIRECCION", OleDbType.VarChar, 255) { Value = (object)(direccion ?? string.Empty) },
                new OleDbParameter("@TELEFONO", OleDbType.VarChar, 30) { Value = (object)(telefono ?? string.Empty) },
                new OleDbParameter("@EMAIL", OleDbType.VarChar, 120) { Value = (object)(email ?? string.Empty) },
                new OleDbParameter("@CUENTA_400", OleDbType.VarChar, 20) { Value = (object)(cuenta400 ?? string.Empty) },
                new OleDbParameter("@ACTIVO", OleDbType.Boolean) { Value = activo },
                new OleDbParameter("@ID", OleDbType.Integer) { Value = id }
            );
        }


        public static void EnsureTablaClientes()
        {
            using (var cn = OpenConnection("SAMOA.MDB"))
            {
                DataTable schema = cn.GetOleDbSchemaTable(
                    OleDbSchemaGuid.Tables,
                    new object[] { null, null, "CLIENTES", "TABLE" });

                if (schema != null && schema.Rows.Count > 0)
                {
                    // Migración suave (ADD-ONLY): si la tabla ya existe, añadimos la columna CUENTA_430 si falta.
                    EnsureClienteColumn(cn, "CUENTA_430", "TEXT(20)");
                    return;
                }

                string sql = @"
CREATE TABLE CLIENTES (
    ID COUNTER CONSTRAINT PK_CLIENTES PRIMARY KEY,
    EMPRESA_ID INTEGER NOT NULL,
    CODIGO TEXT(20),
    NOMBRE TEXT(150) NOT NULL,
    CIF TEXT(20),
    DIRECCION TEXT(255),
    TELEFONO TEXT(30),
    EMAIL TEXT(120),
    CUENTA_430 TEXT(20),
    ACTIVO YESNO,
    FECHA_ALTA DATETIME
)";
                using (var cmd = new OleDbCommand(sql, cn))
                    cmd.ExecuteNonQuery();

                using (var cmdIndex = new OleDbCommand("CREATE INDEX IX_CLIENTES_EMPRESA ON CLIENTES (EMPRESA_ID)", cn))
                    cmdIndex.ExecuteNonQuery();
            }
        }

        public static int InsertCliente(
            int empresaId,
            string codigo,
            string nombre,
            string cif,
            string direccion,
            string telefono,
            string email,
            bool activo)
        {
            // Compatibilidad: si aún se llama sin CUENTA_430, guardamos vacío.
            return InsertCliente(empresaId, codigo, nombre, cif, direccion, telefono, email, "", activo);
        }

        public static int InsertCliente(
            int empresaId,
            string codigo,
            string nombre,
            string cif,
            string direccion,
            string telefono,
            string email,
            string cuenta430,
            bool activo)
        {
            EnsureTablaClientes();

            const string sql = @"
INSERT INTO CLIENTES (EMPRESA_ID, CODIGO, CUENTA_430, NOMBRE, CIF, DIRECCION, TELEFONO, EMAIL, ACTIVO, FECHA_ALTA)
VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?)";

            return ExecuteNonQuery(
                "SAMOA.MDB",
                sql,
                new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId },
                new OleDbParameter("@CODIGO", OleDbType.VarChar, 20) { Value = (object)(codigo ?? string.Empty) },
                new OleDbParameter("@CUENTA_430", OleDbType.VarChar, 20) { Value = (object)(cuenta430 ?? string.Empty) },
                new OleDbParameter("@NOMBRE", OleDbType.VarChar, 150) { Value = (object)(nombre ?? string.Empty) },
                new OleDbParameter("@CIF", OleDbType.VarChar, 20) { Value = (object)(cif ?? string.Empty) },
                new OleDbParameter("@DIRECCION", OleDbType.VarChar, 255) { Value = (object)(direccion ?? string.Empty) },
                new OleDbParameter("@TELEFONO", OleDbType.VarChar, 30) { Value = (object)(telefono ?? string.Empty) },
                new OleDbParameter("@EMAIL", OleDbType.VarChar, 120) { Value = (object)(email ?? string.Empty) },
                new OleDbParameter("@ACTIVO", OleDbType.Boolean) { Value = activo },
                new OleDbParameter("@FECHA_ALTA", OleDbType.Date) { Value = DateTime.Now }
            );
        }

        public static int UpdateCliente(
            int id,
            string codigo,
            string nombre,
            string cif,
            string direccion,
            string telefono,
            string email,
            bool activo)
        {
            // Compatibilidad: si no se pasa CUENTA_430, no la tocamos.
            EnsureTablaClientes();

            const string sql = @"
UPDATE CLIENTES
SET CODIGO = ?, NOMBRE = ?, CIF = ?, DIRECCION = ?, TELEFONO = ?, EMAIL = ?, ACTIVO = ?
WHERE ID = ?";

            return ExecuteNonQuery(
                "SAMOA.MDB",
                sql,
                new OleDbParameter("@CODIGO", OleDbType.VarChar, 20) { Value = (object)(codigo ?? string.Empty) },
                new OleDbParameter("@NOMBRE", OleDbType.VarChar, 150) { Value = (object)(nombre ?? string.Empty) },
                new OleDbParameter("@CIF", OleDbType.VarChar, 20) { Value = (object)(cif ?? string.Empty) },
                new OleDbParameter("@DIRECCION", OleDbType.VarChar, 255) { Value = (object)(direccion ?? string.Empty) },
                new OleDbParameter("@TELEFONO", OleDbType.VarChar, 30) { Value = (object)(telefono ?? string.Empty) },
                new OleDbParameter("@EMAIL", OleDbType.VarChar, 120) { Value = (object)(email ?? string.Empty) },
                new OleDbParameter("@ACTIVO", OleDbType.Boolean) { Value = activo },
                new OleDbParameter("@ID", OleDbType.Integer) { Value = id }
            );
        }

        public static int UpdateCliente(
            int id,
            string codigo,
            string cuenta430,
            string nombre,
            string cif,
            string direccion,
            string telefono,
            string email,
            bool activo)
        {
            EnsureTablaClientes();

            const string sql = @"
UPDATE CLIENTES
SET CODIGO = ?, CUENTA_430 = ?, NOMBRE = ?, CIF = ?, DIRECCION = ?, TELEFONO = ?, EMAIL = ?, ACTIVO = ?
WHERE ID = ?";

            return ExecuteNonQuery(
                "SAMOA.MDB",
                sql,
                new OleDbParameter("@CODIGO", OleDbType.VarChar, 20) { Value = (object)(codigo ?? string.Empty) },
                new OleDbParameter("@CUENTA_430", OleDbType.VarChar, 20) { Value = (object)(cuenta430 ?? string.Empty) },
                new OleDbParameter("@NOMBRE", OleDbType.VarChar, 150) { Value = (object)(nombre ?? string.Empty) },
                new OleDbParameter("@CIF", OleDbType.VarChar, 20) { Value = (object)(cif ?? string.Empty) },
                new OleDbParameter("@DIRECCION", OleDbType.VarChar, 255) { Value = (object)(direccion ?? string.Empty) },
                new OleDbParameter("@TELEFONO", OleDbType.VarChar, 30) { Value = (object)(telefono ?? string.Empty) },
                new OleDbParameter("@EMAIL", OleDbType.VarChar, 120) { Value = (object)(email ?? string.Empty) },
                new OleDbParameter("@ACTIVO", OleDbType.Boolean) { Value = activo },
                new OleDbParameter("@ID", OleDbType.Integer) { Value = id }
            );
        }

        public static int DeleteCliente(int id)
        {
            EnsureTablaClientes();

            const string sql = "DELETE FROM CLIENTES WHERE ID = ?";
            return ExecuteNonQuery("SAMOA.MDB", sql, new OleDbParameter("@ID", OleDbType.Integer) { Value = id });
        }
        // ============================
        // EXPEDIENTES (por empresa/año)
        // ============================


        private static void EnsureExpedienteColumn(OleDbConnection cn, string colName, string colTypeAccess)
        {
            DataTable cols = cn.GetOleDbSchemaTable(OleDbSchemaGuid.Columns,
                new object[] { null, null, "EXPEDIENTES", null });

            bool exists = false;
            if (cols != null)
            {
                foreach (DataRow r in cols.Rows)
                {
                    string c = r["COLUMN_NAME"].ToString();
                    if (string.Equals(c, colName, StringComparison.OrdinalIgnoreCase))
                    {
                        exists = true;
                        break;
                    }
                }
            }

            if (exists) return;

            using (var cmd = new OleDbCommand("ALTER TABLE EXPEDIENTES ADD COLUMN " + colName + " " + colTypeAccess, cn))
                cmd.ExecuteNonQuery();
        }

        public static void EnsureTablaExpedientes()
        {
            using (var cn = OpenConnection("SAMOA.MDB"))
            {
                DataTable schema = cn.GetOleDbSchemaTable(
                    OleDbSchemaGuid.Tables,
                    new object[] { null, null, "EXPEDIENTES", "TABLE" });

                if (schema != null && schema.Rows.Count > 0)
                {
                    // Migración suave: añadir columnas nuevas si faltan
                    EnsureExpedienteColumn(cn, "FECHA_PROXIMA", "DATETIME");
                    EnsureExpedienteColumn(cn, "PROXIMA_ACTUACION", "TEXT(255)");
                    return;
                }

                string sql = @"
CREATE TABLE EXPEDIENTES (
    ID COUNTER CONSTRAINT PK_EXPEDIENTES PRIMARY KEY,
    EMPRESA_ID INTEGER NOT NULL,
    CLIENTE_ID INTEGER NOT NULL,
    ANIO INTEGER NOT NULL,
    NUMERO INTEGER NOT NULL,
    CODIGO TEXT(20) NOT NULL,
    ASUNTO TEXT(255),
    ESTADO TEXT(20),
    RUTA_CARPETA TEXT(255),
    FECHA_ALTA DATETIME,
    FECHA_CIERRE DATETIME,
    FECHA_PROXIMA DATETIME,
    PROXIMA_ACTUACION TEXT(255)
)";
                using (var cmd = new OleDbCommand(sql, cn))
                    cmd.ExecuteNonQuery();

                using (var cmdIdx1 = new OleDbCommand("CREATE INDEX IX_EXPEDIENTES_EMPRESA ON EXPEDIENTES (EMPRESA_ID)", cn))
                    cmdIdx1.ExecuteNonQuery();
                using (var cmdIdx2 = new OleDbCommand("CREATE INDEX IX_EXPEDIENTES_CLIENTE ON EXPEDIENTES (CLIENTE_ID)", cn))
                    cmdIdx2.ExecuteNonQuery();
                using (var cmdIdx3 = new OleDbCommand("CREATE INDEX IX_EXPEDIENTES_ANIO ON EXPEDIENTES (ANIO)", cn))
                    cmdIdx3.ExecuteNonQuery();

                // Único por empresa/año/número
                using (var cmdUx = new OleDbCommand("CREATE UNIQUE INDEX UX_EXPEDIENTES_EMP_ANIO_NUM ON EXPEDIENTES (EMPRESA_ID, ANIO, NUMERO)", cn))
                    cmdUx.ExecuteNonQuery();
            }
        }

        public static int GetSiguienteNumeroExpediente(int empresaId, int anio)
        {
            EnsureTablaExpedientes();

            DataTable dt = ExecuteQuery(
                "SAMOA.MDB",
                "SELECT MAX(NUMERO) FROM EXPEDIENTES WHERE EMPRESA_ID = ? AND ANIO = ?",
                new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId },
                new OleDbParameter("@ANIO", OleDbType.Integer) { Value = anio }
            );

            int max = 0;
            if (dt.Rows.Count > 0 && dt.Rows[0][0] != DBNull.Value)
                max = Convert.ToInt32(dt.Rows[0][0]);

            return max + 1;
        }

        public static string FormatearCodigoExpediente(int anio, int numero)
        {
            // BD: con barra (VBSIR style)
            return anio.ToString() + "/" + numero.ToString("D6");
        }

        public static string FormatearCodigoCarpetaExpediente(int anio, int numero)
        {
            // Carpeta: con guion (mejor para ficheros)
            return anio.ToString() + "-" + numero.ToString("D6");
        }

        public static string CrearCarpetaExpediente(string empresaCodigo, int anio, int numero, string clienteNombre, string asunto)
        {
            string baseEmpresa = GetEmpresaDefaultDataPath(empresaCodigo);
            string carpetaAnio = Path.Combine(baseEmpresa, "Expedientes", anio.ToString());

            if (!Directory.Exists(carpetaAnio))
                Directory.CreateDirectory(carpetaAnio);

            string codCarp = FormatearCodigoCarpetaExpediente(anio, numero);

            string nombreCliente = (clienteNombre ?? "").Trim();
            string asu = (asunto ?? "").Trim();

            string nombre = codCarp;
            if (!string.IsNullOrWhiteSpace(nombreCliente))
                nombre += " - " + nombreCliente;
            if (!string.IsNullOrWhiteSpace(asu))
                nombre += " - " + asu;

            nombre = LimpiarNombreCarpeta(nombre);

            string ruta = Path.Combine(carpetaAnio, nombre);
            if (!Directory.Exists(ruta))
                Directory.CreateDirectory(ruta);

            return ruta;
        }

        public static int InsertExpediente(
            int empresaId,
            int clienteId,
            int anio,
            int numero,
            string codigo,
            string asunto,
            string estado,
            string rutaCarpeta)
        {
            EnsureTablaExpedientes();

            const string sql = @"
INSERT INTO EXPEDIENTES
(EMPRESA_ID, CLIENTE_ID, ANIO, NUMERO, CODIGO, ASUNTO, ESTADO, RUTA_CARPETA, FECHA_ALTA)
VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?)";

            return ExecuteNonQuery(
                "SAMOA.MDB",
                sql,
                new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId },
                new OleDbParameter("@CLIENTE_ID", OleDbType.Integer) { Value = clienteId },
                new OleDbParameter("@ANIO", OleDbType.Integer) { Value = anio },
                new OleDbParameter("@NUMERO", OleDbType.Integer) { Value = numero },
                new OleDbParameter("@CODIGO", OleDbType.VarChar, 20) { Value = (object)(codigo ?? "") },
                new OleDbParameter("@ASUNTO", OleDbType.VarChar, 255) { Value = (object)(asunto ?? "") },
                new OleDbParameter("@ESTADO", OleDbType.VarChar, 20) { Value = (object)(estado ?? "ABIERTO") },
                new OleDbParameter("@RUTA_CARPETA", OleDbType.VarChar, 255) { Value = (object)(rutaCarpeta ?? "") },
                new OleDbParameter("@FECHA_ALTA", OleDbType.Date) { Value = DateTime.Now }
            );
        }



        // Overload: guarda próxima fecha y próxima actuación (sin romper llamadas antiguas)
        public static int InsertExpediente(
            int empresaId,
            int clienteId,
            int anio,
            int numero,
            string codigo,
            string asunto,
            string estado,
            string rutaCarpeta,
            DateTime? fechaProxima,
            string proximaActuacion)
        {
            EnsureTablaExpedientes();

            const string sql = @"
INSERT INTO EXPEDIENTES
(EMPRESA_ID, CLIENTE_ID, ANIO, NUMERO, CODIGO, ASUNTO, ESTADO, RUTA_CARPETA, FECHA_ALTA, FECHA_PROXIMA, PROXIMA_ACTUACION)
VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)";

            return ExecuteNonQuery(
                "SAMOA.MDB",
                sql,
                new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId },
                new OleDbParameter("@CLIENTE_ID", OleDbType.Integer) { Value = clienteId },
                new OleDbParameter("@ANIO", OleDbType.Integer) { Value = anio },
                new OleDbParameter("@NUMERO", OleDbType.Integer) { Value = numero },
                new OleDbParameter("@CODIGO", OleDbType.VarChar, 20) { Value = (object)(codigo ?? "") },
                new OleDbParameter("@ASUNTO", OleDbType.VarChar, 255) { Value = (object)(asunto ?? "") },
                new OleDbParameter("@ESTADO", OleDbType.VarChar, 20) { Value = (object)(estado ?? "ABIERTO") },
                new OleDbParameter("@RUTA_CARPETA", OleDbType.VarChar, 255) { Value = (object)(rutaCarpeta ?? "") },
                new OleDbParameter("@FECHA_ALTA", OleDbType.Date) { Value = DateTime.Now },
                new OleDbParameter("@FECHA_PROXIMA", OleDbType.Date) { Value = (object)(fechaProxima.HasValue ? (object)fechaProxima.Value : DBNull.Value) },
                new OleDbParameter("@PROXIMA_ACTUACION", OleDbType.VarChar, 255) { Value = (object)(proximaActuacion ?? "") }
            );
        }
        public static int UpdateExpediente(
                    int id,
                    int clienteId,
                    string asunto,
                    string estado,
                    DateTime? fechaCierre,
                    string rutaCarpeta)
        {
            EnsureTablaExpedientes();

            const string sql = @"
UPDATE EXPEDIENTES
SET CLIENTE_ID = ?, ASUNTO = ?, ESTADO = ?, FECHA_CIERRE = ?, RUTA_CARPETA = ?
WHERE ID = ?";

            return ExecuteNonQuery(
                "SAMOA.MDB",
                sql,
                new OleDbParameter("@CLIENTE_ID", OleDbType.Integer) { Value = clienteId },
                new OleDbParameter("@ASUNTO", OleDbType.VarChar, 255) { Value = (object)(asunto ?? "") },
                new OleDbParameter("@ESTADO", OleDbType.VarChar, 20) { Value = (object)(estado ?? "ABIERTO") },
                new OleDbParameter("@FECHA_CIERRE", OleDbType.Date) { Value = (object)(fechaCierre.HasValue ? (object)fechaCierre.Value : DBNull.Value) },
                new OleDbParameter("@RUTA_CARPETA", OleDbType.VarChar, 255) { Value = (object)(rutaCarpeta ?? "") },
                new OleDbParameter("@ID", OleDbType.Integer) { Value = id }
            );
        }

        public static int DeleteExpediente(int id)
        {
            EnsureTablaExpedientes();
            return ExecuteNonQuery("SAMOA.MDB", "DELETE FROM EXPEDIENTES WHERE ID = ?", new OleDbParameter("@ID", OleDbType.Integer) { Value = id });
        }


        public static DataRow GetExpedienteById(int id)
        {
            EnsureTablaExpedientes();

            const string sql = @"
SELECT TOP 1 *
FROM EXPEDIENTES
WHERE ID = ?";

            DataTable dt = ExecuteQuery(
                "SAMOA.MDB",
                sql,
                new OleDbParameter("@ID", OleDbType.Integer) { Value = id }
            );

            if (dt.Rows.Count == 0) return null;
            return dt.Rows[0];
        }


        public static System.Data.DataTable GetExpedientes(int empresaId, string filtro, bool soloAbiertos)
        {
            EnsureTablaExpedientes(); // si ya lo tienes con otro nombre, ajusta

            string term = (filtro ?? "").Trim();
            string like = "%" + term + "%";

            string sql = @"
SELECT
    ID,
    NUMERO,
    ANIO,
    CODIGO,
    ASUNTO,
    ESTADO,
    FECHA_ALTA
FROM EXPEDIENTES
WHERE EMPRESA_ID = ?
  AND ( ? = '' 
        OR CStr(NUMERO) LIKE ?
        OR CStr(ANIO) LIKE ?
        OR (CODIGO & '') LIKE ?
        OR (ASUNTO & '') LIKE ?
        OR (ESTADO & '') LIKE ?
      )
  AND ( ? = False OR (ESTADO = 'ABIERTO') )
ORDER BY ANIO DESC, NUMERO DESC";

            return ExecuteQuery(
                "SAMOA.MDB",
                sql,
                new System.Data.OleDb.OleDbParameter("@EMPRESA_ID", System.Data.OleDb.OleDbType.Integer) { Value = empresaId },

                // term vacío
                new System.Data.OleDb.OleDbParameter("@TERM_EMPTY", System.Data.OleDb.OleDbType.VarChar, 255) { Value = term },

                // filtros LIKE (en orden)
                new System.Data.OleDb.OleDbParameter("@NUMERO", System.Data.OleDb.OleDbType.VarChar, 255) { Value = like },
                new System.Data.OleDb.OleDbParameter("@ANIO", System.Data.OleDb.OleDbType.VarChar, 255) { Value = like },
                new System.Data.OleDb.OleDbParameter("@CODIGO", System.Data.OleDb.OleDbType.VarChar, 255) { Value = like },
                new System.Data.OleDb.OleDbParameter("@ASUNTO", System.Data.OleDb.OleDbType.VarChar, 255) { Value = like },
                new System.Data.OleDb.OleDbParameter("@ESTADO", System.Data.OleDb.OleDbType.VarChar, 255) { Value = like },

                // soloAbiertos
                new System.Data.OleDb.OleDbParameter("@SOLO_ABIERTOS", System.Data.OleDb.OleDbType.Boolean) { Value = soloAbiertos }
            );
        }


        // Clientes para combo (activos)
        public static DataTable GetClientes(int empresaId, string filtro)
        {
            EnsureTablaClientes();

            string term = (filtro ?? "").Trim();
            string like = "%" + term + "%";

            string sql = @"
SELECT
    ID,
    CODIGO,
    CUENTA_430,
    NOMBRE,
    CIF,
    DIRECCION,
    TELEFONO,
    EMAIL,
    ACTIVO,
    FECHA_ALTA
FROM CLIENTES
WHERE EMPRESA_ID = ?
  AND (
        ? = '' 
        OR CStr(CODIGO) LIKE ?
        OR NOMBRE LIKE ?
        OR CIF LIKE ?
      )
ORDER BY NOMBRE";

            return ExecuteQuery(
                "SAMOA.MDB",
                sql,
                new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId },
                new OleDbParameter("@TERM_EMPTY", OleDbType.VarChar, 255) { Value = term },
                new OleDbParameter("@CODIGO", OleDbType.VarChar, 255) { Value = like },
                new OleDbParameter("@NOMBRE", OleDbType.VarChar, 255) { Value = like },
                new OleDbParameter("@CIF", OleDbType.VarChar, 255) { Value = like }
            );
        }

        // ============================
        // RECUPERACIÓN (Opción 2)
        // ============================
        // Guardamos un hash del "código de recuperación" en CONFIG (SAMOA.MDB).
        // - CLAVE: RECOVERY_CODE_HASH
        // - Valor: SHA256 Base64 (igual que HashPassword)
        //
        // Inicialización:
        // - Si no existe RECOVERY_CODE_HASH, se intenta inicializar con la clave BDPARAM "REC" (si existe).
        //   Así tienes un “código maestro” tipo VBSIR antiguo, pero ya guardado como hash.
        //
        // Recomendación: una vez dentro, cambia el código desde un menú de administración (lo haremos luego).

        public static void EnsureRecoveryCodeInicializado()
        {
            EnsureTablaConfig();

            string actual = GetConfig("RECOVERY_CODE_HASH");
            if (!string.IsNullOrWhiteSpace(actual))
                return;

            // Intentamos usar BDPARAM CLAVES -> C_REC = "REC"
            string rec = "";
            try { rec = GetClave("REC"); } catch { rec = ""; }

            if (!string.IsNullOrWhiteSpace(rec))
            {
                SetConfig("RECOVERY_CODE_HASH", HashPassword(rec.Trim()));
            }
            else
            {
                // Lo dejamos vacío si no hay REC
                SetConfig("RECOVERY_CODE_HASH", "");
            }
        }

        public static bool HayRecoveryCode()
        {
            EnsureRecoveryCodeInicializado();
            return !string.IsNullOrWhiteSpace(GetConfig("RECOVERY_CODE_HASH"));
        }

        public static void SetRecoveryCode(string nuevoCodigoPlano)
        {
            EnsureRecoveryCodeInicializado();
            string hash = HashPassword((nuevoCodigoPlano ?? "").Trim());
            SetConfig("RECOVERY_CODE_HASH", hash);
        }

        public static bool VerificarRecoveryCode(string codigoPlano)
        {
            EnsureRecoveryCodeInicializado();

            string guardado = GetConfig("RECOVERY_CODE_HASH");
            if (string.IsNullOrWhiteSpace(guardado))
                return false;

            string hash = HashPassword((codigoPlano ?? "").Trim());
            return string.Equals(guardado.Trim(), hash, StringComparison.Ordinal);
        }

        public static DataTable GetUsuariosBasico()
        {
            EnsureTablaUsuarios();
            return ExecuteQuery("SAMOA.MDB",
                "SELECT ID, USUARIO, NOMBRE, ACTIVO FROM USUARIOS ORDER BY USUARIO");
        }

        public static int ResetPasswordUsuario(int idUsuario, string nuevaClavePlano)
        {
            return UpdatePasswordSeguro(idUsuario, nuevaClavePlano ?? "");
        }
        // ============================
        // DOCUMENTOS (por expediente)
        // ============================
        // Guarda referencias a ficheros que físicamente se encuentran (idealmente) dentro de la carpeta del expediente.
        // No hacemos OCR ni nada: solo catálogo y operaciones básicas.

        public static void EnsureTablaDocumentos()
        {
            using (var cn = OpenConnection("SAMOA.MDB"))
            {
                DataTable schema = cn.GetOleDbSchemaTable(
                    OleDbSchemaGuid.Tables,
                    new object[] { null, null, "DOCUMENTOS", "TABLE" });

                if (schema != null && schema.Rows.Count > 0)
                    return;

                string sql = @"
CREATE TABLE DOCUMENTOS (
    ID COUNTER CONSTRAINT PK_DOCUMENTOS PRIMARY KEY,
    EXPEDIENTE_ID INTEGER NOT NULL,
    NOMBRE TEXT(255) NOT NULL,
    TIPO TEXT(50),
    RUTA_FICHERO TEXT(255) NOT NULL,
    FECHA_ALTA DATETIME,
    NOTAS TEXT(255)
)";
                using (var cmd = new OleDbCommand(sql, cn))
                    cmd.ExecuteNonQuery();

                using (var cmdIdx1 = new OleDbCommand("CREATE INDEX IX_DOCUMENTOS_EXPEDIENTE ON DOCUMENTOS (EXPEDIENTE_ID)", cn))
                    cmdIdx1.ExecuteNonQuery();
            }
        }

        public static DataTable GetDocumentos(int expedienteId)
        {
            EnsureTablaDocumentos();

            const string sql = @"
SELECT ID, NOMBRE, TIPO, RUTA_FICHERO, FECHA_ALTA, NOTAS
FROM DOCUMENTOS
WHERE EXPEDIENTE_ID = ?
ORDER BY FECHA_ALTA DESC, NOMBRE";

            return ExecuteQuery(
                "SAMOA.MDB",
                sql,
                new OleDbParameter("@EXPEDIENTE_ID", OleDbType.Integer) { Value = expedienteId }
            );
        }

        public static int InsertDocumento(int expedienteId, string nombre, string tipo, string rutaFichero, string notas)
        {
            EnsureTablaDocumentos();

            const string sql = @"
INSERT INTO DOCUMENTOS (EXPEDIENTE_ID, NOMBRE, TIPO, RUTA_FICHERO, FECHA_ALTA, NOTAS)
VALUES (?, ?, ?, ?, ?, ?)";

            return ExecuteNonQuery(
                "SAMOA.MDB",
                sql,
                new OleDbParameter("@EXPEDIENTE_ID", OleDbType.Integer) { Value = expedienteId },
                new OleDbParameter("@NOMBRE", OleDbType.VarChar, 255) { Value = (object)(nombre ?? "") },
                new OleDbParameter("@TIPO", OleDbType.VarChar, 50) { Value = (object)(tipo ?? "") },
                new OleDbParameter("@RUTA_FICHERO", OleDbType.VarChar, 255) { Value = (object)(rutaFichero ?? "") },
                new OleDbParameter("@FECHA_ALTA", OleDbType.Date) { Value = DateTime.Now },
                new OleDbParameter("@NOTAS", OleDbType.VarChar, 255) { Value = (object)(notas ?? "") }
            );
        }

        public static int DeleteDocumento(int id)
        {
            EnsureTablaDocumentos();
            return ExecuteNonQuery("SAMOA.MDB", "DELETE FROM DOCUMENTOS WHERE ID = ?",
                new OleDbParameter("@ID", OleDbType.Integer) { Value = id });
        }
        // ============================
        // PLANTILLAS (Documentos técnicos)
        // ============================
        // Plantillas se guardan físicamente en:  <App>\Plantillas\
        // En BD guardamos el catálogo (SAMOA.MDB), para mostrarlas en la app.
        //
        // NOTA: las plantillas son .docx normales. De inicio sembramos 4 básicas si faltan.

        public static string GetPlantillasPath()
        {
            string basePath = Application.StartupPath;
            string p = Path.Combine(basePath, "Plantillas");
            if (!Directory.Exists(p))
                Directory.CreateDirectory(p);
            return p;
        }

        public static void EnsureTablaPlantillas()
        {
            using (var cn = OpenConnection("SAMOA.MDB"))
            {
                DataTable schema = cn.GetOleDbSchemaTable(
                    OleDbSchemaGuid.Tables,
                    new object[] { null, null, "PLANTILLAS", "TABLE" });

                if (schema != null && schema.Rows.Count > 0)
                    return;

                string sql = @"
CREATE TABLE PLANTILLAS (
    ID COUNTER CONSTRAINT PK_PLANTILLAS PRIMARY KEY,
    NOMBRE TEXT(120) NOT NULL,
    TIPO TEXT(50),
    RUTA_FICHERO TEXT(255) NOT NULL,
    ACTIVA YESNO,
    ORDEN INTEGER
)";
                using (var cmd = new OleDbCommand(sql, cn))
                    cmd.ExecuteNonQuery();

                using (var cmdIdx = new OleDbCommand("CREATE INDEX IX_PLANTILLAS_ACTIVA ON PLANTILLAS (ACTIVA)", cn))
                    cmdIdx.ExecuteNonQuery();
            }
        }

        private static bool ExistePlantillaRuta(string ruta)
        {
            DataTable dt = ExecuteQuery("SAMOA.MDB",
                "SELECT COUNT(*) FROM PLANTILLAS WHERE RUTA_FICHERO = ?",
                new OleDbParameter("@RUTA", OleDbType.VarChar, 255) { Value = (object)(ruta ?? "") });

            if (dt.Rows.Count == 0 || dt.Rows[0][0] == DBNull.Value) return false;
            return Convert.ToInt32(dt.Rows[0][0]) > 0;
        }

        public static void EnsurePlantillasSeed()
        {
            EnsureTablaPlantillas();

            string dir = GetPlantillasPath();

            // Lista base (técnico / interno)
            var seeds = new[]
            {
        new { Nombre="Informe técnico", Tipo="DOCX", File="Informe_Tecnico.docx", Orden=10 },
        new { Nombre="Parte / incidencia", Tipo="DOCX", File="Parte_Incidencia.docx", Orden=20 },
        new { Nombre="Acta de reunión", Tipo="DOCX", File="Acta_Reunion.docx", Orden=30 },
        new { Nombre="Nota interna", Tipo="DOCX", File="Nota_Interna.docx", Orden=40 },
    };

            foreach (var s in seeds)
            {
                string ruta = Path.Combine(dir, s.File);

                // Si el fichero no existe, lo dejamos: el usuario lo copiará manualmente.
                // Aun así, lo podemos registrar en BD para que aparezca, y avisar si falta al crear.
                if (!ExistePlantillaRuta(ruta))
                {
                    ExecuteNonQuery("SAMOA.MDB",
                        "INSERT INTO PLANTILLAS (NOMBRE, TIPO, RUTA_FICHERO, ACTIVA, ORDEN) VALUES (?, ?, ?, ?, ?)",
                        new OleDbParameter("@NOMBRE", OleDbType.VarChar, 120) { Value = s.Nombre },
                        new OleDbParameter("@TIPO", OleDbType.VarChar, 50) { Value = s.Tipo },
                        new OleDbParameter("@RUTA", OleDbType.VarChar, 255) { Value = ruta },
                        new OleDbParameter("@ACTIVA", OleDbType.Boolean) { Value = true },
                        new OleDbParameter("@ORDEN", OleDbType.Integer) { Value = s.Orden }
                    );
                }
            }
        }

        public static DataTable GetPlantillasActivas()
        {
            EnsurePlantillasSeed();

            const string sql = @"
SELECT ID, NOMBRE, TIPO, RUTA_FICHERO
FROM PLANTILLAS
WHERE ACTIVA = True
ORDER BY ORDEN, NOMBRE";

            return ExecuteQuery("SAMOA.MDB", sql);
        }

        public static DataRow GetPlantillaById(int id)
        {
            EnsurePlantillasSeed();

            DataTable dt = ExecuteQuery("SAMOA.MDB",
                "SELECT TOP 1 * FROM PLANTILLAS WHERE ID = ?",
                new OleDbParameter("@ID", OleDbType.Integer) { Value = id });

            if (dt.Rows.Count == 0) return null;
            return dt.Rows[0];
        }

        // Crea un documento en la carpeta del expediente a partir de una plantilla.
        // Devuelve la ruta final del fichero creado.
        public static string CrearDocumentoDesdePlantilla(string rutaPlantilla, string rutaExpediente, string nombreDestinoSinExt)
        {
            if (string.IsNullOrWhiteSpace(rutaPlantilla) || !File.Exists(rutaPlantilla))
                throw new FileNotFoundException("No se encuentra la plantilla.", rutaPlantilla);

            if (string.IsNullOrWhiteSpace(rutaExpediente) || !Directory.Exists(rutaExpediente))
                throw new DirectoryNotFoundException("No existe la carpeta del expediente: " + rutaExpediente);

            string ext = Path.GetExtension(rutaPlantilla);
            if (string.IsNullOrWhiteSpace(ext))
                ext = ".docx";

            string destino = Path.Combine(rutaExpediente, nombreDestinoSinExt + ext);
            destino = AsegurarNombreUnicoFile(destino);

            File.Copy(rutaPlantilla, destino, false);
            return destino;
        }

        private static string AsegurarNombreUnicoFile(string path)
        {
            if (!File.Exists(path)) return path;

            string dir = Path.GetDirectoryName(path);
            string name = Path.GetFileNameWithoutExtension(path);
            string ext = Path.GetExtension(path);

            int i = 1;
            while (true)
            {
                string cand = Path.Combine(dir, name + " (" + i + ")" + ext);
                if (!File.Exists(cand)) return cand;
                i++;
            }
        }
        // ============================
        // DOCX: Rellenar variables tipo {{CODIGO_EXPEDIENTE}}
        // ============================
        // Implementación simple (sin Office): el .docx es un ZIP.
        // Reemplazamos en word/document.xml (sirve si las variables no están "partidas" en varios runs).
        // Para nuestras plantillas base funciona perfecto.
        //
        // Variables típicas:
        // {{CODIGO_EXPEDIENTE}}, {{FECHA}}, {{CLIENTE}}, {{EMPRESA}}, {{ASUNTO}}

        public static void RellenarDocxPlaceholders(string docxPath, System.Collections.Generic.Dictionary<string, string> map)
        {
            if (string.IsNullOrWhiteSpace(docxPath) || !File.Exists(docxPath))
                throw new FileNotFoundException("No existe el .docx", docxPath);

            if (map == null || map.Count == 0)
                return;

            // Copia temporal para editar el ZIP con seguridad
            string tmp = docxPath + ".tmp";
            File.Copy(docxPath, tmp, true);

            using (var zip = System.IO.Compression.ZipFile.Open(tmp, System.IO.Compression.ZipArchiveMode.Update))
            {
                var entry = zip.GetEntry("word/document.xml");
                if (entry == null)
                    throw new Exception("DOCX inválido: no existe word/document.xml");

                string xml;
                using (var sr = new StreamReader(entry.Open()))
                    xml = sr.ReadToEnd();

                foreach (var kv in map)
                {
                    string key = kv.Key ?? "";
                    string val = kv.Value ?? "";
                    xml = xml.Replace(key, SecurityElement.Escape(val));
                }

                // Reescribir entry
                entry.Delete();
                var newEntry = zip.CreateEntry("word/document.xml");

                using (var sw = new StreamWriter(newEntry.Open()))
                    sw.Write(xml);
            }

            // Reemplazar original
            File.Copy(tmp, docxPath, true);
            File.Delete(tmp);
        }

        // Devuelve valores típicos para rellenar un documento de un expediente.
        public static System.Collections.Generic.Dictionary<string, string> GetPlaceholdersExpediente(int expedienteId)
        {
            EnsureTablaExpedientes();
            EnsureTablaClientes();
            EnsureTablaEmpresas(); // ya la tienes

            // 1) Expediente
            DataTable dtExp = ExecuteQuery("SAMOA.MDB",
                "SELECT TOP 1 * FROM EXPEDIENTES WHERE ID = ?",
                new OleDbParameter("@ID", OleDbType.Integer) { Value = expedienteId });

            if (dtExp.Rows.Count == 0)
                throw new Exception("No se encontró el expediente.");

            DataRow exp = dtExp.Rows[0];

            int empresaId = Convert.ToInt32(exp["EMPRESA_ID"]);
            int clienteId = Convert.ToInt32(exp["CLIENTE_ID"]);

            string codigo = exp.Table.Columns.Contains("CODIGO") ? exp["CODIGO"].ToString() : "";
            string asunto = exp.Table.Columns.Contains("ASUNTO") ? exp["ASUNTO"].ToString() : "";

            // 2) Cliente
            string cliente = "";
            try
            {
                DataTable dtCli = ExecuteQuery("SAMOA.MDB",
                    "SELECT TOP 1 NOMBRE FROM CLIENTES WHERE ID = ?",
                    new OleDbParameter("@ID", OleDbType.Integer) { Value = clienteId });

                if (dtCli.Rows.Count > 0)
                    cliente = dtCli.Rows[0][0].ToString();
            }
            catch { cliente = ""; }

            // 3) Empresa (codigo + nombre si están)
            string empresa = "";
            try
            {
                DataTable dtEmp = ExecuteQuery("SAMOA.MDB",
                    "SELECT TOP 1 CODIGO, NOMBRE FROM EMPRESAS WHERE ID = ?",
                    new OleDbParameter("@ID", OleDbType.Integer) { Value = empresaId });

                if (dtEmp.Rows.Count > 0)
                {
                    string cod = dtEmp.Rows[0]["CODIGO"] != DBNull.Value ? dtEmp.Rows[0]["CODIGO"].ToString().Trim() : "";
                    string nom = dtEmp.Rows[0]["NOMBRE"] != DBNull.Value ? dtEmp.Rows[0]["NOMBRE"].ToString().Trim() : "";
                    empresa = (string.IsNullOrWhiteSpace(nom) ? cod : (cod + " - " + nom)).Trim();
                }
            }
            catch { empresa = ""; }

            var map = new System.Collections.Generic.Dictionary<string, string>();

            map["{{CODIGO_EXPEDIENTE}}"] = codigo ?? "";
            map["{{FECHA}}"] = DateTime.Now.ToShortDateString();
            map["{{CLIENTE}}"] = cliente ?? "";
            map["{{EMPRESA}}"] = empresa ?? "";
            map["{{ASUNTO}}"] = asunto ?? "";

            return map;
        }
        // ============================
        // PLANTILLAS - CRUD + utilidades
        // ============================
        // Requiere que ya tengas:
        // - EnsureTablaPlantillas()
        // - GetPlantillasPath()
        // - EnsurePlantillasSeed()
        // - GetPlantillasActivas()
        // - GetPlantillaById()
        //
        // Añade esto dentro de la clase DbHelper (antes del } final).

        public static DataTable GetPlantillasTodas()
        {
            EnsurePlantillasSeed();

            const string sql = @"
SELECT ID, NOMBRE, TIPO, RUTA_FICHERO, ACTIVA, ORDEN
FROM PLANTILLAS
ORDER BY ACTIVA DESC, ORDEN, NOMBRE";

            return ExecuteQuery("SAMOA.MDB", sql);
        }

        public static int InsertPlantilla(string nombre, string tipo, string rutaFichero, bool activa, int orden)
        {
            EnsureTablaPlantillas();

            return ExecuteNonQuery("SAMOA.MDB",
                "INSERT INTO PLANTILLAS (NOMBRE, TIPO, RUTA_FICHERO, ACTIVA, ORDEN) VALUES (?, ?, ?, ?, ?)",
                new OleDbParameter("@NOMBRE", OleDbType.VarChar, 120) { Value = (object)(nombre ?? "") },
                new OleDbParameter("@TIPO", OleDbType.VarChar, 50) { Value = (object)(tipo ?? "") },
                new OleDbParameter("@RUTA", OleDbType.VarChar, 255) { Value = (object)(rutaFichero ?? "") },
                new OleDbParameter("@ACTIVA", OleDbType.Boolean) { Value = activa },
                new OleDbParameter("@ORDEN", OleDbType.Integer) { Value = orden }
            );
        }

        public static int UpdatePlantilla(int id, string nombre, string tipo, string rutaFichero, bool activa, int orden)
        {
            EnsureTablaPlantillas();

            return ExecuteNonQuery("SAMOA.MDB",
                "UPDATE PLANTILLAS SET NOMBRE=?, TIPO=?, RUTA_FICHERO=?, ACTIVA=?, ORDEN=? WHERE ID=?",
                new OleDbParameter("@NOMBRE", OleDbType.VarChar, 120) { Value = (object)(nombre ?? "") },
                new OleDbParameter("@TIPO", OleDbType.VarChar, 50) { Value = (object)(tipo ?? "") },
                new OleDbParameter("@RUTA", OleDbType.VarChar, 255) { Value = (object)(rutaFichero ?? "") },
                new OleDbParameter("@ACTIVA", OleDbType.Boolean) { Value = activa },
                new OleDbParameter("@ORDEN", OleDbType.Integer) { Value = orden },
                new OleDbParameter("@ID", OleDbType.Integer) { Value = id }
            );
        }

        public static int SetPlantillaActiva(int id, bool activa)
        {
            EnsureTablaPlantillas();
            return ExecuteNonQuery("SAMOA.MDB",
                "UPDATE PLANTILLAS SET ACTIVA=? WHERE ID=?",
                new OleDbParameter("@ACTIVA", OleDbType.Boolean) { Value = activa },
                new OleDbParameter("@ID", OleDbType.Integer) { Value = id }
            );
        }

        public static int DeletePlantilla(int id)
        {
            EnsureTablaPlantillas();
            return ExecuteNonQuery("SAMOA.MDB",
                "DELETE FROM PLANTILLAS WHERE ID=?",
                new OleDbParameter("@ID", OleDbType.Integer) { Value = id }
            );
        }

        public static int GetNextOrdenPlantilla()
        {
            EnsureTablaPlantillas();
            DataTable dt = ExecuteQuery("SAMOA.MDB", "SELECT MAX(ORDEN) FROM PLANTILLAS");
            if (dt.Rows.Count == 0 || dt.Rows[0][0] == DBNull.Value) return 10;
            return Convert.ToInt32(dt.Rows[0][0]) + 10;
        }

        public static void SwapOrdenPlantillas(int idA, int ordenA, int idB, int ordenB)
        {
            EnsureTablaPlantillas();

            // swap en 2 updates
            ExecuteNonQuery("SAMOA.MDB", "UPDATE PLANTILLAS SET ORDEN=? WHERE ID=?",
                new OleDbParameter("@ORDEN", OleDbType.Integer) { Value = ordenB },
                new OleDbParameter("@ID", OleDbType.Integer) { Value = idA }
            );

            ExecuteNonQuery("SAMOA.MDB", "UPDATE PLANTILLAS SET ORDEN=? WHERE ID=?",
                new OleDbParameter("@ORDEN", OleDbType.Integer) { Value = ordenA },
                new OleDbParameter("@ID", OleDbType.Integer) { Value = idB }
            );
        }
        public static string CopiarPlantillaAlDirectorio(string origen)
        {
            if (string.IsNullOrWhiteSpace(origen) || !File.Exists(origen))
                throw new FileNotFoundException("No existe el fichero seleccionado.", origen);

            string dir = GetPlantillasPath();
            string fileName = Path.GetFileName(origen);
            string dest = Path.Combine(dir, fileName);
            dest = AsegurarNombreUnicoFile(dest); // ya lo tienes en DbHelper_ADD_Plantillas

            File.Copy(origen, dest, false);
            return dest;
        }



        // ============================
        // Importación VBSIR - helpers (compatibles con este DbHelper)
        // ============================
        public static int GetEmpresaActivaIdOrThrow()
        {
            var id = GetEmpresaActivaId();
            if (!id.HasValue || id.Value <= 0)
                throw new InvalidOperationException("No hay empresa activa. Selecciona una empresa antes de importar.");
            return id.Value;
        }

        public static bool ExisteClientePorNombreYCif(int empresaId, string nombre, string cif)
        {
            EnsureTablaClientes();
            string sql = @"SELECT COUNT(*) FROM CLIENTES WHERE EMPRESA_ID = ? AND NOMBRE = ? AND CIF = ?";
            DataTable dt = ExecuteQuery("SAMOA.MDB", sql,
                new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId },
                new OleDbParameter("@NOMBRE", OleDbType.VarChar, 255) { Value = (object)(nombre ?? "") },
                new OleDbParameter("@CIF", OleDbType.VarChar, 50) { Value = (object)(cif ?? "") }
            );
            int c = (dt.Rows.Count > 0 && dt.Rows[0][0] != DBNull.Value) ? Convert.ToInt32(dt.Rows[0][0]) : 0;
            return c > 0;
        }

        /// <summary>
        /// Devuelve un CLIENTE_ID válido para expedientes importados cuando no se puede mapear.
        /// Crea un cliente "IMPORTACION" si no existe.
        /// </summary>
        public static int GetOrCreateClienteImportacion(int empresaId)
        {
            EnsureTablaClientes();

            DataTable dt = ExecuteQuery("SAMOA.MDB",
                "SELECT TOP 1 ID FROM CLIENTES WHERE EMPRESA_ID = ? AND NOMBRE = 'IMPORTACION' ORDER BY ID",
                new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId });

            if (dt.Rows.Count > 0 && dt.Rows[0]["ID"] != DBNull.Value)
                return Convert.ToInt32(dt.Rows[0]["ID"]);

            // Crea cliente genérico
            InsertCliente(empresaId, "IMP", "IMPORTACION", "", "", "", "", true);

            dt = ExecuteQuery("SAMOA.MDB",
                "SELECT TOP 1 ID FROM CLIENTES WHERE EMPRESA_ID = ? AND NOMBRE = 'IMPORTACION' ORDER BY ID DESC",
                new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId });

            if (dt.Rows.Count == 0) throw new Exception("No se pudo crear el cliente de importación.");
            return Convert.ToInt32(dt.Rows[0]["ID"]);
        }
        public static string GetEmpresaCodigoById(int empresaId)
        {
            EnsureTablaEmpresas();

            DataTable dt = ExecuteQuery(
                "SAMOA.MDB",
                "SELECT CODIGO FROM EMPRESAS WHERE ID = ?",
                new OleDbParameter("@ID", OleDbType.Integer) { Value = empresaId }
            );

            if (dt.Rows.Count == 0 || dt.Rows[0]["CODIGO"] == DBNull.Value)
                throw new Exception("No se encontró el código de la empresa con ID " + empresaId);

            return dt.Rows[0]["CODIGO"].ToString();
        }
        // ============================
        // Tabla de mapeo LEGADO -> NUEVO
        // Ejecutar una vez (Ensure)
        // ============================
        // ============================
        // Tabla de mapeo LEGADO -> NUEVO
        // (Access no soporta "CREATE TABLE IF NOT EXISTS")
        // ============================
        private static void EnsureTablaMapExpedientes()
        {
            using (var cn = OpenConnection("SAMOA.MDB"))
            {
                var schema = cn.GetOleDbSchemaTable(
                    OleDbSchemaGuid.Tables,
                    new object[] { null, null, "MAP_EXPEDIENTES", "TABLE" });

                if (schema != null && schema.Rows.Count > 0)
                    return;

                string sql = @"
CREATE TABLE MAP_EXPEDIENTES (
    EMPRESA_ID INTEGER NOT NULL,
    LEGADO_ID INTEGER NOT NULL,
    NUEVO_ID INTEGER NOT NULL
)";
                using (var cmd = new OleDbCommand(sql, cn))
                    cmd.ExecuteNonQuery();

                using (var cmdIdx = new OleDbCommand("CREATE INDEX IX_MAP_EXPEDIENTES_EMP_LEG ON MAP_EXPEDIENTES (EMPRESA_ID, LEGADO_ID)", cn))
                    cmdIdx.ExecuteNonQuery();
            }
        }

        public static void InsertMapExpediente(int empresaId, int legadoId, int nuevoId)
        {
            EnsureTablaMapExpedientes();
            ExecuteNonQuery("SAMOA.MDB",
                "INSERT INTO MAP_EXPEDIENTES (EMPRESA_ID, LEGADO_ID, NUEVO_ID) VALUES (?, ?, ?)",
                new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId },
                new OleDbParameter("@LEGADO_ID", OleDbType.Integer) { Value = legadoId },
                new OleDbParameter("@NUEVO_ID", OleDbType.Integer) { Value = nuevoId }
            );
        }

        public static int GetExpedienteNuevoDesdeLegado(int empresaId, int legadoId)
        {
            EnsureTablaMapExpedientes();
            DataTable dt = ExecuteQuery("SAMOA.MDB",
                "SELECT NUEVO_ID FROM MAP_EXPEDIENTES WHERE EMPRESA_ID = ? AND LEGADO_ID = ?",
                new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId },
                new OleDbParameter("@LEGADO_ID", OleDbType.Integer) { Value = legadoId }
            );

            if (dt.Rows.Count == 0 || dt.Rows[0]["NUEVO_ID"] == DBNull.Value)
                return 0;

            return Convert.ToInt32(dt.Rows[0]["NUEVO_ID"]);
        }

        // =========================================================
        // PENDIENTES / VENCIDOS (Próxima actuación)
        // =========================================================

        public static int GetNumeroVencidosHoy(int empresaId, bool soloAbiertos)
        {
            EnsureTablaExpedientes();

            string sql = @"
SELECT COUNT(*)
FROM EXPEDIENTES
WHERE EMPRESA_ID = ?
  AND FECHA_PROXIMA IS NOT NULL
  AND FECHA_PROXIMA <= Date()
";
            if (soloAbiertos)
                sql += "  AND (ESTADO IS NULL OR UCASE(ESTADO) = 'ABIERTO')\n";

            DataTable dt = ExecuteQuery(
                "SAMOA.MDB",
                sql,
                new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId }
            );

            if (dt.Rows.Count == 0 || dt.Rows[0][0] == DBNull.Value) return 0;
            return Convert.ToInt32(dt.Rows[0][0]);
        }

        public static int MarcarPendienteHecho(int expedienteId)
        {
            EnsureTablaExpedientes();

            const string sql = @"
UPDATE EXPEDIENTES
SET FECHA_PROXIMA = NULL,
    PROXIMA_ACTUACION = ''
WHERE ID = ?";

            return ExecuteNonQuery(
                "SAMOA.MDB",
                sql,
                new OleDbParameter("@ID", OleDbType.Integer) { Value = expedienteId }
            );
        }

        public static DataTable GetExpedientesPendientes(
            int empresaId,
            string buscar,
            bool soloVencidos,
            bool soloAbiertos,
            DateTime? desde,
            DateTime? hasta)
        {
            EnsureTablaExpedientes();
            EnsureTablaClientes();

            string term = (buscar ?? "").Trim();
            string like = "%" + term + "%";

            string sql = @"
SELECT
    E.ID,
    E.CODIGO,
    C.NOMBRE AS CLIENTE,
    E.ASUNTO,
    E.ESTADO,
    E.FECHA_PROXIMA,
    E.PROXIMA_ACTUACION,
    E.RUTA_CARPETA
FROM (EXPEDIENTES E
INNER JOIN CLIENTES C ON E.CLIENTE_ID = C.ID)
WHERE E.EMPRESA_ID = ?
  AND E.FECHA_PROXIMA IS NOT NULL
  AND (
        ? = ''
        OR E.CODIGO LIKE ?
        OR C.NOMBRE LIKE ?
        OR E.ASUNTO LIKE ?
      )
";
            if (soloAbiertos)
                sql += "  AND (E.ESTADO IS NULL OR UCASE(E.ESTADO) = 'ABIERTO')\n";

            if (soloVencidos)
            {
                sql += "  AND E.FECHA_PROXIMA <= Date()\n";
            }
            else
            {
                if (desde.HasValue) sql += "  AND E.FECHA_PROXIMA >= ?\n";
                if (hasta.HasValue) sql += "  AND E.FECHA_PROXIMA <= ?\n";
            }

            // Orden: abiertos primero (por si se desmarca solo Abiertos), luego fecha y código
            sql += "ORDER BY IIF(UCASE(IIF(E.ESTADO IS NULL,'',E.ESTADO))='ABIERTO', 0, 1), E.FECHA_PROXIMA, E.CODIGO";

            var pars = new System.Collections.Generic.List<OleDbParameter>();
            pars.Add(new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId });
            pars.Add(new OleDbParameter("@TERM_EMPTY", OleDbType.VarChar, 255) { Value = term });
            pars.Add(new OleDbParameter("@CODIGO", OleDbType.VarChar, 255) { Value = like });
            pars.Add(new OleDbParameter("@CLIENTE", OleDbType.VarChar, 255) { Value = like });
            pars.Add(new OleDbParameter("@ASUNTO", OleDbType.VarChar, 255) { Value = like });

            if (!soloVencidos)
            {
                if (desde.HasValue) pars.Add(new OleDbParameter("@DESDE", OleDbType.Date) { Value = desde.Value.Date });
                if (hasta.HasValue) pars.Add(new OleDbParameter("@HASTA", OleDbType.Date) { Value = hasta.Value.Date });
            }

            return ExecuteQuery("SAMOA.MDB", sql, pars.ToArray());
        }

        // =========================================================
        // HISTÓRICO / BITÁCORA DE EXPEDIENTE
        // =========================================================
        public static void EnsureTablaExpedienteEventos()
        {
            using (var cn = OpenConnection("SAMOA.MDB"))
            {
                DataTable schema = cn.GetOleDbSchemaTable(
                    OleDbSchemaGuid.Tables,
                    new object[] { null, null, "EXPEDIENTE_EVENTOS", "TABLE" });

                if (schema != null && schema.Rows.Count > 0)
                    return;

                string sql = @"
CREATE TABLE EXPEDIENTE_EVENTOS (
    ID COUNTER CONSTRAINT PK_EXPEDIENTE_EVENTOS PRIMARY KEY,
    EXPEDIENTE_ID INTEGER NOT NULL,
    FECHA DATETIME,
    USUARIO TEXT(50),
    TIPO TEXT(50),
    DESCRIPCION TEXT(255)
)";
                using (var cmd = new OleDbCommand(sql, cn))
                    cmd.ExecuteNonQuery();

                using (var cmdIdx = new OleDbCommand("CREATE INDEX IX_EXP_EVT_EXPEDIENTE ON EXPEDIENTE_EVENTOS (EXPEDIENTE_ID)", cn))
                    cmdIdx.ExecuteNonQuery();
                using (var cmdIdx2 = new OleDbCommand("CREATE INDEX IX_EXP_EVT_FECHA ON EXPEDIENTE_EVENTOS (FECHA)", cn))
                    cmdIdx2.ExecuteNonQuery();
            }
        }

        public static int InsertEventoExpediente(int expedienteId, string tipo, string descripcion, string usuario = null, DateTime? fecha = null)
        {
            EnsureTablaExpedienteEventos();

            if (usuario == null) usuario = "";
            if (tipo == null) tipo = "";
            if (descripcion == null) descripcion = "";

            const string sql = @"
INSERT INTO EXPEDIENTE_EVENTOS (EXPEDIENTE_ID, FECHA, USUARIO, TIPO, DESCRIPCION)
VALUES (?, ?, ?, ?, ?)";

            return ExecuteNonQuery(
                "SAMOA.MDB",
                sql,
                new OleDbParameter("@EXPEDIENTE_ID", OleDbType.Integer) { Value = expedienteId },
                new OleDbParameter("@FECHA", OleDbType.Date) { Value = (object)(fecha.HasValue ? (object)fecha.Value : DateTime.Now) },
                new OleDbParameter("@USUARIO", OleDbType.VarChar, 50) { Value = (object)usuario },
                new OleDbParameter("@TIPO", OleDbType.VarChar, 50) { Value = (object)tipo },
                new OleDbParameter("@DESCRIPCION", OleDbType.VarChar, 255) { Value = (object)descripcion }
            );
        }

        public static DataTable GetEventosExpediente(int expedienteId)
        {
            EnsureTablaExpedienteEventos();

            const string sql = @"
SELECT ID, FECHA, USUARIO, TIPO, DESCRIPCION
FROM EXPEDIENTE_EVENTOS
WHERE EXPEDIENTE_ID = ?
ORDER BY FECHA DESC, ID DESC";

            return ExecuteQuery(
                "SAMOA.MDB",
                sql,
                new OleDbParameter("@EXPEDIENTE_ID", OleDbType.Integer) { Value = expedienteId }
            );
        }



        public static int UpdateExpedienteProxima(int id, DateTime? fechaProxima, string proximaActuacion)
        {
            EnsureTablaExpedientes();

            const string sql = @"
UPDATE EXPEDIENTES
SET FECHA_PROXIMA = ?,
    PROXIMA_ACTUACION = ?
WHERE ID = ?";

            return ExecuteNonQuery(
                "SAMOA.MDB",
                sql,
                new OleDbParameter("@FECHA_PROXIMA", OleDbType.Date) { Value = (object)(fechaProxima.HasValue ? (object)fechaProxima.Value : DBNull.Value) },
                new OleDbParameter("@PROXIMA_ACTUACION", OleDbType.VarChar, 255) { Value = (object)(proximaActuacion ?? "") },
                new OleDbParameter("@ID", OleDbType.Integer) { Value = id }
            );
        }

        // ============================================================
        // HISTÓRICO / EVENTOS DE EXPEDIENTE (compatibilidad + wrappers)
        // ============================================================

        /// <summary>
        /// Wrapper para mantener nomenclatura "HISTORICO_EXPEDIENTE" en otras capas sin duplicar tablas.
        /// Internamente usa la tabla EXPEDIENTE_EVENTOS (ya existente en el proyecto).
        /// </summary>
        public static void EnsureTableHistoricoExpediente()
        {
            // Reutilizamos la tabla existente de eventos por expediente
            EnsureTablaExpedienteEventos();
        }

        /// <summary>
        /// Inserta un evento en el histórico del expediente. Wrapper sobre InsertEventoExpediente.
        /// </summary>
        public static void InsertHistoricoExpediente(
    int expedienteId,
    string tipo,
    string descripcion,
    string usuario = null,
    DateTime? fecha = null)
        {
            // Orden correcto según InsertEventoExpediente(...)
            InsertEventoExpediente(expedienteId, tipo, descripcion, usuario, fecha);
        }
        public static DataTable GetHistoricoExpediente(int expedienteId)
        {
            return GetEventosExpediente(expedienteId);
        }


        // =========================================================
        // BUSCADOR GLOBAL (tipo VBSIR)
        // =========================================================
        /// <summary>
        /// Búsqueda rápida global por empresa. Devuelve una tabla unificada de EXPEDIENTES + CLIENTES.
        /// Columnas: TIPO, ID, CODIGO, NOMBRE, EXTRA, ESTADO
        /// </summary>
        public static DataTable BusquedaGlobal(int empresaId, string termino, bool incluirCerradosExpedientes)
        {
            EnsureTablaClientes();
            EnsureTablaExpedientes();

            // Si está vacío: mostramos últimos expedientes (TOP 50) para que el buscador sea útil desde 0.
            bool vacio = string.IsNullOrWhiteSpace(termino);
            string like = "%" + (termino ?? "").Trim() + "%";

            string sqlExp = @"
SELECT {0} 'EXPEDIENTE' AS TIPO,
       E.ID AS ID,
       E.CODIGO AS CODIGO,
       C.NOMBRE AS NOMBRE,
       E.ASUNTO AS EXTRA,
       E.ESTADO AS ESTADO
  FROM EXPEDIENTES E
 INNER JOIN CLIENTES C ON C.ID = E.CLIENTE_ID
 WHERE E.EMPRESA_ID = ?
   {1}
   {2}
";

            string whereTermExp = vacio ? "" : "AND (E.CODIGO LIKE ? OR E.ASUNTO LIKE ? OR E.PROXIMA_ACTUACION LIKE ? OR C.NOMBRE LIKE ?)";
            string whereEstado = incluirCerradosExpedientes ? "" : "AND (E.ESTADO IS NULL OR E.ESTADO <> 'CERRADO')";

            sqlExp = string.Format(sqlExp, vacio ? "TOP 50" : "", whereEstado, whereTermExp);

            string sqlCli = @"
SELECT {0} 'CLIENTE' AS TIPO,
       C.ID AS ID,
       C.CODIGO AS CODIGO,
       C.NOMBRE AS NOMBRE,
       C.CIF AS EXTRA,
       IIF(C.ACTIVO, 'ACTIVO', 'INACTIVO') AS ESTADO
  FROM CLIENTES C
 WHERE C.EMPRESA_ID = ?
   {1}
";
            string whereTermCli = vacio ? "" : "AND (C.NOMBRE LIKE ? OR C.CODIGO LIKE ? OR C.CIF LIKE ? OR C.EMAIL LIKE ?)";
            sqlCli = string.Format(sqlCli, vacio ? "TOP 50" : "", whereTermCli);

            string sqlUnion = $@"
SELECT * FROM (
    {sqlExp}
    UNION ALL
    {sqlCli}
) AS Q
ORDER BY Q.TIPO, Q.CODIGO, Q.NOMBRE
";

            // Parámetros: primero los del bloque EXPEDIENTES, luego los de CLIENTES
            var parametros = new System.Collections.Generic.List<OleDbParameter>();

            parametros.Add(new OleDbParameter("@pEmpresaExp", OleDbType.Integer) { Value = empresaId });

            if (!vacio)
            {
                parametros.Add(new OleDbParameter("@pLike1", OleDbType.VarWChar) { Value = like });
                parametros.Add(new OleDbParameter("@pLike2", OleDbType.VarWChar) { Value = like });
                parametros.Add(new OleDbParameter("@pLike3", OleDbType.VarWChar) { Value = like });
                parametros.Add(new OleDbParameter("@pLike4", OleDbType.VarWChar) { Value = like });
            }

            parametros.Add(new OleDbParameter("@pEmpresaCli", OleDbType.Integer) { Value = empresaId });

            if (!vacio)
            {
                parametros.Add(new OleDbParameter("@pLike5", OleDbType.VarWChar) { Value = like });
                parametros.Add(new OleDbParameter("@pLike6", OleDbType.VarWChar) { Value = like });
                parametros.Add(new OleDbParameter("@pLike7", OleDbType.VarWChar) { Value = like });
                parametros.Add(new OleDbParameter("@pLike8", OleDbType.VarWChar) { Value = like });
            }

            return ExecuteQuery("SAMOA.MDB", sqlUnion, parametros.ToArray());
        }

        /// <summary>
        /// Devuelve el DataRow del cliente por ID (para abrir AltaClienteForm en modo edición).
        /// </summary>
        public static DataRow GetClienteByIdRow(int clienteId)
        {
            EnsureTablaClientes();
            string sql = "SELECT * FROM CLIENTES WHERE ID = ?";
            DataTable dt = ExecuteQuery("SAMOA.MDB", sql, new OleDbParameter("@p1", OleDbType.Integer) { Value = clienteId });
            if (dt.Rows.Count == 0) return null;
            return dt.Rows[0];
        }

        internal static DataTable BusquedaGlobal(int empresaId, string text)
        {
            // Reutiliza la implementación "completa" ya existente
            return BusquedaGlobal(empresaId, text, incluirCerradosExpedientes: true);
        }

        public static DataTable GetDiarioEventos(DateTime desde, DateTime hasta, int? empresaId, string texto)
        {
            EnsureTablaExpedienteEventos();

            if (texto == null) texto = "";
            texto = texto.Trim();

            var sql = @"
SELECT
    EV.ID,
    EV.FECHA,
    EV.USUARIO,
    EV.TIPO,
    EV.DESCRIPCION,
    E.ID AS EXPEDIENTE_ID,
    E.ANIO,
    E.NUMERO,
    E.EMPRESA_ID,
    C.NOMBRE AS CLIENTE
FROM (EXPEDIENTE_EVENTOS EV
      INNER JOIN EXPEDIENTES E ON EV.EXPEDIENTE_ID = E.ID)
      LEFT JOIN CLIENTES C ON E.CLIENTE_ID = C.ID
WHERE EV.FECHA >= ? AND EV.FECHA < ?
";

            var parametros = new List<OleDbParameter>
    {
        new OleDbParameter("@DESDE", OleDbType.Date) { Value = desde.Date },
        // hasta inclusivo -> usamos < (hasta + 1 día)
        new OleDbParameter("@HASTA", OleDbType.Date) { Value = hasta.Date.AddDays(1) },
    };

            if (empresaId.HasValue)
            {
                sql += " AND E.EMPRESA_ID = ? ";
                parametros.Add(new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId.Value });
            }

            if (!string.IsNullOrWhiteSpace(texto))
            {
                sql += " AND (";
                sql += " UCASE(EV.USUARIO) LIKE ? OR UCASE(EV.TIPO) LIKE ? OR UCASE(EV.DESCRIPCION) LIKE ? OR UCASE(C.NOMBRE) LIKE ? ";
                sql += " ) ";
                string like = "%" + texto.ToUpperInvariant().Replace("%", "") + "%";
                parametros.Add(new OleDbParameter("@P1", OleDbType.VarWChar) { Value = like });
                parametros.Add(new OleDbParameter("@P2", OleDbType.VarWChar) { Value = like });
                parametros.Add(new OleDbParameter("@P3", OleDbType.LongVarWChar) { Value = like });
                parametros.Add(new OleDbParameter("@P4", OleDbType.VarWChar) { Value = like });
            }

            sql += " ORDER BY EV.FECHA DESC, EV.ID DESC";

            return ExecuteQuery("SAMOA.MDB", sql, parametros.ToArray());
        }

        // =========================================================
        // CONTABILIDAD (base) - por empresa
        // =========================================================

        public static void EnsureTablasContabilidad()
        {
            EnsureTablaCtPlanCuentas();
            EnsureTablaCtConfig();
            EnsureTablaCtAsientos();
            EnsureTablaCtApuntes();

            // 🔥 Estas dos NO se estaban creando nunca y petaban Ejercicio/Cierres
            EnsureTablaCtEjercicios();
            EnsureTablaCtBloqueos();

            // Huella de asientos automáticos (cierre/apertura)
            EnsureAutoAsientosTable("SAMOA.MDB");

            EnsureTablaSeriesDocumento();
        }


        public static void EnsureTablaCtPlanCuentas()
        {
            using (var cn = OpenConnection("SAMOA.MDB"))
            {
                var schema = cn.GetOleDbSchemaTable(
                    OleDbSchemaGuid.Tables,
                    new object[] { null, null, "CT_PLAN_CUENTAS", "TABLE" });

                if (schema != null && schema.Rows.Count > 0) return;

                string sql = @"
CREATE TABLE CT_PLAN_CUENTAS (
    ID COUNTER CONSTRAINT PK_CT_PLAN_CUENTAS PRIMARY KEY,
    EMPRESA_ID LONG NOT NULL,
    CODIGO TEXT(20) NOT NULL,
    NOMBRE TEXT(255) NOT NULL,
    TIPO TEXT(30),
    ACTIVA YESNO
)";
                using (var cmd = new OleDbCommand(sql, cn)) cmd.ExecuteNonQuery();
                using (var cmdIdx = new OleDbCommand("CREATE INDEX IX_CT_PLAN_EMPRESA ON CT_PLAN_CUENTAS (EMPRESA_ID)", cn)) cmdIdx.ExecuteNonQuery();
                using (var cmdIdx2 = new OleDbCommand("CREATE UNIQUE INDEX UX_CT_PLAN_EMPRESA_CODIGO ON CT_PLAN_CUENTAS (EMPRESA_ID, CODIGO)", cn)) cmdIdx2.ExecuteNonQuery();
            }
        }

        public static void EnsureTablaCtConfig()
        {
            using (var cn = OpenConnection("SAMOA.MDB"))
            {
                var schema = cn.GetOleDbSchemaTable(
                    OleDbSchemaGuid.Tables,
                    new object[] { null, null, "CT_CONFIG", "TABLE" });

                if (schema != null && schema.Rows.Count > 0) return;

                string sql = @"
CREATE TABLE CT_CONFIG (
    ID COUNTER CONSTRAINT PK_CT_CONFIG PRIMARY KEY,
    EMPRESA_ID LONG NOT NULL,
    CTA_CLIENTES TEXT(20),
    CTA_VENTAS TEXT(20),
    CTA_IVA_REP TEXT(20),
    CTA_IVA_SOP TEXT(20),
    CTA_CAJA TEXT(20),
    CTA_BANCO TEXT(20),
    UPDATED_AT DATETIME
)";
                using (var cmd = new OleDbCommand(sql, cn)) cmd.ExecuteNonQuery();
                using (var cmdIdx = new OleDbCommand("CREATE UNIQUE INDEX UX_CT_CONFIG_EMPRESA ON CT_CONFIG (EMPRESA_ID)", cn)) cmdIdx.ExecuteNonQuery();
            }
        }

        public static void EnsureTablaCtAsientos()
        {
            using (var cn = OpenConnection("SAMOA.MDB"))
            {
                var schema = cn.GetOleDbSchemaTable(
                    OleDbSchemaGuid.Tables,
                    new object[] { null, null, "CT_ASIENTOS", "TABLE" });

                if (schema != null && schema.Rows.Count > 0) return;

                string sql = @"
CREATE TABLE CT_ASIENTOS (
    ID COUNTER CONSTRAINT PK_CT_ASIENTOS PRIMARY KEY,
    EMPRESA_ID LONG NOT NULL,
    FECHA DATETIME NOT NULL,
    NUMERO LONG NOT NULL,
    CONCEPTO TEXT(255),
    ORIGEN_TIPO TEXT(30),
    ORIGEN_ID LONG,
    USUARIO TEXT(60),
    CREADO_EN DATETIME,
    CONFIRMADO YESNO,
    CONFIRMADO_EN DATETIME
)";
                using (var cmd = new OleDbCommand(sql, cn)) cmd.ExecuteNonQuery();
                using (var cmdIdx = new OleDbCommand("CREATE INDEX IX_CT_ASIENTOS_EMPRESA_FECHA ON CT_ASIENTOS (EMPRESA_ID, FECHA)", cn)) cmdIdx.ExecuteNonQuery();
                using (var cmdIdx2 = new OleDbCommand("CREATE UNIQUE INDEX UX_CT_ASIENTOS_EMPRESA_NUM ON CT_ASIENTOS (EMPRESA_ID, NUMERO)", cn)) cmdIdx2.ExecuteNonQuery();
            }
        }

        public static void EnsureTablaCtApuntes()
        {
            using (var cn = OpenConnection("SAMOA.MDB"))
            {
                var schema = cn.GetOleDbSchemaTable(
                    OleDbSchemaGuid.Tables,
                    new object[] { null, null, "CT_APUNTES", "TABLE" });

                if (schema != null && schema.Rows.Count > 0) return;

                string sql = @"
CREATE TABLE CT_APUNTES (
    ID COUNTER CONSTRAINT PK_CT_APUNTES PRIMARY KEY,
    ASIENTO_ID LONG NOT NULL,
    EMPRESA_ID LONG NOT NULL,
    CUENTA_CODIGO TEXT(20) NOT NULL,
    CUENTA_NOMBRE TEXT(255),
    DEBE CURRENCY,
    HABER CURRENCY,
    CLIENTE_ID LONG,
    FACTURA_ID LONG,
    BASE_IMP CURRENCY,
    TIPO_IVA DOUBLE,
    CUOTA_IVA CURRENCY
)";
                using (var cmd = new OleDbCommand(sql, cn)) cmd.ExecuteNonQuery();
                using (var cmdIdx = new OleDbCommand("CREATE INDEX IX_CT_APUNTES_ASIENTO ON CT_APUNTES (ASIENTO_ID)", cn)) cmdIdx.ExecuteNonQuery();
                using (var cmdIdx2 = new OleDbCommand("CREATE INDEX IX_CT_APUNTES_EMPRESA ON CT_APUNTES (EMPRESA_ID)", cn)) cmdIdx2.ExecuteNonQuery();
                using (var cmdIdx3 = new OleDbCommand("CREATE INDEX IX_CT_APUNTES_CUENTA ON CT_APUNTES (EMPRESA_ID, CUENTA_CODIGO)", cn)) cmdIdx3.ExecuteNonQuery();
            }
        }

        public static void EnsureTablaSeriesDocumento()
        {
            using (var cn = OpenConnection("SAMOA.MDB"))
            {
                var schema = cn.GetOleDbSchemaTable(
                    OleDbSchemaGuid.Tables,
                    new object[] { null, null, "SERIES_DOCUMENTO", "TABLE" });

                if (schema != null && schema.Rows.Count > 0)
                {
                    // Migración suave si existía una versión antigua:
                    EnsureColumnExists(cn, "SERIES_DOCUMENTO", "PREFIJO", "TEXT(20)");
                    EnsureColumnExists(cn, "SERIES_DOCUMENTO", "ANIO", "LONG");
                    EnsureColumnExists(cn, "SERIES_DOCUMENTO", "ACTIVA", "YESNO");
                    return;
                }

                string sql = @"
CREATE TABLE SERIES_DOCUMENTO (
    ID COUNTER CONSTRAINT PK_SERIES_DOCUMENTO PRIMARY KEY,
    EMPRESA_ID LONG NOT NULL,
    TIPO TEXT(30) NOT NULL,
    PREFIJO TEXT(20),
    ANIO LONG,
    CONTADOR LONG NOT NULL,
    ACTIVA YESNO
)";
                using (var cmd = new OleDbCommand(sql, cn)) cmd.ExecuteNonQuery();
                using (var cmdIdx = new OleDbCommand("CREATE INDEX IX_SERIES_EMPRESA_TIPO ON SERIES_DOCUMENTO (EMPRESA_ID, TIPO)", cn)) cmdIdx.ExecuteNonQuery();
            }
        }

        private static void EnsureColumnExists(OleDbConnection cn, string tableName, string colName, string colTypeAccess)
        {
            var cols = cn.GetOleDbSchemaTable(OleDbSchemaGuid.Columns, new object[] { null, null, tableName, null });
            bool exists = false;

            if (cols != null)
            {
                foreach (DataRow r in cols.Rows)
                {
                    string c = r["COLUMN_NAME"].ToString();
                    if (string.Equals(c, colName, StringComparison.OrdinalIgnoreCase))
                    {
                        exists = true;
                        break;
                    }
                }
            }

            if (exists) return;

            using (var cmd = new OleDbCommand($"ALTER TABLE {tableName} ADD COLUMN {colName} {colTypeAccess}", cn))
                cmd.ExecuteNonQuery();
        }

        public static long GetNextNumeroSerie(int empresaId, string tipo, string prefijo = "A")
        {
            if (string.IsNullOrWhiteSpace(tipo))
                throw new ArgumentException("tipo vacío");

            EnsureTablaSeriesDocumento();

            using (var cn = OpenConnection("SAMOA.MDB"))
            using (var tx = cn.BeginTransaction())
            {
                long? serieId = null;
                long contador = 0;

                using (var cmdSel = new OleDbCommand(
                    "SELECT TOP 1 ID, CONTADOR FROM SERIES_DOCUMENTO WHERE EMPRESA_ID=? AND TIPO=? AND ACTIVA=TRUE ORDER BY ID DESC",
                    cn, tx))
                {
                    cmdSel.Parameters.Add(new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId });
                    cmdSel.Parameters.Add(new OleDbParameter("@TIPO", OleDbType.VarWChar) { Value = tipo });

                    using (var rd = cmdSel.ExecuteReader())
                    {
                        if (rd != null && rd.Read())
                        {
                            serieId = Convert.ToInt64(rd["ID"]);
                            contador = Convert.ToInt64(rd["CONTADOR"]);
                        }
                    }
                }

                if (!serieId.HasValue)
                {
                    using (var cmdIns = new OleDbCommand(
                        "INSERT INTO SERIES_DOCUMENTO (EMPRESA_ID, TIPO, PREFIJO, ANIO, CONTADOR, ACTIVA) VALUES (?, ?, ?, ?, ?, TRUE)",
                        cn, tx))
                    {
                        cmdIns.Parameters.Add(new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId });
                        cmdIns.Parameters.Add(new OleDbParameter("@TIPO", OleDbType.VarWChar) { Value = tipo });
                        cmdIns.Parameters.Add(new OleDbParameter("@PREFIJO", OleDbType.VarWChar) { Value = (prefijo ?? "").Trim() });
                        cmdIns.Parameters.Add(new OleDbParameter("@ANIO", OleDbType.Integer) { Value = DateTime.Today.Year });
                        cmdIns.Parameters.Add(new OleDbParameter("@CONTADOR", OleDbType.Integer) { Value = 0 });
                        cmdIns.ExecuteNonQuery();
                    }

                    using (var cmdId = new OleDbCommand("SELECT @@IDENTITY", cn, tx))
                        serieId = Convert.ToInt64(cmdId.ExecuteScalar());

                    contador = 0;
                }

                long next = contador + 1;

                using (var cmdUpd = new OleDbCommand("UPDATE SERIES_DOCUMENTO SET CONTADOR=?, ANIO=? WHERE ID=?", cn, tx))
                {
                    cmdUpd.Parameters.Add(new OleDbParameter("@CONTADOR", OleDbType.Integer) { Value = next });
                    cmdUpd.Parameters.Add(new OleDbParameter("@ANIO", OleDbType.Integer) { Value = DateTime.Today.Year });
                    cmdUpd.Parameters.Add(new OleDbParameter("@ID", OleDbType.Integer) { Value = (int)serieId.Value });
                    cmdUpd.ExecuteNonQuery();
                }

                tx.Commit();
                return next;
            }
        }

        public static DataTable GetCtDiario(int empresaId, DateTime desde, DateTime hasta, string texto)
        {
            EnsureTablaCtAsientos();

            string term = (texto ?? "").Trim();
            string like = "%" + term.Replace("%", "") + "%";

            string sql = @"
SELECT
    A.ID,
    A.FECHA,
    A.NUMERO,
    A.CONCEPTO,
    A.ORIGEN_TIPO,
    A.ORIGEN_ID,
    A.USUARIO,
    A.CREADO_EN
FROM CT_ASIENTOS A
WHERE A.EMPRESA_ID=?
  AND A.FECHA >= ? AND A.FECHA < ?
  AND ( ? = '' OR A.CONCEPTO LIKE ? OR A.ORIGEN_TIPO LIKE ? OR CSTR(A.NUMERO) LIKE ? )
ORDER BY A.FECHA DESC, A.NUMERO DESC";

            return ExecuteQuery("SAMOA.MDB", sql,
                new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId },
                new OleDbParameter("@DESDE", OleDbType.Date) { Value = desde.Date },
                new OleDbParameter("@HASTA", OleDbType.Date) { Value = hasta.Date.AddDays(1) },
                new OleDbParameter("@TERM", OleDbType.VarWChar) { Value = term },
                new OleDbParameter("@L1", OleDbType.VarWChar) { Value = like },
                new OleDbParameter("@L2", OleDbType.VarWChar) { Value = like },
                new OleDbParameter("@L3", OleDbType.VarWChar) { Value = like }
            );
        }

        public static DataTable GetCtApuntesByAsiento(int empresaId, long asientoId)
        {
            EnsureTablaCtApuntes();

            string sql = @"
SELECT
    ID,
    ASIENTO_ID,
    CUENTA_CODIGO,
    CUENTA_NOMBRE,
    DEBE,
    HABER,
    CLIENTE_ID,
    FACTURA_ID,
    BASE_IMP,
    TIPO_IVA,
    CUOTA_IVA
FROM CT_APUNTES
WHERE EMPRESA_ID=? AND ASIENTO_ID=?
ORDER BY ID";

            return ExecuteQuery("SAMOA.MDB", sql,
                new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId },
                new OleDbParameter("@ASIENTO_ID", OleDbType.Integer) { Value = (int)asientoId }
            );
        }

        public static DataRow GetCtConfig(int empresaId)
        {
            EnsureTablaCtConfig();
            DataTable dt = ExecuteQuery("SAMOA.MDB", "SELECT * FROM CT_CONFIG WHERE EMPRESA_ID=?",
                new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId });
            return dt.Rows.Count > 0 ? dt.Rows[0] : null;
        }

        public static void SaveCtConfig(int empresaId, string ctaClientes, string ctaVentas, string ctaIvaRep, string ctaIvaSop)
        {
            EnsureTablaCtConfig();

            DataRow row = GetCtConfig(empresaId);
            if (row == null)
            {
                ExecuteNonQuery("SAMOA.MDB",
                    "INSERT INTO CT_CONFIG (EMPRESA_ID, CTA_CLIENTES, CTA_VENTAS, CTA_IVA_REP, CTA_IVA_SOP, UPDATED_AT) VALUES (?, ?, ?, ?, ?, ?)",
                    new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId },
                    new OleDbParameter("@C1", OleDbType.VarWChar) { Value = (ctaClientes ?? "").Trim() },
                    new OleDbParameter("@C2", OleDbType.VarWChar) { Value = (ctaVentas ?? "").Trim() },
                    new OleDbParameter("@C3", OleDbType.VarWChar) { Value = (ctaIvaRep ?? "").Trim() },
                    new OleDbParameter("@C4", OleDbType.VarWChar) { Value = (ctaIvaSop ?? "").Trim() },
                    new OleDbParameter("@UPD", OleDbType.Date) { Value = DateTime.Now }
                );
            }
            else
            {
                ExecuteNonQuery("SAMOA.MDB",
                    "UPDATE CT_CONFIG SET CTA_CLIENTES=?, CTA_VENTAS=?, CTA_IVA_REP=?, CTA_IVA_SOP=?, UPDATED_AT=? WHERE EMPRESA_ID=?",
                    new OleDbParameter("@C1", OleDbType.VarWChar) { Value = (ctaClientes ?? "").Trim() },
                    new OleDbParameter("@C2", OleDbType.VarWChar) { Value = (ctaVentas ?? "").Trim() },
                    new OleDbParameter("@C3", OleDbType.VarWChar) { Value = (ctaIvaRep ?? "").Trim() },
                    new OleDbParameter("@C4", OleDbType.VarWChar) { Value = (ctaIvaSop ?? "").Trim() },
                    new OleDbParameter("@UPD", OleDbType.Date) { Value = DateTime.Now },
                    new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId }
                );
            }
        }
        /// Crea las tablas de facturación si no existen.
        /// ADD-ONLY: no modifica tablas legacy.
        /// </summary>
        public static void EnsureTablasFacturacion()
        {
            // Circuito definitivo: FACTURACIÓN operativa = FAC_* (BD principal)
            // Fiscal (FC_*) se usa SOLO para config/colas/logs (no facturas).
            try
            {
                var path = LEGYAS.Data.AppDb.ResolveMainDbPath();
                if (!string.IsNullOrWhiteSpace(path))
                {
                    using (var db = new LEGYAS.Data.AccessDb(path))
                    {
                        LEGYAS.Facturacion.FacturacionBootstrap.Ensure(db);
                        LEGYAS.Contabilidad.TrazabilidadContableBootstrap.Ensure(db);
                    }
                }
            }
            catch { }

            // Best-effort: colas/log/config fiscal (no bloquea arranque)
            try { LEGYAS.Facturacion.FiscalSchemaService.EnsureFiscalSchemas(); } catch { }

            // Best-effort: extras antifraude / conectores (si se usan)
            try { EnsureTablasSIF(); } catch { }
            try { EnsureTablasSII(); } catch { }
            try { EnsureTablasTicketBAI(); } catch { }
        }


        // ============================================================
        // FACTURACIÓN: ESQUEMA COMPLETO "DE GOLPE"
        // ============================================================
        // Esto evita ir columna a columna. Si faltan, se crean con ALTER TABLE.
        // También crea tablas si no existen.
        private static void Facturacion_EnsureSchemaAllAtOnce()
        {
            const string mdb = "SAMOA.MDB";

            using (var cn = OpenConnection(mdb))
            {
                // Asegurar tablas base
                if (!Facturacion_TableExists(cn, "FC_FACTURAS"))
                    Facturacion_CreateTable_FC_FACTURAS(cn);

                if (!Facturacion_TableExists(cn, "FC_FACTURAS_LINEAS"))
                    Facturacion_CreateTable_FC_FACTURAS_LINEAS(cn);

                // --- FC_FACTURAS (cabecera) ---
                Facturacion_EnsureColumn(cn, "FC_FACTURAS", "TIPO_SERIE", "TEXT(20)");
                Facturacion_EnsureColumn(cn, "FC_FACTURAS", "SERIE", "TEXT(10)");
                Facturacion_EnsureColumn(cn, "FC_FACTURAS", "NUMERO", "LONG");
                Facturacion_EnsureColumn(cn, "FC_FACTURAS", "NUMERO_TEXTO", "TEXT(50)");

                Facturacion_EnsureColumn(cn, "FC_FACTURAS", "ESTADO", "TEXT(20)");
                Facturacion_EnsureColumn(cn, "FC_FACTURAS", "FECHA_BORRADOR", "DATETIME");
                Facturacion_EnsureColumn(cn, "FC_FACTURAS", "FECHA_EMISION", "DATETIME");

                Facturacion_EnsureColumn(cn, "FC_FACTURAS", "CLIENTE_ID", "LONG");
                Facturacion_EnsureColumn(cn, "FC_FACTURAS", "NIF", "TEXT(30)");
                Facturacion_EnsureColumn(cn, "FC_FACTURAS", "NOMBRE", "TEXT(255)");
                Facturacion_EnsureColumn(cn, "FC_FACTURAS", "DIRECCION", "MEMO");
                Facturacion_EnsureColumn(cn, "FC_FACTURAS", "OBSERVACIONES", "MEMO");

                Facturacion_EnsureColumn(cn, "FC_FACTURAS", "BASE", "CURRENCY");
                Facturacion_EnsureColumn(cn, "FC_FACTURAS", "IVA", "CURRENCY");
                Facturacion_EnsureColumn(cn, "FC_FACTURAS", "TOTAL", "CURRENCY");

                Facturacion_EnsureColumn(cn, "FC_FACTURAS", "CT_ASIENTO_ID", "LONG");
                Facturacion_EnsureColumn(cn, "FC_FACTURAS", "CREATED_AT", "DATETIME");
                Facturacion_EnsureColumn(cn, "FC_FACTURAS", "UPDATED_AT", "DATETIME");
                // --- LEGYAS antifraude: columnas inmutables / SIF / rectificativas (ADD-ONLY) ---
                Facturacion_EnsureColumn(cn, "FC_FACTURAS", "INMUTABLE", "YESNO");
                Facturacion_EnsureColumn(cn, "FC_FACTURAS", "EMITIDA_RF_ID", "LONG");
                Facturacion_EnsureColumn(cn, "FC_FACTURAS", "EMITIDA_HASH", "TEXT(64)");
                Facturacion_EnsureColumn(cn, "FC_FACTURAS", "EMITIDA_QR", "MEMO");
                Facturacion_EnsureColumn(cn, "FC_FACTURAS", "BLOQUEADA_DESDE", "DATETIME");

                Facturacion_EnsureColumn(cn, "FC_FACTURAS", "TIPO_FACTURA", "TEXT(20)");
                Facturacion_EnsureColumn(cn, "FC_FACTURAS", "RECTIFICA_ID", "LONG");
                Facturacion_EnsureColumn(cn, "FC_FACTURAS", "RECTIFICA_TIPO", "TEXT(20)");
                Facturacion_EnsureColumn(cn, "FC_FACTURAS", "RECTIFICA_MOTIVO", "TEXT(255)");
                Facturacion_EnsureColumn(cn, "FC_FACTURAS", "RECTIFICADA", "YESNO");
                Facturacion_EnsureColumn(cn, "FC_FACTURAS", "RECTIFICADA_AT", "DATETIME");

                // --- MIGRACIÓN LEGACY: toda EMITIDA debe ser INMUTABLE (para cumplir antifraude y habilitar rectificar) ---
                try
                {
                    using (var cmd = new OleDbCommand(
                        "UPDATE [FC_FACTURAS] SET [INMUTABLE]=TRUE " +
                        "WHERE [ESTADO]='EMITIDA' AND ([INMUTABLE] IS NULL OR [INMUTABLE]=FALSE)", cn))
                    {
                        cmd.ExecuteNonQuery();
                    }
                }
                catch { }


                // --- FC_FACTURAS_LINEAS (detalle) ---
                Facturacion_EnsureColumn(cn, "FC_FACTURAS_LINEAS", "FACTURA_ID", "LONG");
                Facturacion_EnsureColumn(cn, "FC_FACTURAS_LINEAS", "ORDEN", "LONG");
                Facturacion_EnsureColumn(cn, "FC_FACTURAS_LINEAS", "CONCEPTO", "MEMO");
                Facturacion_EnsureColumn(cn, "FC_FACTURAS_LINEAS", "CANTIDAD", "DOUBLE");
                Facturacion_EnsureColumn(cn, "FC_FACTURAS_LINEAS", "PRECIO", "CURRENCY");
                Facturacion_EnsureColumn(cn, "FC_FACTURAS_LINEAS", "DTO_PORC", "DOUBLE");
                Facturacion_EnsureColumn(cn, "FC_FACTURAS_LINEAS", "IVA_PORC", "DOUBLE");

                Facturacion_EnsureColumn(cn, "FC_FACTURAS_LINEAS", "BASE", "CURRENCY");
                Facturacion_EnsureColumn(cn, "FC_FACTURAS_LINEAS", "IVA", "CURRENCY");
                Facturacion_EnsureColumn(cn, "FC_FACTURAS_LINEAS", "TOTAL", "CURRENCY");
            }

            // Defaults (fuera del cn para reutilizar tu ExecuteNonQuery ya existente)
            try { ExecuteNonQuery(mdb, "UPDATE FC_FACTURAS SET TIPO_SERIE='FACTURA' WHERE TIPO_SERIE IS NULL"); } catch { }
            try { ExecuteNonQuery(mdb, "UPDATE FC_FACTURAS SET NUMERO_TEXTO='' WHERE NUMERO_TEXTO IS NULL"); } catch { }
            try { ExecuteNonQuery(mdb, "UPDATE FC_FACTURAS SET ESTADO='BORRADOR' WHERE ESTADO IS NULL"); } catch { }
            try { ExecuteNonQuery(mdb, "UPDATE FC_FACTURAS SET FECHA_BORRADOR=Date() WHERE FECHA_BORRADOR IS NULL"); } catch { }
        }

        private static bool Facturacion_TableExists(OleDbConnection cn, string tableName)
        {
            var schema = cn.GetOleDbSchemaTable(
                OleDbSchemaGuid.Tables,
                new object[] { null, null, tableName, "TABLE" }
            );
            return schema != null && schema.Rows.Count > 0;
        }

        private static void Facturacion_EnsureColumn(OleDbConnection cn, string table, string column, string accessTypeSql)
        {
            var schema = cn.GetOleDbSchemaTable(
                OleDbSchemaGuid.Columns,
                new object[] { null, null, table, column }
            );

            if (schema == null || schema.Rows.Count == 0)
            {
                using (var cmd = new OleDbCommand($"ALTER TABLE [{table}] ADD COLUMN [{column}] {accessTypeSql}", cn))
                    cmd.ExecuteNonQuery();
            }
        }

        private static void Facturacion_CreateTable_FC_FACTURAS(OleDbConnection cn)
        {
            var sql = @"
CREATE TABLE FC_FACTURAS
(
    [ID] AUTOINCREMENT PRIMARY KEY,
    [EMPRESA_ID] LONG NOT NULL,

    [TIPO_SERIE] TEXT(20),
    [SERIE] TEXT(10),
    [NUMERO] LONG,
    [NUMERO_TEXTO] TEXT(50),

    [ESTADO] TEXT(20),
    [FECHA_BORRADOR] DATETIME,
    [FECHA_EMISION] DATETIME,

    [CLIENTE_ID] LONG,
    [NIF] TEXT(30),
    [NOMBRE] TEXT(255),
    [DIRECCION] MEMO,
    [OBSERVACIONES] MEMO,

    [BASE] CURRENCY,
    [IVA] CURRENCY,
    [TOTAL] CURRENCY,

    [CT_ASIENTO_ID] LONG,
    [CREATED_AT] DATETIME,
    [UPDATED_AT] DATETIME
)";
            using (var cmd = new OleDbCommand(sql, cn))
                cmd.ExecuteNonQuery();
        }

        private static void Facturacion_CreateTable_FC_FACTURAS_LINEAS(OleDbConnection cn)
        {
            var sql = @"
CREATE TABLE FC_FACTURAS_LINEAS
(
    [ID] AUTOINCREMENT PRIMARY KEY,
    [FACTURA_ID] LONG NOT NULL,
    [ORDEN] LONG,

    [CONCEPTO] MEMO,
    [CANTIDAD] DOUBLE,
    [PRECIO] CURRENCY,
    [DTO_PORC] DOUBLE,
    [IVA_PORC] DOUBLE,

    [BASE] CURRENCY,
    [IVA] CURRENCY,
    [TOTAL] CURRENCY
)";
            using (var cmd = new OleDbCommand(sql, cn))
                cmd.ExecuteNonQuery();
        }

        /// <summary>
        /// Compatibilidad: algunas migraciones antiguas llaman a EnsureColumnExists(tabla, columna, alterSql).
        /// Este overload NO puede lanzar NotImplementedException porque rompe el arranque del esquema.
        /// </summary>
        private static void EnsureColumnExists(string tableName, string colName, string alterSql)
        {
            if (string.IsNullOrWhiteSpace(tableName) || string.IsNullOrWhiteSpace(colName))
                return;

            try
            {
                using (var cn = OpenConnection("SAMOA.MDB"))
                {
                    // ¿Existe columna?
                    var cols = cn.GetOleDbSchemaTable(
                        OleDbSchemaGuid.Columns,
                        new object[] { null, null, tableName, null }
                    );

                    bool exists = false;
                    if (cols != null)
                    {
                        foreach (DataRow r in cols.Rows)
                        {
                            var c = (r["COLUMN_NAME"] ?? "").ToString();
                            if (string.Equals(c, colName, StringComparison.OrdinalIgnoreCase))
                            {
                                exists = true;
                                break;
                            }
                        }
                    }

                    if (exists) return;

                    // Ejecuta ALTER TABLE ... ADD COLUMN ...
                    using (var cmd = new OleDbCommand(alterSql, cn))
                        cmd.ExecuteNonQuery();
                }
            }
            catch
            {
                // Migración suave: no tumbar la app por una columna ya existente o por locks.
            }
        }

        // ===== Helpers ADD-ONLY =====

        // Devuelve true si existe una tabla con ese nombre (MS Access)
        private static bool TableExists(string tableName)
        {
            try
            {
                using (var cn = OpenConnection("SAMOA.MDB"))
                {
                    DataTable dt = cn.GetSchema("Tables");
                    foreach (DataRow r in dt.Rows)
                    {
                        string n = (r["TABLE_NAME"] ?? "").ToString();
                        if (string.Equals(n, tableName, StringComparison.OrdinalIgnoreCase))
                            return true;
                    }
                }
            }
            catch
            {
                // Si falla el schema, caemos a "no existe" para no romper.
            }
            return false;
        }

        private static void TryCreateIndex(string indexName, string tableName, string columnsSql)
        {
            try
            {
                // Access: CREATE INDEX idx ON table (col1, col2)
                ExecuteNonQuery("SAMOA.MDB", $"CREATE INDEX {indexName} ON {tableName} ({columnsSql})");


                // Migración suave: si falta, añadimos TIPO_SERIE para compatibilidad con FacturacionService
                using (var cn = OpenConnection("SAMOA.MDB"))
                {
                    EnsureColumnExists(cn, "FC_FACTURAS", "TIPO_SERIE", "TEXT(20)");
                    EnsureColumnExists(cn, "FC_FACTURAS", "TIPO_SERIE", "TEXT(20)");
                    EnsureColumnExists(cn, "FC_FACTURAS", "SERIE", "TEXT(10)");
                    EnsureColumnExists(cn, "FC_FACTURAS", "NUMERO", "INTEGER");
                    EnsureColumnExists(cn, "FC_FACTURAS", "NUMERO_TEXTO", "TEXT(50)");

                    EnsureColumnExists(cn, "FC_FACTURAS", "ESTADO", "TEXT(20)");
                    EnsureColumnExists(cn, "FC_FACTURAS", "FECHA_BORRADOR", "DATETIME");
                    EnsureColumnExists(cn, "FC_FACTURAS", "FECHA_EMISION", "DATETIME");

                    EnsureColumnExists(cn, "FC_FACTURAS", "CLIENTE_ID", "INTEGER");
                    EnsureColumnExists(cn, "FC_FACTURAS", "NIF", "TEXT(30)");
                    EnsureColumnExists(cn, "FC_FACTURAS", "NOMBRE", "TEXT(255)");
                    EnsureColumnExists(cn, "FC_FACTURAS", "DIRECCION", "LONGTEXT");
                    EnsureColumnExists(cn, "FC_FACTURAS", "OBSERVACIONES", "LONGTEXT");

                    EnsureColumnExists(cn, "FC_FACTURAS", "BASE", "CURRENCY");
                    EnsureColumnExists(cn, "FC_FACTURAS", "IVA", "CURRENCY");
                    EnsureColumnExists(cn, "FC_FACTURAS", "TOTAL", "CURRENCY");

                    EnsureColumnExists(cn, "FC_FACTURAS", "CT_ASIENTO_ID", "INTEGER");
                    EnsureColumnExists(cn, "FC_FACTURAS", "CREATED_AT", "DATETIME");
                    EnsureColumnExists(cn, "FC_FACTURAS", "UPDATED_AT", "DATETIME");

                    // Defaults/normalización (solo si existen columnas)
                    ExecuteNonQuery("SAMOA.MDB", "UPDATE FC_FACTURAS SET TIPO_SERIE='FACTURA' WHERE TIPO_SERIE IS NULL");
                    ExecuteNonQuery("SAMOA.MDB", "UPDATE FC_FACTURAS SET NUMERO_TEXTO='' WHERE NUMERO_TEXTO IS NULL");
                    ExecuteNonQuery("SAMOA.MDB", "UPDATE FC_FACTURAS SET ESTADO='BORRADOR' WHERE ESTADO IS NULL");
                    ExecuteNonQuery("SAMOA.MDB", "UPDATE FC_FACTURAS SET FECHA_BORRADOR=Date() WHERE FECHA_BORRADOR IS NULL");

                    // ---- FC_FACTURAS_LINEAS (detalle) ----
                    EnsureColumnExists(cn, "FC_FACTURAS_LINEAS", "FACTURA_ID", "INTEGER");
                    EnsureColumnExists(cn, "FC_FACTURAS_LINEAS", "ORDEN", "INTEGER");
                    EnsureColumnExists(cn, "FC_FACTURAS_LINEAS", "CONCEPTO", "LONGTEXT");
                    EnsureColumnExists(cn, "FC_FACTURAS_LINEAS", "CANTIDAD", "DOUBLE");
                    EnsureColumnExists(cn, "FC_FACTURAS_LINEAS", "PRECIO", "CURRENCY");
                    EnsureColumnExists(cn, "FC_FACTURAS_LINEAS", "DTO_PORC", "DOUBLE");
                    EnsureColumnExists(cn, "FC_FACTURAS_LINEAS", "IVA_PORC", "DOUBLE");

                    EnsureColumnExists(cn, "FC_FACTURAS_LINEAS", "BASE", "CURRENCY");
                    EnsureColumnExists(cn, "FC_FACTURAS_LINEAS", "IVA", "CURRENCY");
                    EnsureColumnExists(cn, "FC_FACTURAS_LINEAS", "TOTAL", "CURRENCY");
                }
            }
            catch
            {
                // Si ya existe o Access no lo acepta por cualquier motivo, no rompemos.
            }
        }
        public static void EnsureTablasSIF()
        {
            // Tabla de Registros de Facturación (RF)
            if (!TableExists("FC_RF"))
            {
                string sql = @"
CREATE TABLE FC_RF
(
    [ID] AUTOINCREMENT PRIMARY KEY,
    [EMPRESA_ID] LONG NOT NULL,
    [FACTURA_ID] LONG NOT NULL,

    [TIPO] TEXT(20) NOT NULL,
    [SERIE] TEXT(10) NOT NULL,
    [NUMERO] LONG NOT NULL,
    [NUMERO_TEXTO] TEXT(50),
    [FECHA_EMISION] DATETIME NOT NULL,

    [FECHA_HORA_GENERACION] DATETIME NOT NULL,
    [HASH_ANTERIOR] TEXT(128),
    [HASH_ACTUAL] TEXT(128) NOT NULL,

    [MODO] TEXT(20) NOT NULL,
    [FIRMADO] YESNO,
    [ENVIADO_AEAT] YESNO,
    [CSV_AEAT] TEXT(50),

    [PAYLOAD_JSON] MEMO,
    [QR_TEXT] TEXT(255),
    [CREATED_AT] DATETIME NOT NULL
)";
                ExecuteNonQuery("SAMOA.MDB", sql);

                TryCreateIndex("IX_FC_RF_EMPRESA_FECHA", "FC_RF", "[EMPRESA_ID], [FECHA_HORA_GENERACION]");
                TryCreateIndex("IX_FC_RF_FACTURA", "FC_RF", "[FACTURA_ID]");
                TryCreateIndex("IX_FC_RF_HASH", "FC_RF", "[HASH_ACTUAL]");
            }

            // Eventos SIF
            if (!TableExists("FC_EVENTOS_SIF"))
            {
                string sql = @"
CREATE TABLE FC_EVENTOS_SIF
(
    [ID] AUTOINCREMENT PRIMARY KEY,
    [EMPRESA_ID] LONG NOT NULL,

    [FECHA_HORA] DATETIME NOT NULL,
    [TIPO] TEXT(30) NOT NULL,
    [CODIGO] TEXT(50),
    [MENSAJE] TEXT(255),
    [DETALLE] MEMO,

    [FACTURA_ID] LONG,
    [RF_ID] LONG,

    [CREATED_AT] DATETIME NOT NULL
)";
                ExecuteNonQuery("SAMOA.MDB", sql);
                TryCreateIndex("IX_FC_EVENTOS_EMPRESA_FECHA", "FC_EVENTOS_SIF", "[EMPRESA_ID], [FECHA_HORA]");
                TryCreateIndex("IX_FC_EVENTOS_FACTURA", "FC_EVENTOS_SIF", "[FACTURA_ID]");
            }

            // ✅ Compat VBSIR: SOLO si existe FC_FACTURAS en SAMOA.
            try
            {
                if (TableExists("FC_FACTURAS"))
                {
                    using (var cn = OpenConnection("SAMOA.MDB"))
                    {
                        EnsureColumnExists(cn, "FC_FACTURAS", "EMITIDA_RF_ID", "ALTER TABLE FC_FACTURAS ADD COLUMN EMITIDA_RF_ID LONG");
                        EnsureColumnExists(cn, "FC_FACTURAS", "EMITIDA_HASH", "ALTER TABLE FC_FACTURAS ADD COLUMN EMITIDA_HASH TEXT(128)");
                        EnsureColumnExists(cn, "FC_FACTURAS", "EMITIDA_QR", "ALTER TABLE FC_FACTURAS ADD COLUMN EMITIDA_QR TEXT(255)");
                        EnsureColumnExists(cn, "FC_FACTURAS", "INMUTABLE", "ALTER TABLE FC_FACTURAS ADD COLUMN INMUTABLE YESNO");
                        EnsureColumnExists(cn, "FC_FACTURAS", "BLOQUEADA_DESDE", "ALTER TABLE FC_FACTURAS ADD COLUMN BLOQUEADA_DESDE DATETIME");
                    }
                }
            }
            catch
            {
                // best-effort
            }
        }


        public static string GetUltimoRfHash(int empresaId, OleDbConnection cn, OleDbTransaction tx)
        {
            using (var cmd = new OleDbCommand(
                "SELECT TOP 1 [HASH_ACTUAL] FROM [FC_RF] WHERE [EMPRESA_ID]=? ORDER BY [ID] DESC", cn, tx))
            {
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Integer, Value = empresaId });
                var o = cmd.ExecuteScalar();
                return o == null || o == DBNull.Value ? "" : Convert.ToString(o);
            }
        }

        public static long InsertRegistroFacturacion(
            int empresaId,
            long facturaId,
            string tipo,
            string serie,
            long numero,
            string numeroTexto,
            DateTime fechaEmision,
            DateTime fechaHoraGeneracion,
            string hashAnterior,
            string hashActual,
            string modo,
            bool firmado,
            bool enviadoAeat,
            string csvAeat,
            string payloadJson,
            string qrText,
            OleDbConnection cn,
            OleDbTransaction tx)
        {
            using (var cmd = new OleDbCommand(@"
INSERT INTO FC_RF
([EMPRESA_ID],[FACTURA_ID],[TIPO],[SERIE],[NUMERO],[NUMERO_TEXTO],[FECHA_EMISION],
 [FECHA_HORA_GENERACION],[HASH_ANTERIOR],[HASH_ACTUAL],[MODO],[FIRMADO],[ENVIADO_AEAT],[CSV_AEAT],
 [PAYLOAD_JSON],[QR_TEXT],[CREATED_AT])
VALUES
(?,?,?,?,?,?,?,
 ?,?,?,?,?,?,?,?,
 ?,?,?)", cn, tx))
            {
                var now = DateTime.Now;

                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Integer, Value = empresaId });
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Integer, Value = (int)facturaId });

                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.VarWChar, Value = tipo ?? "ALTA" });
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.VarWChar, Value = serie ?? "A" });
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Integer, Value = (int)numero });
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.VarWChar, Value = (object)(numeroTexto ?? "") });
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Date, Value = fechaEmision });

                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Date, Value = fechaHoraGeneracion });
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.VarWChar, Value = (object)(hashAnterior ?? "") });
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.VarWChar, Value = hashActual ?? "" });

                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.VarWChar, Value = modo ?? "NO_VERIFACTU" });
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Boolean, Value = firmado });
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Boolean, Value = enviadoAeat });
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.VarWChar, Value = (object)(csvAeat ?? "") });

                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.LongVarWChar, Value = (object)(payloadJson ?? "") });
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.VarWChar, Value = (object)(qrText ?? "") });
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Date, Value = now });

                cmd.ExecuteNonQuery();

                using (var cmdId = new OleDbCommand("SELECT @@IDENTITY", cn, tx))
                    return Convert.ToInt64(cmdId.ExecuteScalar());
            }
        }

        public static void InsertEventoSif(
            int empresaId,
            DateTime fechaHora,
            string tipo,
            string codigo,
            string mensaje,
            string detalle,
            long? facturaId,
            long? rfId,
            OleDbConnection cn,
            OleDbTransaction tx)
        {
            using (var cmd = new OleDbCommand(@"
INSERT INTO FC_EVENTOS_SIF
([EMPRESA_ID],[FECHA_HORA],[TIPO],[CODIGO],[MENSAJE],[DETALLE],[FACTURA_ID],[RF_ID],[CREATED_AT])
VALUES (?,?,?,?,?,?,?,?,?)", cn, tx))
            {
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Integer, Value = empresaId });
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Date, Value = fechaHora });
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.VarWChar, Value = tipo ?? "INFO" });
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.VarWChar, Value = codigo ?? "" });
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.VarWChar, Value = (object)(mensaje ?? "") });
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.LongVarWChar, Value = (object)(detalle ?? "") });

                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Integer, Value = facturaId.HasValue ? (object)(int)facturaId.Value : DBNull.Value });
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Integer, Value = rfId.HasValue ? (object)(int)rfId.Value : DBNull.Value });
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Date, Value = DateTime.Now });
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Boolean, Value = true });
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Date, Value = DateTime.Now });

                cmd.ExecuteNonQuery();
            }
        }
        public sealed class CtConfig
        {
            public string CtaClientes;
            public string CtaVentas;
            public string CtaIvaRep;
            public string CtaIvaSop;
            public string CtaCaja;
            public string CtaBanco;
        }

        public static CtConfig GetCtConfigOrCreateDefaults(int empresaId, OleDbConnection cn, OleDbTransaction tx)
        {
            // 1) Intentar leer
            using (var cmd = new OleDbCommand(
                "SELECT TOP 1 [CTA_CLIENTES],[CTA_VENTAS],[CTA_IVA_REP],[CTA_IVA_SOP],[CTA_CAJA],[CTA_BANCO] FROM [CT_CONFIG] WHERE [EMPRESA_ID]=?", cn, tx))
            {
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Integer, Value = empresaId });
                using (var rd = cmd.ExecuteReader())
                {
                    if (rd.Read())
                    {
                        return new CtConfig
                        {
                            CtaClientes = Convert.ToString(rd["CTA_CLIENTES"] ?? "") ?? "",
                            CtaVentas = Convert.ToString(rd["CTA_VENTAS"] ?? "") ?? "",
                            CtaIvaRep = Convert.ToString(rd["CTA_IVA_REP"] ?? "") ?? "",
                            CtaIvaSop = Convert.ToString(rd["CTA_IVA_SOP"] ?? "") ?? "",
                            CtaCaja = Convert.ToString(rd["CTA_CAJA"] ?? "") ?? "",
                            CtaBanco = Convert.ToString(rd["CTA_BANCO"] ?? "") ?? ""
                        };
                    }
                }
            }

            // 2) Crear defaults (ajusta si quieres)
            var def = new CtConfig
            {
                CtaClientes = "430000",
                CtaVentas = "700000",
                CtaIvaRep = "477000",
                CtaIvaSop = "472000",
                CtaCaja = "570000",
                CtaBanco = "572000"
            };

            using (var cmdIns = new OleDbCommand(
                "INSERT INTO CT_CONFIG ([EMPRESA_ID],[CTA_CLIENTES],[CTA_VENTAS],[CTA_IVA_REP],[CTA_IVA_SOP],[CTA_CAJA],[CTA_BANCO],[UPDATED_AT]) " +
                "VALUES (?,?,?,?,?,?,?,?)", cn, tx))
            {
                cmdIns.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Integer, Value = empresaId });
                cmdIns.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.VarWChar, Value = def.CtaClientes });
                cmdIns.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.VarWChar, Value = def.CtaVentas });
                cmdIns.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.VarWChar, Value = def.CtaIvaRep });
                cmdIns.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.VarWChar, Value = def.CtaIvaSop });
                cmdIns.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.VarWChar, Value = def.CtaCaja });
                cmdIns.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.VarWChar, Value = def.CtaBanco });
                cmdIns.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Date, Value = DateTime.Now });
                cmdIns.ExecuteNonQuery();
            }

            return def;
        }

        public static long InsertCtAsiento(int empresaId, DateTime fecha, string concepto, long facturaId, OleDbConnection cn, OleDbTransaction tx)
        {
            // Numero asiento por empresa (si ya tienes numeración, enchufar aquí)
            long num = 0;
            using (var cmdMax = new OleDbCommand(
                "SELECT MAX([NUMERO]) FROM [CT_ASIENTOS] WHERE [EMPRESA_ID]=?", cn, tx))
            {
                cmdMax.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Integer, Value = empresaId });
                var o = cmdMax.ExecuteScalar();
                num = (o == null || o == DBNull.Value) ? 1 : (Convert.ToInt64(o) + 1);
            }

            using (var cmd = new OleDbCommand(@"
INSERT INTO CT_ASIENTOS ([EMPRESA_ID],[NUMERO],[FECHA],[CONCEPTO],[FACTURA_ID],[CREADO_EN],[CONFIRMADO],[CONFIRMADO_EN])
VALUES (?,?,?,?,?,?,?,?)", cn, tx))
            {
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Integer, Value = empresaId });
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Integer, Value = (int)num });
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Date, Value = fecha });
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.VarWChar, Value = concepto ?? "" });
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Integer, Value = (int)facturaId });
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Date, Value = DateTime.Now });
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Boolean, Value = true });
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Date, Value = DateTime.Now });
                cmd.ExecuteNonQuery();
            }

            using (var cmdId = new OleDbCommand("SELECT @@IDENTITY", cn, tx))
                return Convert.ToInt64(cmdId.ExecuteScalar());
        }

        public static void InsertCtApunte(
            int empresaId,
            long asientoId,
            string cuentaCodigo,
            string cuentaNombre,
            decimal debe,
            decimal haber,
            long? clienteId,
            long facturaId,
            decimal? baseImp,
            double? tipoIva,
            decimal? cuotaIva,
            OleDbConnection cn,
            OleDbTransaction tx)
        {
            using (var cmd = new OleDbCommand(@"
INSERT INTO CT_APUNTES
([ASIENTO_ID],[EMPRESA_ID],[CUENTA_CODIGO],[CUENTA_NOMBRE],[DEBE],[HABER],[CLIENTE_ID],[FACTURA_ID],[BASE_IMP],[TIPO_IVA],[CUOTA_IVA])
VALUES (?,?,?,?,?,?,?,?,?,?,?)", cn, tx))
            {
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Integer, Value = (int)asientoId });
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Integer, Value = empresaId });
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.VarWChar, Value = cuentaCodigo ?? "" });
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.VarWChar, Value = (object)(cuentaNombre ?? "") });

                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Currency, Value = debe });
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Currency, Value = haber });

                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Integer, Value = clienteId.HasValue ? (object)(int)clienteId.Value : DBNull.Value });
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Integer, Value = (int)facturaId });

                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Currency, Value = baseImp.HasValue ? (object)baseImp.Value : DBNull.Value });
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Double, Value = tipoIva.HasValue ? (object)tipoIva.Value : DBNull.Value });
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Currency, Value = cuotaIva.HasValue ? (object)cuotaIva.Value : DBNull.Value });

                cmd.ExecuteNonQuery();
            }
        }


        // =========================
        // COMPRAS (Proveedor)
        // =========================
        public static void EnsureTablaCompras()
        {
            using (var cn = OpenConnection("SAMOA.MDB"))
            {
                var schema = cn.GetOleDbSchemaTable(
                    OleDbSchemaGuid.Tables,
                    new object[] { null, null, "COMPRAS", "TABLE" });

                if (schema == null || schema.Rows.Count == 0)
                {
                    string sql = @"
CREATE TABLE COMPRAS (
    ID COUNTER CONSTRAINT PK_COMPRAS PRIMARY KEY,
    EMPRESA_ID LONG NOT NULL,
    NUMERO LONG NOT NULL,
    FECHA DATETIME NOT NULL,
    PROVEEDOR_ID LONG,
    PROVEEDOR_NOMBRE TEXT(255),
    CUENTA_400 TEXT(20),
    CUENTA_GASTO TEXT(20),
    CONCEPTO TEXT(255),
    BASE_IMP CURRENCY,
    TIPO_IVA DOUBLE,
    CUOTA_IVA CURRENCY,
    TOTAL CURRENCY,
    ESTADO TEXT(20),
    ASIENTO_ID LONG,
    CREADO_EN DATETIME,
    MODIF_EN DATETIME
)";
                    using (var cmd = new OleDbCommand(sql, cn))
                        cmd.ExecuteNonQuery();

                    // Índices
                    using (var cmd = new OleDbCommand(
                        "CREATE INDEX COMPRAS_EMPRESA_NUM ON COMPRAS (EMPRESA_ID, NUMERO)", cn))
                        cmd.ExecuteNonQuery();

                    using (var cmd = new OleDbCommand(
                        "CREATE INDEX COMPRAS_EMPRESA_FECHA ON COMPRAS (EMPRESA_ID, FECHA)", cn))
                        cmd.ExecuteNonQuery();

                    return;
                }

                // ADD-ONLY: garantizar columnas si la tabla ya existía (migración suave)
                EnsureColumnExists(cn, "COMPRAS", "EMPRESA_ID", "LONG");
                EnsureColumnExists(cn, "COMPRAS", "NUMERO", "LONG");
                EnsureColumnExists(cn, "COMPRAS", "FECHA", "DATETIME");
                EnsureColumnExists(cn, "COMPRAS", "PROVEEDOR_ID", "LONG");
                EnsureColumnExists(cn, "COMPRAS", "PROVEEDOR_NOMBRE", "TEXT(255)");
                EnsureColumnExists(cn, "COMPRAS", "CUENTA_400", "TEXT(20)");
                EnsureColumnExists(cn, "COMPRAS", "CUENTA_GASTO", "TEXT(20)");
                EnsureColumnExists(cn, "COMPRAS", "CONCEPTO", "TEXT(255)");
                EnsureColumnExists(cn, "COMPRAS", "BASE_IMP", "CURRENCY");
                EnsureColumnExists(cn, "COMPRAS", "TIPO_IVA", "DOUBLE");
                EnsureColumnExists(cn, "COMPRAS", "CUOTA_IVA", "CURRENCY");
                EnsureColumnExists(cn, "COMPRAS", "TOTAL", "CURRENCY");
                EnsureColumnExists(cn, "COMPRAS", "ESTADO", "TEXT(20)");
                EnsureColumnExists(cn, "COMPRAS", "ASIENTO_ID", "LONG");
                EnsureColumnExists(cn, "COMPRAS", "CREADO_EN", "DATETIME");
                EnsureColumnExists(cn, "COMPRAS", "MODIF_EN", "DATETIME");
            }
        }

        public static long GetSiguienteNumeroCompra(int empresaId, int anio)
        {
            EnsureTablaCompras();

            using (var cn = OpenConnection("SAMOA.MDB"))
            using (var cmd = new OleDbCommand(
                "SELECT IIF(MAX(NUMERO) IS NULL, 1, MAX(NUMERO)+1) FROM COMPRAS WHERE EMPRESA_ID=? AND Year(FECHA)=?",
                cn))
            {
                cmd.Parameters.Add(new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId });
                cmd.Parameters.Add(new OleDbParameter("@ANIO", OleDbType.Integer) { Value = anio });

                object o = cmd.ExecuteScalar();
                return Convert.ToInt64(o);
            }
        }

        public static DataTable GetCompras(int empresaId, DateTime? desde = null, DateTime? hasta = null, string texto = null)
        {
            EnsureTablaCompras();

            var sql = new StringBuilder();
            sql.Append("SELECT * FROM COMPRAS WHERE EMPRESA_ID=? ");

            var parametros = new List<OleDbParameter>
            {
                new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId }
            };

            if (desde.HasValue)
            {
                sql.Append(" AND FECHA>=? ");
                parametros.Add(new OleDbParameter("@DESDE", OleDbType.Date) { Value = desde.Value.Date });
            }
            if (hasta.HasValue)
            {
                sql.Append(" AND FECHA<=? ");
                parametros.Add(new OleDbParameter("@HASTA", OleDbType.Date) { Value = hasta.Value.Date });
            }
            if (!string.IsNullOrWhiteSpace(texto))
            {
                sql.Append(" AND (CONCEPTO LIKE ? OR PROVEEDOR_NOMBRE LIKE ? OR CStr(NUMERO) LIKE ?) ");
                string like = "%" + texto.Trim() + "%";
                parametros.Add(new OleDbParameter("@T1", OleDbType.VarWChar) { Value = like });
                parametros.Add(new OleDbParameter("@T2", OleDbType.VarWChar) { Value = like });
                parametros.Add(new OleDbParameter("@T3", OleDbType.VarWChar) { Value = like });
            }

            sql.Append(" ORDER BY FECHA DESC, NUMERO DESC");

            return ExecuteQuery("SAMOA.MDB", sql.ToString(), parametros.ToArray());
        }

        public static DataRow GetCompraById(long compraId)
        {
            EnsureTablaCompras();

            var dt = ExecuteQuery("SAMOA.MDB", "SELECT * FROM COMPRAS WHERE ID=?",
                new OleDbParameter("@ID", OleDbType.Integer) { Value = compraId });

            return dt.Rows.Count > 0 ? dt.Rows[0] : null;
        }

        public static long InsertCompra(
            int empresaId,
            long numero,
            DateTime fecha,
            long? proveedorId,
            string proveedorNombre,
            string cuenta400,
            string cuentaGasto,
            string concepto,
            decimal baseImp,
            double tipoIva,
            decimal cuotaIva,
            decimal total,
            string estado = "BORRADOR")
        {
            EnsureTablaCompras();

            using (var cn = OpenConnection("SAMOA.MDB"))
            using (var cmd = new OleDbCommand(@"
INSERT INTO COMPRAS
(EMPRESA_ID, NUMERO, FECHA, PROVEEDOR_ID, PROVEEDOR_NOMBRE, CUENTA_400, CUENTA_GASTO, CONCEPTO,
 BASE_IMP, TIPO_IVA, CUOTA_IVA, TOTAL, ESTADO, ASIENTO_ID, CREADO_EN, MODIF_EN)
VALUES
(?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, NULL, ?, ?)
", cn))
            {
                cmd.Parameters.Add(new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId });
                cmd.Parameters.Add(new OleDbParameter("@NUMERO", OleDbType.Integer) { Value = numero });
                cmd.Parameters.Add(new OleDbParameter("@FECHA", OleDbType.Date) { Value = fecha });
                cmd.Parameters.Add(new OleDbParameter("@PROVEEDOR_ID", OleDbType.Integer) { Value = (object)proveedorId ?? DBNull.Value });
                cmd.Parameters.Add(new OleDbParameter("@PROVEEDOR_NOMBRE", OleDbType.VarWChar) { Value = (object)proveedorNombre ?? DBNull.Value });
                cmd.Parameters.Add(new OleDbParameter("@CUENTA_400", OleDbType.VarWChar) { Value = (object)cuenta400 ?? DBNull.Value });
                cmd.Parameters.Add(new OleDbParameter("@CUENTA_GASTO", OleDbType.VarWChar) { Value = (object)cuentaGasto ?? DBNull.Value });
                cmd.Parameters.Add(new OleDbParameter("@CONCEPTO", OleDbType.VarWChar) { Value = (object)concepto ?? DBNull.Value });
                cmd.Parameters.Add(new OleDbParameter("@BASE_IMP", OleDbType.Currency) { Value = baseImp });
                cmd.Parameters.Add(new OleDbParameter("@TIPO_IVA", OleDbType.Double) { Value = tipoIva });
                cmd.Parameters.Add(new OleDbParameter("@CUOTA_IVA", OleDbType.Currency) { Value = cuotaIva });
                cmd.Parameters.Add(new OleDbParameter("@TOTAL", OleDbType.Currency) { Value = total });
                cmd.Parameters.Add(new OleDbParameter("@ESTADO", OleDbType.VarWChar) { Value = estado ?? "BORRADOR" });
                var now = DateTime.Now;
                cmd.Parameters.Add(new OleDbParameter("@CREADO_EN", OleDbType.Date) { Value = now });
                cmd.Parameters.Add(new OleDbParameter("@MODIF_EN", OleDbType.Date) { Value = now });

                cmd.ExecuteNonQuery();

                using (var cmdId = new OleDbCommand("SELECT @@IDENTITY", cn))
                    return Convert.ToInt64(cmdId.ExecuteScalar());
            }
        }

        public static void UpdateCompra(
            long compraId,
            DateTime fecha,
            long? proveedorId,
            string proveedorNombre,
            string cuenta400,
            string cuentaGasto,
            string concepto,
            decimal baseImp,
            double tipoIva,
            decimal cuotaIva,
            decimal total)
        {
            EnsureTablaCompras();

            using (var cn = OpenConnection("SAMOA.MDB"))
            using (var cmd = new OleDbCommand(@"
UPDATE COMPRAS
SET FECHA=?,
    PROVEEDOR_ID=?,
    PROVEEDOR_NOMBRE=?,
    CUENTA_400=?,
    CUENTA_GASTO=?,
    CONCEPTO=?,
    BASE_IMP=?,
    TIPO_IVA=?,
    CUOTA_IVA=?,
    TOTAL=?,
    MODIF_EN=?
WHERE ID=?
", cn))
            {
                cmd.Parameters.Add(new OleDbParameter("@FECHA", OleDbType.Date) { Value = fecha });
                cmd.Parameters.Add(new OleDbParameter("@PROVEEDOR_ID", OleDbType.Integer) { Value = (object)proveedorId ?? DBNull.Value });
                cmd.Parameters.Add(new OleDbParameter("@PROVEEDOR_NOMBRE", OleDbType.VarWChar) { Value = (object)proveedorNombre ?? DBNull.Value });
                cmd.Parameters.Add(new OleDbParameter("@CUENTA_400", OleDbType.VarWChar) { Value = (object)cuenta400 ?? DBNull.Value });
                cmd.Parameters.Add(new OleDbParameter("@CUENTA_GASTO", OleDbType.VarWChar) { Value = (object)cuentaGasto ?? DBNull.Value });
                cmd.Parameters.Add(new OleDbParameter("@CONCEPTO", OleDbType.VarWChar) { Value = (object)concepto ?? DBNull.Value });
                cmd.Parameters.Add(new OleDbParameter("@BASE_IMP", OleDbType.Currency) { Value = baseImp });
                cmd.Parameters.Add(new OleDbParameter("@TIPO_IVA", OleDbType.Double) { Value = tipoIva });
                cmd.Parameters.Add(new OleDbParameter("@CUOTA_IVA", OleDbType.Currency) { Value = cuotaIva });
                cmd.Parameters.Add(new OleDbParameter("@TOTAL", OleDbType.Currency) { Value = total });
                cmd.Parameters.Add(new OleDbParameter("@MODIF_EN", OleDbType.Date) { Value = DateTime.Now });
                cmd.Parameters.Add(new OleDbParameter("@ID", OleDbType.Integer) { Value = compraId });

                cmd.ExecuteNonQuery();
            }
        }

        public static void SetCompraAsiento(long compraId, long asientoId)
        {
            EnsureTablaCompras();

            using (var cn = OpenConnection("SAMOA.MDB"))
            using (var cmd = new OleDbCommand("UPDATE COMPRAS SET ASIENTO_ID=?, ESTADO=?, MODIF_EN=? WHERE ID=?", cn))
            {
                cmd.Parameters.Add(new OleDbParameter("@ASIENTO_ID", OleDbType.Integer) { Value = asientoId });
                cmd.Parameters.Add(new OleDbParameter("@ESTADO", OleDbType.VarWChar) { Value = "CONTABILIZADA" });
                cmd.Parameters.Add(new OleDbParameter("@MODIF_EN", OleDbType.Date) { Value = DateTime.Now });
                cmd.Parameters.Add(new OleDbParameter("@ID", OleDbType.Integer) { Value = compraId });
                cmd.ExecuteNonQuery();
            }
        }


        // =====================
        // SII / TicketBAI (PREPARACIÓN)
        // =====================

        public static void EnsureTablasSII()
        {
            // Cola de envíos SII (emitidas/recibidas) – preparado para integrar WS más adelante
            if (!TableExists("SII_COLA"))
            {
                string sql = @"
CREATE TABLE SII_COLA
(
    [ID] AUTOINCREMENT PRIMARY KEY,
    [EMPRESA_ID] LONG NOT NULL,
    [TIPO] TEXT(20) NOT NULL,              -- 'EMITIDA' / 'RECIBIDA'
    [FACTURA_ID] LONG,                     -- opcional
    [COMPRA_ID] LONG,                      -- opcional

    [ESTADO] TEXT(20) NOT NULL,            -- 'PENDIENTE' / 'ENVIADO' / 'ERROR'
    [FECHA_CREACION] DATETIME NOT NULL,
    [FECHA_ULTIMO_INTENTO] DATETIME,
    [INTENTOS] LONG DEFAULT 0,
    [ULTIMO_ERROR] MEMO,

    [PAYLOAD] MEMO
)";
                ExecuteNonQuery(MDB, sql);
                TryCreateIndex("IX_SII_COLA_ESTADO", "SII_COLA", "[ESTADO], [FECHA_CREACION]");
                TryCreateIndex("IX_SII_COLA_FACTURA", "SII_COLA", "[FACTURA_ID]");
                TryCreateIndex("IX_SII_COLA_COMPRA", "SII_COLA", "[COMPRA_ID]");
            }
        }

        public static void EnsureTablasTicketBAI()
        {
            // Cola TicketBAI – preparado para XML+firma+QR (según territorio)
            if (!TableExists("TBAI_COLA"))
            {
                string sql = @"
CREATE TABLE TBAI_COLA
(
    [ID] AUTOINCREMENT PRIMARY KEY,
    [EMPRESA_ID] LONG NOT NULL,
    [FACTURA_ID] LONG NOT NULL,

    [ESTADO] TEXT(20) NOT NULL,            -- 'PENDIENTE' / 'GENERADO' / 'ENVIADO' / 'ERROR'
    [FECHA_CREACION] DATETIME NOT NULL,
    [FECHA_ULTIMO_INTENTO] DATETIME,
    [INTENTOS] LONG DEFAULT 0,
    [ULTIMO_ERROR] MEMO,

    [XML] MEMO,
    [QR] MEMO,
    [HASH_ANTERIOR] TEXT(128),
    [HASH_ACTUAL] TEXT(128)
)";
                ExecuteNonQuery(MDB, sql);
                TryCreateIndex("IX_TBAI_COLA_ESTADO", "TBAI_COLA", "[ESTADO], [FECHA_CREACION]");
                TryCreateIndex("IX_TBAI_COLA_FACTURA", "TBAI_COLA", "[FACTURA_ID]");
            }
        }

        public static long EnqueueSiiFacturaEmitida(int empresaId, long facturaId, string payloadJson)
        {
            EnsureTablasSII();
            using (var cn = OpenConnection(MDB))
            using (var cmd = cn.CreateCommand())
            {
                cmd.CommandText = "INSERT INTO SII_COLA (EMPRESA_ID, TIPO, FACTURA_ID, ESTADO, FECHA_CREACION, PAYLOAD) VALUES (?, ?, ?, ?, ?, ?)";
                cmd.Parameters.AddWithValue("@EMPRESA_ID", empresaId);
                cmd.Parameters.AddWithValue("@TIPO", "EMITIDA");
                cmd.Parameters.AddWithValue("@FACTURA_ID", facturaId);
                cmd.Parameters.AddWithValue("@ESTADO", "PENDIENTE");
                cmd.Parameters.AddWithValue("@FECHA_CREACION", DateTime.Now);
                cmd.Parameters.AddWithValue("@PAYLOAD", (object)payloadJson ?? DBNull.Value);
                cmd.ExecuteNonQuery();

                cmd.CommandText = "SELECT @@IDENTITY";
                cmd.Parameters.Clear();
                return Convert.ToInt64(cmd.ExecuteScalar());
            }
        }

        public static long EnqueueTicketBaiFacturaEmitida(int empresaId, long facturaId, string xml, string qr, string hashAnterior, string hashActual)
        {
            EnsureTablasTicketBAI();
            using (var cn = OpenConnection(MDB))
            using (var cmd = cn.CreateCommand())
            {
                cmd.CommandText = "INSERT INTO TBAI_COLA (EMPRESA_ID, FACTURA_ID, ESTADO, FECHA_CREACION, XML, QR, HASH_ANTERIOR, HASH_ACTUAL) VALUES (?, ?, ?, ?, ?, ?, ?, ?)";
                cmd.Parameters.AddWithValue("@EMPRESA_ID", empresaId);
                cmd.Parameters.AddWithValue("@FACTURA_ID", facturaId);
                cmd.Parameters.AddWithValue("@ESTADO", "PENDIENTE");
                cmd.Parameters.AddWithValue("@FECHA_CREACION", DateTime.Now);
                cmd.Parameters.AddWithValue("@XML", (object)xml ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@QR", (object)qr ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@HASH_ANTERIOR", (object)hashAnterior ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@HASH_ACTUAL", (object)hashActual ?? DBNull.Value);
                cmd.ExecuteNonQuery();

                cmd.CommandText = "SELECT @@IDENTITY";
                cmd.Parameters.Clear();
                return Convert.ToInt64(cmd.ExecuteScalar());
            }
        }
        public static void EnsureTablaCtEjercicios()
        {
            if (TableExists("CT_EJERCICIOS")) return;

            string sql = @"
CREATE TABLE CT_EJERCICIOS
(
    [ID] AUTOINCREMENT PRIMARY KEY,
    [EMPRESA_ID] LONG NOT NULL,
    [ANIO] LONG NOT NULL,
    [FECHA_INICIO] DATETIME NOT NULL,
    [FECHA_FIN] DATETIME NOT NULL,
    [ESTADO] TEXT(20) NOT NULL,
    [CREATED_AT] DATETIME NOT NULL,
    [CERRADO_AT] DATETIME
)";
            ExecuteNonQuery("SAMOA.MDB", sql);

            TryCreateIndex("IX_CT_EJERCICIOS_EMP_ANIO", "CT_EJERCICIOS", "[EMPRESA_ID], [ANIO]");
            TryCreateIndex("IX_CT_EJERCICIOS_EMP_ESTADO", "CT_EJERCICIOS", "[EMPRESA_ID], [ESTADO]");
        }

        public static void EnsureTablaCtBloqueos()
        {
            if (TableExists("CT_BLOQUEOS")) return;

            string sql = @"
CREATE TABLE CT_BLOQUEOS
(
    [ID] AUTOINCREMENT PRIMARY KEY,
    [EMPRESA_ID] LONG NOT NULL,
    [BLOQUEAR_HASTA] DATETIME NOT NULL,
    [MOTIVO] TEXT(255),
    [USUARIO] TEXT(50),
    [CREATED_AT] DATETIME NOT NULL
)";
            ExecuteNonQuery("SAMOA.MDB", sql);

            TryCreateIndex("IX_CT_BLOQUEOS_EMP_CREATED", "CT_BLOQUEOS", "[EMPRESA_ID], [CREATED_AT]");
        }
        // ==== AUDITORIA (LEGYAS_AUDIT) ====
        public static void EnsureAuditoriaTable(string mdbFile = "SAMOA.MDB")
        {
            using (var cn = OpenConnection(mdbFile))
            {
                EnsureAuditoriaTable(cn, null);
            }
        }

        public static void EnsureAuditoriaTable(OleDbConnection cn, OleDbTransaction tx)
        {
            // Access: intentamos CREATE TABLE y si ya existe, ignoramos el error.
            string ddl = @"
CREATE TABLE LEGYAS_AUDIT (
    ID AUTOINCREMENT PRIMARY KEY,
    FECHA DATETIME,
    EMPRESA_ID LONG,
    USUARIO TEXT(80),
    MODULO TEXT(80),
    ACCION TEXT(120),
    ENTIDAD TEXT(80),
    ENTIDAD_ID LONG,
    DETALLE MEMO
)";

            try
            {
                using (var cmd = new OleDbCommand(ddl, cn, tx))
                    cmd.ExecuteNonQuery();
            }
            catch (OleDbException)
            {
                // Tabla ya existe u otra condición: ignoramos para no romper el arranque.
            }
        }

        public static void InsertAuditoria(
            int empresaId,
            string usuario,
            string modulo,
            string accion,
            string entidad,
            long entidadId,
            string detalle,
            OleDbConnection cn,
            OleDbTransaction tx)
        {
            EnsureAuditoriaTable(cn, tx);

            string sql = @"
INSERT INTO LEGYAS_AUDIT
(FECHA, EMPRESA_ID, USUARIO, MODULO, ACCION, ENTIDAD, ENTIDAD_ID, DETALLE)
VALUES (?, ?, ?, ?, ?, ?, ?, ?)";

            using (var cmd = new OleDbCommand(sql, cn, tx))
            {
                cmd.Parameters.Add(new OleDbParameter("@p1", OleDbType.Date) { Value = DateTime.Now });
                cmd.Parameters.Add(new OleDbParameter("@p2", OleDbType.Integer) { Value = empresaId });
                cmd.Parameters.Add(new OleDbParameter("@p3", OleDbType.VarWChar) { Value = (object)(usuario ?? "") });
                cmd.Parameters.Add(new OleDbParameter("@p4", OleDbType.VarWChar) { Value = (object)(modulo ?? "") });
                cmd.Parameters.Add(new OleDbParameter("@p5", OleDbType.VarWChar) { Value = (object)(accion ?? "") });
                cmd.Parameters.Add(new OleDbParameter("@p6", OleDbType.VarWChar) { Value = (object)(entidad ?? "") });
                cmd.Parameters.Add(new OleDbParameter("@p7", OleDbType.BigInt) { Value = entidadId });
                cmd.Parameters.Add(new OleDbParameter("@p8", OleDbType.LongVarWChar) { Value = (object)(detalle ?? "") });
                cmd.ExecuteNonQuery();
            }
        }
        public static void DeleteCtAsientoCascade(long asientoId, OleDbConnection cn, OleDbTransaction tx)
        {
            using (var cmd1 = new OleDbCommand("DELETE FROM CT_APUNTES WHERE ASIENTO_ID = ?", cn, tx))
            {
                cmd1.Parameters.Add(new OleDbParameter("@p1", OleDbType.BigInt) { Value = asientoId });
                cmd1.ExecuteNonQuery();
            }

            using (var cmd2 = new OleDbCommand("DELETE FROM CT_ASIENTOS WHERE ID = ?", cn, tx))
            {
                cmd2.Parameters.Add(new OleDbParameter("@p1", OleDbType.BigInt) { Value = asientoId });
                cmd2.ExecuteNonQuery();
            }
        }

        public static DataTable FindCtAsientosByConcepto(int empresaId, DateTime fecha, string conceptoExacto, OleDbConnection cn, OleDbTransaction tx)
        {
            string sql = @"SELECT ID, EMPRESA_ID, FECHA, NUMERO, CONCEPTO
FROM CT_ASIENTOS
WHERE EMPRESA_ID = ?
  AND FECHA = ?
  AND CONCEPTO = ?
ORDER BY ID DESC";

            using (var cmd = new OleDbCommand(sql, cn, tx))
            {
                cmd.Parameters.Add(new OleDbParameter("@p1", OleDbType.Integer) { Value = empresaId });
                cmd.Parameters.Add(new OleDbParameter("@p2", OleDbType.Date) { Value = fecha.Date });
                cmd.Parameters.Add(new OleDbParameter("@p3", OleDbType.VarWChar) { Value = (object)(conceptoExacto ?? "") });

                using (var da = new OleDbDataAdapter(cmd))
                {
                    var dt = new DataTable();
                    da.Fill(dt);
                    return dt;
                }
            }
        }
        // ==== HUELLA ASIENTOS AUTO (LEGYAS_AUTO_ASIENTOS) ====
        // Añadir dentro de la clase DbHelper, sin borrar nada.
        public static void EnsureAutoAsientosTable(string mdbFile = "SAMOA.MDB")
        {
            using (var cn = OpenConnection(mdbFile))
            {
                EnsureAutoAsientosTable(cn, null);
            }
        }

        public static void EnsureAutoAsientosTable(OleDbConnection cn, OleDbTransaction tx)
        {
            string ddl = @"
CREATE TABLE LEGYAS_AUTO_ASIENTOS (
    ID AUTOINCREMENT PRIMARY KEY,
    EMPRESA_ID LONG,
    ANIO LONG,
    TIPO TEXT(40),
    ASIENTO_ID LONG,
    FECHA DATETIME,
    CONCEPTO TEXT(255),
    USUARIO TEXT(80),
    CREATED_AT DATETIME
)";

            try
            {
                using (var cmd = new OleDbCommand(ddl, cn, tx))
                    cmd.ExecuteNonQuery();
            }
            catch (OleDbException)
            {
                // existe
            }
        }

        public static void InsertAutoAsiento(
            int empresaId,
            int anio,
            string tipo,
            long asientoId,
            DateTime fecha,
            string concepto,
            string usuario,
            OleDbConnection cn,
            OleDbTransaction tx)
        {
            EnsureAutoAsientosTable(cn, tx);

            string sql = @"
INSERT INTO LEGYAS_AUTO_ASIENTOS
(EMPRESA_ID, ANIO, TIPO, ASIENTO_ID, FECHA, CONCEPTO, USUARIO, CREATED_AT)
VALUES (?, ?, ?, ?, ?, ?, ?, ?)";

            using (var cmd = new OleDbCommand(sql, cn, tx))
            {
                cmd.Parameters.Add(new OleDbParameter("@p1", OleDbType.Integer) { Value = empresaId });
                cmd.Parameters.Add(new OleDbParameter("@p2", OleDbType.Integer) { Value = anio });
                cmd.Parameters.Add(new OleDbParameter("@p3", OleDbType.VarWChar) { Value = (object)(tipo ?? "") });
                cmd.Parameters.Add(new OleDbParameter("@p4", OleDbType.BigInt) { Value = asientoId });
                cmd.Parameters.Add(new OleDbParameter("@p5", OleDbType.Date) { Value = fecha.Date });
                cmd.Parameters.Add(new OleDbParameter("@p6", OleDbType.VarWChar) { Value = (object)(concepto ?? "") });
                cmd.Parameters.Add(new OleDbParameter("@p7", OleDbType.VarWChar) { Value = (object)(usuario ?? "") });
                cmd.Parameters.Add(new OleDbParameter("@p8", OleDbType.Date) { Value = DateTime.Now });
                cmd.ExecuteNonQuery();
            }
        }

        public static DataTable GetAutoAsientos(int empresaId, int anio, OleDbConnection cn, OleDbTransaction tx)
        {
            EnsureAutoAsientosTable(cn, tx);

            string sql = @"
SELECT ID, EMPRESA_ID, ANIO, TIPO, ASIENTO_ID, FECHA, CONCEPTO, USUARIO, CREATED_AT
FROM LEGYAS_AUTO_ASIENTOS
WHERE EMPRESA_ID = ? AND ANIO = ?
ORDER BY ID";

            using (var cmd = new OleDbCommand(sql, cn, tx))
            {
                cmd.Parameters.Add(new OleDbParameter("@p1", OleDbType.Integer) { Value = empresaId });
                cmd.Parameters.Add(new OleDbParameter("@p2", OleDbType.Integer) { Value = anio });

                using (var da = new OleDbDataAdapter(cmd))
                {
                    var dt = new DataTable();
                    da.Fill(dt);
                    return dt;
                }
            }
        }

        public static void DeleteAutoAsientos(int empresaId, int anio, OleDbConnection cn, OleDbTransaction tx)
        {
            EnsureAutoAsientosTable(cn, tx);

            using (var cmd = new OleDbCommand("DELETE FROM LEGYAS_AUTO_ASIENTOS WHERE EMPRESA_ID = ? AND ANIO = ?", cn, tx))
            {
                cmd.Parameters.Add(new OleDbParameter("@p1", OleDbType.Integer) { Value = empresaId });
                cmd.Parameters.Add(new OleDbParameter("@p2", OleDbType.Integer) { Value = anio });
                cmd.ExecuteNonQuery();
            }
        }
        private static readonly object _ensureLock = new object();
        private static bool _ensuredFacturacion;

        private static void AutoEnsureForSql(string sql)
        {
            if (string.IsNullOrWhiteSpace(sql)) return;

            // Si el SQL toca tablas FAC_, garantizamos esquema de Facturación en la BD principal
            if (!_ensuredFacturacion && sql.IndexOf("FAC_", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                lock (_ensureLock)
                {
                    if (_ensuredFacturacion) return;
                    try { EnsureTablasFacturacion(); }
                    finally { _ensuredFacturacion = true; }
                }
            }
        }
    }
}