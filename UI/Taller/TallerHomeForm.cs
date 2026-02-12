// REEMPLAZO COMPLETO de UI/Taller/TallerHomeForm.cs
// Suite PLUS:
// - Órdenes (módulo específico)
// - Clientes/Vehículos/Artículos/Proveedores (CRUD universal auto-adaptativo)
// - Explorador BD (DataExplorerForm) para soporte/implantación (clave para comercializar)
// C# 7.3 compatible.

using System;
using System.Windows.Forms;
using LEGYAS.UI.Common;
using LEGYAS.UI.Ordenes;
using LEGYAS.UI.Theming;

namespace LEGYAS.UI.Taller
{
    public partial class TallerHomeForm : ThemedForm
    {
        private readonly string _cs;
        private readonly int _empresaId;
        private readonly LookupProfilesFactory _profiles;

        public TallerHomeForm(string connectionString, int empresaId)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentException("connectionString vacío", nameof(connectionString));

            _cs = connectionString;
            _empresaId = empresaId;
            _profiles = new LookupProfilesFactory(_cs);

            InitializeComponent();

            btnOrdenes.Click += (s, e) => OpenOrdenes();
            btnClientes.Click += (s, e) => OpenClientes();
            btnVehiculos.Click += (s, e) => OpenVehiculos();
            btnArticulos.Click += (s, e) => OpenArticulos();
            btnProveedores.Click += (s, e) => OpenProveedores();
            btnExplorador.Click += (s, e) => OpenExplorer();

            btnCerrar.Click += (s, e) => Close();
        }

        private void OpenOrdenes()
        {
            using (var f = new OrdenLauncherForm(_cs, _empresaId))
                f.ShowDialog(this);
        }

        private void OpenClientes()
        {
            var p = _profiles.BuildClienteProfile();
            if (p == null) { MsgNo("Clientes"); return; }
            using (var f = new DynamicTableCrudForm(_cs, p)) f.ShowDialog(this);
        }

        private void OpenVehiculos()
        {
            var p = _profiles.BuildVehiculoProfile();
            if (p == null) { MsgNo("Vehículos"); return; }
            using (var f = new DynamicTableCrudForm(_cs, p)) f.ShowDialog(this);
        }

        private void OpenArticulos()
        {
            var p = _profiles.BuildArticuloProfile();
            if (p == null) { MsgNo("Artículos"); return; }
            using (var f = new DynamicTableCrudForm(_cs, p)) f.ShowDialog(this);
        }

        private void OpenProveedores()
        {
            var p = _profiles.BuildProveedorProfile();
            if (p == null) { MsgNo("Proveedores"); return; }
            using (var f = new DynamicTableCrudForm(_cs, p)) f.ShowDialog(this);
        }

        private void OpenExplorer()
        {
            using (var f = new DataExplorerForm(_cs))
                f.ShowDialog(this);
        }

        private void MsgNo(string what)
        {
            MessageBox.Show(this, "No se pudo detectar " + what + " en la BD.", "Taller", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
