using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.IO;

namespace LEGYAS.Import
{
    /// <summary>
    /// Importador VBSIR (Clientes + Expedientes) con MAPEO LEGADO->NUEVO.
    /// Compatible con C# 7.3 y con tu DbHelper actual:
    /// - InsertCliente(empresaId, codigo, nombre, cif, direccion, telefono, email, activo)
    /// - InsertExpediente(empresaId, clienteId, anio, numero, codigo, asunto, estado, rutaCarpeta)
    ///
    /// IMPORTANTE:
    /// - Para enlazar documentos, necesitamos un ID legado por expediente. Este importador intenta detectarlo.
    /// - Si no se puede detectar, importará el expediente pero NO guardará mapeo (y por tanto documentos no se enlazarán).
    /// </summary>
    public static class VbsirImportService
    {
        public class ImportResult
        {
            public int Empresas { get; set; }
            public int Clientes { get; set; }
            public int Expedientes { get; set; }
            public int Documentos { get; set; }
            public List<string> Log { get; } = new List<string>();
        }

        public static ImportResult ImportAll(string mdbPath)
        {
            int empresaId = DbHelper.GetEmpresaActivaIdOrThrow();
            return ImportAll(mdbPath, empresaId);
        }

        public static ImportResult ImportAll(string mdbPath, int empresaIdDestino)
        {
            if (string.IsNullOrWhiteSpace(mdbPath) || !File.Exists(mdbPath))
                throw new FileNotFoundException("No se encuentra el MDB de VBSIR.", mdbPath);

            var res = new ImportResult { Empresas = 0, Documentos = 0 };

            using (OleDbConnection cn = OpenMdb(mdbPath))
            {
                List<string> tablas = GetTables(cn);

                string tClientes = FindTable(tablas, "CLIENT");
                if (tClientes != null)
                    res.Clientes = ImportClientes(cn, tClientes, empresaIdDestino, res.Log);
                else
                    res.Log.Add("No se encontró tabla de CLIENTES.");

                string tExp = FindTable(tablas, "EXP");
                if (tExp != null)
                    res.Expedientes = ImportExpedientesConMapeo(cn, tExp, empresaIdDestino, res.Log);
                else
                    res.Log.Add("No se encontró tabla de EXPEDIENTES.");
            }

            return res;
        }

        // ==================== helpers MDB ====================

        private static OleDbConnection OpenMdb(string path)
        {
            string cs = "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + path + ";Persist Security Info=False;";
            var cn = new OleDbConnection(cs);
            cn.Open();
            return cn;
        }

        private static List<string> GetTables(OleDbConnection cn)
        {
            var list = new List<string>();
            DataTable dt = cn.GetOleDbSchemaTable(OleDbSchemaGuid.Tables, new object[] { null, null, null, "TABLE" });
            if (dt == null) return list;

            foreach (DataRow r in dt.Rows)
            {
                string name = r["TABLE_NAME"].ToString();
                if (!string.IsNullOrWhiteSpace(name))
                    list.Add(name);
            }
            return list;
        }

        private static string FindTable(List<string> tables, string contains)
        {
            foreach (string t in tables)
                if (t.IndexOf(contains, StringComparison.OrdinalIgnoreCase) >= 0)
                    return t;
            return null;
        }

