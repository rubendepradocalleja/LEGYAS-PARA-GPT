using System;
using System.Collections.Generic;

namespace LEGYAS.Facturacion
{
    /// <summary>
    /// Carga y cachea el FiscalContext por empresa.
    /// Compatible con llamadas existentes: Load(...) y GetOrCreate(...).
    /// </summary>
    public sealed class FiscalContextLoader
    {
        private readonly FiscalConfigService _cfgSvc;
        private readonly Dictionary<int, FiscalContext> _cache = new Dictionary<int, FiscalContext>();

        
        // =========================================================
        // Static facade (compatibilidad con llamadas antiguas)
        // =========================================================
        private static readonly FiscalContextLoader _global = new FiscalContextLoader();

        public static FiscalContext Load(int empresaId) => _global.GetOrCreate(empresaId);
        public static FiscalContext Load(long empresaId) => _global.GetOrCreate(empresaId);

        public static FiscalContext GetOrCreateStatic(int empresaId) => _global.GetOrCreate(empresaId);
        public static FiscalContext GetOrCreateStatic(long empresaId) => _global.GetOrCreate(empresaId);

        public static void InvalidateStatic(int empresaId) => _global.Invalidate(empresaId);
        public static void InvalidateStatic(long empresaId) => _global.Invalidate(empresaId);
public FiscalContextLoader()
        {
            _cfgSvc = new FiscalConfigService();
        }
public FiscalContext GetOrCreate(long empresaId)
        {
            return GetOrCreate(ToEmpresaIdInt(empresaId));
        }

        public FiscalContext GetOrCreate(int empresaId)
        {
            if (empresaId <= 0) throw new ArgumentOutOfRangeException(nameof(empresaId));

            if (_cache.TryGetValue(empresaId, out var ctx))
                return ctx;

            var cfg = _cfgSvc.GetOrCreate(empresaId);
            ctx = new FiscalContext(cfg);
            _cache[empresaId] = ctx;
            return ctx;
        }

        public void Invalidate(int empresaId)
        {
            if (_cache.ContainsKey(empresaId))
                _cache.Remove(empresaId);
        }

        public void Invalidate(long empresaId) => Invalidate(ToEmpresaIdInt(empresaId));

        private static int ToEmpresaIdInt(long empresaId)
        {
            if (empresaId <= 0) return 0;
            if (empresaId > int.MaxValue) throw new OverflowException("EmpresaId fuera de rango (int).");
            return (int)empresaId;
        }
    }
}
