using System;
using System.Globalization;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;

namespace LEGYAS.Security.Licensing
{
    public sealed class LicenseCheckResult
    {
        public bool IsValid;
        public string Reason;
        public LicensePayload Payload;
        public int DaysLeft;
    }

    public static class LicenseService
    {
        // ⚠️ PON AQUÍ TU CLAVE PÚBLICA (XML) (la privada NO debe estar en LEGYAS)
        // Puedes generar un par RSA y pegar aquí el PUBLIC KEY en XML.
        //
        // Ejemplo de formato:
        // <RSAKeyValue><Modulus>...</Modulus><Exponent>...</Exponent></RSAKeyValue>
        //
        // De momento es placeholder: si no lo cambias, NUNCA validará.
        public static string PublicKeyXml = @"
<RSAKeyValue>
  <Modulus>wxBBk5yt+pNJGRDVJiicZ+eQOjoSGAu2Hd5/vYlmtU94PhgE+YKIgAvDYw8W1z97YwlQ2hvlSgSaoQnq6O24WMznGeKA+XfmbFUjr6HzsBWh5qfZTcApZO4xejW93vcVHvwC28NfOdeP34MTgTyqyAvPkIx7fnmNpov3GZOYxRECiI6LVIWowRjrktxIbNQcCUWfBp2HWeL+uqM8O0gzrKH1J7KQX+mo3s3ag7hz+9EsdyM1tIwasGdIEB558zaoXKk95qM0v5tABUVkkblVf1zcO0WIn16EAAtvn0RsuR0Q6GMekVVjkpLqLh7UkGxKPIRhWJoshssCrLMWHDGQiQ==</Modulus>
  <Exponent>AQAB</Exponent>
</RSAKeyValue>";


        public static LicenseCheckResult CheckCurrentLicense()
        {
            var nowUtc = DateTime.UtcNow;
            var raw = LicenseStorage.LoadRaw();

            if (string.IsNullOrWhiteSpace(raw))
                return Fail("No hay licencia instalada.");

            LicenseFile lf;
            try { lf = DeserializeJson<LicenseFile>(raw); }
            catch { return Fail("Licencia corrupta (formato inválido)."); }

            if (lf == null || string.IsNullOrWhiteSpace(lf.PayloadB64) || string.IsNullOrWhiteSpace(lf.SignatureB64))
                return Fail("Licencia incompleta.");

            byte[] payloadBytes, sigBytes;
            try
            {
                payloadBytes = Convert.FromBase64String(lf.PayloadB64.Trim());
                sigBytes = Convert.FromBase64String(lf.SignatureB64.Trim());
            }
            catch
            {
                return Fail("Licencia corrupta (Base64 inválido).");
            }

            // 1) Verificar firma
            if (!VerifySignature(payloadBytes, sigBytes))
                return Fail("Firma inválida. Licencia no autorizada.");

            // 2) Leer payload
            LicensePayload payload;
            try
            {
                var payloadJson = Encoding.UTF8.GetString(payloadBytes);
                payload = DeserializeJson<LicensePayload>(payloadJson);
            }
            catch
            {
                return Fail("Licencia inválida (payload corrupto).");
            }

            if (payload == null)
                return Fail("Licencia inválida (payload vacío).");

            // 3) Validar campos fecha
            DateTime issuedUtc, expiresUtc;
            if (!TryParseUtc(payload.IssuedUtc, out issuedUtc))
                return Fail("Licencia inválida (IssuedUtc no válido).");

            if (!TryParseUtc(payload.ExpiresUtc, out expiresUtc))
                return Fail("Licencia inválida (ExpiresUtc no válido).");

            // 4) Anti-rollback de reloj
            var lastSeen = ClockGuard.LoadLastSeenUtc();
            if (ClockGuard.IsClockRollbackSuspicious(nowUtc, lastSeen))
            {
                return Fail("Reloj del sistema detectado como manipulado. Contacta con soporte.");
            }

            // 5) Check expiración con gracia
            var expiresWithGrace = expiresUtc + ClockGuard.GracePeriod;
            if (nowUtc > expiresWithGrace)
            {
                var r = Fail("Licencia caducada.");
                r.Payload = payload;
                r.DaysLeft = (int)Math.Floor((expiresUtc - nowUtc).TotalDays);
                return r;
            }

            // 6) Machine binding opcional
            if (!string.IsNullOrWhiteSpace(payload.MachineId))
            {
                var mid = MachineFingerprint.GetMachineId();
                if (!string.Equals(payload.MachineId.Trim(), mid, StringComparison.OrdinalIgnoreCase))
                    return Fail("Esta licencia pertenece a otro equipo (MachineId no coincide).");
            }

            // 7) OK -> actualizar lastSeen
            ClockGuard.SaveLastSeenUtc(Max(lastSeen, nowUtc));

            var ok = new LicenseCheckResult();
            ok.IsValid = true;
            ok.Payload = payload;
            ok.Reason = "OK";

            ok.DaysLeft = (int)Math.Ceiling((expiresUtc - nowUtc).TotalDays);
            if (ok.DaysLeft < 0) ok.DaysLeft = 0;

            return ok;
        }

