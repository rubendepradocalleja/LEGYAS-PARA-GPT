// NUEVO: Facturacion/TicketBaiClient.cs
using LEGYAS.Facturacion.Net;
using System;
using System.Collections.Generic;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Xml;

namespace LEGYAS.Facturacion
{
    public sealed class TicketBaiSendResult
    {
        public bool Ok;
        public string TbaiId;
        public string Huella;
        public string Qr;
        public string Raw;
    }

    /// <summary>
    /// Cliente único TicketBAI (NO duplicar envío).
    /// - Firma XAdES-EPES
    /// - POST por territorio (resolver)
    /// - Parse respuesta
    /// </summary>
    public static class TicketBaiClient
    {
        public static TicketBaiSendResult SendAlta(FiscalContext ctx, string unsignedXml)
        {
            return SendCore(ctx, unsignedXml, isAnulacion: false);
        }

        public static TicketBaiSendResult SendAnulacion(FiscalContext ctx, string unsignedXml)
        {
            return SendCore(ctx, unsignedXml, isAnulacion: true);
        }

        private static TicketBaiSendResult SendCore(FiscalContext ctx, string unsignedXml, bool isAnulacion)
        {
            if (ctx == null) throw new ArgumentNullException(nameof(ctx));
            if (string.IsNullOrWhiteSpace(unsignedXml)) throw new ArgumentException("XML vacío.");

            var url = isAnulacion ? TicketBaiEndpointResolver.ResolveAnulacion(ctx)
                                  : TicketBaiEndpointResolver.ResolveAlta(ctx);

            if (string.IsNullOrWhiteSpace(url))
                throw new InvalidOperationException("Endpoint TicketBAI vacío.");

            if (string.IsNullOrWhiteSpace(ctx.TbaiCertRuta))
                throw new InvalidOperationException("TicketBAI: certificado no configurado (TbaiCertRuta).");

            X509Certificate2 cert = FiscalCertLoader.LoadFromPath(ctx.TbaiCertRuta, ctx.TbaiCertPassword);
            if (cert == null) throw new InvalidOperationException("TicketBAI: no se pudo cargar certificado.");

            // 1) Firmar (XAdES-EPES)
            string signedXml = TicketBaiXadesSigner.SignTicketBaiXml(unsignedXml, ctx, cert);

            // 2) Enviar
            var headers = new Dictionary<string, string>
            {
                { "Accept", "application/xml" }
            };

            var http = FiscalHttp.Post(
                url,
                Encoding.UTF8.GetBytes(signedXml),
                "application/xml; charset=utf-8",
                cert,
                headers,
                timeoutMs: 90000
            );

            // 3) Parsear respuesta
            var parsed = ParseResponse(ctx, http.Body ?? "");
            parsed.Raw = http.Body ?? "";
            return parsed;
        }

        private static TicketBaiSendResult ParseResponse(FiscalContext ctx, string xml)
        {
            var r = new TicketBaiSendResult { Ok = false, Raw = xml ?? "" };

            if (string.IsNullOrWhiteSpace(xml))
                return r;

            try
            {
                var doc = new XmlDocument { PreserveWhitespace = true };
                doc.LoadXml(xml);

                string tbaiId =
                    FindFirst(doc, "IdTicketBai") ??
                    FindFirst(doc, "IDTicketBai") ??
                    FindFirst(doc, "Identificador") ??
                    FindFirst(doc, "idTicketBai") ??
                    "";

                string huella =
                    FindFirst(doc, "HuellaTBAI") ??
                    FindFirst(doc, "huellaTBAI") ??
                    FindFirst(doc, "Huella") ??
                    "";

                string qr =
                    FindFirst(doc, "CodigoQR") ??
                    FindFirst(doc, "codigoQR") ??
                    FindFirst(doc, "QR") ??
                    "";

                string codErr = FindFirst(doc, "CodigoError") ?? FindFirst(doc, "codigoError") ?? "";
                if (!string.IsNullOrWhiteSpace(codErr))
                {
                    r.Ok = false;
                    r.TbaiId = tbaiId;
                    r.Huella = huella;
                    r.Qr = qr;
                    return r;
                }

                // A veces la anulación responde sin id/huella, pero con "Estado=OK"
                string estado = FindFirst(doc, "Estado") ?? FindFirst(doc, "estado") ?? "";
                bool okByEstado = string.Equals((estado ?? "").Trim(), "OK", StringComparison.OrdinalIgnoreCase) ||
                                  string.Equals((estado ?? "").Trim(), "Correcto", StringComparison.OrdinalIgnoreCase);

                // OK si: hay id o huella o estado OK o al menos no hay error y hay respuesta XML
                r.Ok = okByEstado || !string.IsNullOrWhiteSpace(tbaiId) || !string.IsNullOrWhiteSpace(huella);

                r.TbaiId = tbaiId;
                r.Huella = huella;

                if (string.IsNullOrWhiteSpace(qr) && !string.IsNullOrWhiteSpace(tbaiId))
                {
                    var baseQr = TicketBaiEndpointResolver.ResolveQrBase(ctx) ?? "";
                    if (!string.IsNullOrWhiteSpace(baseQr))
                        qr = baseQr.TrimEnd('/') + "/?id=" + Uri.EscapeDataString(tbaiId);
                }

                r.Qr = qr ?? "";
                return r;
            }
            catch
            {
                r.Ok = false;
                return r;
            }
        }

        private static string FindFirst(XmlDocument doc, string localName)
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
