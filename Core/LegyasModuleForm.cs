// Archivo: Core/LegyasModuleForm.cs
// FIX: namespace a 'LEGYAS.Core'
using System.Windows.Forms;

namespace LEGYAS.Core
{
    public class LegyasModuleForm : Form, IModuleEmpresaAware, IRefreshableModule
    {
        public int EmpresaId { get; private set; }
        public string EmpresaCodigo { get; private set; } = string.Empty;
        public string EmpresaNombre { get; private set; } = string.Empty;

        public virtual void SetEmpresa(int empresaId, string empresaCodigo, string empresaNombre)
        {
            EmpresaId = empresaId;
            EmpresaCodigo = empresaCodigo ?? string.Empty;
            EmpresaNombre = empresaNombre ?? string.Empty;

            OnEmpresaChanged();
        }

        protected virtual void OnEmpresaChanged()
        {
        }

        public virtual void Refrescar()
        {
        }
    }
}
