using System;
using System.Data;
using System.Text.RegularExpressions;

namespace LEGYAS.Facturacion
{
    public static class FiscalFacturaValidationService
    {
        public static void ValidateForSii(DataRow empresaRow, Factura factura)
        {
            if (empresaRow == null) throw new ArgumentNullException(nameof(empresaRow));
            if (factura == null) throw new ArgumentNullException(nameof(factura));

            var cif = Convert.ToString(empresaRow["CIF"] ?? "").Trim();

            // SII REAL vs SIMULADO:
            // - Si hay certificado SII => realSend=true => exigimos CIF/NIF.
            // - Si NO hay certificado => simulado => NO bloqueamos por CIF vacío (QA / entornos mínimos).
            if (string.IsNullOrWhiteSpace(cif))
            {
                var empresaId = TryGetEmpresaId(empresaRow);
                FiscalContext ctx = null;

                try { if (empresaId > 0) ctx = FiscalContextLoader.Load(empresaId); } catch { }

                bool realSend = ctx != null && !string.IsNullOrWhiteSpace(ctx.SiiCertRuta);

                if (realSend)
                    throw new InvalidOperationException("SII: la empresa no tiene CIF/NIF configurado (SAMOA.EMPRESAS.CIF).");

                // SIMULADO: permitido (no tiramos excepción)
            }

            if (factura.Numero <= 0)
                throw new InvalidOperationException("SII: la factura no tiene número válido.");

            if (factura.Fecha == default(DateTime))
                throw new InvalidOperationException("SII: la factura no tiene fecha válida.");
        }

        /// <summary>
        /// Validación para TicketBAI (ALTA/EMISIÓN).
        /// NO bloquea simulado: si no hay cert => no exigimos datos EPES, ni bloqueamos por CIF/NIF vacío/formato.
        /// </summary>
        public static void ValidateForTbai(FiscalContext ctx, DataRow empresaRow, Factura factura)
        {
            if (ctx == null) throw new ArgumentNullException(nameof(ctx));
            if (empresaRow == null) throw new ArgumentNullException(nameof(empresaRow));
            if (factura == null) throw new ArgumentNullException(nameof(factura));

            if (!ctx.TBaiActivo)
                throw new InvalidOperationException("TicketBAI: no está activo para esta empresa.");

            // REAL si hay cert. Si no hay cert => SIMULADO permitido.
            bool realSend = !string.IsNullOrWhiteSpace(ctx.TBaiCertRuta);

            var nifEmisor = Convert.ToString(empresaRow["CIF"] ?? "").Trim().ToUpperInvariant();

            if (string.IsNullOrWhiteSpace(nifEmisor))
            {
                if (realSend)
                    throw new InvalidOperationException("TicketBAI: la empresa no tiene CIF/NIF configurado (SAMOA.EMPRESAS.CIF).");

                // SIMULADO: no bloqueamos (placeholder opcional por si el builder lo imprime)
                nifEmisor = "B00000000";
            }

            if (!LooksLikeNif(nifEmisor))
            {
                if (realSend)
                    throw new InvalidOperationException("TicketBAI: CIF/NIF del emisor no parece válido.");

                // SIMULADO: permitido
            }

            if (factura.Numero <= 0)
                throw new InvalidOperationException("TicketBAI: la factura no tiene número válido.");

            if (factura.Fecha == default(DateTime))
                throw new InvalidOperationException("TicketBAI: la factura no tiene fecha válida.");

            if (factura.Lineas == null || factura.Lineas.Count == 0)
                throw new InvalidOperationException("TicketBAI: la factura no tiene líneas.");

            if (realSend)
            {
                // Datos software garante (necesarios para XML y/o aceptación)
                if (string.IsNullOrWhiteSpace(ctx.TBaiLicenciaTBAI))
                    throw new InvalidOperationException("TicketBAI: falta LicenciaTBAI (configuración fiscal).");

                if (string.IsNullOrWhiteSpace(ctx.TBaiSoftwareNombre))
                    throw new InvalidOperationException("TicketBAI: falta Nombre de software (configuración fiscal).");

                if (string.IsNullOrWhiteSpace(ctx.TBaiSoftwareVersion))
                    throw new InvalidOperationException("TicketBAI: falta Versión de software (configuración fiscal).");

                if (string.IsNullOrWhiteSpace(ctx.TBaiDeveloperNif) || !LooksLikeNif(ctx.TBaiDeveloperNif))
                    throw new InvalidOperationException("TicketBAI: falta NIF del desarrollador (configuración fiscal).");

                if (string.IsNullOrWhiteSpace(ctx.TBaiDeveloperNombre))
                    throw new InvalidOperationException("TicketBAI: falta Nombre/Razón social del desarrollador (configuración fiscal).");

                // EPES policy (firmador lo necesita)
                if (string.IsNullOrWhiteSpace(ctx.TbaiPolicyUrl))
                    throw new InvalidOperationException("TicketBAI: falta Policy URL (XAdES-EPES).");

                if (string.IsNullOrWhiteSpace(ctx.TbaiPolicyHashB64))
                    throw new InvalidOperationException("TicketBAI: falta Policy Hash (base64) (XAdES-EPES).");

                if (string.IsNullOrWhiteSpace(ctx.TbaiPolicyHashAlg))
                    throw new InvalidOperationException("TicketBAI: falta Policy Hash Algorithm (XAdES-EPES).");
            }
        }

