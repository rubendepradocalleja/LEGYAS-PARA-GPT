using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Windows.Forms;
using LEGYAS.Security;

namespace LEGYAS.Usuarios
{
    /// <summary>
    /// Editor simple de permisos por rol.
    /// - Catálogo de permisos en PERMISOS
    /// - Asignación en ROL_PERMISOS
    /// </summary>
    public partial class PermisosRolForm : Form
    {
        private ComboBox cboRol;
        private CheckedListBox lstPermisos;
        private Button btnGuardar;
        private Button btnCerrar;
        private Label lblInfo;

        public PermisosRolForm()
        {
            Text = "Permisos por rol";
            StartPosition = FormStartPosition.CenterParent;
            Width = 820;
            Height = 600;

            BuildUi();

            Load += (s, e) =>
            {
                PermissionsDb.EnsurePermisosSchema();
                PermissionManager.Refresh(AppState.UsuarioRol);

                cboRol.Items.Clear();
                cboRol.Items.Add("USER");
                cboRol.Items.Add("ADMIN");
                cboRol.Items.Add("CONTABILIDAD");
                cboRol.Items.Add("TALLER");
                cboRol.Items.Add("ALMACEN");

                cboRol.SelectedItem = string.IsNullOrWhiteSpace(AppState.UsuarioRol) ? "USER" : AppState.UsuarioRol;
                ReloadPermisos();
            };

            cboRol.SelectedIndexChanged += (s, e) => ReloadPermisos();
            btnGuardar.Click += (s, e) => Guardar();
            btnCerrar.Click += (s, e) => Close();
        }

        private void BuildUi()
        {
            var top = new Panel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(12) };
            var mid = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12) };
            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 56, Padding = new Padding(12) };

            Controls.Add(mid);
            Controls.Add(bottom);
            Controls.Add(top);

            var lblRol = new Label { Text = "Rol:", AutoSize = true, Left = 0, Top = 16 };
            cboRol = new ComboBox { Left = 45, Top = 12, Width = 220, DropDownStyle = ComboBoxStyle.DropDownList };

            lblInfo = new Label
            {
                AutoSize = true,
                Left = 290,
                Top = 16,
                Text = "Marca permisos. ADMIN tiene acceso total (no necesita asignación)."
            };

            top.Controls.Add(lblRol);
            top.Controls.Add(cboRol);
            top.Controls.Add(lblInfo);

            lstPermisos = new CheckedListBox { Dock = DockStyle.Fill, CheckOnClick = true };
            mid.Controls.Add(lstPermisos);

            btnGuardar = new Button { Text = "Guardar", Width = 140, Height = 32, Left = 12, Top = 10 };
            btnCerrar = new Button { Text = "Cerrar", Width = 140, Height = 32, Left = 160, Top = 10 };

            bottom.Controls.Add(btnGuardar);
            bottom.Controls.Add(btnCerrar);
        }

        private void ReloadPermisos()
        {
            var rol = Convert.ToString(cboRol.SelectedItem) ?? "USER";

            var catalog = PermissionsDb.GetAllPermisosCatalog();
            var current = new HashSet<string>(PermissionsDb.GetPermisosByRol(rol), StringComparer.OrdinalIgnoreCase);

            lstPermisos.Items.Clear();

            foreach (DataRow r in catalog.Rows)
            {
                var code = Convert.ToString(r["CODIGO"]) ?? "";
                var desc = Convert.ToString(r["DESCRIPCION"]) ?? "";
                var text = string.IsNullOrWhiteSpace(desc) ? code : (code + "  —  " + desc);
                var idx = lstPermisos.Items.Add(new PermItem { Code = code, Text = text });
                lstPermisos.SetItemChecked(idx, current.Contains(code));
            }

            // ADMIN: sólo informativo
            lstPermisos.Enabled = !string.Equals(rol, "ADMIN", StringComparison.OrdinalIgnoreCase);
            btnGuardar.Enabled = !string.Equals(rol, "ADMIN", StringComparison.OrdinalIgnoreCase);
        }

        private void Guardar()
        {
            var rol = Convert.ToString(cboRol.SelectedItem) ?? "USER";

            var selected = new List<string>();
            for (int i = 0; i < lstPermisos.Items.Count; i++)
            {
                if (!lstPermisos.GetItemChecked(i)) continue;

                var item = lstPermisos.Items[i] as PermItem;
                if (item == null) continue;

                selected.Add(item.Code);
            }

            PermissionsDb.SetPermisosRol(rol, selected);

            MessageBox.Show(this, "Permisos guardados.", "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private class PermItem
        {
            public string Code;
            public string Text;
            public override string ToString() => Text ?? Code ?? base.ToString();
        }
    }
}
