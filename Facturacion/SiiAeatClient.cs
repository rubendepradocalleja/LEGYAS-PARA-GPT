// REEMPLAZAR ENTERO: Facturacion/SiiAeatClient.cs
using LEGYAS.Facturacion.Net;
using System;
using System.Collections.Generic;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Xml;

namespace LEGYAS.Facturacion
{
    /// <summary>
    /// Cliente único SII (NO duplicar llamadas HTTP).
    /// Usa el tipo SiiSendResult que YA existe en SiiService.cs.
    /// </summary>
    public static class SiiAeatClient
    {
        public static SiiSendResult SendEmitida(FiscalContext ctx, string soapXml)
        {
            if (ctx == null) throw new ArgumentNullException(nameof(ctx));
            if (string.IsNullOrWhiteSpace(soapXml)) throw new ArgumentException("SOAP vacío.");

            var url = SiiEndpointResolver.Resolve(ctx);
            if (string.IsNullOrWhiteSpace(url)) throw new InvalidOperationException("Endpoint SII vacío.");

            X509Certificate2 cert = null;
            if (!string.IsNullOrWhiteSpace(ctx.SiiCertRuta))
                cert = FiscalCertLoader.LoadFromPath(ctx.SiiCertRuta, ctx.SiiCertPassword);

            if (cert == null)
                throw new InvalidOperationException("SII: certificado no configurado (SiiCertRuta).");

            var headers = new Dictionary<string, string>
            {
                { "Accept", "text/xml" },
                { "SOAPAction", "" }
            };

            var http = FiscalHttp.Post(
                url,
                Encoding.UTF8.GetBytes(soapXml),
                "text/xml; charset=utf-8",
                cert,
                headers,
                timeoutMs: 90000
            );

            return ParseSoapResponse(http.Body ?? "");
        }

        private static SiiSendResult ParseSoapResponse(string soap)
        {
            var r = new SiiSendResult
            {
                Ok = false,
                Csv = "",
                EstadoEnvio = "",
                RespuestaRaw = soap ?? ""
            };

            if (string.IsNullOrWhiteSpace(soap))
            {
                r.EstadoEnvio = "ERROR";
                return r;
            }

            try
            {
                var doc = new XmlDocument { PreserveWhitespace = true };
                doc.LoadXml(soap);

                string csv =
                    FindFirstByLocalName(doc, "CSV") ??
                    FindFirstByLocalName(doc, "Csv") ??
                    "";

                string estado =
                    FindFirstByLocalName(doc, "EstadoEnvio") ??
                    FindFirstByLocalName(doc, "EstadoRegistro") ??
                    FindFirstByLocalName(doc, "Estado") ??
                    "";

                string codErr =
                    FindFirstByLocalName(doc, "CodigoError") ??
                    "";

                r.Csv = (csv ?? "").Trim();
                r.EstadoEnvio = (estado ?? "").Trim();

                // Si viene error -> KO
                if (!string.IsNullOrWhiteSpace(codErr))
                {
                    r.Ok = false;
                    r.EstadoEnvio = "ERROR";
                    return r;
                }

                // Heurística OK
                r.Ok = !string.IsNullOrWhiteSpace(r.Csv) || !string.IsNullOrWhiteSpace(r.EstadoEnvio);
                if (r.Ok && string.IsNullOrWhiteSpace(r.EstadoEnvio))
                    r.EstadoEnvio = "ENVIADO";

                // Si el estado contiene "Incorrecto" -> KO
                if (r.EstadoEnvio.IndexOf("INCORRECT", StringComparison.OrdinalIgnoreCase) >= 0)
                    r.Ok = false;

                return r;
            }
            catch
            {
                r.Ok = false;
                r.EstadoEnvio = "ERROR";
                return r;
            }
        }

        private static string FindFirstByLocalName(XmlDocument doc, string localName)
        {
            if (doc == null || string.IsNullOrWhiteSpace(localName)) return null;
            try
            {
                var n = doc.SelectSingleNode("//*[local-name()='" + localName + "']");
                return n?.InnerText;
            }
            catch
            {
                return null;
            }
        }
    }
}
