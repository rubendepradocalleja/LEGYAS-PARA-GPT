using System;
using System.Collections.Generic;
using LEGYAS.Model;
using LEGYAS.Facturacion;

namespace LEGYAS.Repository
{
    /// <summary>
    /// Implementación REAL: usa LEGYAS.Facturacion.FacturacionService.
    /// - SaveBorrador() => crea/actualiza borrador (recalcula bases/IVA/total)
    /// - Emitir(id) => asigna número, bloquea (INMUTABLE) y dispara SIF/Veri*Factu, TicketBAI, SII y contabilidad según tu proyecto.
    /// Compatible C# 7.3.
    /// </summary>
    public sealed class LegyasOrdenFacturacionService : IOrdenFacturacionService
    {
        private readonly long _empresaId;

        public LegyasOrdenFacturacionService(long empresaId)
        {
            _empresaId = empresaId;
        }

        public long EmitirFacturaDesdeOrden(Orden orden, List<OrdenLinea> lineas)
        {
            if (orden == null) throw new ArgumentNullException("orden");
            if (lineas == null) lineas = new List<OrdenLinea>();

            // Mapeo Orden -> Factura (módulo de Facturación existente)
            var f = new Factura();
            f.EmpresaId = (int)_empresaId;
            f.Fecha = DateTime.Today;

            // Cliente
            if (orden.IdCliente > 0) f.ClienteId = orden.IdCliente;

            // Observaciones
            f.Observaciones = (orden.Observaciones ?? "").Trim();

            // Construir líneas
            int ord = 1;
            foreach (var li in lineas)
            {
                if (li == null) continue;

                var concepto = (li.Descripcion ?? "").Trim();
                if (concepto.Length == 0) concepto = li.Tipo ?? "TEXTO";

                var fl = new FacturaLinea();
                fl.Orden = ord;
                fl.Concepto = concepto;

                // Cantidad/Precio. Para TEXTO puro, fuerza 0.
                if (string.Equals(li.Tipo, "TEXTO", StringComparison.OrdinalIgnoreCase))
                {
                    fl.Cantidad = 0m;
                    fl.PrecioUnitario = 0m;
                }
                else
                {
                    fl.Cantidad = li.Cantidad <= 0 ? 1m : li.Cantidad;
                    fl.PrecioUnitario = li.Precio;
                }

                // IVA: por defecto 21%. (Luego lo conectamos a tu configuración fiscal por artículo/cliente)
                fl.IvaPct = 21m;
                fl.DtoPct = 0m;

                f.Lineas.Add(fl);
                ord++;
            }

            // Guardar y emitir por el circuito oficial
            var svc = new FacturacionService(_empresaId);

            long id = svc.SaveBorrador(f);   // crea borrador en SAMOA.MDB (y calcula BI/IVA/TOTAL)
            svc.Emitir(id);                  // asigna número, bloquea e integra SIF/TicketBAI/SII/conta según tu LEGYAS

            return id;
        }
    }
}
