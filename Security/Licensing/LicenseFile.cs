using System.Runtime.Serialization;

namespace LEGYAS.Security.Licensing
{
    // Formato guardado en disco:
    // {
    //   "PayloadB64": "base64(json payload)",
    //   "SignatureB64": "base64(signature over payload-bytes)"
    // }
    [DataContract]
    public sealed class LicenseFile
    {
        [DataMember(Order = 1)]
        public string PayloadB64 { get; set; } = "";

        [DataMember(Order = 2)]
        public string SignatureB64 { get; set; } = "";
    }
}
