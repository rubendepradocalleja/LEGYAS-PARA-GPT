using System;
using System.IO;
using System.Security.Cryptography.X509Certificates;

namespace LEGYAS.Facturacion
{
    /// <summary>
    /// Carga de certificados (PFX) para envíos fiscales.
    /// En modo MVP/simulado, puede devolverse null si no hay ruta.
    /// </summary>
    public static class FiscalCertLoader
    {
        public static X509Certificate2 LoadFromPath(string pfxPath, string password)
        {
            pfxPath = (pfxPath ?? "").Trim();

            if (string.IsNullOrWhiteSpace(pfxPath))
                return null;

            if (!File.Exists(pfxPath))
                throw new FileNotFoundException("No existe el certificado PFX.", pfxPath);

            // Flags compatibles con servicios + evita prompts de UI en Windows.
            return new X509Certificate2(
                pfxPath,
                password ?? "",
                X509KeyStorageFlags.MachineKeySet | X509KeyStorageFlags.PersistKeySet | X509KeyStorageFlags.Exportable
            );
        }
    }
}
