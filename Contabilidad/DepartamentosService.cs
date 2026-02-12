using System;
using System.Data;
using System.Data.OleDb;

namespace LEGYAS.Contabilidad
{
    /// <summary>
    /// Circuito de Departamentos (SAMOA.MDB) - ADD-ONLY
    /// </summary>
    public static class DepartamentosService
    {
        private const string MDB = "SAMOA.MDB";

        public static void Ensure()
        {
            DbHelper.EnsureTablasContabilidad(); // asegura conexión SAMOA y CT_* base

            using (var cn = DbHelper.OpenConnection(MDB))
            {
                var schema = cn.GetOleDbSchemaTable(OleDbSchemaGuid.Tables, new object[] { null, null, "CT_DEPARTAMENTOS", "TABLE" });
                if (schema == null || schema.Rows.Count == 0)
                {
                    string sql = @"
CREATE TABLE CT_DEPARTAMENTOS (
    ID COUNTER CONSTRAINT PK_CT_DEPARTAMENTOS PRIMARY KEY,
    EMPRESA_ID LONG NOT NULL,
    CODIGO TEXT(20) NOT NULL,
    NOMBRE TEXT(80) NOT NULL,
    ACTIVO YESNO,
    CREATED_AT DATETIME,
    UPDATED_AT DATETIME
)";
                    using (var cmd = new OleDbCommand(sql, cn)) cmd.ExecuteNonQuery();
                    TryCreateIndex(cn, "CREATE INDEX IX_CT_DEP_EMPRESA ON CT_DEPARTAMENTOS (EMPRESA_ID)");
                    TryCreateIndex(cn, "CREATE UNIQUE INDEX UX_CT_DEP_EMP_COD ON CT_DEPARTAMENTOS (EMPRESA_ID, CODIGO)");
                }

                EnsureColumn(cn, "CT_DEPARTAMENTOS", "EMPRESA_ID", "LONG");
                EnsureColumn(cn, "CT_DEPARTAMENTOS", "CODIGO", "TEXT(20)");
                EnsureColumn(cn, "CT_DEPARTAMENTOS", "NOMBRE", "TEXT(80)");
                EnsureColumn(cn, "CT_DEPARTAMENTOS", "ACTIVO", "YESNO");
                EnsureColumn(cn, "CT_DEPARTAMENTOS", "CREATED_AT", "DATETIME");
                EnsureColumn(cn, "CT_DEPARTAMENTOS", "UPDATED_AT", "DATETIME");
            }
        }

        public static DataTable GetDepartamentos(int empresaId)
        {
            Ensure();
            return DbHelper.ExecuteQuery(MDB,
                "SELECT ID, CODIGO, NOMBRE, ACTIVO FROM CT_DEPARTAMENTOS WHERE EMPRESA_ID=? ORDER BY CODIGO",
                new OleDbParameter("@E", OleDbType.Integer) { Value = empresaId }
            );
        }

        public static DataTable GetDepartamentosForCombo(int empresaId)
        {
            Ensure();
            var dt = DbHelper.ExecuteQuery(MDB,
                "SELECT ID, (CODIGO & ' - ' & NOMBRE) AS DISPLAY FROM CT_DEPARTAMENTOS WHERE EMPRESA_ID=? AND (ACTIVO=True OR ACTIVO IS NULL) ORDER BY CODIGO",
                new OleDbParameter("@E", OleDbType.Integer) { Value = empresaId }
            );

            // Añadimos "(Sin asignar)" como 0
            var dt2 = dt.Clone();
            dt2.Rows.Add(0, "(Sin asignar)");
            foreach (DataRow r in dt.Rows) dt2.ImportRow(r);
            return dt2;
        }

