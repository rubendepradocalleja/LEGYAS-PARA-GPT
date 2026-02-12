using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace LEGYAS.Facturacion.Net
{
    public sealed class FiscalHttpResult
    {
        public int StatusCode;
        public string Body;
        public string ContentType;
    }

    public static class FiscalHttp
    {
        public static FiscalHttpResult Post(
            string url,
            byte[] body,
            string contentType,
            X509Certificate2 clientCert,
            IDictionary<string, string> headers,
            int timeoutMs = 90000)
        {
            if (string.IsNullOrWhiteSpace(url)) throw new ArgumentException("URL vacía.");

            ServicePointManager.SecurityProtocol =
                (SecurityProtocolType)3072 /*Tls12*/ |
                (SecurityProtocolType)768  /*Tls11*/ |
                (SecurityProtocolType)192  /*Tls*/;

            var req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "POST";
            req.Timeout = timeoutMs;
            req.ReadWriteTimeout = timeoutMs;
            req.AllowAutoRedirect = true;
            req.ContentType = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType;

            if (clientCert != null)
                req.ClientCertificates.Add(clientCert);

            if (headers != null)
            {
                foreach (var kv in headers)
                {
                    if (string.IsNullOrWhiteSpace(kv.Key)) continue;
                    req.Headers[kv.Key] = kv.Value ?? "";
                }
            }

            if (body == null) body = new byte[0];
            req.ContentLength = body.Length;

            using (var rs = req.GetRequestStream())
                rs.Write(body, 0, body.Length);

            try
            {
                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var sr = new StreamReader(resp.GetResponseStream() ?? Stream.Null, Encoding.UTF8))
                {
                    return new FiscalHttpResult
                    {
                        StatusCode = (int)resp.StatusCode,
                        ContentType = resp.ContentType ?? "",
                        Body = sr.ReadToEnd()
                    };
                }
            }
            catch (WebException wex)
            {
                var bodyErr = "";
                int code = 0;
                try
                {
                    if (wex.Response is HttpWebResponse r)
                    {
                        code = (int)r.StatusCode;
                        using (var sr = new StreamReader(r.GetResponseStream() ?? Stream.Null, Encoding.UTF8))
                            bodyErr = sr.ReadToEnd();
                    }
                }
                catch { }

                throw new InvalidOperationException($"HTTP ERROR {code}. {bodyErr}", wex);
            }
        }
    }
}
