// ContabilidadService.cs
using System;
using System.Data;
using System.Data.OleDb;

namespace LEGYAS
{
    /// <summary>
    /// Motor contable (base).
    /// - Asegura tablas contables
    /// - Diario (consulta) + Plan de cuentas + IVA + regenerar saldos
    /// - Asientos manuales (cabecera + apuntes)
    ///
    /// IMPORTANTE:
    /// - Access SQL NO garantiza NZ() desde OleDb; usamos IIF(IsNull(x),...,x)
    /// - ADD-ONLY: no rompe legacy, solo añade columnas si faltan.
    /// </summary>
    public static class ContabilidadService
    {
        private const string MDB = "SAMOA.MDB";

        // ==========
        // Bootstrap
        // ==========
        public static void Ensure(int empresaId)
        {
            DbHelper.EnsureTablasContabilidad();
            EnsureSchemaAddons();
        }

        private static void EnsureSchemaAddons()
        {
            // PLAN CUENTAS: acumulados
            EnsureColumn("CT_PLAN_CUENTAS", "DEBE_ACUM", "CURRENCY");
            EnsureColumn("CT_PLAN_CUENTAS", "HABER_ACUM", "CURRENCY");
            EnsureColumn("CT_PLAN_CUENTAS", "SALDO", "CURRENCY");

            // APUNTES: datos IVA / enlace proveedor / factura
            EnsureColumn("CT_APUNTES", "PROVEEDOR_ID", "LONG");
            EnsureColumn("CT_APUNTES", "FACTURA_ID", "LONG");
            EnsureColumn("CT_APUNTES", "BASE_IMP", "CURRENCY");
            EnsureColumn("CT_APUNTES", "TIPO_IVA", "DOUBLE");
            EnsureColumn("CT_APUNTES", "CUOTA_IVA", "CURRENCY");
            EnsureColumn("CT_APUNTES", "CUENTA_NOMBRE", "TEXT(255)");


// APUNTES: fecha (se usa para informes) + departamento (análisis por área)
EnsureColumn("CT_APUNTES", "FECHA", "DATETIME");
EnsureColumn("CT_APUNTES", "DEPARTAMENTO_ID", "LONG");

// Departamentos (tabla maestra)
LEGYAS.Contabilidad.DepartamentosService.Ensure();

// Índices (best-effort, no rompe si ya existen)
TryCreateIndex("CREATE INDEX IX_CT_APUNTES_FECHA ON CT_APUNTES (FECHA)");
TryCreateIndex("CREATE INDEX IX_CT_APUNTES_DEP ON CT_APUNTES (DEPARTAMENTO_ID)");

            // ASIENTOS: inmutabilidad (antifraude base)
            EnsureColumn("CT_ASIENTOS", "CONFIRMADO", "YESNO");
            EnsureColumn("CT_ASIENTOS", "CONFIRMADO_EN", "DATETIME");
        }

        private static void EnsureColumn(string table, string col, string ddlType)
        {
            using (var cn = DbHelper.OpenConnection(MDB))
            {
                var dt = cn.GetOleDbSchemaTable(OleDbSchemaGuid.Columns, new object[] { null, null, table, col });
                if (dt != null && dt.Rows.Count > 0) return;

                using (var cmd = new OleDbCommand($"ALTER TABLE [{table}] ADD COLUMN [{col}] {ddlType}", cn))
                    cmd.ExecuteNonQuery();
            }
        }
        private static void TryCreateIndex(string ddl)
        {
            if (string.IsNullOrWhiteSpace(ddl)) return;
            try
            {
                using (var cn = DbHelper.OpenConnection(MDB))
                using (var cmd = new OleDbCommand(ddl, cn))
                    cmd.ExecuteNonQuery();
            }
            catch { }
        }


