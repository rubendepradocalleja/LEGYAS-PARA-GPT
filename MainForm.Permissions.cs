using System;
using System.Collections.Generic;
using System.Windows.Forms;
using LEGYAS.Security;
using LEGYAS.Usuarios;

namespace LEGYAS
{
    public partial class MainForm
    {
        private ToolStripMenuItem _menuSeguridad;

        /// <summary>
        /// Llamar una vez en InitRuntime() tras InitializeComponent().
        /// Crea menú Seguridad y aplica permisos a todo el menú.
        /// </summary>
        private void InstallPermissions()
        {
            // Asegura esquema (SAMOA.MDB)
            PermissionsDb.EnsurePermisosSchema();

            // Refresca permisos del rol actual
            PermissionManager.Refresh(AppState.UsuarioRol);

            // Menú Seguridad
            _menuSeguridad = new ToolStripMenuItem { Text = "Seguridad" };
            var miPermisos = new ToolStripMenuItem { Text = "Permisos por rol", Tag = "SECURITY.PERMISOS" };
            miPermisos.Click += (s, e) => new PermisosRolForm().ShowDialog(this);

            var miUsuarios = new ToolStripMenuItem { Text = "Usuarios", Tag = "SECURITY.USUARIOS" };
            miUsuarios.Click += (s, e) => new UsuariosForm().ShowDialog(this);

            _menuSeguridad.DropDownItems.Add(miUsuarios);
            _menuSeguridad.DropDownItems.Add(miPermisos);

            // Inserta antes de Herramientas si existe; si no, al final.
            if (menuStrip1 != null)
            {
                int idxHerr = -1;
                for (int i = 0; i < menuStrip1.Items.Count; i++)
                {
                    var it = menuStrip1.Items[i] as ToolStripMenuItem;
                    if (it != null && string.Equals(it.Text, "Herramientas", StringComparison.OrdinalIgnoreCase))
                    {
                        idxHerr = i;
                        break;
                    }
                }

                if (idxHerr >= 0)
                    menuStrip1.Items.Insert(idxHerr, _menuSeguridad);
                else
                    menuStrip1.Items.Add(_menuSeguridad);
            }

            // Aplica permisos iniciales
            ApplyPermissionsToMenu();
        }

        /// <summary>
        /// Re-aplicar permisos cuando cambie el usuario/rol.
        /// Llamar tras login o tras cambiar rol.
        /// </summary>
        private void ApplyPermissionsToMenu()
        {
            if (menuStrip1 == null) return;
            PermissionManager.Refresh(AppState.UsuarioRol);

            foreach (ToolStripItem root in menuStrip1.Items)
                ApplyPermissionsRecursive(root);
        }

        private void ApplyPermissionsRecursive(ToolStripItem item)
        {
            if (item == null) return;

            var mi = item as ToolStripMenuItem;

            // Determina permiso por Tag (string). Si no hay, permitimos.
            var code = mi != null ? (mi.Tag as string) : (item.Tag as string);

            bool allowed = PermissionManager.IsAllowed(code);
            item.Enabled = allowed;

            if (mi == null) return;

            foreach (ToolStripItem child in mi.DropDownItems)
                ApplyPermissionsRecursive(child);
        }
    }
}