        public static long UpsertDepartamento(int empresaId, long id, string codigo, string nombre, bool activo)
        {
            Ensure();
            codigo = (codigo ?? "").Trim();
            nombre = (nombre ?? "").Trim();
            if (codigo.Length == 0) throw new ArgumentException("Código vacío.");
            if (nombre.Length == 0) throw new ArgumentException("Nombre vacío.");

            if (id > 0)
            {
                DbHelper.ExecuteNonQuery(MDB,
                    "UPDATE CT_DEPARTAMENTOS SET CODIGO=?, NOMBRE=?, ACTIVO=?, UPDATED_AT=? WHERE ID=? AND EMPRESA_ID=?",
                    new OleDbParameter("@C", OleDbType.VarWChar) { Value = codigo },
                    new OleDbParameter("@N", OleDbType.VarWChar) { Value = nombre },
                    new OleDbParameter("@A", OleDbType.Boolean) { Value = activo },
                    new OleDbParameter("@U", OleDbType.Date) { Value = DateTime.Now },
                    new OleDbParameter("@ID", OleDbType.Integer) { Value = (int)id },
                    new OleDbParameter("@E", OleDbType.Integer) { Value = empresaId }
                );
                return id;
            }

            DbHelper.ExecuteNonQuery(MDB,
                "INSERT INTO CT_DEPARTAMENTOS (EMPRESA_ID, CODIGO, NOMBRE, ACTIVO, CREATED_AT, UPDATED_AT) VALUES (?,?,?,?,?,?)",
                new OleDbParameter("@E", OleDbType.Integer) { Value = empresaId },
                new OleDbParameter("@C", OleDbType.VarWChar) { Value = codigo },
                new OleDbParameter("@N", OleDbType.VarWChar) { Value = nombre },
                new OleDbParameter("@A", OleDbType.Boolean) { Value = activo },
                new OleDbParameter("@CA", OleDbType.Date) { Value = DateTime.Now },
                new OleDbParameter("@UA", OleDbType.Date) { Value = DateTime.Now }
            );

            var dt = DbHelper.ExecuteQuery(MDB, "SELECT MAX(ID) AS ID FROM CT_DEPARTAMENTOS WHERE EMPRESA_ID=?", new OleDbParameter("@E", OleDbType.Integer) { Value = empresaId });
            return dt.Rows.Count > 0 ? Convert.ToInt64(dt.Rows[0]["ID"]) : 0;
        }

        public static void DeleteDepartamento(int empresaId, long id)
        {
            Ensure();

            // No borrar si está usado en apuntes
            var used = DbHelper.ExecuteScalar(MDB,
                "SELECT COUNT(*) FROM CT_APUNTES WHERE EMPRESA_ID=? AND DEPARTAMENTO_ID=?",
                new OleDbParameter("@E", OleDbType.Integer) { Value = empresaId },
                new OleDbParameter("@D", OleDbType.Integer) { Value = (int)id }
            );

            try
            {
                if (Convert.ToInt32(used) > 0)
                    throw new InvalidOperationException("El departamento está usado en apuntes y no se puede eliminar.");
            }
            catch { }

            DbHelper.ExecuteNonQuery(MDB,
                "DELETE FROM CT_DEPARTAMENTOS WHERE ID=? AND EMPRESA_ID=?",
                new OleDbParameter("@ID", OleDbType.Integer) { Value = (int)id },
                new OleDbParameter("@E", OleDbType.Integer) { Value = empresaId }
            );
        }

        private static void EnsureColumn(OleDbConnection cn, string table, string col, string ddlType)
        {
            try
            {
                var dt = cn.GetOleDbSchemaTable(OleDbSchemaGuid.Columns, new object[] { null, null, table, col });
                if (dt != null && dt.Rows.Count > 0) return;
                using (var cmd = new OleDbCommand($"ALTER TABLE [{table}] ADD [{col}] {ddlType}", cn)) cmd.ExecuteNonQuery();
            }
            catch { }
        }

        private static void TryCreateIndex(OleDbConnection cn, string createSql)
        {
            try { using (var cmd = new OleDbCommand(createSql, cn)) cmd.ExecuteNonQuery(); } catch { }
        }
    }
}