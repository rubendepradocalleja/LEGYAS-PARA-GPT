// Facturacion/FiscalWorkerHost.cs
using System;
using System.Threading;

namespace LEGYAS.Facturacion
{
    /// <summary>
    /// Worker fiscal (SII/TicketBAI/LROE):
    /// - Ejecuta batches periódicos.
    /// - NO inventa tablas nuevas: usa el procesador existente si lo encuentra.
    /// - Si no puede instanciarlo, no rompe: loguea y se detiene.
    /// </summary>
    public sealed class FiscalWorkerHost : IDisposable
    {
        private readonly object _lock = new object();
        private Timer _timer;
        private bool _running;
        private bool _disposed;

        public int IntervalSeconds { get; set; } = 60;
        public int MaxBatch { get; set; } = 50;

        /// <summary>null => empresa actual</summary>
        public int? EmpresaFiltro { get; set; }

        public event Action<string> Log;

        public void Start()
        {
            if (_disposed) return;

            lock (_lock)
            {
                if (_timer != null) return;

                _timer = new Timer(OnTick, null, 1000, IntervalSeconds * 1000);
                SafeLog("FiscalWorker: START");
            }
        }

        public void Stop()
        {
            lock (_lock)
            {
                if (_timer != null)
                {
                    _timer.Dispose();
                    _timer = null;
                    SafeLog("FiscalWorker: STOP");
                }
            }
        }

        private void OnTick(object state)
        {
            if (_disposed) return;

            lock (_lock)
            {
                if (_running) return; // evita solape
                _running = true;
            }

            try
            {
                int empresa = EmpresaFiltro.HasValue ? EmpresaFiltro.Value : FiscalRuntime.GetEmpresaActualSafe();
                SafeLog("FiscalWorker: tick empresa=" + empresa + " batch=" + MaxBatch);

                // Llama al procesador existente por reflexión (sin acoplar firmas)
                bool ok = FiscalWorkerInvoker.TryProcess(MaxBatch, empresa, SafeLog);
                if (!ok)
                    SafeLog("FiscalWorker: no se encontró un método procesador compatible (revisar FiscalProcesadorService).");
            }
            catch (Exception ex)
            {
                SafeLog("FiscalWorker ERROR: " + ex.Message);
            }
            finally
            {
                lock (_lock) { _running = false; }
            }
        }

        private void SafeLog(string s)
        {
            try { Log?.Invoke(DateTime.Now.ToString("HH:mm:ss") + " " + s); } catch { }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Stop();
        }
    }

    internal static class FiscalWorkerInvoker
    {
        public static bool TryProcess(int maxBatch, int empresaId, Action<string> log)
        {
            try
            {
                // buscamos tipo FiscalProcesadorService
                var t = FiscalRuntime.FindType("LEGYAS.Facturacion.FiscalProcesadorService") ?? FiscalRuntime.FindType("FiscalProcesadorService");
                if (t == null) return false;

                object svc = TryCreate(t, empresaId);
                if (svc == null) return false;

                // Estrategia: probar métodos típicos por nombre (sin romper compatibilidad)
                // 1) ProcesarPendientes(maxBatch, empresaId)
                if (InvokeIfExists(t, svc, "ProcesarPendientes", new object[] { maxBatch, empresaId }, log)) return true;

                // 2) ProcesarTodo(maxBatch, empresaId)
                if (InvokeIfExists(t, svc, "ProcesarTodo", new object[] { maxBatch, empresaId }, log)) return true;

                // 3) Procesar(maxBatch) (usa empresa actual interna)
                if (InvokeIfExists(t, svc, "Procesar", new object[] { maxBatch }, log)) return true;

                // 4) Procesar() sin args
                if (InvokeIfExists(t, svc, "Procesar", new object[0], log)) return true;

                return false;
            }
            catch (Exception ex)
            {
                log?.Invoke("Invoker ERROR: " + ex.Message);
                return false;
            }
        }

        private static bool InvokeIfExists(Type t, object svc, string name, object[] argsTry, Action<string> log)
        {
            try
            {
                var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
                foreach (var mi in t.GetMethods(flags))
                {
                    if (!string.Equals(mi.Name, name, StringComparison.OrdinalIgnoreCase))
                        continue;

                    var ps = mi.GetParameters();
                    if (ps.Length != argsTry.Length) continue;

                    // intento directo (tipos compatibles)
                    mi.Invoke(svc, argsTry);
                    log?.Invoke("Invoker: " + name + "(" + argsTry.Length + ") OK");
                    return true;
                }
            }
            catch { }
            return false;
        }

        private static object TryCreate(Type t, int empresaId)
        {
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;

            // 1) ctor()
            var c0 = t.GetConstructor(flags, null, Type.EmptyTypes, null);
            if (c0 != null) return c0.Invoke(null);

            // 2) ctor(int empresaId)
            var c1 = t.GetConstructor(flags, null, new[] { typeof(int) }, null);
            if (c1 != null) return c1.Invoke(new object[] { empresaId });

            // 3) ctor(AccessDb db, int empresaId) => db lo sacamos del runtime
            var db = FiscalRuntime.TryGetAccessDb();
            if (db != null)
            {
                var c2 = t.GetConstructor(flags, null, new[] { db.GetType(), typeof(int) }, null);
                if (c2 != null) return c2.Invoke(new object[] { db, empresaId });
            }

            // 4) ctor(object db, int empresaId) (por si el tipo está tipado a una interfaz/base)
            if (db != null)
            {
                foreach (var ctor in t.GetConstructors(flags))
                {
                    var ps = ctor.GetParameters();
                    if (ps.Length == 2 && ps[1].ParameterType == typeof(int))
                    {
                        if (ps[0].ParameterType.IsAssignableFrom(db.GetType()))
                        {
                            return ctor.Invoke(new object[] { db, empresaId });
                        }
                    }
                }
            }

            return null;
        }
    }
}
