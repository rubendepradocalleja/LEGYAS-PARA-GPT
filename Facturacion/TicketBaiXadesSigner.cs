// REEMPLAZAR ENTERO: Facturacion/TicketBaiXadesSigner.cs
using System;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Xml;

namespace LEGYAS.Facturacion
{
    /// <summary>
    /// Firma XAdES-EPES mínima para TicketBAI (net48).
    /// - Solo firma (NO envía). Circuito: Builder -> Signer -> Client -> Procesador.
    /// </summary>
    public static class TicketBaiXadesSigner
    {
        private const string DS = "http://www.w3.org/2000/09/xmldsig#";
        private const string XADES = "http://uri.etsi.org/01903/v1.3.2#";

        public static string SignTicketBaiXml(string unsignedXml, FiscalContext ctx, X509Certificate2 cert)
        {
            if (string.IsNullOrWhiteSpace(unsignedXml)) throw new ArgumentException("XML vacío.");
            if (ctx == null) throw new ArgumentNullException(nameof(ctx));
            if (cert == null) throw new ArgumentNullException(nameof(cert));
            if (!cert.HasPrivateKey) throw new InvalidOperationException("Certificado sin clave privada.");

            // EPES requiere policy (si no la tienes, configúralo en FC_EMPRESA_CONFIG)
            if (string.IsNullOrWhiteSpace(ctx.TbaiPolicyUrl) ||
                string.IsNullOrWhiteSpace(ctx.TbaiPolicyHashB64))
            {
                throw new InvalidOperationException("TicketBAI: faltan datos de Policy (TbaiPolicyUrl / TbaiPolicyHashB64).");
            }

            var doc = new XmlDocument { PreserveWhitespace = true };
            doc.LoadXml(unsignedXml);

            string sigId = "SIG-" + Guid.NewGuid().ToString("N");
            string signedPropsId = "SignedProperties-" + Guid.NewGuid().ToString("N");

            var signedXml = new SignedXml(doc);

            // Clave RSA
            var rsa = cert.GetRSAPrivateKey();
            if (rsa != null) signedXml.SigningKey = rsa;
            else signedXml.SigningKey = cert.PrivateKey;

            signedXml.SignedInfo.CanonicalizationMethod = SignedXml.XmlDsigExcC14NTransformUrl;
            signedXml.SignedInfo.SignatureMethod = SignedXml.XmlDsigRSASHA256Url;

            // Referencia al documento (enveloped)
            var rDoc = new Reference("");
            rDoc.DigestMethod = SignedXml.XmlDsigSHA256Url;
            rDoc.AddTransform(new XmlDsigEnvelopedSignatureTransform());
            rDoc.AddTransform(new XmlDsigExcC14NTransform());
            signedXml.AddReference(rDoc);

            // Referencia a SignedProperties (XAdES)
            var rProps = new Reference("#" + signedPropsId);
            rProps.Type = "http://uri.etsi.org/01903#SignedProperties";
            rProps.DigestMethod = SignedXml.XmlDsigSHA256Url;
            rProps.AddTransform(new XmlDsigExcC14NTransform());
            signedXml.AddReference(rProps);

            // KeyInfo X509
            var ki = new KeyInfo();
            var x509 = new KeyInfoX509Data(cert);
            x509.AddSubjectName(cert.Subject);
            ki.AddClause(x509);
            signedXml.KeyInfo = ki;

            // XAdES Object como DataObject (usando LoadXml para evitar DataObject de WinForms)
            var xadesObj = BuildXadesDataObject(sigId, signedPropsId, ctx, cert);
            signedXml.AddObject(xadesObj);

            signedXml.ComputeSignature();

            XmlElement xmlSig = signedXml.GetXml();
            xmlSig.SetAttribute("Id", sigId);

            doc.DocumentElement.AppendChild(doc.ImportNode(xmlSig, true));
            return doc.OuterXml;
        }

