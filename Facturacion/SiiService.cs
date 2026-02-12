// REEMPLAZAR ENTERO: Facturacion/SiiService.cs
using System;
using System.Data.OleDb;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Xml;
using LEGYAS.Facturacion.Net;
using LEGYAS.Data;

namespace LEGYAS.Facturacion
{
    public sealed class SiiSendResult
    {
        public bool Ok;
        public string EstadoEnvio;
        public string Csv;
        public string RespuestaRaw;
    }

    public sealed class SiiService
    {
        private const string MDB = "SAMOA.MDB";
        private readonly long _empresaId;

        public SiiService(long empresaId)
        {
            _empresaId = empresaId <= 0 ? 1 : empresaId;
            FiscalSchemaService.EnsureFiscalSchemas();
        }

        // =========================
        // Envío REAL SII (Factura emitida)
        // =========================
        public SiiSendResult EnviarEmitida(FiscalContext ctx, long facturaId, string payloadSoap)
        {
            if (ctx == null) throw new ArgumentNullException(nameof(ctx));

            string url = SiiEndpointResolver.Resolve(ctx);

            X509Certificate2 cert = FiscalCertLoader.LoadFromPath(ctx.SiiCertRuta, ctx.SiiCertPassword);

            var headers = new System.Collections.Generic.Dictionary<string, string>();
            headers["SOAPAction"] = ""; // AEAT suele aceptar vacío; si tu territorio exige, se parametriza aquí.

            var bodyBytes = Encoding.UTF8.GetBytes(payloadSoap ?? "");

            var http = FiscalHttp.Post(
                url,
                bodyBytes,
                "text/xml; charset=utf-8",
                cert,
                headers,
                timeoutMs: 120000);

            var raw = http.Body ?? "";

            // Parse respuesta
            var (estado, csv) = ParseRespuesta(raw);

            bool ok = string.Equals(estado, "Correcto", StringComparison.OrdinalIgnoreCase)
                      || string.Equals(estado, "AceptadoConErrores", StringComparison.OrdinalIgnoreCase);

            return new SiiSendResult
            {
                Ok = ok,
                EstadoEnvio = estado,
                Csv = csv,
                RespuestaRaw = raw
            };
        }

