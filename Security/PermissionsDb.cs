using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using LEGYAS.Data;

namespace LEGYAS.Security
{
    /// <summary>
    /// Persistencia de permisos en SAMOA.MDB (la misma BD que USUARIOS).
    /// Tablas:
    /// - PERMISOS (CATÁLOGO)
    /// - ROL_PERMISOS (asignación)
    /// </summary>
    public static class PermissionsDb
    {
        public static void EnsurePermisosSchema()
        {
            using (var cn = LEGYAS.DbHelper.OpenConnection("SAMOA.MDB"))
            {
                EnsureTablePermisos(cn);
                EnsureTableRolPermisos(cn);

                // Semillas mínimas: permisos de gestión
                EnsurePermiso(cn, "SECURITY.PERMISOS", "Administrar permisos por rol");
                EnsurePermiso(cn, "SECURITY.USUARIOS", "Administrar usuarios");

                // Por defecto: ADMIN tiene todo (no hace falta persistir)
                // USER: si no tiene filas, se interpreta como "sin restricciones"? NO.
                // Aquí mantenemos estricto: si hay tabla y no hay permisos asignados, se bloquean items marcados con código.
            }
        }

        private static void EnsureTablePermisos(OleDbConnection cn)
        {
            var schema = cn.GetOleDbSchemaTable(
                OleDbSchemaGuid.Tables,
                new object[] { null, null, "PERMISOS", "TABLE" });

            if (schema != null && schema.Rows.Count > 0)
                return;

            var sql = @"
CREATE TABLE PERMISOS (
    ID COUNTER CONSTRAINT PK_PERMISOS PRIMARY KEY,
    CODIGO TEXT(80) NOT NULL,
    DESCRIPCION TEXT(255)
)";
            using (var cmd = new OleDbCommand(sql, cn))
                cmd.ExecuteNonQuery();

            using (var cmd = new OleDbCommand("CREATE UNIQUE INDEX UX_PERMISOS_CODIGO ON PERMISOS (CODIGO)", cn))
                cmd.ExecuteNonQuery();
        }

        private static void EnsureTableRolPermisos(OleDbConnection cn)
        {
            var schema = cn.GetOleDbSchemaTable(
                OleDbSchemaGuid.Tables,
                new object[] { null, null, "ROL_PERMISOS", "TABLE" });

            if (schema != null && schema.Rows.Count > 0)
                return;

            var sql = @"
CREATE TABLE ROL_PERMISOS (
    ROL TEXT(30) NOT NULL,
    PERMISO TEXT(80) NOT NULL
)";
            using (var cmd = new OleDbCommand(sql, cn))
                cmd.ExecuteNonQuery();

            using (var cmd = new OleDbCommand("CREATE UNIQUE INDEX UX_ROL_PERM ON ROL_PERMISOS (ROL, PERMISO)", cn))
                cmd.ExecuteNonQuery();
        }

        private static void EnsurePermiso(OleDbConnection cn, string codigo, string descripcion)
        {
            if (string.IsNullOrWhiteSpace(codigo)) return;

            using (var cmd = new OleDbCommand("SELECT COUNT(*) FROM PERMISOS WHERE CODIGO = ?", cn))
            {
                cmd.Parameters.Add(AccessDb.P("@p1", codigo.Trim()));
                var n = Convert.ToInt32(cmd.ExecuteScalar());
                if (n > 0) return;
            }

            using (var cmd = new OleDbCommand("INSERT INTO PERMISOS (CODIGO, DESCRIPCION) VALUES (?, ?)", cn))
            {
                cmd.Parameters.Add(AccessDb.P("@p1", codigo.Trim()));
                cmd.Parameters.Add(AccessDb.P("@p2", (object)(descripcion ?? "") ?? ""));
                cmd.ExecuteNonQuery();
            }
        }

        public static List<string> GetPermisosByRol(string rol)
        {
            var list = new List<string>();
            if (string.IsNullOrWhiteSpace(rol)) return list;

            using (var cn = LEGYAS.DbHelper.OpenConnection("SAMOA.MDB"))
            using (var cmd = new OleDbCommand("SELECT PERMISO FROM ROL_PERMISOS WHERE ROL = ?", cn))
            {
                cmd.Parameters.Add(AccessDb.P("@p1", rol.Trim()));
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        var p = Convert.ToString(rd["PERMISO"]);
                        if (!string.IsNullOrWhiteSpace(p))
                            list.Add(p.Trim());
                    }
                }
            }

            return list;
        }

        public static DataTable GetAllPermisosCatalog()
        {
            EnsurePermisosSchema();
            using (var cn = LEGYAS.DbHelper.OpenConnection("SAMOA.MDB"))
            using (var da = new OleDbDataAdapter("SELECT CODIGO, DESCRIPCION FROM PERMISOS ORDER BY CODIGO", cn))
            {
                var dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        public static void SetPermisosRol(string rol, IEnumerable<string> permisos)
        {
            if (string.IsNullOrWhiteSpace(rol))
                throw new ArgumentException("rol vacío", "rol");

            EnsurePermisosSchema();

            using (var cn = LEGYAS.DbHelper.OpenConnection("SAMOA.MDB"))
            using (var tx = cn.BeginTransaction())
            {
                try
                {
                    using (var del = new OleDbCommand("DELETE FROM ROL_PERMISOS WHERE ROL = ?", cn, tx))
                    {
                        del.Parameters.Add(AccessDb.P("@p1", rol.Trim()));
                        del.ExecuteNonQuery();
                    }

                    if (permisos != null)
                    {
                        foreach (var p in permisos)
                        {
                            var code = (p ?? "").Trim();
                            if (code.Length == 0) continue;

                            using (var ins = new OleDbCommand("INSERT INTO ROL_PERMISOS (ROL, PERMISO) VALUES (?, ?)", cn, tx))
                            {
                                ins.Parameters.Add(AccessDb.P("@p1", rol.Trim()));
                                ins.Parameters.Add(AccessDb.P("@p2", code));
                                ins.ExecuteNonQuery();
                            }
                        }
                    }

                    tx.Commit();
                }
                catch
                {
                    try { tx.Rollback(); } catch { }
                    throw;
                }
            }
        }
    }
}