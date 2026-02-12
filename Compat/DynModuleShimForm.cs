// Compat/DynModuleShimForm.cs (NUEVO)
using System;
using System.Windows.Forms;
using LEGYAS.Tools;
using Legyas.Core;

namespace LEGYAS.Compat
{
    public abstract partial class DynModuleShimForm : LegyasModuleForm
    {
        private Form _inner;

        protected abstract string[] TargetTypeNames { get; }
        protected virtual object[] TargetArgs => Array.Empty<object>();

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (_inner != null) return;

            if (!DynFormOpener.TryCreateForm(TargetTypeNames, TargetArgs, out var frm, out var err))
            {
                MessageBox.Show(this, err, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _inner = frm;
            _inner.TopLevel = false;
            _inner.FormBorderStyle = FormBorderStyle.None;
            _inner.Dock = DockStyle.Fill;

            Controls.Clear();
            Controls.Add(_inner);

            // Propagar empresa si el inner es también módulo
            if (_inner is LegyasModuleForm lm)
                lm.SetEmpresa(EmpresaId, EmpresaCodigo, EmpresaNombre);

            _inner.Show();
        }

        protected override void OnEmpresaChanged()
        {
            if (_inner is LegyasModuleForm lm)
                lm.SetEmpresa(EmpresaId, EmpresaCodigo, EmpresaNombre);
        }

        public override void Refrescar()
        {
            if (_inner is LegyasModuleForm lm) lm.Refrescar();
        }
    }
}
