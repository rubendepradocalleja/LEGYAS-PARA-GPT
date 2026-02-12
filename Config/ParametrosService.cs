using System;
using System.Data;
using LEGYAS.Data;

namespace LEGYAS.Config
{
    public sealed class ParametrosService
    {
        private readonly AccessDb _db;

        public ParametrosService(AccessDb db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
        }

        public void Ensure()
        {
            // tabla base
            try
            {
                _db.TryCreateTable(
                    "CREATE TABLE C_PARAMETROS (" +
                    "EMPRESA_ID LONG NOT NULL," +
                    "CLAVE TEXT(64) NOT NULL," +
                    "VALOR TEXT(255) NOT NULL," +
                    "PRIMARY KEY (EMPRESA_ID, CLAVE)" +
                    ")"
                );
            }
            catch { }

            // defaults globales
            EnsureDefault(0, "STOCK_PERMITIR_NEGATIVO", "0");
            EnsureDefault(0, "IVA_DEFECTO", "21");
            EnsureDefault(0, "SERIE_FACTURA_DEFECTO", "A");
            EnsureDefault(0, "SERIE_ALBARAN_DEFECTO", "A");

            // Series usadas por servicios nuevos
            EnsureDefault(0, "SERIE_FACTURA_DEF", "F");
            EnsureDefault(0, "SERIE_RECIBO_DEF", "R");

            // Recibos (cobros)
            EnsureDefault(0, "RECIBO_CREAR_AUTOMATICO", "1");
            EnsureDefault(0, "RECIBO_EMITIR_AUTOMATICO", "0");
            EnsureDefault(0, "RECIBO_VENCIMIENTO_DIAS", "30");
            EnsureDefault(0, "RECIBO_PLAZOS_DEF", "1");
            EnsureDefault(0, "RECIBO_PLAZOS_INTERVALO_DIAS", "30");
            EnsureDefault(0, "RECIBO_DOMICILIADO_DEF", "1");
            EnsureDefault(0, "RECIBO_BANCO_DEF", "");

            // SEPA (pain.008)
            EnsureDefault(0, "SEPA_CREDITOR_NAME", "");
            EnsureDefault(0, "SEPA_CREDITOR_IBAN", "");
            EnsureDefault(0, "SEPA_CREDITOR_BIC", "");
            EnsureDefault(0, "SEPA_CREDITOR_ID", "ES00ZZZ000000000");
            EnsureDefault(0, "SEPA_MSG_PREFIX", "LEGYAS");
            EnsureDefault(0, "SEPA_PMTINF_PREFIX", "LEGYASPMT");

            // Cuentas
            EnsureDefault(0, "CTA_CLIENTES_430", "430000");
            EnsureDefault(0, "CTA_VENTAS_PIEZAS_700", "700000");
            EnsureDefault(0, "CTA_VENTAS_MO_705", "705000");
            EnsureDefault(0, "CTA_IVA_REP_477", "477000");
            EnsureDefault(0, "CTA_IVA_SOP_472", "472000");
            EnsureDefault(0, "CTA_CAJA_570", "570000");
            EnsureDefault(0, "CTA_BANCO_572", "572000");
            EnsureDefault(0, "CTA_PROVEEDORES_400", "400000");
            EnsureDefault(0, "CTA_COMPRAS_600", "600000");

            // Recambios
            EnsureDefault(0, "RC_IVA_PCT", "21");
            EnsureDefault(0, "RC_IMPORTES_INCLUYEN_IVA", "0");
            EnsureDefault(0, "CTA_EXISTENCIAS_300", "300000");
            EnsureDefault(0, "CTA_VAR_EXIST_610", "610000");
            EnsureDefault(0, "CTA_PUENTE_999", "999000");
            // Datos impresión factura (formato VBSIR)
            EnsureDefault(0, "EMPRESA_DIRECCION", "");
            EnsureDefault(0, "EMPRESA_CP", "");
            EnsureDefault(0, "EMPRESA_POBLACION", "");
            EnsureDefault(0, "EMPRESA_PROVINCIA", "");
            EnsureDefault(0, "EMPRESA_TELEFONO", "");
            EnsureDefault(0, "EMPRESA_EMAIL", "");
            EnsureDefault(0, "EMPRESA_WEB", "");
            EnsureDefault(0, "EMPRESA_LOGO_PATH", "");      // ruta a logo (png/jpg)
            EnsureDefault(0, "FACTURA_FOOTER_1", "");
            EnsureDefault(0, "FACTURA_FOOTER_2", "");
            EnsureDefault(0, "FACTURA_NOTA_LEGAL", "");
        }

        // ✅ COMPAT: ParametrosForm.cs usa GetAll()
        public DataTable GetAll()
        {
            var emp = AppState.EmpresaId > 0 ? AppState.EmpresaId : 0;
            return GetAll(emp);
        }
        // COMPAT: algunos forms antiguos llaman SetString(...)
        public void SetString(int empresaId, string clave, string valor)
        {
            Set(empresaId, clave, valor);
        }