        // ==========
        // Diario
        // ==========
        public static DataTable GetDiario(int empresaId, DateTime desde, DateTime hasta, string buscar)
        {
            Ensure(empresaId);

            buscar = (buscar ?? "").Trim();

            string sql =
                "SELECT A.ID AS ASIENTO_ID, A.FECHA, A.NUMERO, A.CONCEPTO, IIF(IsNull(A.CONFIRMADO),False,A.CONFIRMADO) AS CONFIRMADO, " +
                "P.ID AS APUNTE_ID, P.CUENTA_CODIGO, P.CUENTA_NOMBRE, P.DEBE, P.HABER, " +
                "P.CLIENTE_ID, P.PROVEEDOR_ID, P.FACTURA_ID, P.BASE_IMP, P.TIPO_IVA, P.CUOTA_IVA " +
                "FROM CT_ASIENTOS AS A " +
                "INNER JOIN CT_APUNTES AS P ON P.ASIENTO_ID = A.ID " +
                "WHERE A.EMPRESA_ID=? AND A.FECHA>=? AND A.FECHA<=? ";

            var prms = new System.Collections.Generic.List<OleDbParameter>
            {
                new OleDbParameter("@EMPRESA_ID", OleDbType.Integer){ Value = empresaId },
                new OleDbParameter("@DESDE", OleDbType.Date){ Value = desde.Date },
                new OleDbParameter("@HASTA", OleDbType.Date){ Value = hasta.Date.AddDays(1).AddTicks(-1) }
            };

            if (!string.IsNullOrWhiteSpace(buscar))
            {
                sql += "AND (UCASE(IIF(IsNull(A.CONCEPTO),'',A.CONCEPTO)) LIKE ? " +
                       "OR UCASE(IIF(IsNull(P.CUENTA_CODIGO),'',P.CUENTA_CODIGO)) LIKE ? " +
                       "OR UCASE(IIF(IsNull(P.CUENTA_NOMBRE),'',P.CUENTA_NOMBRE)) LIKE ?) ";

                string like = "%" + buscar.ToUpperInvariant().Replace("%", "").Replace("*", "") + "%";
                prms.Add(new OleDbParameter("@B1", OleDbType.VarWChar) { Value = like });
                prms.Add(new OleDbParameter("@B2", OleDbType.VarWChar) { Value = like });
                prms.Add(new OleDbParameter("@B3", OleDbType.VarWChar) { Value = like });
            }

            sql += "ORDER BY A.FECHA DESC, A.NUMERO DESC, P.ID ASC";

            return DbHelper.ExecuteQuery(MDB, sql, prms.ToArray());
        }

        // =========================
        // PLAN DE CUENTAS
        // =========================
        public static DataTable GetPlanCuentas(int empresaId, string buscar)
        {
            Ensure(empresaId);

            buscar = (buscar ?? "").Trim();

            string sql =
                "SELECT ID, CODIGO, NOMBRE, TIPO, ACTIVA, DEBE_ACUM, HABER_ACUM, SALDO " +
                "FROM CT_PLAN_CUENTAS WHERE EMPRESA_ID=? ";

            var prms = new System.Collections.Generic.List<OleDbParameter>
            {
                new OleDbParameter("@EMPRESA_ID", OleDbType.Integer){ Value = empresaId }
            };

            if (!string.IsNullOrWhiteSpace(buscar))
            {
                sql += "AND (UCASE(IIF(IsNull(CODIGO),'',CODIGO)) LIKE ? OR UCASE(IIF(IsNull(NOMBRE),'',NOMBRE)) LIKE ?) ";
                string like = "%" + buscar.ToUpperInvariant().Replace("%", "").Replace("*", "") + "%";
                prms.Add(new OleDbParameter("@B1", OleDbType.VarWChar) { Value = like });
                prms.Add(new OleDbParameter("@B2", OleDbType.VarWChar) { Value = like });
            }

            sql += "ORDER BY CODIGO";

            return DbHelper.ExecuteQuery(MDB, sql, prms.ToArray());
        }

        // =========================
        // Regenerar saldos
        // =========================
        public static void RegenerarSaldos(int empresaId)
        {
            Ensure(empresaId);

            // Reset
            DbHelper.ExecuteNonQuery(MDB,
                "UPDATE CT_PLAN_CUENTAS SET DEBE_ACUM=0, HABER_ACUM=0, SALDO=0 WHERE EMPRESA_ID=?",
                new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId });

            // Aggregate
            string sqlAgg =
                "SELECT CUENTA_CODIGO, SUM(IIF(IsNull(DEBE),0,DEBE)) AS SDEBE, SUM(IIF(IsNull(HABER),0,HABER)) AS SHABER " +
                "FROM CT_APUNTES WHERE EMPRESA_ID=? GROUP BY CUENTA_CODIGO";

            var dt = DbHelper.ExecuteQuery(MDB, sqlAgg,
                new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId });

