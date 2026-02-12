// Facturacion/FiscalRuntime.cs
using System;
using System.Data.OleDb;
using System.Reflection;

namespace LEGYAS.Facturacion
{
    /// <summary>
    /// Helper runtime: intenta obtener EmpresaId y conexión/AccessDb del runtime actual.
    /// No rompe si algún tipo no existe: best-effort.
    /// </summary>
    internal static class FiscalRuntime
    {
        public static int GetEmpresaActualSafe()
        {
            // Intenta AppState.EmpresaId si existe; si no, devuelve 1
            try
            {
                var t = FindType("LEGYAS.Core.AppState") ?? FindType("AppState");
                if (t != null)
                {
                    var p = t.GetProperty("EmpresaId", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                    if (p != null)
                    {
                        var v = p.GetValue(null, null);
                        if (v is int i && i > 0) return i;
                        if (v != null && int.TryParse(v.ToString(), out i) && i > 0) return i;
                    }
                }
            }
            catch { }
            return 1;
        }

        /// <summary>
        /// Intenta obtener un AccessDb runtime (si existe DbSession.Current.Db).
        /// </summary>
        public static object TryGetAccessDb()
        {
            try
            {
                var t = FindType("LEGYAS.Data.DbSession") ?? FindType("DbSession");
                if (t == null) return null;

                var pCur = t.GetProperty("Current", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                var cur = pCur != null ? pCur.GetValue(null, null) : null;
                if (cur == null) return null;

                var pDb = cur.GetType().GetProperty("Db", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                return pDb != null ? pDb.GetValue(cur, null) : null;
            }
            catch { }
            return null;
        }

        /// <summary>
        /// Intenta abrir OleDbConnection desde AccessDb (si expone Connection/ConnectionString).
        /// </summary>
        public static OleDbConnection TryOpenOleDbFromAccessDb(object accessDb)
        {
            if (accessDb == null) return null;

            try
            {
                // 1) Propiedad Connection (OleDbConnection)
                var pConn = accessDb.GetType().GetProperty("Connection", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (pConn != null)
                {
                    var cn = pConn.GetValue(accessDb, null) as OleDbConnection;
                    if (cn != null)
                    {
                        if (cn.State != System.Data.ConnectionState.Open) cn.Open();
                        return cn;
                    }
                }

                // 2) Propiedad ConnectionString
                var pCs = accessDb.GetType().GetProperty("ConnectionString", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (pCs != null)
                {
                    var cs = pCs.GetValue(accessDb, null) as string;
                    if (!string.IsNullOrWhiteSpace(cs))
                    {
                        var cn = new OleDbConnection(cs);
                        cn.Open();
                        return cn;
                    }
                }
            }
            catch { }

            return null;
        }

        public static Type FindType(string fullName)
        {
            try
            {
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    try
                    {
                        var t = asm.GetType(fullName, false, true);
                        if (t != null) return t;
                    }
                    catch { }
                }
            }
            catch { }
            return null;
        }
    }
}
