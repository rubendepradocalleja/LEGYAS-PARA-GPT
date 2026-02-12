using System;
using System.Data;
using LEGYAS.Data;

namespace LEGYAS.Recambios
{
    /// <summary>
    /// Construye el informe de inventario (diferencias + valoración) desde R_Inventarios/R_InventarioLineas.
    /// No aplica stock ni modifica datos: solo lectura.
    /// </summary>
    public static class RecambiosInventarioReportService
    {
        public static DataRow LoadHeaderOrNull(AccessDb db, long inventarioId)
        {
            try
            {
                var cab = db.Query("SELECT * FROM R_Inventarios WHERE Id=?", AccessDb.P("@p1", inventarioId));
                if (cab.Rows.Count > 0) return cab.Rows[0];
            }
            catch { }
            return null;
        }

        public static DataTable BuildReport(AccessDb db, long inventarioId)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));

            // Base: lineas del inventario, best-effort con joins.
            DataTable dt;
            try
            {
                dt = db.Query(
                    "SELECT " +
                    "L.ArticuloId, " +
                    "Nz(A.Codigo,'') AS Codigo, " +
                    "Nz(C.Ubicacion,'') AS Ubicacion, " +
                    "Nz(L.Descripcion,'') AS Descripcion, " +
                    "Nz(L.CantidadSistema,0) AS CantidadSistema, " +
                    "Nz(L.CantidadConteo,0) AS CantidadConteo, " +
                    "Nz(L.Diferencia,0) AS Diferencia, " +
                    "Nz(L.CosteUnit,0) AS CosteUnit " +
                    "FROM (R_InventarioLineas AS L " +
                    "LEFT JOIN R_Articulos AS A ON L.ArticuloId=A.Id) " +
                    "LEFT JOIN R_ArticulosCfg AS C ON L.ArticuloId=C.ArticuloId " +
                    "WHERE L.InventarioId=? " +
                    "ORDER BY L.Orden, L.Id",
                    AccessDb.P("@p1", inventarioId));
            }
            catch
            {
                // Fallback sin joins (por si falta R_ArticulosCfg u otras variaciones).
                dt = db.Query(
                    "SELECT " +
                    "ArticuloId, '' AS Codigo, '' AS Ubicacion, Nz(Descripcion,'') AS Descripcion, " +
                    "Nz(CantidadSistema,0) AS CantidadSistema, " +
                    "Nz(CantidadConteo,0) AS CantidadConteo, " +
                    "Nz(Diferencia,0) AS Diferencia, " +
                    "Nz(CosteUnit,0) AS CosteUnit " +
                    "FROM R_InventarioLineas WHERE InventarioId=? ORDER BY Orden, Id",
                    AccessDb.P("@p1", inventarioId));
            }

            // Columnas calculadas (valoración)
            EnsureColumn(dt, "ValorSistema", typeof(decimal));
            EnsureColumn(dt, "ValorConteo", typeof(decimal));
            EnsureColumn(dt, "ValorDiferencia", typeof(decimal));

            foreach (DataRow r in dt.Rows)
            {
                var sistema = ToDouble(r["CantidadSistema"]);
                var conteo = ToDouble(r["CantidadConteo"]);
                var diff = ToDouble(r["Diferencia"]);
                var coste = ToDecimal(r["CosteUnit"]);

                r["ValorSistema"] = (decimal)sistema * coste;
                r["ValorConteo"] = (decimal)conteo * coste;
                r["ValorDiferencia"] = (decimal)diff * coste;
            }

            return dt;
        }

        private static void EnsureColumn(DataTable dt, string name, Type t)
        {
            if (!dt.Columns.Contains(name))
                dt.Columns.Add(name, t);
        }

        private static double ToDouble(object o)
        {
            try
            {
                if (o == null || o == DBNull.Value) return 0.0;
                return Convert.ToDouble(o);
            }
            catch { return 0.0; }
        }

        private static decimal ToDecimal(object o)
        {
            try
            {
                if (o == null || o == DBNull.Value) return 0m;
                return Convert.ToDecimal(o);
            }
            catch { return 0m; }
        }
    }
}
