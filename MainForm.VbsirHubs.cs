using System;
using System.Windows.Forms;
using LEGYAS.Core;
using LEGYAS.Security;
using LEGYAS.UI.Vbsir;

namespace LEGYAS
{
    public partial class MainForm
    {
        private Button _btnHubTaller;
        private Button _btnHubRecambios;
        private Button _btnHubComercial;
        private Button _btnHubRecibos;
        private Button _btnHubFacturacion;
        private Button _btnHubEstadistica;
        private Button _btnHubContabilidad;
        private Label _lblHubTitle;

        private void InstallVbsirHubs()
        {
            if (pnlNav == null) return;

            AppPaths.EnsureImagesDir();

            _lblHubTitle = new Label
            {
                AutoSize = false,
                Height = 26,
                Dock = DockStyle.Top,
                Text = "MÓDULOS VBSIR",
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft,
                Padding = new Padding(8, 0, 8, 0)
            };

            // Botones de módulos (Tag = permiso)
            _btnHubTaller = MakeNavButton("🛠  Taller", "MOD.TALLER");
            _btnHubRecambios = MakeNavButton("📦  Recambios", "MOD.RECAMBIOS");
            _btnHubComercial = MakeNavButton("🚗  Comercial", "MOD.COMERCIAL");
            _btnHubRecibos = MakeNavButton("🏦  Recibos", "MOD.RECIBOS");
            _btnHubFacturacion = MakeNavButton("🧾  Facturación", "MOD.FACTURACION");
            _btnHubEstadistica = MakeNavButton("📊  Estadística", "MOD.ESTADISTICA");
            _btnHubContabilidad = MakeNavButton("🧾  Contabilidad", "MOD.CONTABILIDAD");

            // Imágenes (si existen en /Images)
            TrySetButtonImage(_btnHubTaller, "Modulo Taller.png");
            TrySetButtonImage(_btnHubRecambios, "Modulo Recambios.png");
            TrySetButtonImage(_btnHubEstadistica, "Modulo Estadistica.png");

            // Añadir al panel (Dock=Top)
            pnlNav.Controls.Add(_btnHubContabilidad);
            pnlNav.Controls.Add(_btnHubEstadistica);
            pnlNav.Controls.Add(_btnHubFacturacion);
            pnlNav.Controls.Add(_btnHubRecibos);
            pnlNav.Controls.Add(_btnHubComercial);
            pnlNav.Controls.Add(_btnHubRecambios);
            pnlNav.Controls.Add(_btnHubTaller);
            pnlNav.Controls.Add(_lblHubTitle);

            // Orden visual (debajo del título)
            pnlNav.Controls.SetChildIndex(_btnHubTaller, 1);
            pnlNav.Controls.SetChildIndex(_btnHubRecambios, 2);
            pnlNav.Controls.SetChildIndex(_btnHubComercial, 3);
            pnlNav.Controls.SetChildIndex(_btnHubRecibos, 4);
            pnlNav.Controls.SetChildIndex(_btnHubFacturacion, 5);
            pnlNav.Controls.SetChildIndex(_btnHubEstadistica, 6);
            pnlNav.Controls.SetChildIndex(_btnHubContabilidad, 7);

            // Clicks
            _btnHubTaller.Click += (s, e) => OpenHub(new TallerHubForm());
            _btnHubRecambios.Click += (s, e) => OpenHub(new RecambiosHubForm());

            _btnHubComercial.Click += (s, e) =>
            {
                if (!EnsureEmpresaSeleccionada()) return;
                OpenHub(new ComercialHubForm());
            };

            _btnHubRecibos.Click += (s, e) =>
            {
                if (!EnsureEmpresaSeleccionada()) return;
                OpenHub(new RecibosHubForm());
            };

            _btnHubFacturacion.Click += (s, e) =>
            {
                if (!EnsureEmpresaSeleccionada()) return;
                OpenHub(new FacturacionHubForm(AppState.EmpresaId));
            };

            _btnHubEstadistica.Click += (s, e) => OpenHub(new EstadisticaHubForm());

            _btnHubContabilidad.Click += (s, e) =>
            {
                if (!EnsureEmpresaSeleccionada()) return;
                OpenHub(new ContabilidadHubForm(_empresaId, AppState.EmpresaCodigo));
            };

            // Aplica permisos por Tag a la navegación
            UiPermissionApplier.Apply(pnlNav);
        }

        private Button MakeNavButton(string text, string permissionCode)
        {
            return new Button
            {
                Height = 44,
                Dock = DockStyle.Top,
                Text = text,
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft,
                FlatStyle = FlatStyle.Standard,
                Tag = permissionCode
            };
        }

        private void TrySetButtonImage(Button b, string fileName)
        {
            if (b == null) return;

            var img = ImageLoader.TryLoad(fileName);
            if (img == null) return;

            b.Image = img;
            b.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
            b.TextImageRelation = TextImageRelation.ImageBeforeText;
        }

        private void OpenHub(VbsirHubBaseForm hub)
        {
            if (hub == null) return;

            hub.OpenFormRequested += (f) => ShowInHost(f);
            ShowInHost(hub);

            // Reaplicamos permisos al hub cargado
            UiPermissionApplier.Apply(hub);
        }
    }
}
