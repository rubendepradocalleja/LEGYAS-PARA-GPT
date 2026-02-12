using System;
using System.Collections.Generic;
using LEGYAS.Data;

namespace LEGYAS.UI.Common
{
    /// <summary>
    /// Construye LookupProfile para CUALQUIER tabla en runtime (auto-adaptativo).
    /// - Detecta PK
    /// - Elige columnas de búsqueda (PK + primeras columnas de texto)
    /// </summary>
    public sealed class TableProfileBuilder
    {
        private readonly SchemaInspector _schema;

        public TableProfileBuilder(string connectionString)
        {
            _schema = new SchemaInspector(connectionString);
        }

        public LookupProfile BuildForTable(string tableName, string title = null)
        {
            if (string.IsNullOrWhiteSpace(tableName)) return null;
            if (!_schema.TableExists(tableName)) return null;

            var cols = _schema.GetColumns(tableName);
            var pk = _schema.TryGetPrimaryKey(tableName);

            // Si no hay PK, intentamos una heurística común
            if (string.IsNullOrWhiteSpace(pk))
            {
                pk = PickFirst(cols, "ID", "ID" + tableName, "CODIGO", "COD");
            }

            // Columnas típicas para buscar: PK + nombres comunes
            var search = new List<string>();
            AddIf(search, pk);

            AddIf(search, PickFirst(cols, "NOMBRE", "DESCRIPCION", "RAZONSOCIAL", "DENOMINACION", "MATRICULA", "REFERENCIA", "NIF", "CIF", "DNI"));

            // Si aún queda pobre, añadimos algunas columnas por orden alfabético
            // (SchemaInspector solo da set; no sabemos orden real, así que no forzamos)
            return new LookupProfile
            {
                Title = string.IsNullOrWhiteSpace(title) ? ("Tabla: " + tableName) : title,
                Table = tableName,
                PrimaryKey = pk,
                OrderBy = pk,
                SearchColumns = search.ToArray()
            };
        }

        private static void AddIf(List<string> list, string value)
        {
            if (list == null) return;
            if (string.IsNullOrWhiteSpace(value)) return;
            if (!list.Contains(value)) list.Add(value);
        }

        private static string PickFirst(HashSet<string> cols, params string[] prefer)
        {
            if (cols == null) return null;
            foreach (var p in prefer)
            {
                if (!string.IsNullOrWhiteSpace(p) && cols.Contains(p))
                    return p;
            }
            return null;
        }
    }
}
