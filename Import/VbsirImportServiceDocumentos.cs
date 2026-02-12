using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.IO;

namespace LEGYAS.Import
{
    /// <summary>
    /// Importación de DOCUMENTOS desde MDB VBSIR.
    /// Compatible con C# 7.3 (sin "using var").
    ///
    /// Requisitos:
    /// - Debe existir mapeo en MAP_EXPEDIENTES: (EMPRESA_ID, LEGADO_ID, NUEVO_ID)
    /// - DbHelper debe tener: GetExpedienteNuevoDesdeLegado(empresaId, legadoId)
    /// - DbHelper debe tener: InsertDocumento(int expedienteId, string nombre, string ruta, string tipo, string notas)
    ///   (según el error de compilación que te salió).
    /// </summary>
    public static class VbsirImportServiceDocumentos
    {
        public static int ImportarDocumentos(string mdbPath, int empresaId, List<string> log)
        {
            if (string.IsNullOrWhiteSpace(mdbPath) || !File.Exists(mdbPath))
                throw new FileNotFoundException("No se encuentra el MDB de VBSIR.", mdbPath);

            int imported = 0;

            using (OleDbConnection cn = OpenMdb(mdbPath))
            {
                List<string> tablas = GetTables(cn);

                // Detectar tabla de documentos (heurística)
                string tDocs = FindTable(tablas, "DOC");
                if (tDocs == null)
                {
                    if (log != null) log.Add("No se encontró tabla de DOCUMENTOS (busqué 'DOC').");
                    return 0;
                }

                DataTable dt = LoadTable(cn, tDocs);

                string cExp = Col(dt, "IDEXPEDIENTE", "EXPEDIENTE", "ID_EXP", "EXP_ID", "IDEXP");
                string cRuta = Col(dt, "RUTA", "PATH", "ARCHIVO", "FICHERO", "FILE");
                string cNombre = Col(dt, "NOMBRE", "TITULO", "DESCRIPCION", "DOC");
                string cFecha = Col(dt, "FECHA", "ALTA", "FECHA_ALTA");
                string cTipo = Col(dt, "TIPO", "CLASE", "EXTENSION");
                string cNotas = Col(dt, "NOTAS", "OBS", "OBSERVACIONES");

                foreach (DataRow r in dt.Rows)
                {
                    int legadoId = ToInt(S(r, cExp));
                    if (legadoId <= 0) continue;

                    int nuevoExpId = DbHelper.GetExpedienteNuevoDesdeLegado(empresaId, legadoId);
                    if (nuevoExpId <= 0) continue;

                    string rutaOrigen = S(r, cRuta);
                    if (string.IsNullOrWhiteSpace(rutaOrigen)) continue;

                    // Si la ruta viene relativa, no podemos adivinar. Se omite.
                    if (!File.Exists(rutaOrigen))
                        continue;

                    string nombre = S(r, cNombre);
                    if (string.IsNullOrWhiteSpace(nombre))
                        nombre = Path.GetFileName(rutaOrigen);

                    string tipo = S(r, cTipo);
                    if (string.IsNullOrWhiteSpace(tipo))
                        tipo = Path.GetExtension(rutaOrigen);

                    string notas = S(r, cNotas);

                    DateTime fecha = ToDate(S(r, cFecha), DateTime.Now);

                    // Copiar físicamente el fichero al expediente (sin depender de DbHelper.CopiarDocumentoExpediente)
                    string rutaDestino = CopyToExpedienteFolder(nuevoExpId, rutaOrigen);

                    // Insertar registro en la BD (firma real que te exige el compilador: (int,string,string,string,string))
                    DbHelper.InsertDocumento(nuevoExpId, nombre, rutaDestino, tipo, notas);

                    imported++;
                }
            }

            if (log != null) log.Add("Documentos importados: " + imported);
            return imported;
        }

        // ==================== Copia física ====================

        private static string CopyToExpedienteFolder(int expedienteId, string rutaOrigen)
        {
            string rutaCarpeta = GetRutaCarpetaExpediente(expedienteId);

            if (string.IsNullOrWhiteSpace(rutaCarpeta))
                throw new Exception("El expediente " + expedienteId + " no tiene ruta de carpeta.");

            // Subcarpeta Documentos
            string destDir = Path.Combine(rutaCarpeta, "Documentos");
            if (!Directory.Exists(destDir))
                Directory.CreateDirectory(destDir);

            string fileName = Path.GetFileName(rutaOrigen);
            string destPath = Path.Combine(destDir, fileName);

            // Evitar sobrescrituras: añade sufijo si existe
            if (File.Exists(destPath))
            {
                string name = Path.GetFileNameWithoutExtension(fileName);
                string ext = Path.GetExtension(fileName);
                int i = 2;
                while (File.Exists(destPath))
                {
                    destPath = Path.Combine(destDir, name + "_" + i + ext);
                    i++;
                }
            }

            File.Copy(rutaOrigen, destPath, false);
            return destPath;
        }

        private static string GetRutaCarpetaExpediente(int expedienteId)
        {
            DbHelper.EnsureTablaExpedientes();

            // En tu esquema el campo se llama RUTA_CARPETA (lo vimos cuando creamos carpetas)
            DataTable dt = DbHelper.ExecuteQuery(
                "SAMOA.MDB",
                "SELECT RUTA_CARPETA FROM EXPEDIENTES WHERE ID = ?",
                new OleDbParameter("@ID", OleDbType.Integer) { Value = expedienteId }
            );

            if (dt.Rows.Count == 0) return null;
            if (dt.Rows[0]["RUTA_CARPETA"] == DBNull.Value) return null;
            return dt.Rows[0]["RUTA_CARPETA"].ToString();
        }

        // ==================== MDB helpers ====================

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
            {
                foreach (DataColumn c in dt.Columns)
                    if (string.Equals(c.ColumnName, n, StringComparison.OrdinalIgnoreCase))
                        return c.ColumnName;
            }
            // Partial
            foreach (string n in names)
            {
                foreach (DataColumn c in dt.Columns)
                    if (c.ColumnName.IndexOf(n, StringComparison.OrdinalIgnoreCase) >= 0)
                        return c.ColumnName;
            }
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

        private static DateTime ToDate(string s, DateTime def)
        {
            DateTime d;
            return DateTime.TryParse((s ?? "").Trim(), out d) ? d : def;
        }
    }
}
