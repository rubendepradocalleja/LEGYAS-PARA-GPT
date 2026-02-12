// Archivo: Taller/Repos/OrdenesRepository.cs
// Propósito: acceso real a RORDEN (cabecera) y RORDENLI (líneas) desde V_SIRIO.accdb.
// Funciona aunque no sepamos todas las columnas: devuelve DataTable para enlazar a DataGridView.

using System;
using System.Data;
using System.Data.OleDb;
using System.Linq;

namespace LEGYAS.Taller.Repos
{
    public sealed class OrdenesRepository
    {
        private readonly LEGYAS.Data.AccessDb _db;
        private readonly LEGYAS.Data.DbSchemaReader _schema;

        public OrdenesRepository(LEGYAS.Data.AccessDb db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            _schema = new LEGYAS.Data.DbSchemaReader(_db);
        }

        public string DetectOrdenKeyColumn()
        {
            // Buscamos un campo que parezca "número de orden"
            var cols = _schema.GetColumns("RORDEN").Select(c => c.Name).ToList();

            string pick(params string[] patterns)
            {
                foreach (var p in patterns)
                {
                    var hit = cols.FirstOrDefault(n => n.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0);
                    if (!string.IsNullOrWhiteSpace(hit)) return hit;
                }
                return null;
            }

            return pick("NORDEN", "ORDEN", "OT", "NUM") ?? cols.FirstOrDefault() ?? "ID";
        }

        public DataTable GetOrdenesTop(int top = 200)
        {
            if (top < 1) top = 1;
            if (top > 2000) top = 2000;

            var key = DetectOrdenKeyColumn();
            // Ordenamos por key desc cuando sea posible (si es texto también vale)
            var sql = $"SELECT TOP {top} * FROM [RORDEN] ORDER BY [{key}] DESC";
            return _db.Query(sql);
        }

        public DataTable BuscarOrdenes(string texto, int top = 200)
        {
            texto = (texto ?? "").Trim();
            if (string.IsNullOrWhiteSpace(texto))
                return GetOrdenesTop(top);

            var key = DetectOrdenKeyColumn();

            // Access/OleDb usa parámetros posicionales (aunque pongas nombre)
            var sql = $"SELECT TOP {top} * FROM [RORDEN] WHERE [{key}] LIKE ? ORDER BY [{key}] DESC";
            return _db.Query(sql, new OleDbParameter("@p1", "%" + texto + "%"));
        }

        public DataTable GetLineasPorOrden(object nOrdenValue, int top = 2000)
        {
            if (nOrdenValue == null || nOrdenValue == DBNull.Value)
                return new DataTable();

            if (top < 1) top = 1;
            if (top > 10000) top = 10000;

            // Aquí sí sabemos el vínculo por lo que viste: L_NORDEN
            var sql = $"SELECT TOP {top} * FROM [RORDENLI] WHERE [L_NORDEN] = ? ORDER BY [L_LINEA] ASC";
            return _db.Query(sql, new OleDbParameter("@p1", nOrdenValue));
        }
    }
}
