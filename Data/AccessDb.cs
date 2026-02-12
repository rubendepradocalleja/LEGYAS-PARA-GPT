using System;
using System.Data;
using System.Data.OleDb;
using System.IO;

namespace LEGYAS.Data
{
    public sealed class AccessDb : IDisposable
    {
        private OleDbConnection _cn;

        public string DbPath { get; private set; }
        public string ConnectionString => _cn?.ConnectionString;


        public AccessDb()
        {
        }

        public AccessDb(string dbPath)
        {
            Open(dbPath);
        }

        // =========================
        // INSTANCIA (fluido)
        // =========================
        // Dentro de Data/AccessDb.cs, reemplaza el método Open(...) por este:
        public AccessDb Open(string dbPathOrConnectionString)
        {
            if (string.IsNullOrWhiteSpace(dbPathOrConnectionString))
                throw new ArgumentException("dbPath/connectionString vacío.");

            try { _cn?.Close(); } catch { }
            try { _cn?.Dispose(); } catch { }

            // Si parece connection string (Provider=...;Data Source=...)
            var s = dbPathOrConnectionString;
            if (LooksLikeConnectionString(s))
            {
                DbPath = TryExtractDataSource(s) ?? s;
                _cn = new OleDbConnection(s);
                _cn.Open();
                return this;
            }

            // Si es ruta, construimos connection string correcto (ACE/Jet) según tipo
            if (!File.Exists(s))
            {
                // Resolver legacy: SAMOA / BDPARAM / Datos\*
                try
                {
                    var fileOnly = Path.GetFileName(s ?? "");
                    if (!string.IsNullOrWhiteSpace(fileOnly))
                    {
                        if (fileOnly.Equals("SAMOA.MDB", StringComparison.OrdinalIgnoreCase) ||
                            fileOnly.Equals("SAMOA.mdb", StringComparison.OrdinalIgnoreCase))
                        {
                            var p = SamoaDb.Ensure() ?? SamoaDb.ResolvePath();
                            if (!string.IsNullOrWhiteSpace(p) && File.Exists(p)) s = p;
                        }
                        else if (fileOnly.Equals("BDPARAM.MDB", StringComparison.OrdinalIgnoreCase) ||
                                 fileOnly.Equals("BDPARAM.mdb", StringComparison.OrdinalIgnoreCase))
                        {
                            var p = BdParamDb.Ensure() ?? BdParamDb.ResolvePath();
                            if (!string.IsNullOrWhiteSpace(p) && File.Exists(p)) s = p;
                        }
                        else
                        {
                            // Intento: baseDir\Datos\<archivo>
                            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
                            var cand = Path.Combine(baseDir, "Datos", fileOnly);
                            if (File.Exists(cand)) s = cand;
                            else
                            {
                                // Dev: subir carpetas buscando Datos\<archivo>
                                var d = baseDir;
                                for (int i = 0; i < 8; i++)
                                {
                                    var c = Path.Combine(d, "Datos", fileOnly);
                                    if (File.Exists(c)) { s = c; break; }
                                    var parent = Directory.GetParent(d);
                                    if (parent == null) break;
                                    d = parent.FullName;
                                }
                            }
                        }
                    }
                }
                catch { }

                if (!File.Exists(s))
                    throw new FileNotFoundException("No existe la base de datos Access (MDB/ACCDB).", s);
            }

            DbPath = s;

            // Usa el factory ya existente (prueba ACE/Jet y devuelve el que abre)
            var cs = AccessConnectionFactory.BuildForFile(s);
            _cn = new OleDbConnection(cs);
            _cn.Open();

            return this;
        }

