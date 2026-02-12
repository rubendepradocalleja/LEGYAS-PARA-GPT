using System;

namespace LEGYAS.Core
{
    public static class EmpresaContext
    {
        private static long _empresaId = 1;

        public static event Action<long> EmpresaChanged;

        public static long EmpresaId
        {
            get { return _empresaId; }
        }

        public static void SetEmpresa(long empresaId)
        {
            if (empresaId <= 0) empresaId = 1;
            if (_empresaId == empresaId) return;

            _empresaId = empresaId;
            var h = EmpresaChanged;
            if (h != null) h(_empresaId);
        }
    }
}
