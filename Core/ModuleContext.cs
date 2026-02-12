// Archivo: Core/ModuleContext.cs
// FIX: namespace a 'LEGYAS.Core'
using System;

namespace LEGYAS.Core
{
    public sealed class ModuleContext
    {
        public int EmpresaId { get; }
        public string EmpresaCodigo { get; }
        public string EmpresaNombre { get; }

        public ModuleContext(int empresaId, string empresaCodigo, string empresaNombre)
        {
            EmpresaId = empresaId;
            EmpresaCodigo = empresaCodigo ?? string.Empty;
            EmpresaNombre = empresaNombre ?? string.Empty;
        }

        public override string ToString()
            => $"{EmpresaCodigo} - {EmpresaNombre} (ID={EmpresaId})";
    }
}