        // =========================
        // Payload builder REAL (SOAP)
        // =========================
        public string BuildPayloadEmitida(Factura f, FiscalContext ctx)
        {
            if (f == null) throw new ArgumentNullException(nameof(f));
            if (ctx == null) throw new ArgumentNullException(nameof(ctx));

            // Nota: para datos completos (Titular/Contraparte) usamos EMPRESA + cliente.
            var emp = DbHelper.GetEmpresaById((int)f.EmpresaId);
            string nifEmisor = Convert.ToString(emp?["CIF"] ?? "").Trim();
            string nombreEmisor = Convert.ToString(emp?["NOMBRE"] ?? "").Trim();

            string nifCli = (f.Nif ?? "").Trim();
            string nombreCli = (f.ClienteNombre ?? "").Trim();

            // Ejercicio/Periodo: por fecha factura
            int y = f.Fecha.Year;
            string periodo = f.Fecha.Month.ToString("00");

            // IVA desglosado: versión sencilla: 1 tipo (si hay varios, ampliar con líneas).
            decimal baseImp = f.BaseImponible;
            decimal cuotaIva = f.Iva;
            decimal tipo = baseImp == 0 ? 0 : Math.Round((cuotaIva / baseImp) * 100m, 2);

            string numSerie = (f.Serie ?? "F") + f.Numero;

            // SOAP envelope (estructura estándar)
            var sb = new StringBuilder();

            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
            sb.Append("<soapenv:Envelope xmlns:soapenv=\"http://schemas.xmlsoap.org/soap/envelope/\" ");
            sb.Append("xmlns:sum=\"https://www2.agenciatributaria.gob.es/static_files/common/internet/dep/aplicaciones/es/aeat/ssii/fact/ws/SuministroLR.xsd\" ");
            sb.Append("xmlns:sii=\"https://www2.agenciatributaria.gob.es/static_files/common/internet/dep/aplicaciones/es/aeat/ssii/fact/ws/SuministroInformacion.xsd\">");
            sb.Append("<soapenv:Header/>");
            sb.Append("<soapenv:Body>");

            sb.Append("<sum:SuministroLRFacturasEmitidas>");

            sb.Append("<sum:Cabecera>");
            sb.Append("<sii:IDVersionSii>1.1</sii:IDVersionSii>");
            sb.Append("<sii:Titular>");
            sb.Append("<sii:NombreRazon>").Append(FiscalXml.E(nombreEmisor)).Append("</sii:NombreRazon>");
            sb.Append("<sii:NIF>").Append(FiscalXml.E(nifEmisor)).Append("</sii:NIF>");
            sb.Append("</sii:Titular>");
            sb.Append("<sii:TipoComunicacion>A0</sii:TipoComunicacion>");
            sb.Append("</sum:Cabecera>");

            sb.Append("<sum:RegistroLRFacturasEmitidas>");

            sb.Append("<sii:PeriodoLiquidacion>");
            sb.Append("<sii:Ejercicio>").Append(y).Append("</sii:Ejercicio>");
            sb.Append("<sii:Periodo>").Append(periodo).Append("</sii:Periodo>");
            sb.Append("</sii:PeriodoLiquidacion>");

            sb.Append("<sii:IDFactura>");
            sb.Append("<sii:IDEmisorFactura>");
            sb.Append("<sii:NIF>").Append(FiscalXml.E(nifEmisor)).Append("</sii:NIF>");
            sb.Append("</sii:IDEmisorFactura>");
            sb.Append("<sii:NumSerieFacturaEmisor>").Append(FiscalXml.E(numSerie)).Append("</sii:NumSerieFacturaEmisor>");
            sb.Append("<sii:FechaExpedicionFacturaEmisor>").Append(f.Fecha.ToString("dd-MM-yyyy")).Append("</sii:FechaExpedicionFacturaEmisor>");
            sb.Append("</sii:IDFactura>");

            sb.Append("<sii:FacturaExpedida>");
            sb.Append("<sii:TipoFactura>F1</sii:TipoFactura>");
            sb.Append("<sii:ClaveRegimenEspecialOTrascendencia>01</sii:ClaveRegimenEspecialOTrascendencia>");
            sb.Append("<sii:DescripcionOperacion>").Append(FiscalXml.E("Venta")).Append("</sii:DescripcionOperacion>");
            sb.Append("<sii:ImporteTotal>").Append(FiscalXml.Dec(f.Total)).Append("</sii:ImporteTotal>");

            sb.Append("<sii:Contraparte>");
            sb.Append("<sii:NombreRazon>").Append(FiscalXml.E(nombreCli)).Append("</sii:NombreRazon>");
            if (!string.IsNullOrWhiteSpace(nifCli))
                sb.Append("<sii:NIF>").Append(FiscalXml.E(nifCli)).Append("</sii:NIF>");
            sb.Append("</sii:Contraparte>");

            sb.Append("<sii:TipoDesglose>");
            sb.Append("<sii:DesgloseFactura>");
            sb.Append("<sii:Sujeta>");
            sb.Append("<sii:NoExenta>");
            sb.Append("<sii:TipoNoExenta>S1</sii:TipoNoExenta>");
            sb.Append("<sii:DesgloseIVA>");
            sb.Append("<sii:DetalleIVA>");
            sb.Append("<sii:TipoImpositivo>").Append(FiscalXml.Dec(tipo)).Append("</sii:TipoImpositivo>");
            sb.Append("<sii:BaseImponible>").Append(FiscalXml.Dec(baseImp)).Append("</sii:BaseImponible>");
            sb.Append("<sii:CuotaRepercutida>").Append(FiscalXml.Dec(cuotaIva)).Append("</sii:CuotaRepercutida>");
            sb.Append("</sii:DetalleIVA>");
            sb.Append("</sii:DesgloseIVA>");
            sb.Append("</sii:NoExenta>");
            sb.Append("</sii:Sujeta>");
            sb.Append("</sii:DesgloseFactura>");
            sb.Append("</sii:TipoDesglose>");

            sb.Append("</sii:FacturaExpedida>");

            sb.Append("</sum:RegistroLRFacturasEmitidas>");

            sb.Append("</sum:SuministroLRFacturasEmitidas>");

            sb.Append("</soapenv:Body>");
            sb.Append("</soapenv:Envelope>");

            return sb.ToString();
        }

        public string BuildPayloadEmitida(Factura f) => BuildPayloadEmitida(f, new FiscalContext(new FiscalConfigService().GetOrCreate((int)f.EmpresaId)));


