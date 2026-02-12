using System;
using System.Runtime.Serialization;

namespace LEGYAS.Security.Licensing
{
    [DataContract]
    public sealed class LicensePayload
    {
        // Identidad cliente
        [DataMember(Order = 1)]
        public string CustomerId { get; set; } = "";

        // Fecha de emisión y caducidad (UTC)
        [DataMember(Order = 2)]
        public string IssuedUtc { get; set; } = "";     // ISO 8601

        [DataMember(Order = 3)]
        public string ExpiresUtc { get; set; } = "";    // ISO 8601

        // Ligado opcional a una máquina
        [DataMember(Order = 4)]
        public string MachineId { get; set; } = "";     // si no se usa, vacío

        // Opcional: texto libre (plan, notas, módulos, etc.)
        [DataMember(Order = 5)]
        public string Notes { get; set; } = "";
    }
}
