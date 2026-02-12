// Recambios/RecambiosSuministroHostForm.cs (NUEVO)
using System;
using System.Reflection;
using System.Windows.Forms;
using Legyas.Core;
using LEGYAS.Tools;

namespace LEGYAS.Recambios
{
    public partial class RecambiosSuministroHostForm : LegyasModuleForm
    {
        private Form _inner;
        private readonly int? _selectTab;

        protected RecambiosSuministroHostForm(string title, int? selectTab)
        {
            Text = title;
            Width = 1200;
            Height = 760;
            StartPosition = FormStartPosition.CenterParent;
            _selectTab = selectTab;

            Shown += (s, e) => EnsureInner();
        }

        protected virtual string[] TargetReaproTypeNames => new[]
        {
            "Legyas.Recambios.RecambiosReaprovisionamientoForm",
            "LEGYAS.Recambios.RecambiosReaprovisionamientoForm"
        };

        private void EnsureInner()
        {
            if (_inner != null) return;

            try { RecambiosVbsirParityBootstrap.Ensure(); } catch { }

            if (!DynFormOpener.TryCreateForm(TargetReaproTypeNames, null, out var f, out var err))
            {
                MessageBox.Show(this, err, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _inner = f;
            _inner.TopLevel = false;
            _inner.FormBorderStyle = FormBorderStyle.None;
            _inner.Dock = DockStyle.Fill;

            Controls.Clear();
            Controls.Add(_inner);

            if (_inner is LegyasModuleForm lm)
                lm.SetEmpresa(EmpresaId, EmpresaCodigo, EmpresaNombre);

            _inner.Show();

            if (_selectTab.HasValue)
                TrySelectTab(_inner, _selectTab.Value);
        }

        protected override void OnEmpresaChanged()
        {
            if (_inner is LegyasModuleForm lm)
                lm.SetEmpresa(EmpresaId, EmpresaCodigo, EmpresaNombre);
        }

        private static void TrySelectTab(Form frm, int idx)
        {
            try
            {
                var fi = frm.GetType().GetField("_tabs", BindingFlags.Instance | BindingFlags.NonPublic);
                var tabs = fi?.GetValue(frm) as TabControl;
                if (tabs == null) return;
                if (idx >= 0 && idx < tabs.TabPages.Count) tabs.SelectedIndex = idx;
            }
            catch { }
        }
    }
}