        private static System.Security.Cryptography.Xml.DataObject BuildXadesDataObject(
            string sigId, string signedPropsId, FiscalContext ctx, X509Certificate2 cert)
        {
            var xdoc = new XmlDocument { PreserveWhitespace = true };

            XmlElement qualifyingProps = xdoc.CreateElement("xades", "QualifyingProperties", XADES);
            qualifyingProps.SetAttribute("Target", "#" + sigId);

            XmlElement signedProps = xdoc.CreateElement("xades", "SignedProperties", XADES);
            signedProps.SetAttribute("Id", signedPropsId);

            XmlElement ssp = xdoc.CreateElement("xades", "SignedSignatureProperties", XADES);

            // SigningTime
            XmlElement signingTime = xdoc.CreateElement("xades", "SigningTime", XADES);
            signingTime.InnerText = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss");
            ssp.AppendChild(signingTime);

            // SigningCertificate
            XmlElement signingCert = xdoc.CreateElement("xades", "SigningCertificate", XADES);
            XmlElement certEl = xdoc.CreateElement("xades", "Cert", XADES);

            XmlElement certDigest = xdoc.CreateElement("xades", "CertDigest", XADES);
            XmlElement dm = xdoc.CreateElement("ds", "DigestMethod", DS);
            dm.SetAttribute("Algorithm", SignedXml.XmlDsigSHA256Url);

            XmlElement dv = xdoc.CreateElement("ds", "DigestValue", DS);
            dv.InnerText = ComputeSha256B64(cert.RawData);

            certDigest.AppendChild(dm);
            certDigest.AppendChild(dv);

            XmlElement issuerSerial = xdoc.CreateElement("xades", "IssuerSerial", XADES);
            XmlElement iname = xdoc.CreateElement("ds", "X509IssuerName", DS);
            iname.InnerText = cert.Issuer;

            XmlElement snum = xdoc.CreateElement("ds", "X509SerialNumber", DS);
            snum.InnerText = cert.SerialNumber;

            issuerSerial.AppendChild(iname);
            issuerSerial.AppendChild(snum);

            certEl.AppendChild(certDigest);
            certEl.AppendChild(issuerSerial);

            signingCert.AppendChild(certEl);
            ssp.AppendChild(signingCert);

            // SignaturePolicyIdentifier (EPES)
            XmlElement spi = xdoc.CreateElement("xades", "SignaturePolicyIdentifier", XADES);
            XmlElement spid = xdoc.CreateElement("xades", "SignaturePolicyId", XADES);

            XmlElement sigPolicyId = xdoc.CreateElement("xades", "SigPolicyId", XADES);
            XmlElement identifier = xdoc.CreateElement("xades", "Identifier", XADES);
            identifier.InnerText = (ctx.TbaiPolicyUrl ?? "").Trim();
            sigPolicyId.AppendChild(identifier);
            spid.AppendChild(sigPolicyId);

            XmlElement sigPolicyHash = xdoc.CreateElement("xades", "SigPolicyHash", XADES);
            XmlElement dm2 = xdoc.CreateElement("ds", "DigestMethod", DS);
            dm2.SetAttribute("Algorithm",
                string.IsNullOrWhiteSpace(ctx.TbaiPolicyHashAlg) ? SignedXml.XmlDsigSHA256Url : ctx.TbaiPolicyHashAlg);

            XmlElement dv2 = xdoc.CreateElement("ds", "DigestValue", DS);
            dv2.InnerText = (ctx.TbaiPolicyHashB64 ?? "").Trim();

            sigPolicyHash.AppendChild(dm2);
            sigPolicyHash.AppendChild(dv2);
            spid.AppendChild(sigPolicyHash);

            if (!string.IsNullOrWhiteSpace(ctx.TbaiPolicyQualifierUrl))
            {
                XmlElement spqs = xdoc.CreateElement("xades", "SigPolicyQualifiers", XADES);
                XmlElement spq = xdoc.CreateElement("xades", "SigPolicyQualifier", XADES);
                XmlElement spuri = xdoc.CreateElement("xades", "SPURI", XADES);
                spuri.InnerText = ctx.TbaiPolicyQualifierUrl.Trim();

                spq.AppendChild(spuri);
                spqs.AppendChild(spq);
                spid.AppendChild(spqs);
            }

            spi.AppendChild(spid);
            ssp.AppendChild(spi);

            signedProps.AppendChild(ssp);
            qualifyingProps.AppendChild(signedProps);

            // Cargar en DataObject
            var dataObj = new System.Security.Cryptography.Xml.DataObject();
            dataObj.Id = "XadesObject-" + Guid.NewGuid().ToString("N");

            // Debe ser un XmlElement único
            dataObj.LoadXml(qualifyingProps);
            return dataObj;
        }

        private static string ComputeSha256B64(byte[] data)
        {
            using (var sha = SHA256.Create())
            {
                var hash = sha.ComputeHash(data ?? new byte[0]);
                return Convert.ToBase64String(hash);
            }
        }
    }
}
