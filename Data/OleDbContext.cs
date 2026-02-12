using System;
using System.Data.OleDb;
using System.Reflection;

namespace LEGYAS.Data
{
    /// <summary>
    /// Obtiene una OleDbConnection lista usando la configuración actual de la app.
    /// NO acopla a un tipo concreto: intenta DbSession / Dbhelper por reflexión.
    /// Así evitamos romperte el proyecto si los nombres exactos cambian.
    /// </summary>
    public static class OleDbContext
    {
        public static OleDbConnection Open()
        {
            var cs = TryGetConnectionString();
            if (string.IsNullOrWhiteSpace(cs))
                throw new InvalidOperationException("No hay ConnectionString activa. Asegura DatabaseBootstrapper.EnsureMainDatabase() antes de abrir pantallas.");

            var cn = new OleDbConnection(cs);
            cn.Open();
            return cn;
        }

        private static string TryGetConnectionString()
        {
            // 1) LEGYAS.Data.DbSession.ConnectionString / CurrentConnectionString / ActiveConnectionString...
            var cs = TryGetStaticString("LEGYAS.Data.DbSession", new[]
            {
                "ConnectionString",
                "CurrentConnectionString",
                "ActiveConnectionString"
            });
            if (!string.IsNullOrWhiteSpace(cs)) return cs;

            // 2) Dbhelper.GetConnectionString() / ConnectionString property
            cs = TryInvokeStaticString("LEGYAS.Dbhelper", new[]
            {
                "GetConnectionString",
                "BuildConnectionString"
            });
            if (!string.IsNullOrWhiteSpace(cs)) return cs;

            cs = TryGetStaticString("LEGYAS.Dbhelper", new[] { "ConnectionString" });
            if (!string.IsNullOrWhiteSpace(cs)) return cs;

            return "";
        }

        private static string TryGetStaticString(string typeName, string[] memberNames)
        {
            try
            {
                var t = Type.GetType(typeName);
                if (t == null) return "";

                foreach (var name in memberNames)
                {
                    var p = t.GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                    if (p != null && p.PropertyType == typeof(string))
                    {
                        var v = p.GetValue(null) as string;
                        if (!string.IsNullOrWhiteSpace(v)) return v;
                    }

                    var f = t.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                    if (f != null && f.FieldType == typeof(string))
                    {
                        var v = f.GetValue(null) as string;
                        if (!string.IsNullOrWhiteSpace(v)) return v;
                    }
                }
            }
            catch { }

            return "";
        }

        private static string TryInvokeStaticString(string typeName, string[] methodNames)
        {
            try
            {
                var t = Type.GetType(typeName);
                if (t == null) return "";

                foreach (var name in methodNames)
                {
                    var m = t.GetMethod(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static, null, Type.EmptyTypes, null);
                    if (m != null && m.ReturnType == typeof(string))
                    {
                        var v = m.Invoke(null, null) as string;
                        if (!string.IsNullOrWhiteSpace(v)) return v;
                    }
                }
            }
            catch { }

            return "";
        }
    }
}
