using System;
using System.IO;

namespace LEGYAS.Facturacion
{
    /// <summary>
    /// Validaciones mínimas previas a encolar/procesar envíos fiscales.
    /// IMPORTANTE: Adaptado a las propiedades reales de FiscalContext en LEGYAS.
    /// </summary>
    public static class FiscalValidationService
    {
        public sealed class FiscalValidationResult
        {
            public bool Ok { get; }
            public string Message { get; }

            public FiscalValidationResult(bool ok, string message)
            {
                Ok = ok;
                Message = message ?? "";
            }

            public static FiscalValidationResult Success() => new FiscalValidationResult(true, "OK");
            public static FiscalValidationResult Fail(string msg) => new FiscalValidationResult(false, msg);
        }

        // --- SII ---
        public static FiscalValidationResult ValidateForSii(FiscalContext ctx)
        {
            if (ctx == null) return FiscalValidationResult.Fail("Contexto fiscal nulo.");

            // Entorno siempre debe existir (PRUEBAS/PRODUCCION)
            if (string.IsNullOrWhiteSpace(ctx.SiiEntorno))
                return FiscalValidationResult.Fail("SII: Falta entorno (PRUEBAS/PRODUCCION).");

            // En PRODUCCION exigimos certificado (ruta existente). En PRUEBAS permitimos vacío.
            if (string.Equals(ctx.SiiEntorno.Trim(), "PRODUCCION", StringComparison.OrdinalIgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(ctx.SiiCertRuta))
                    return FiscalValidationResult.Fail("SII: Falta ruta del certificado para PRODUCCION.");

                if (!File.Exists(ctx.SiiCertRuta))
                    return FiscalValidationResult.Fail("SII: No existe el certificado en la ruta indicada.");
            }

            return FiscalValidationResult.Success();
        }

        // Alias usados por distintas partes del proyecto
        public static FiscalValidationResult ValidateForSiiResult(FiscalContext ctx) => ValidateForSii(ctx);

        // --- TicketBAI ---
        public static FiscalValidationResult ValidateForTbai(FiscalContext ctx)
        {
            if (ctx == null) return FiscalValidationResult.Fail("Contexto fiscal nulo.");

            if (string.IsNullOrWhiteSpace(ctx.TbaiEntorno))
                return FiscalValidationResult.Fail("TicketBAI: Falta entorno (PRUEBAS/PRODUCCION).");

            if (string.IsNullOrWhiteSpace(ctx.TbaiTerritorio))
                return FiscalValidationResult.Fail("TicketBAI: Falta territorio (Araba/Bizkaia/Gipuzkoa...).");

            // En PRODUCCION exigimos certificado (ruta existente). En PRUEBAS permitimos vacío.
            if (string.Equals(ctx.TbaiEntorno.Trim(), "PRODUCCION", StringComparison.OrdinalIgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(ctx.TbaiCertRuta))
                    return FiscalValidationResult.Fail("TicketBAI: Falta ruta del certificado para PRODUCCION.");

                if (!File.Exists(ctx.TbaiCertRuta))
                    return FiscalValidationResult.Fail("TicketBAI: No existe el certificado en la ruta indicada.");
            }

            return FiscalValidationResult.Success();
        }

        // Alias (distintos nombres en el proyecto)
        public static FiscalValidationResult ValidateForTicketBai(FiscalContext ctx) => ValidateForTbai(ctx);
        public static FiscalValidationResult ValidateForTbaiResult(FiscalContext ctx) => ValidateForTbai(ctx);

        // --- LROE ---
        public static FiscalValidationResult ValidateForLroeExport(FiscalContext ctx)
        {
            if (ctx == null) return FiscalValidationResult.Fail("Contexto fiscal nulo.");

            if (string.IsNullOrWhiteSpace(ctx.LroeRutaExport))
                return FiscalValidationResult.Fail("LROE: No hay ruta de exportación configurada.");

            // No obligamos a que exista (puede crearse), pero sí validamos que sea ruta válida.
            try
            {
                var full = Path.GetFullPath(ctx.LroeRutaExport);
                if (string.IsNullOrWhiteSpace(full))
                    return FiscalValidationResult.Fail("LROE: Ruta de exportación inválida.");
            }
            catch
            {
                return FiscalValidationResult.Fail("LROE: Ruta de exportación inválida.");
            }

            return FiscalValidationResult.Success();
        }

        public static FiscalValidationResult ValidateForLroeExportResult(FiscalContext ctx) => ValidateForLroeExport(ctx);
    }
}
