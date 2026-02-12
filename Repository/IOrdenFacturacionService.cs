using System.Collections.Generic;
using LEGYAS.Model;

namespace LEGYAS.Repository
{
    /// <summary>
    /// Punto ÚNICO para facturar desde una Orden.
    /// Implementación real debe delegar en el módulo de Facturación (SIF/VeriFactu, TicketBAI, SII, contabilidad).
    /// </summary>
    public interface IOrdenFacturacionService
    {
        /// <summary>
        /// Crea BORRADOR de factura desde una orden y la EMITE por el circuito oficial.
        /// Devuelve el ID de factura (interno del módulo de facturación).
        /// </summary>
        long EmitirFacturaDesdeOrden(Orden orden, List<OrdenLinea> lineas);
    }
}
