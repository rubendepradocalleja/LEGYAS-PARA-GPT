namespace LEGYAS.Facturacion
{
    public static class SiiEndpointResolver
    {
        public static string Resolve(FiscalContext ctx)
        {
            var entorno = (ctx?.SiiEntorno ?? "PRUEBAS").Trim().ToUpperInvariant();
            var terr = (ctx?.SiiTerritorio ?? "COMUN").Trim().ToUpperInvariant();

            // SOAP endpoint (no WSDL). Valores por territorio.
            if (terr == "BIZKAIA")
                return (entorno == "PRODUCCION")
                    ? "https://sii.bizkaia.eus/SSII-FACT/ws/fe/SiiFactFEV1SOAP"
                    : "https://pruapps.bizkaia.eus/SSII-FACT/ws/fe/SiiFactFEV1SOAP";

            if (terr == "GIPUZKOA")
                return (entorno == "PRODUCCION")
                    ? "https://sii-z.egoitza.gipuzkoa.eus/SSII-FACT/ws/fe/SiiFactFEV1SOAP"
                    : "https://sii-z.prep.egoitza.gipuzkoa.eus/SSII-FACT/ws/fe/SiiFactFEV1SOAP";

            if (terr == "ARABA")
                return (entorno == "PRODUCCION")
                    ? "https://sii.araba.eus/SSII-FACT/ws/fe/SiiFactFEV1SOAP"
                    : "https://pruebas-sii.araba.eus/SSII-FACT/ws/fe/SiiFactFEV1SOAP";

            // COMUN (AEAT)
            return (entorno == "PRODUCCION")
                ? "https://www1.agenciatributaria.gob.es/wlpl/SSII-FACT/ws/fe/SiiFactFEV1SOAP"
                : "https://www7.aeat.es/wlpl/SSII-FACT/ws/fe/SiiFactFEV1SOAP";
        }
    }
}
