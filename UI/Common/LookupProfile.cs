using System;

namespace LEGYAS.UI.Common
{
    /// <summary>
    /// Perfil de selección (lookup): describe cómo seleccionar registros de una entidad
    /// sin hardcodear nombres de tablas/columnas.
    /// Se resuelve dinámicamente con SchemaInspector.
    /// C# 7.3 compatible.
    /// </summary>
    public sealed class LookupProfile
    {
        /// <summary>Título del selector.</summary>
        public string Title { get; set; }

        /// <summary>Nombre de tabla destino.</summary>
        public string Table { get; set; }

        /// <summary>Nombre de la columna PK (ID) a devolver.</summary>
        public string PrimaryKey { get; set; }

        /// <summary>Columna por la que ordenar (si null, se usa PK).</summary>
        public string OrderBy { get; set; }

        /// <summary>Columnas a usar para la búsqueda LIKE (si vacío, se usa PK).</summary>
        public string[] SearchColumns { get; set; }

        public LookupProfile()
        {
            SearchColumns = new string[0];
        }

        public override string ToString()
        {
            return $"{Title} ({Table})";
        }
    }
}