        public static bool TryInstallFromRaw(string raw, out string error)
        {
            error = null;
            if (string.IsNullOrWhiteSpace(raw))
            {
                error = "Pega o selecciona una licencia.";
                return false;
            }

            // Validación rápida antes de guardar
            LicenseFile lf;
            try { lf = DeserializeJson<LicenseFile>(raw); }
            catch
            {
                error = "Formato de licencia inválido.";
                return false;
            }

            if (lf == null || string.IsNullOrWhiteSpace(lf.PayloadB64) || string.IsNullOrWhiteSpace(lf.SignatureB64))
            {
                error = "Licencia incompleta.";
                return false;
            }

            // Intentar check completo (sin persistir lastSeen si falla)
            var tmpPath = LicenseStorage.LicensePath;
            var prev = LicenseStorage.LoadRaw();

            // Guardamos temporalmente para reutilizar CheckCurrentLicense
            if (!LicenseStorage.SaveRaw(raw))
            {
                error = "No se pudo guardar la licencia en disco (permisos).";
                return false;
            }

            var check = CheckCurrentLicense();
            if (!check.IsValid)
            {
                // revertir
                try
                {
                    if (prev == null) LicenseStorage.Remove();
                    else LicenseStorage.SaveRaw(prev);
                }
                catch { }

                error = check.Reason ?? "Licencia inválida.";
                return false;
            }

            return true;
        }

        private static bool VerifySignature(byte[] payloadBytes, byte[] signatureBytes)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(PublicKeyXml)) return false;

                using (var rsa = new RSACryptoServiceProvider())
                {
                    rsa.FromXmlString(PublicKeyXml);

                    // SHA256 con PKCS#1 v1.5
                    return rsa.VerifyData(payloadBytes, new SHA256CryptoServiceProvider(), signatureBytes);
                }
            }
            catch
            {
                return false;
            }
        }

        private static LicenseCheckResult Fail(string reason)
        {
            return new LicenseCheckResult { IsValid = false, Reason = reason ?? "ERROR" };
        }

        private static bool TryParseUtc(string iso, out DateTime utc)
        {
            utc = DateTime.MinValue;
            if (string.IsNullOrWhiteSpace(iso)) return false;

            return DateTime.TryParseExact(
                iso.Trim(),
                "O",
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out utc);
        }

        private static T DeserializeJson<T>(string json) where T : class
        {
            var bytes = Encoding.UTF8.GetBytes(json ?? "");
            using (var ms = new MemoryStream(bytes))
            {
                var ser = new DataContractJsonSerializer(typeof(T));
                return ser.ReadObject(ms) as T;
            }
        }

        private static DateTime Max(DateTime? a, DateTime b)
        {
            if (!a.HasValue) return b;
            return a.Value > b ? a.Value : b;
        }
    }
}
