using System;
using System.Collections.Generic;

namespace LEGYAS.Crud
{
    /// <summary>
    /// Registro central de pantallas CRUD.
    /// La idea: reemplazar los 100 forms "iguales" (Taller) por 1 GenericCrudForm + defs.
    /// Eso sí es "terminarlo bien": menos duplicación, más mantenimiento.
    /// </summary>
    public static class CrudRegistry
    {
        private static readonly Dictionary<string, CrudDefinition> _defs =
            new Dictionary<string, CrudDefinition>(StringComparer.OrdinalIgnoreCase);

        public static void Register(CrudDefinition def)
        {
            if (def == null) throw new ArgumentNullException(nameof(def));
            if (string.IsNullOrWhiteSpace(def.Key)) throw new ArgumentException("Key vacía.", nameof(def));
            if (string.IsNullOrWhiteSpace(def.TableName)) throw new ArgumentException("TableName vacío.", nameof(def));

            _defs[def.Key.Trim()] = def;
        }

        public static CrudDefinition Get(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) return null;
            CrudDefinition d;
            return _defs.TryGetValue(key.Trim(), out d) ? d : null;
        }

        public static IEnumerable<CrudDefinition> All() => _defs.Values;

        /// <summary>
        /// Registros iniciales: mete aquí las tablas reales que ya usáis en Taller.
        /// Empieza con 5-10 "core" y luego vas añadiendo.
        /// </summary>
        public static void RegisterDefaults()
        {
            if (_defs.Count > 0) return;

            // EJEMPLOS (cambia TableName/Title por los reales de tu BD)
            Register(new CrudDefinition { Key = "Taller.Clientes", Title = "Clientes (Taller)", TableName = "CLIENTES" });
            Register(new CrudDefinition { Key = "Taller.Vehiculos", Title = "Vehículos (Taller)", TableName = "VEHICULOS" });
            Register(new CrudDefinition { Key = "Taller.Ordenes", Title = "Órdenes de trabajo", TableName = "OT" });
        }
    }
}
