using System;
using System.Collections.Generic;
using System.Security;

namespace LEGYAS.Security
{
    /// <summary>
    /// Capa en memoria para permisos del usuario actual.
    /// - Se alimenta desde SAMOA.MDB (tabla ROL_PERMISOS).
    /// - ADMIN tiene acceso total.
    /// </summary>
    public static class PermissionManager
    {
        private static readonly HashSet<string> _allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public static string CurrentRole { get; private set; } = "USER";

        public static void Refresh(string role)
        {
            CurrentRole = string.IsNullOrWhiteSpace(role) ? "USER" : role.Trim();

            _allowed.Clear();

            if (IsAdminRole(CurrentRole))
                return; // admin = todo permitido

            // Asegura tablas y lee permisos
            PermissionsDb.EnsurePermisosSchema();

            foreach (var p in PermissionsDb.GetPermisosByRol(CurrentRole))
                _allowed.Add(p);
        }

        public static bool IsAllowed(string permissionCode)
        {
            if (IsAdminRole(CurrentRole))
                return true;

            if (string.IsNullOrWhiteSpace(permissionCode))
                return true; // si no se marca permiso, no bloqueamos

            return _allowed.Contains(permissionCode.Trim());
        }

        private static bool IsAdminRole(string role)
        {
            return string.Equals(role, "ADMIN", StringComparison.OrdinalIgnoreCase)
                || string.Equals(role, "ADMINISTRADOR", StringComparison.OrdinalIgnoreCase);
        }
    }
}