        // =========================
        // Cola: encolado SII (Factura emitida)
        // =========================
        public void EncolarEmitida(long facturaId, string payloadSoap)
        {
            FiscalSchemaService.EnsureFiscalSchemas();

            using (var cn = DbHelper.OpenConnection(MDB))
            using (var cmd = new OleDbCommand(@"
INSERT INTO FC_SII_ENVIO
(EMPRESA_ID, FACTURA_ID, TIPO, ESTADO, FECHA_ENCOLADO, INTENTOS, PAYLOAD)
VALUES (?, ?, 'EMITIDA', 'PENDIENTE', ?, 0, ?)
", cn))
            {
                cmd.Parameters.Add(AccessDb.P("@p1", _empresaId));
                cmd.Parameters.Add(AccessDb.P("@p2", facturaId));
                cmd.Parameters.Add(AccessDb.P("@p3", DateTime.Now));
                cmd.Parameters.Add(AccessDb.P("@p4", payloadSoap ?? ""));
                cmd.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Helper estático para el worker (firma compatible con el código de cola).
        /// Genera el SOAP a partir de la factura (BD empresa) + config fiscal.
        /// </summary>
        public static string BuildPayloadEmitida (AccessDb dbEmpresa, int empresaId, long facturaId, DateTime fechaEmision)
        {
            if (dbEmpresa == null) throw new ArgumentNullException(nameof(dbEmpresa));
            if (empresaId <= 0) empresaId = 1;

            var f = Factura.LoadFromDb(dbEmpresa, facturaId);
            var cfg = new FiscalConfigService().GetOrCreate(empresaId);
            var ctx = new FiscalContext(cfg);

            // La fechaEmision ya está en la factura, pero se conserva por compat.
            return new SiiService(empresaId).BuildPayloadEmitida(f, ctx);
        }

        private (string estadoEnvio, string csv) ParseRespuesta(string raw)
        {
            try
            {
                var xd = new XmlDocument();
                xd.LoadXml(raw);

                string estado = "";
                string csv = "";

                var nEstado = xd.SelectSingleNode("//*[local-name()='EstadoEnvio']");
                if (nEstado != null) estado = nEstado.InnerText.Trim();

                var nCsv = xd.SelectSingleNode("//*[local-name()='CSV']");
                if (nCsv != null) csv = nCsv.InnerText.Trim();

                return (estado, csv);
            }
            catch
            {
                return ("", "");
            }
        }

        // =========================
        // Estado cola
        // =========================
        public void MarcarEnviado(long envioId, string respuesta, string csv)
        {
            using (var cn = DbHelper.OpenConnection(MDB))
            {
                using (var cmd = cn.CreateCommand())
                {
                    cmd.CommandText = "UPDATE FC_SII_ENVIO SET ESTADO='ENVIADO', FECHA_ENVIO=?, ERROR=NULL, RESPUESTA=?, NEXT_AT=NULL WHERE ID=? AND EMPRESA_ID=?";
                    cmd.Parameters.Add(AccessDb.P("@p1", DateTime.Now));
                    cmd.Parameters.Add(AccessDb.P("@p2", respuesta ?? ""));
                    cmd.Parameters.Add(AccessDb.P("@p3", envioId));
                    cmd.Parameters.Add(AccessDb.P("@p4", _empresaId));
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public void MarcarErrorOReintento(long envioId, int intentos, bool maxed, DateTime nextAt, string error, string respuesta)
        {
            using (var cn = DbHelper.OpenConnection(MDB))
            {
                using (var cmd = cn.CreateCommand())
                {
                    cmd.CommandText = "UPDATE FC_SII_ENVIO SET ESTADO=?, INTENTOS=?, NEXT_AT=?, ERROR=?, RESPUESTA=? WHERE ID=? AND EMPRESA_ID=?";
                    cmd.Parameters.Add(AccessDb.P("@p1", maxed ? "ERROR" : "PENDIENTE"));
                    cmd.Parameters.Add(AccessDb.P("@p2", intentos));
                    cmd.Parameters.Add(AccessDb.P("@p3", maxed ? null : (object)nextAt));
                    cmd.Parameters.Add(AccessDb.P("@p4", error ?? ""));
                    cmd.Parameters.Add(AccessDb.P("@p5", respuesta ?? ""));
                    cmd.Parameters.Add(AccessDb.P("@p6", envioId));
                    cmd.Parameters.Add(AccessDb.P("@p7", _empresaId));
                    cmd.ExecuteNonQuery();
                }
            }
        }
    }
}
