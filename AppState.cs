using System;
using System.Data;

namespace LEGYAS
{
    public static class AppState
    {
        // Usuario
        public static int UsuarioId { get; private set; }
        public static string UsuarioLogin { get; private set; } = "";
        public static string UsuarioNombre { get; private set; } = "";
        public static string UsuarioRol { get; private set; } = "USER";

        // Empresa
        public static int EmpresaId { get; private set; }
        public static string EmpresaCodigo { get; private set; } = "";
        public static string EmpresaNombre { get; private set; } = "";

        public static bool HasEmpresa => EmpresaId > 0;

        // Evento: permite enganchar “multiempresa” sin tocar MainForm
        public static event Action EmpresaChanged;

        public static void SetUsuario(int id, string login, string nombre, string rol)
        {
            UsuarioId = id;
            UsuarioLogin = login ?? "";
            UsuarioNombre = nombre ?? "";
            UsuarioRol = string.IsNullOrWhiteSpace(rol) ? "USER" : rol.Trim().ToUpperInvariant();
        }

        public static void ClearEmpresa()
        {
            EmpresaId = 0;
            EmpresaCodigo = "";
            EmpresaNombre = "";
            try { EmpresaChanged?.Invoke(); } catch { }
        }

        public static void SetEmpresa(DataRow row)
        {
            if (row == null)
            {
                ClearEmpresa();
                return;
            }

            EmpresaId = TryInt(row, "ID", "Id", "EMPRESA_ID", "EmpresaId");
            EmpresaCodigo = TryString(row, "CODIGO", "Codigo", "COD", "EMPRESA_CODIGO", "EmpresaCodigo");
            EmpresaNombre = TryString(row, "NOMBRE", "Nombre", "EMPRESA_NOMBRE", "EmpresaNombre");

            if (EmpresaId <= 0)
            {
                ClearEmpresa();
                return;
            }

            try { EmpresaChanged?.Invoke(); } catch { }
        }

        private static int TryInt(DataRow row, params string[] cols)
        {
            foreach (var c in cols)
            {
                if (row.Table.Columns.Contains(c) && row[c] != DBNull.Value)
                {
                    if (int.TryParse(Convert.ToString(row[c]), out var v))
                        return v;
                }
            }
            return 0;
        }

        private static string TryString(DataRow row, params string[] cols)
        {
            foreach (var c in cols)
            {
                if (row.Table.Columns.Contains(c) && row[c] != DBNull.Value)
                    return Convert.ToString(row[c]) ?? "";
            }
            return "";
        }
    }
}