        private static bool LooksLikeConnectionString(string s)
        {
            return s.IndexOf("Provider=", StringComparison.OrdinalIgnoreCase) >= 0
                && s.IndexOf("Data Source=", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string TryExtractDataSource(string cs)
        {
            try
            {
                // Busca "Data Source=....;"
                var key = "Data Source=";
                var i = cs.IndexOf(key, StringComparison.OrdinalIgnoreCase);
                if (i < 0) return null;
                i += key.Length;

                var j = cs.IndexOf(';', i);
                if (j < 0) j = cs.Length;

                var path = cs.Substring(i, j - i).Trim();
                return string.IsNullOrWhiteSpace(path) ? null : path;
            }
            catch { return null; }
        }


        public AccessDb Open()
        {
            var path = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(path))
                throw new InvalidOperationException("No se pudo resolver la ruta de la base de datos.");

            return Open(path);
        }

        // =========================
        // ESTÁTICO (sin ambigüedad)
        // =========================
        public static AccessDb OpenDb(string dbPath)
        {
            return new AccessDb(dbPath);
        }

        public static AccessDb OpenMain()
        {
            var path = AppDb.ResolveMainDbPath();
            if (string.IsNullOrWhiteSpace(path))
                throw new InvalidOperationException("No se pudo resolver la ruta de la base de datos.");

            return new AccessDb(path);
        }
        // =========================
        // ESQUEMA (compatibilidad)
        // =========================
        public DataTable GetSchema()
        {
            EnsureOpen();
            return _cn.GetSchema();
        }

        public DataTable GetSchema(string collectionName)
        {
            EnsureOpen();
            return _cn.GetSchema(collectionName);
        }

        public DataTable GetSchema(string collectionName, string[] restrictionValues)
        {
            EnsureOpen();
            return _cn.GetSchema(collectionName, restrictionValues);
        }


        public void Dispose()
        {
            try { _cn?.Close(); } catch { }
            try { _cn?.Dispose(); } catch { }
            _cn = null;
        }

        private void EnsureOpen()
        {
            if (_cn == null)
                throw new InvalidOperationException("AccessDb no está abierto. Llama a Open().");
        }

        public int ExecuteNonQuery(string sql, params OleDbParameter[] ps)
        {
            EnsureOpen();
            using (var cmd = _cn.CreateCommand())
            {
                cmd.CommandText = sql;
                if (ps != null && ps.Length > 0)
                    cmd.Parameters.AddRange(ps);
                return cmd.ExecuteNonQuery();
            }
        }

        public object ExecuteScalar(string sql, params OleDbParameter[] ps)
        {
            EnsureOpen();
            using (var cmd = _cn.CreateCommand())
            {
                cmd.CommandText = sql;
                if (ps != null && ps.Length > 0)
                    cmd.Parameters.AddRange(ps);
                return cmd.ExecuteScalar();
            }
        }

        public DataTable Query(string sql, params OleDbParameter[] ps)
        {
            EnsureOpen();
            using (var cmd = _cn.CreateCommand())
            {
                cmd.CommandText = sql;
                if (ps != null && ps.Length > 0)
                    cmd.Parameters.AddRange(ps);

                using (var da = new OleDbDataAdapter((OleDbCommand)cmd))
                {
                    var dt = new DataTable();
                    da.Fill(dt);
                    return dt;
                }
            }
        }


        /// <summary>
        /// Alias de compatibilidad: INSERT/UPDATE/DELETE.
        /// </summary>
        public int Execute(string sql, params OleDbParameter[] ps)
        {
            return ExecuteNonQuery(sql, ps);
        }

        // Data/AccessDb.cs  (REEMPLAZAR SOLO EL MÉTODO P)
        public static System.Data.OleDb.OleDbParameter P(string name, object value)
        {
            var p = new System.Data.OleDb.OleDbParameter();
            p.ParameterName = name ?? "";

            if (value == null)
            {
                p.Value = DBNull.Value;
                return p;
            }

            var t = value.GetType();

            // Access "LONG" = Int32. Evitamos Int64 en parámetros.
            if (t == typeof(long) || t == typeof(Int64))
            {
                var v = (long)value;
                if (v <= int.MaxValue && v >= int.MinValue)
                {
                    p.OleDbType = System.Data.OleDb.OleDbType.Integer;
                    p.Value = (int)v;
                }
                else
                {
                    // ultra raro para IDs, pero por seguridad:
                    p.OleDbType = System.Data.OleDb.OleDbType.Double;
                    p.Value = (double)v;
                }
                return p;
            }

            if (t == typeof(int) || t == typeof(Int32))
            {
                p.OleDbType = System.Data.OleDb.OleDbType.Integer;
                p.Value = value;
                return p;
            }

            if (t == typeof(short) || t == typeof(Int16))
            {
                p.OleDbType = System.Data.OleDb.OleDbType.SmallInt;
                p.Value = value;
                return p;
            }

            if (t == typeof(decimal))
            {
                p.OleDbType = System.Data.OleDb.OleDbType.Currency;
                p.Value = value;
                return p;
            }

            if (t == typeof(double) || t == typeof(float))
            {
                p.OleDbType = System.Data.OleDb.OleDbType.Double;
                p.Value = Convert.ToDouble(value);
                return p;
            }

            if (t == typeof(bool))
            {
                p.OleDbType = System.Data.OleDb.OleDbType.Boolean;
                p.Value = value;
                return p;
            }

            if (t == typeof(DateTime))
            {
                p.OleDbType = System.Data.OleDb.OleDbType.Date;
                p.Value = value;
                return p;
            }

            if (t == typeof(byte[]))
            {
                p.OleDbType = System.Data.OleDb.OleDbType.Binary;
                p.Value = value;
                return p;
            }

            p.OleDbType = System.Data.OleDb.OleDbType.VarWChar;
            p.Value = Convert.ToString(value) ?? "";
            return p;
        }

        public void TryCreateTable(string createSql)
        {
            try { ExecuteNonQuery(createSql); }
            catch { }
        }
    }
}