        private static DataTable LoadTable(OleDbConnection cn, string table)
        {
            using (var da = new OleDbDataAdapter("SELECT * FROM [" + table + "]", cn))
            {
                var dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        private static string Col(DataTable dt, params string[] names)
        {
            // Exact
            foreach (string n in names)
                foreach (DataColumn c in dt.Columns)
                    if (string.Equals(c.ColumnName, n, StringComparison.OrdinalIgnoreCase))
                        return c.ColumnName;

            // Partial
            foreach (string n in names)
                foreach (DataColumn c in dt.Columns)
                    if (c.ColumnName.IndexOf(n, StringComparison.OrdinalIgnoreCase) >= 0)
                        return c.ColumnName;

            return null;
        }

        private static string S(DataRow r, string c)
        {
            if (c == null) return "";
            if (!r.Table.Columns.Contains(c)) return "";
            return r[c] == DBNull.Value ? "" : r[c].ToString().Trim();
        }

        private static int ToInt(string s)
        {
            int x;
            return int.TryParse((s ?? "").Trim(), out x) ? x : 0;
        }

        // ================= CLIENTES =================

        private static int ImportClientes(OleDbConnection cn, string table, int empresaId, List<string> log)
        {
            DataTable dt = LoadTable(cn, table);

            string cCodigo = Col(dt, "CODIGO", "COD", "IDCLIENTE", "ID_CLI");
            string cNombre = Col(dt, "NOMBRE", "CLIENTE", "RAZON", "RAZON_SOCIAL");
            string cCif = Col(dt, "CIF", "NIF");
            string cDir = Col(dt, "DIRECCION", "DIR", "DOMICILIO");
            string cTel = Col(dt, "TELEFONO", "TEL", "MOVIL");
            string cEmail = Col(dt, "EMAIL", "MAIL", "CORREO");
            string cActivo = Col(dt, "ACTIVO", "ACTIVA");

            int count = 0;

            foreach (DataRow r in dt.Rows)
            {
                string nombre = S(r, cNombre);
                if (string.IsNullOrWhiteSpace(nombre)) continue;

                string codigo = S(r, cCodigo);
                if (string.IsNullOrWhiteSpace(codigo))
                    codigo = (count + 1).ToString();

                string cif = S(r, cCif);
                string dir = S(r, cDir);
                string tel = S(r, cTel);
                string email = S(r, cEmail);

                bool activo = true;
                if (!string.IsNullOrWhiteSpace(cActivo))
                {
                    try { activo = Convert.ToBoolean(r[cActivo]); } catch { activo = true; }
                }

                if (DbHelper.ExisteClientePorNombreYCif(empresaId, nombre, cif))
                    continue;

                DbHelper.InsertCliente(empresaId, codigo, nombre, cif, dir, tel, email, activo);
                count++;
            }

            if (log != null) log.Add("Clientes importados: " + count);
            return count;
        }

        // ================= EXPEDIENTES + MAPEO =================

        private static int ImportExpedientesConMapeo(OleDbConnection cn, string table, int empresaId, List<string> log)
        {
            DataTable dt = LoadTable(cn, table);

            // Intentamos detectar el ID legado real del expediente en el MDB
            string cLegadoId = Col(dt, "ID", "IDEXPEDIENTE", "ID_EXP", "EXPEDIENTE_ID", "EXP_ID");
            string cNum = Col(dt, "NUMERO", "NUM", "NEXP", "N_EXP");
            string cAnio = Col(dt, "ANIO", "AÑO", "YEAR");
            string cCod = Col(dt, "CODIGO", "REF", "REFERENCIA");
            string cAsunto = Col(dt, "ASUNTO", "DESCRIPCION", "TITULO");
            string cEstado = Col(dt, "ESTADO", "CERRADO", "SITUACION");

            int clienteImport = DbHelper.GetOrCreateClienteImportacion(empresaId);
            string empresaCodigo = DbHelper.GetEmpresaCodigoById(empresaId);

            int count = 0;
            int sinMapeo = 0;

            foreach (DataRow r in dt.Rows)
            {
                int legadoId = ToInt(S(r, cLegadoId)); // 👈 YA EXISTE EN CONTEXTO (se acabó el CS0103)

                string asunto = S(r, cAsunto);
                string codigo = S(r, cCod);

                if (string.IsNullOrWhiteSpace(asunto) && string.IsNullOrWhiteSpace(codigo))
                    continue;

                int anio = ToInt(S(r, cAnio));
                if (anio <= 0) anio = DateTime.Now.Year;

                int numero = ToInt(S(r, cNum));
                if (numero <= 0) numero = DbHelper.GetSiguienteNumeroExpediente(empresaId, anio);

                if (string.IsNullOrWhiteSpace(codigo))
                    codigo = DbHelper.FormatearCodigoExpediente(anio, numero);

                string estado = "ABIERTO";
                string er = S(r, cEstado).ToUpperInvariant();
                if (er.Contains("CERR") || er == "1" || er == "TRUE")
                    estado = "CERRADO";

                string rutaCarpeta = DbHelper.CrearCarpetaExpediente(empresaCodigo, anio, numero, "IMPORTACION", asunto);

                // Evitar duplicados por unique index empresa/año/número
                if (ExisteExpediente(empresaId, anio, numero))
                    continue;

                DbHelper.InsertExpediente(empresaId, clienteImport, anio, numero, codigo, asunto, estado, rutaCarpeta);

                // Obtener el ID NUEVO SIN GetUltimoIdInsertado (no existe en tu DbHelper)
                int nuevoId = GetExpedienteIdPorEmpresaAnioNumero(empresaId, anio, numero);

                // Guardar mapeo si tenemos legadoId y nuevoId
                if (legadoId > 0 && nuevoId > 0)
                {
                    DbHelper.InsertMapExpediente(empresaId, legadoId, nuevoId);
                }
                else
                {
                    sinMapeo++;
                }

                count++;
            }

            if (log != null)
            {
                log.Add("Expedientes importados: " + count);
                if (sinMapeo > 0)
                    log.Add("⚠ Expedientes SIN mapeo legado→nuevo: " + sinMapeo + " (no se podrán enlazar documentos si el MDB no trae ID).");
            }

            return count;
        }

        private static bool ExisteExpediente(int empresaId, int anio, int numero)
        {
            DbHelper.EnsureTablaExpedientes();
            DataTable dt = DbHelper.ExecuteQuery(
                "SAMOA.MDB",
                "SELECT COUNT(*) FROM EXPEDIENTES WHERE EMPRESA_ID = ? AND ANIO = ? AND NUMERO = ?",
                new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId },
                new OleDbParameter("@ANIO", OleDbType.Integer) { Value = anio },
                new OleDbParameter("@NUMERO", OleDbType.Integer) { Value = numero }
            );
            int c = (dt.Rows.Count > 0 && dt.Rows[0][0] != DBNull.Value) ? Convert.ToInt32(dt.Rows[0][0]) : 0;
            return c > 0;
        }

        private static int GetExpedienteIdPorEmpresaAnioNumero(int empresaId, int anio, int numero)
        {
            DbHelper.EnsureTablaExpedientes();
            DataTable dt = DbHelper.ExecuteQuery(
                "SAMOA.MDB",
                "SELECT TOP 1 ID FROM EXPEDIENTES WHERE EMPRESA_ID = ? AND ANIO = ? AND NUMERO = ? ORDER BY ID DESC",
                new OleDbParameter("@EMPRESA_ID", OleDbType.Integer) { Value = empresaId },
                new OleDbParameter("@ANIO", OleDbType.Integer) { Value = anio },
                new OleDbParameter("@NUMERO", OleDbType.Integer) { Value = numero }
            );
            if (dt.Rows.Count == 0 || dt.Rows[0]["ID"] == DBNull.Value) return 0;
            return Convert.ToInt32(dt.Rows[0]["ID"]);
        }
    }
}