            foreach (DataRow r in dt.Rows)
            {
                string codigo = Convert.ToString(r["CUENTA_CODIGO"] ?? "") ?? "";
                decimal debe = r["SDEBE"] == DBNull.Value ? 0m : Convert.ToDecimal(r["SDEBE"]);
                decimal haber = r["SHABER"] == DBNull.Value ? 0m : Convert.ToDecimal(r["SHABER"]);
                decimal saldo = debe - haber;

                DbHelper.ExecuteNonQuery(MDB,
                    "UPDATE CT_PLAN_CUENTAS SET DEBE_ACUM=?, HABER_ACUM=?, SALDO=? WHERE EMPRESA_ID=? AND CODIGO=?",
                    new OleDbParameter("@DEBE", OleDbType.Currency) { Value = debe },
                    new OleDbParameter("@HABER", OleDbType.Currency) { Value = haber },
                    new OleDbParameter("@SALDO", OleDbType.Currency) { Value = saldo },
                    new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId },
                    new OleDbParameter("@COD", OleDbType.VarWChar) { Value = codigo }
                );
            }
        }

        // =========================
        // IVA
        // =========================
        public static DataTable GetIvaRepercutido(int empresaId, DateTime desde, DateTime hasta)
        {
            Ensure(empresaId);

            string sql =
                "SELECT P.TIPO_IVA, " +
                "SUM(IIF(IsNull(P.BASE_IMP),0,P.BASE_IMP)) AS BASE, " +
                "SUM(IIF(IsNull(P.CUOTA_IVA),0,P.CUOTA_IVA)) AS CUOTA " +
                "FROM CT_ASIENTOS AS A " +
                "INNER JOIN CT_APUNTES AS P ON P.ASIENTO_ID = A.ID " +
                "WHERE A.EMPRESA_ID=? AND A.FECHA>=? AND A.FECHA<=? " +
                "AND IIF(IsNull(P.CUOTA_IVA),0,P.CUOTA_IVA)<>0 " +
                "AND (P.CUENTA_CODIGO LIKE '477%' OR P.CUENTA_CODIGO LIKE '477*') " +
                "GROUP BY P.TIPO_IVA ORDER BY P.TIPO_IVA";

            return DbHelper.ExecuteQuery(MDB, sql,
                new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId },
                new OleDbParameter("@DESDE", OleDbType.Date) { Value = desde.Date },
                new OleDbParameter("@HASTA", OleDbType.Date) { Value = hasta.Date.AddDays(1).AddTicks(-1) }
            );
        }

        public static DataTable GetIvaSoportado(int empresaId, DateTime desde, DateTime hasta)
        {
            Ensure(empresaId);

            string sql =
                "SELECT P.TIPO_IVA, " +
                "SUM(IIF(IsNull(P.BASE_IMP),0,P.BASE_IMP)) AS BASE, " +
                "SUM(IIF(IsNull(P.CUOTA_IVA),0,P.CUOTA_IVA)) AS CUOTA " +
                "FROM CT_ASIENTOS AS A " +
                "INNER JOIN CT_APUNTES AS P ON P.ASIENTO_ID = A.ID " +
                "WHERE A.EMPRESA_ID=? AND A.FECHA>=? AND A.FECHA<=? " +
                "AND IIF(IsNull(P.CUOTA_IVA),0,P.CUOTA_IVA)<>0 " +
                "AND (P.CUENTA_CODIGO LIKE '472%' OR P.CUENTA_CODIGO LIKE '472*') " +
                "GROUP BY P.TIPO_IVA ORDER BY P.TIPO_IVA";

            return DbHelper.ExecuteQuery(MDB, sql,
                new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId },
                new OleDbParameter("@DESDE", OleDbType.Date) { Value = desde.Date },
                new OleDbParameter("@HASTA", OleDbType.Date) { Value = hasta.Date.AddDays(1).AddTicks(-1) }
            );
        }

        public enum LibroIvaFiltro
        {
            Ambos = 0,
            Repercutido = 1,
            Soportado = 2
        }

        public static DataTable GetLibroIva(int empresaId, DateTime desde, DateTime hasta, LibroIvaFiltro filtro)
        {
            Ensure(empresaId);

            // Devolvemos un DataTable con columna LIBRO para poder filtrar/agrupaar en UI:
            // - "REPER" (477...)
            // - "SOPOR" (472...)
            var dt = new DataTable();
            dt.Columns.Add("LIBRO", typeof(string));
            dt.Columns.Add("TIPO_IVA", typeof(double));
            dt.Columns.Add("BASE", typeof(decimal));
            dt.Columns.Add("CUOTA", typeof(decimal));

            void Merge(string libro, DataTable src)
            {
                foreach (DataRow r in src.Rows)
                {
                    var nr = dt.NewRow();
                    nr["LIBRO"] = libro;
                    nr["TIPO_IVA"] = r["TIPO_IVA"];
                    nr["BASE"] = r["BASE"];
                    nr["CUOTA"] = r["CUOTA"];
                    dt.Rows.Add(nr);
                }
            }

            if (filtro == LibroIvaFiltro.Ambos || filtro == LibroIvaFiltro.Repercutido)
                Merge("REPER", GetIvaRepercutido(empresaId, desde, hasta));

            if (filtro == LibroIvaFiltro.Ambos || filtro == LibroIvaFiltro.Soportado)
                Merge("SOPOR", GetIvaSoportado(empresaId, desde, hasta));

            return dt;
        }


        // =========================
        // Asientos manuales este es el motor contable "base" para asientos manuales, que se pueden usar para cualquier asiento no generado por facturas (regularizaciones, ajustes, etc).
        // =========================
        public static long CrearAsientoManual(int empresaId, DateTime fecha, string concepto, string v, bool confirmar = false)
        {
            Ensure(empresaId);

            if (string.IsNullOrWhiteSpace(concepto))
                concepto = "Asiento manual";

            long numero = DbHelper.GetNextNumeroSerie(empresaId, "ASIENTO", "A");

            DbHelper.ExecuteNonQuery(MDB,
                "INSERT INTO CT_ASIENTOS (EMPRESA_ID, FECHA, NUMERO, CONCEPTO, ORIGEN_TIPO, ORIGEN_ID, USUARIO, CREADO_EN, CONFIRMADO, CONFIRMADO_EN) " +
                "VALUES (?,?,?,?,?,?,?,?,?,?)",
                new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId },
                new OleDbParameter("@FECHA", OleDbType.Date) { Value = fecha.Date },
                new OleDbParameter("@NUMERO", OleDbType.Integer) { Value = (int)numero },
                new OleDbParameter("@CONCEPTO", OleDbType.VarWChar) { Value = concepto },
                new OleDbParameter("@ORIGEN_TIPO", OleDbType.VarWChar) { Value = "MANUAL" },
                new OleDbParameter("@ORIGEN_ID", OleDbType.Integer) { Value = 0 },
                new OleDbParameter("@USUARIO", OleDbType.VarWChar) { Value = Environment.UserName ?? "" },
                new OleDbParameter("@CREADO_EN", OleDbType.Date) { Value = DateTime.Now },
                new OleDbParameter("@CONFIRMADO", OleDbType.Boolean) { Value = confirmar },
                new OleDbParameter("@CONFIRMADO_EN", OleDbType.Date) { Value = confirmar ? (object)DateTime.Now : DBNull.Value }
            );

            var dt = DbHelper.ExecuteQuery(MDB, "SELECT @@IDENTITY AS ID");
            return Convert.ToInt64(dt.Rows[0]["ID"]);
        }


        public static void AddApunte(int empresaId, long asientoId, DateTime fecha,
            string cuentaCodigo, string cuentaNombre, decimal debe, decimal haber,
            long? clienteId, long? proveedorId, long? facturaId, decimal? baseImp, double? tipoIva, decimal? cuotaIva,
            long? departamentoId = null)
        {
            Ensure(empresaId);

            DbHelper.ExecuteNonQuery(MDB,
                "INSERT INTO CT_APUNTES (ASIENTO_ID, EMPRESA_ID, FECHA, DEPARTAMENTO_ID, CUENTA_CODIGO, CUENTA_NOMBRE, DEBE, HABER, CLIENTE_ID, PROVEEDOR_ID, FACTURA_ID, BASE_IMP, TIPO_IVA, CUOTA_IVA) " +
                "VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?)",
                new OleDbParameter("@ASIENTO_ID", OleDbType.Integer) { Value = (int)asientoId },
                new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId },
                new OleDbParameter("@FECHA", OleDbType.Date) { Value = fecha.Date },
                new OleDbParameter("@DEPARTAMENTO_ID", OleDbType.Integer) { Value = (departamentoId.HasValue && departamentoId.Value > 0) ? (object)(int)departamentoId.Value : DBNull.Value },
                new OleDbParameter("@CUENTA", OleDbType.VarWChar) { Value = cuentaCodigo ?? "" },
                new OleDbParameter("@NOMBRE", OleDbType.VarWChar) { Value = cuentaNombre ?? "" },
                new OleDbParameter("@DEBE", OleDbType.Currency) { Value = debe },
                new OleDbParameter("@HABER", OleDbType.Currency) { Value = haber },
                new OleDbParameter("@CLIENTE_ID", OleDbType.Integer) { Value = clienteId.HasValue ? (object)(int)clienteId.Value : DBNull.Value },
                new OleDbParameter("@PROVEEDOR_ID", OleDbType.Integer) { Value = proveedorId.HasValue ? (object)(int)proveedorId.Value : DBNull.Value },
                new OleDbParameter("@FACTURA_ID", OleDbType.Integer) { Value = facturaId.HasValue ? (object)(int)facturaId.Value : DBNull.Value },
                new OleDbParameter("@BASE", OleDbType.Currency) { Value = baseImp.HasValue ? (object)baseImp.Value : DBNull.Value },
                new OleDbParameter("@TIPO_IVA", OleDbType.Double) { Value = tipoIva.HasValue ? (object)tipoIva.Value : DBNull.Value },
                new OleDbParameter("@CUOTA", OleDbType.Currency) { Value = cuotaIva.HasValue ? (object)cuotaIva.Value : DBNull.Value }
            );
        }
    }
}
