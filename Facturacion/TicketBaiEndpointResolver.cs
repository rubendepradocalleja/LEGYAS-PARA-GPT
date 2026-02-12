namespace LEGYAS.Facturacion
{
    /// <summary>
    /// Resuelve endpoints TicketBAI por Territorio + Entorno.
    /// - Mantiene firmas "Resolve(...)" y "ResolveQrBase(...)" para compatibilidad.
    /// - No duplica circuito: solo centraliza URLs.
    /// </summary>
    public static class TicketBaiEndpointResolver
    {
        /// <summary>
        /// Compat: algunos sitios llaman Resolve(...) esperando el endpoint de ALTA.
        /// </summary>
        public static string Resolve(FiscalContext ctx) => ResolveAlta(ctx);

        /// <summary>
        /// Endpoint de ALTA (envío de facturas).
        /// </summary>
        public static string ResolveAlta(FiscalContext ctx)
        {
            var terr = (ctx?.TbaiTerritorio ?? "ARABA").Trim().ToUpperInvariant();
            var ent = (ctx?.TbaiEntorno ?? "PRUEBAS").Trim().ToUpperInvariant();

            // ===== ARABA / ÁLAVA =====
            if (terr == "ARABA" || terr == "ALAVA" || terr == "ÁLAVA")
            {
                return (ent == "PRODUCCION" || ent == "PRODUCCIÓN")
                    ? "https://ticketbai.araba.eus/TicketBAI/v1/facturas/"
                    : "https://pruebas-ticketbai.araba.eus/TicketBAI/v1/facturas/";
            }

            // ===== GIPUZKOA =====
            if (terr == "GIPUZKOA")
            {
                return (ent == "PRODUCCION" || ent == "PRODUCCIÓN")
                    ? "https://tbai.egoitza.gipuzkoa.eus/sarrerak/alta"
                    : "https://tbai-z.egoitza.gipuzkoa.eus/sarrerak/alta";
            }

            // ===== BIZKAIA ===== (BATUZ - servicio entradas)
            // Alta / modificación / anulación se presentan en el mismo endpoint de "aurkezpena".
            return (ent == "PRODUCCION" || ent == "PRODUCCIÓN")
                ? "https://sarrerak.bizkaia.eus/N3B4000M/aurkezpena"
                : "https://pruesarrerak.bizkaia.eus/N3B4000M/aurkezpena";
        }

        /// <summary>
        /// Endpoint de ANULACIÓN (baja).
        /// </summary>
        public static string ResolveAnulacion(FiscalContext ctx)
        {
            var terr = (ctx?.TbaiTerritorio ?? "ARABA").Trim().ToUpperInvariant();
            var ent = (ctx?.TbaiEntorno ?? "PRUEBAS").Trim().ToUpperInvariant();

            // ===== ARABA / ÁLAVA =====
            if (terr == "ARABA" || terr == "ALAVA" || terr == "ÁLAVA")
            {
                return (ent == "PRODUCCION" || ent == "PRODUCCIÓN")
                    ? "https://ticketbai.araba.eus/TicketBAI/v1/anulaciones/"
                    : "https://pruebas-ticketbai.araba.eus/TicketBAI/v1/anulaciones/";
            }

            // ===== GIPUZKOA =====
            if (terr == "GIPUZKOA")
            {
                return (ent == "PRODUCCION" || ent == "PRODUCCIÓN")
                    ? "https://tbai.egoitza.gipuzkoa.eus/sarrerak/baja"
                    : "https://tbai-z.egoitza.gipuzkoa.eus/sarrerak/baja";
            }

            // ===== BIZKAIA =====
            // En Bizkaia se presenta también por "aurkezpena" (el XML determina el tipo).
            return (ent == "PRODUCCION" || ent == "PRODUCCIÓN")
                ? "https://sarrerak.bizkaia.eus/N3B4000M/aurkezpena"
                : "https://pruesarrerak.bizkaia.eus/N3B4000M/aurkezpena";
        }

        /// <summary>
        /// URL base para comprobación/lectura QR (la que se incrusta en el QR con params).
        /// Nota: cada territorio publica su base.
        /// </summary>
        public static string ResolveQrBase(FiscalContext ctx)
        {
            var terr = (ctx?.TbaiTerritorio ?? "ARABA").Trim().ToUpperInvariant();
            var ent = (ctx?.TbaiEntorno ?? "PRUEBAS").Trim().ToUpperInvariant();

            if (terr == "BIZKAIA")
                return "https://batuz.eus/QRTBAI/"; // Bizkaia (con /)

            if (terr == "GIPUZKOA")
                return "https://tbai.egoitza.gipuzkoa.eus/qr/"; // Gipuzkoa (con /)

            // ARABA / ÁLAVA
            // En la web oficial de Araba se indica: https://ticketbai.araba.eus/tbai/qrtbai/
            return (ent == "PRODUCCION" || ent == "PRODUCCIÓN")
                ? "https://ticketbai.araba.eus/tbai/qrtbai/"
                : "https://pruebas-ticketbai.araba.eus/tbai/qrtbai/";
        }
    }
}
