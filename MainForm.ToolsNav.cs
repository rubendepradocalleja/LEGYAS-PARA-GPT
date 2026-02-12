// Archivo: MainForm.ToolsNav.cs
using System;
using System.Windows.Forms;
using LEGYAS.Security;
using LEGYAS.Tools;
using LEGYAS.UI.Masters;

namespace LEGYAS
{
    public partial class MainForm
    {
        private Button _btnCrudStudio;
        private Button _btnPiezas;
        private Button _btnOperarios;
        private Button _btnMultiEmpresaAudit;
        private Button _btnCierre100;
        private Button _btnVbsirReports;

        private void InstallToolsNav()
        {
            if (pnlNav == null) return;

            _btnPiezas = new Button
            {
                Height = 36,
                Dock = DockStyle.Top,
                Text = "📦  Piezas",
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft,
                FlatStyle = FlatStyle.Standard,
                Tag = "MOD.PIEZAS"
            };

            _btnVbsirReports = new Button
            {
                Height = 40,
                Dock = DockStyle.Top,
                Text = "📄  Informes VBSIR (.rpt)",
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft,
                FlatStyle = FlatStyle.Standard,
                Tag = "TOOLS.REPORTS"
            };

            _btnOperarios = new Button
            {
                Height = 36,
                Dock = DockStyle.Top,
                Text = "👷  Operarios",
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft,
                FlatStyle = FlatStyle.Standard,
                Tag = "MOD.OPERARIOS"
            };

            _btnCierre100 = new Button
            {
                Height = 40,
                Dock = DockStyle.Top,
                Text = "✅  Cierre 100% (QA)",
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft,
                FlatStyle = FlatStyle.Standard,
                Tag = "TOOLS.QA"
            };

            _btnMultiEmpresaAudit = new Button
            {
                Height = 40,
                Dock = DockStyle.Top,
                Text = "🧪  Auditor Multiempresa",
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft,
                FlatStyle = FlatStyle.Standard,
                Tag = "TOOLS.CRUD"
            };

            _btnCrudStudio = new Button
            {
                Height = 40,
                Dock = DockStyle.Top,
                Text = "🧰  Gestor de Tablas (CRUD)",
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft,
                FlatStyle = FlatStyle.Standard,
                Tag = "TOOLS.CRUD"
            };

            // Orden (de abajo a arriba visual)
            pnlNav.Controls.Add(_btnCrudStudio);
            pnlNav.Controls.Add(_btnVbsirReports);
            pnlNav.Controls.Add(_btnMultiEmpresaAudit);
            pnlNav.Controls.Add(_btnCierre100);
            pnlNav.Controls.Add(_btnOperarios);
            pnlNav.Controls.Add(_btnPiezas);

            _btnPiezas.Click += (s, e) => ShowToolForm(new PiezasForm());
            _btnOperarios.Click += (s, e) => ShowToolForm(new OperariosForm());
            _btnVbsirReports.Click += (s, e) => ShowToolForm(new LEGYAS.Tools.VbsirReportBrowserForm());

            _btnCierre100.Click += (s, e) =>
            {
                ShowToolForm(new Cierre100Form());
            };

            _btnMultiEmpresaAudit.Click += (s, e) =>
            {
                if (AppState.EmpresaId <= 0)
                {
                    MessageBox.Show("Selecciona una empresa.", "Auditor", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                ShowToolForm(new MultiEmpresaAuditForm());
            };

            _btnCrudStudio.Click += (s, e) =>
            {
                var f = new CrudStudioForm();
                f.TopLevel = false;
                f.FormBorderStyle = FormBorderStyle.None;
                f.Dock = DockStyle.Fill;

                ShowInHost(f);
                UiPermissionApplier.Apply(f);
            };

            UiPermissionApplier.Apply(_btnPiezas);
            UiPermissionApplier.Apply(_btnOperarios);
            UiPermissionApplier.Apply(_btnCierre100);
            UiPermissionApplier.Apply(_btnMultiEmpresaAudit);
            UiPermissionApplier.Apply(_btnCrudStudio);
            UiPermissionApplier.Apply(_btnVbsirReports);
        }

        private void ShowToolForm(Form f)
        {
            if (f == null) return;

            f.TopLevel = false;
            f.FormBorderStyle = FormBorderStyle.None;
            f.Dock = DockStyle.Fill;

            ShowInHost(f);
            UiPermissionApplier.Apply(f);
        }
    }
}
