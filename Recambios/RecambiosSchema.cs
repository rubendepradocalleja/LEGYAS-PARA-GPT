// Archivo: Recambios/RecambiosSchema.cs
using System;
using System.Data;
using LEGYAS.Data;

namespace LEGYAS.Recambios
{
    /// <summary>
    /// Localiza tablas clave de Recambios sin acoplarse a un nombre único.
    /// </summary>
    public static class RecambiosSchema
    {
        public static string FindMovimientosTable(AccessDb db)
        {
            var direct = RecambiosIntrospection.FindFirstExistingTable(db,
                "RC_Movimientos", "R_Movimientos", "RECAMBIOS_MOVIMIENTOS", "MOVIMIENTOS_RECAMBIOS", "MOV_RECAMBIOS");
            if (!string.IsNullOrWhiteSpace(direct)) return direct;

            var tables = RecambiosIntrospection.GetTableNames(db);

            foreach (var t in tables)
                if (t.IndexOf("MOV", StringComparison.OrdinalIgnoreCase) >= 0 &&
                    (t.IndexOf("REC", StringComparison.OrdinalIgnoreCase) >= 0 || t.IndexOf("RECAMB", StringComparison.OrdinalIgnoreCase) >= 0))
                    return t;

            foreach (var t in tables)
                if (t.IndexOf("MOV", StringComparison.OrdinalIgnoreCase) >= 0)
                    return t;

            return null;
        }

        public static string FindArticulosTable(AccessDb db)
        {
            var direct = RecambiosIntrospection.FindFirstExistingTable(db,
                "RC_Articulos", "R_Articulos", "RECAMBIOS_ARTICULOS", "ARTICULOS_RECAMBIOS", "ART_RECAMBIOS");
            if (!string.IsNullOrWhiteSpace(direct)) return direct;

            var tables = RecambiosIntrospection.GetTableNames(db);

            foreach (var t in tables)
                if (t.IndexOf("ART", StringComparison.OrdinalIgnoreCase) >= 0 &&
                    (t.IndexOf("REC", StringComparison.OrdinalIgnoreCase) >= 0 || t.IndexOf("RECAMB", StringComparison.OrdinalIgnoreCase) >= 0))
                    return t;

            foreach (var t in tables)
                if (t.IndexOf("ARTIC", StringComparison.OrdinalIgnoreCase) >= 0)
                    return t;

            return null;
        }

        public static DataTable TryReadAll(AccessDb db, string table)
        {
            if (string.IsNullOrWhiteSpace(table)) return null;
            try { return db.Query($"SELECT * FROM {RecambiosIntrospection.Bracket(table)}"); }
            catch { return null; }
        }
    }
}
