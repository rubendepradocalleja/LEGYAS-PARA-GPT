// REEMPLAZAR ENTERO: Recibos/RecibosCarteraActionInvoker.cs
using System;
using System.Collections.Generic;
using System.Linq;
using LEGYAS.Data;

namespace LEGYAS.Recibos
{
    /// <summary>
    /// Invocador único para acciones masivas en cartera.
    /// Antes: usaba SAMOA.MDB + reflexión + columnas no garantizadas.
    /// Ahora: usa el circuito real (RecibosService) y la BD principal.
    /// </summary>
    public static class RecibosCarteraActionInvoker
    {
        private static AccessDb OpenDbSmart()
        {
            if (DbSession.IsReady) return DbSession.OpenDb();
            return AccessDb.OpenMain();
        }

        public static int Cobrar(IEnumerable<long> reciboIds, long? bancoId, DateTime fechaCobro, bool contabilizar)
        {
            var ids = (reciboIds ?? Enumerable.Empty<long>()).Where(x => x > 0).Distinct().ToList();
            if (ids.Count == 0) return 0;

            using (var db = OpenDbSmart())
            {
                var rs = new RecibosService(db);
                rs.CobrarMasivoYContabilizar(ids, bancoId, fechaCobro, contabilizar);
            }

            return ids.Count;
        }

        public static int MarcarImpagado(IEnumerable<long> reciboIds, DateTime fecha, string motivo)
        {
            var ids = (reciboIds ?? Enumerable.Empty<long>()).Where(x => x > 0).Distinct().ToList();
            if (ids.Count == 0) return 0;

            using (var db = OpenDbSmart())
            {
                var rs = new RecibosService(db);
                rs.MarcarImpagadoBulk(ids, fecha, motivo);
            }

            return ids.Count;
        }

        public static int MarcarRemesado(IEnumerable<long> reciboIds, long remesaId, DateTime fechaEnvio)
        {
            var ids = (reciboIds ?? Enumerable.Empty<long>()).Where(x => x > 0).Distinct().ToList();
            if (ids.Count == 0) return 0;

            using (var db = OpenDbSmart())
            {
                var rs = new RecibosService(db);
                rs.MarcarRemesadoBulk(ids, remesaId, fechaEnvio);
            }

            return ids.Count;
        }
    }
}