        /// <summary>
        /// Validación para ANULACIÓN TicketBAI. Requiere huella/id previo si es envío real.
        /// </summary>
        public static void ValidateForTbaiAnulacion(FiscalContext ctx, DataRow empresaRow, DataRow facturaRow)
        {
            if (ctx == null) throw new ArgumentNullException(nameof(ctx));
            if (empresaRow == null) throw new ArgumentNullException(nameof(empresaRow));
            if (facturaRow == null) throw new ArgumentNullException(nameof(facturaRow));

            if (!ctx.TBaiActivo)
                throw new InvalidOperationException("TicketBAI: no está activo para esta empresa.");

            var nifEmisor = Convert.ToString(empresaRow["CIF"] ?? "").Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(nifEmisor))
                throw new InvalidOperationException("TicketBAI (anulación): empresa sin CIF/NIF.");

            // Necesitamos identificar factura original
            var serie = Convert.ToString(facturaRow["Serie"] ?? "").Trim();
            var numero = Convert.ToString(facturaRow["Numero"] ?? "").Trim();
            var fechaObj = facturaRow["Fecha"];
            DateTime fecha = fechaObj == null || fechaObj == DBNull.Value ? default(DateTime) : Convert.ToDateTime(fechaObj);

            if (string.IsNullOrWhiteSpace(numero))
                throw new InvalidOperationException("TicketBAI (anulación): la factura no tiene número.");

            if (fecha == default(DateTime))
                throw new InvalidOperationException("TicketBAI (anulación): la factura no tiene fecha.");

            bool realSend = !string.IsNullOrWhiteSpace(ctx.TBaiCertRuta);

            if (realSend)
            {
                // Para anular de verdad, necesitamos encadenamiento de la enviada:
                var huella = Convert.ToString(facturaRow["TBAI_HUELLA"] ?? "").Trim();
                var id = Convert.ToString(facturaRow["TBAI_ID"] ?? "").Trim();

                if (string.IsNullOrWhiteSpace(huella) && string.IsNullOrWhiteSpace(id))
                    throw new InvalidOperationException("TicketBAI (anulación): falta TBAI_HUELLA/TBAI_ID en la factura (no se puede anular envío real).");

                // Policy/Software también aplican (firma EPES)
                if (string.IsNullOrWhiteSpace(ctx.TbaiPolicyUrl) ||
                    string.IsNullOrWhiteSpace(ctx.TbaiPolicyHashB64) ||
                    string.IsNullOrWhiteSpace(ctx.TbaiPolicyHashAlg))
                    throw new InvalidOperationException("TicketBAI (anulación): falta policy XAdES-EPES en configuración fiscal.");
            }
        }

        private static int TryGetEmpresaId(DataRow r)
        {
            try
            {
                if (r.Table.Columns.Contains("ID")) return Convert.ToInt32(r["ID"]);
                if (r.Table.Columns.Contains("Id")) return Convert.ToInt32(r["Id"]);
                if (r.Table.Columns.Contains("EMPRESA_ID")) return Convert.ToInt32(r["EMPRESA_ID"]);
                if (r.Table.Columns.Contains("EmpresaId")) return Convert.ToInt32(r["EmpresaId"]);
            }
            catch { }
            return 0;
        }

        private static bool LooksLikeNif(string s)
        {
            s = (s ?? "").Trim().ToUpperInvariant();
            if (s.Length < 8) return false;
            return Regex.IsMatch(s, @"^[A-Z0-9]{8,15}$");
        }
    }
}