        // ✅ devuelve global(0) + empresa seleccionada
        public DataTable GetAll(int empresaId)
        {
            Ensure();

            try
            {
                return _db.Query(
                    "SELECT EMPRESA_ID AS EmpresaId, CLAVE AS Clave, VALOR AS Valor " +
                    "FROM C_PARAMETROS WHERE EMPRESA_ID=? OR EMPRESA_ID=0 " +
                    "ORDER BY CLAVE, EMPRESA_ID DESC",
                    AccessDb.P("@p1", empresaId)
                );
            }
            catch
            {
                var dt = new DataTable();
                dt.Columns.Add("EmpresaId", typeof(long));
                dt.Columns.Add("Clave", typeof(string));
                dt.Columns.Add("Valor", typeof(string));
                return dt;
            }
        }

        public string GetString(int empresaId, string clave, string fallback = "")
        {
            var v = GetRaw(empresaId, clave);
            if (v != null) return v;

            if (empresaId != 0)
            {
                v = GetRaw(0, clave);
                if (v != null) return v;
            }

            return fallback ?? "";
        }

        public bool GetBool(int empresaId, string clave, bool fallback = false)
        {
            var s = (GetString(empresaId, clave, null) ?? "").Trim();
            if (string.IsNullOrWhiteSpace(s)) return fallback;

            if (s == "1") return true;
            if (s == "0") return false;

            if (string.Equals(s, "true", StringComparison.OrdinalIgnoreCase)) return true;
            if (string.Equals(s, "false", StringComparison.OrdinalIgnoreCase)) return false;
            if (string.Equals(s, "si", StringComparison.OrdinalIgnoreCase)) return true;
            if (string.Equals(s, "no", StringComparison.OrdinalIgnoreCase)) return false;

            return fallback;
        }

        public int GetInt(int empresaId, string clave, int fallback = 0)
        {
            int n;
            return int.TryParse(GetString(empresaId, clave, null), out n) ? n : fallback;
        }

        public decimal GetDecimal(int empresaId, string clave, decimal fallback = 0m)
        {
            decimal n;
            return decimal.TryParse(GetString(empresaId, clave, null), out n) ? n : fallback;
        }

        public void Set(int empresaId, string clave, string valor)
        {
            if (clave == null) throw new ArgumentNullException(nameof(clave));
            if (valor == null) valor = "";

            Ensure();

            var exists = _db.ExecuteScalar(
                "SELECT COUNT(*) FROM C_PARAMETROS WHERE EMPRESA_ID=? AND CLAVE=?",
                AccessDb.P("@p1", empresaId),
                AccessDb.P("@p2", clave)
            );

            var n = 0;
            int.TryParse(Convert.ToString(exists), out n);

            if (n > 0)
            {
                _db.ExecuteNonQuery(
                    "UPDATE C_PARAMETROS SET VALOR=? WHERE EMPRESA_ID=? AND CLAVE=?",
                    AccessDb.P("@p1", valor),
                    AccessDb.P("@p2", empresaId),
                    AccessDb.P("@p3", clave)
                );
            }
            else
            {
                _db.ExecuteNonQuery(
                    "INSERT INTO C_PARAMETROS (EMPRESA_ID, CLAVE, VALOR) VALUES (?,?,?)",
                    AccessDb.P("@p1", empresaId),
                    AccessDb.P("@p2", clave),
                    AccessDb.P("@p3", valor)
                );
            }
        }

        private string GetRaw(int empresaId, string clave)
        {
            try
            {
                var dt = _db.Query(
                    "SELECT VALOR FROM C_PARAMETROS WHERE EMPRESA_ID=? AND CLAVE=?",
                    AccessDb.P("@p1", empresaId),
                    AccessDb.P("@p2", clave)
                );

                if (dt.Rows.Count == 0) return null;
                var o = dt.Rows[0]["VALOR"];
                if (o == null || o == DBNull.Value) return null;
                return Convert.ToString(o);
            }
            catch { return null; }
        }

        private void EnsureDefault(int empresaId, string clave, string valor)
        {
            try
            {
                var dt = _db.Query(
                    "SELECT COUNT(*) AS N FROM C_PARAMETROS WHERE EMPRESA_ID=? AND CLAVE=?",
                    AccessDb.P("@p1", empresaId),
                    AccessDb.P("@p2", clave)
                );

                var n = 0;
                if (dt.Rows.Count > 0 && dt.Rows[0]["N"] != DBNull.Value)
                    int.TryParse(Convert.ToString(dt.Rows[0]["N"]), out n);

                if (n <= 0)
                {
                    _db.ExecuteNonQuery(
                        "INSERT INTO C_PARAMETROS (EMPRESA_ID, CLAVE, VALOR) VALUES (?,?,?)",
                        AccessDb.P("@p1", empresaId),
                        AccessDb.P("@p2", clave),
                        AccessDb.P("@p3", valor)
                    );
                }
            }
            catch { }
        }
    }
}
