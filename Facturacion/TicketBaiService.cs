using LEGYAS.Data;
using System;
using System.Data;
using System.Data.OleDb;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;

namespace LEGYAS.Facturacion
{
    public static class TicketBaiService
    {
        private const string MDB = "SAMOA.MDB";

        public static void EnqueueAlta(int empresaId, long facturaId)
        {
            Encolar(empresaId, facturaId, payload: null, tipo: "ALTA");
        }

        public static void EnqueueAnulacion(int empresaId, long facturaId)
        {
            // payload puede generarse en el procesador (mejor: abre BD empresa correcta)
            Encolar(empresaId, facturaId, payload: null, tipo: "ANULACION");
        }

        /// <summary>
        /// Encolado genérico (sin duplicar): permite encolar con payload ya generado.
        /// - DEDUPE: si existe un envío en curso (no ENVIADO) para misma factura+tipo, no inserta otro.
        /// </summary>
        public static void Encolar(int empresaId, long facturaId, string payload, string tipo = "EMITIDA")
        {
            FiscalSchemaService.EnsureFiscalSchemas();

            tipo = (tipo ?? "EMITIDA").Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(tipo)) tipo = "EMITIDA";

            using (var cn = DbHelper.OpenConnection(MDB))
            {

                if (ExistsInFlight(cn, empresaId, facturaId, tipo))
                    return;

                using (var cmd = new OleDbCommand(@"
INSERT INTO FC_TBAI_ENVIO
(EMPRESA_ID, FACTURA_ID, TIPO, ESTADO, FECHA_ENCOLADO, INTENTOS, PAYLOAD, CREATED_AT)
VALUES (?, ?, ?, 'PENDIENTE', ?, 0, ?, ?)
", cn))
                {
                    cmd.Parameters.Add(AccessDb.P("@p1", empresaId));
                    cmd.Parameters.Add(AccessDb.P("@p2", facturaId));
                    cmd.Parameters.Add(AccessDb.P("@p3", tipo));
                    cmd.Parameters.Add(AccessDb.P("@p4", DateTime.Now));
                    cmd.Parameters.Add(AccessDb.P("@p5", payload ?? ""));
                    cmd.Parameters.Add(AccessDb.P("@p6", DateTime.Now));

                    cmd.ExecuteNonQuery();
                }
            }
        }

        private static bool ExistsInFlight(OleDbConnection cn, int empresaId, long facturaId, string tipo)
        {
            try
            {
                using (var cmd = new OleDbCommand(@"
SELECT TOP 1 ID
FROM FC_TBAI_ENVIO
WHERE EMPRESA_ID=? AND FACTURA_ID=? AND TIPO=? AND (ESTADO IS NULL OR ESTADO <> 'ENVIADO')
ORDER BY ID DESC
", cn))
                {
                    cmd.Parameters.Add(AccessDb.P("@p1", empresaId));
                    cmd.Parameters.Add(AccessDb.P("@p2", facturaId));
                    cmd.Parameters.Add(AccessDb.P("@p3", tipo ?? ""));
                    var o = cmd.ExecuteScalar();
                    return o != null && o != DBNull.Value;
                }
            }
            catch
            {
                return false;
            }
        }

        // =========================================================
        // PAYLOAD EMISIÓN (ya existente)
        // =========================================================
        public static string BuildPayload(AccessDb dbEmpresa, int empresaId, long facturaId, DateTime fechaEmision)
        {
            if (dbEmpresa == null) throw new ArgumentNullException(nameof(dbEmpresa));

            var ctx = FiscalContextLoader.Load(empresaId);
            if (ctx == null) ctx = new FiscalContext(new FiscalConfigService().GetOrCreate(empresaId));
            var emp = DbHelper.GetEmpresaById(empresaId);
            if (emp == null) throw new InvalidOperationException("Empresa no encontrada en SAMOA.MDB");

            var nifEmisor = Convert.ToString(emp["CIF"] ?? "").Trim().ToUpperInvariant();
            var nombreEmisor = Convert.ToString(emp["NOMBRE"] ?? "").Trim();

            var f = Factura.LoadFromDb(dbEmpresa, facturaId);

            // Destinatario: intentamos extraer NIF del campo Cliente (hack sin duplicar UI)
            string nifCli, nombreCli;
            ExtractNifNombre(f.Cliente, out nifCli, out nombreCli);

            // Agrupar IVA
            var gruposIva = f.Lineas
                .GroupBy(x => x.IvaPct)
                .Select(g => new
                {
                    Tipo = g.Key,
                    Base = g.Sum(x => x.BaseLinea),
                    Cuota = g.Sum(x => x.IvaLinea)
                })
                .OrderBy(x => x.Tipo)
                .ToList();

            var inv = CultureInfo.InvariantCulture;

            var doc = new XmlDocument();
            doc.PreserveWhitespace = true;

            var nsTbai = "urn:ticketbai:emision";
            var root = doc.CreateElement("T", "TicketBai", nsTbai);
            doc.AppendChild(root);

            var cab = doc.CreateElement("Cabecera", nsTbai);
            root.AppendChild(cab);

            AppendText(doc, cab, nsTbai, "IDVersionTBAI", (ctx.TBaiVersion ?? "1.2.2").Trim());
            AppendText(doc, cab, nsTbai, "TipoComunicacion", "A0");

            var sujetos = doc.CreateElement("Sujetos", nsTbai);
            root.AppendChild(sujetos);

            var emisor = doc.CreateElement("Emisor", nsTbai);
            sujetos.AppendChild(emisor);
            AppendText(doc, emisor, nsTbai, "NIF", nifEmisor);
            AppendText(doc, emisor, nsTbai, "ApellidosNombreRazonSocial", nombreEmisor);

            if (!string.IsNullOrWhiteSpace(nifCli) || !string.IsNullOrWhiteSpace(nombreCli))
            {
                var dests = doc.CreateElement("Destinatarios", nsTbai);
                sujetos.AppendChild(dests);

                var idDest = doc.CreateElement("IDDestinatario", nsTbai);
                dests.AppendChild(idDest);

                if (!string.IsNullOrWhiteSpace(nifCli))
                    AppendText(doc, idDest, nsTbai, "NIF", nifCli.Trim().ToUpperInvariant());

                AppendText(doc, idDest, nsTbai, "ApellidosNombreRazonSocial", (nombreCli ?? f.Cliente ?? "").Trim());
            }

            var fac = doc.CreateElement("Factura", nsTbai);
            root.AppendChild(fac);

            var cabFac = doc.CreateElement("CabeceraFactura", nsTbai);
            fac.AppendChild(cabFac);

            AppendText(doc, cabFac, nsTbai, "SerieFactura", (f.Serie ?? "F").Trim());
            AppendText(doc, cabFac, nsTbai, "NumFactura", f.Numero.ToString(inv));
            AppendText(doc, cabFac, nsTbai, "FechaExpedicionFactura", f.Fecha.ToString("dd-MM-yyyy"));
            AppendText(doc, cabFac, nsTbai, "HoraExpedicionFactura", fechaEmision.ToString("HH:mm:ss"));

            var datos = doc.CreateElement("DatosFactura", nsTbai);
            fac.AppendChild(datos);

            AppendText(doc, datos, nsTbai, "DescripcionFactura", $"Factura {f.Serie}{f.Numero}");
            AppendText(doc, datos, nsTbai, "ImporteTotalFactura", f.Total.ToString("0.00", inv));

            var tipoDesglose = doc.CreateElement("TipoDesglose", nsTbai);
            fac.AppendChild(tipoDesglose);

            var desglose = doc.CreateElement("DesgloseFactura", nsTbai);
            tipoDesglose.AppendChild(desglose);

            var sujeta = doc.CreateElement("Sujeta", nsTbai);
            desglose.AppendChild(sujeta);

            var noExenta = doc.CreateElement("NoExenta", nsTbai);
            sujeta.AppendChild(noExenta);

            AppendText(doc, noExenta, nsTbai, "TipoNoExenta", "S1");

            var detalleIVA = doc.CreateElement("DesgloseIVA", nsTbai);
            noExenta.AppendChild(detalleIVA);

            foreach (var g in gruposIva)
            {
                var det = doc.CreateElement("DetalleIVA", nsTbai);
                detalleIVA.AppendChild(det);

                AppendText(doc, det, nsTbai, "TipoImpositivo", g.Tipo.ToString("0.00", inv));
                AppendText(doc, det, nsTbai, "BaseImponible", g.Base.ToString("0.00", inv));
                AppendText(doc, det, nsTbai, "CuotaImpuesto", g.Cuota.ToString("0.00", inv));
            }

            var huella = doc.CreateElement("HuellaTBAI", nsTbai);
            root.AppendChild(huella);

            var software = doc.CreateElement("Software", nsTbai);
            huella.AppendChild(software);

            AppendText(doc, software, nsTbai, "LicenciaTBAI", (ctx.TBaiLicenciaTBAI ?? "").Trim());

            var dev = doc.CreateElement("EntidadDesarrolladora", nsTbai);
            software.AppendChild(dev);
            AppendText(doc, dev, nsTbai, "NIF", (ctx.TBaiDeveloperNif ?? "").Trim());
            AppendText(doc, dev, nsTbai, "ApellidosNombreRazonSocial", (ctx.TBaiDeveloperNombre ?? "").Trim());

            AppendText(doc, software, nsTbai, "Nombre", (ctx.TBaiSoftwareNombre ?? "").Trim());
            AppendText(doc, software, nsTbai, "Version", (ctx.TBaiSoftwareVersion ?? "").Trim());

            AppendText(doc, huella, nsTbai, "NumSerieDispositivo", (ctx.TBaiDeviceSerial ?? Environment.MachineName).Trim());

            TryAppendEncadenamiento(dbEmpresa, huella, nsTbai, empresaId, f);

            return doc.OuterXml;
        }

        // =========================================================
        // PAYLOAD ANULACIÓN (NUEVO)
        // =========================================================
        public static string BuildPayloadAnulacion(AccessDb dbEmpresa, int empresaId, long facturaId)
        {
            if (dbEmpresa == null) throw new ArgumentNullException(nameof(dbEmpresa));

            var ctx = FiscalContextLoader.Load(empresaId);
            if (ctx == null) ctx = new FiscalContext(new FiscalConfigService().GetOrCreate(empresaId));
            var emp = DbHelper.GetEmpresaById(empresaId);
            if (emp == null) throw new InvalidOperationException("Empresa no encontrada en SAMOA.MDB");

            var nifEmisor = Convert.ToString(emp["CIF"] ?? "").Trim().ToUpperInvariant();
            var nombreEmisor = Convert.ToString(emp["NOMBRE"] ?? "").Trim();

            var dt = dbEmpresa.Query(
                "SELECT TOP 1 Serie, Numero, Fecha, TBAI_ID, TBAI_HUELLA FROM FAC_Facturas WHERE Id=?",
                AccessDb.P("@p1", facturaId)
            );

            if (dt.Rows.Count == 0)
                throw new InvalidOperationException("TicketBAI (anulación): factura no encontrada.");

            var r = dt.Rows[0];

            string serie = Convert.ToString(r["Serie"] ?? "").Trim();
            string numero = Convert.ToString(r["Numero"] ?? "").Trim();
            DateTime fecha = r["Fecha"] == DBNull.Value ? default(DateTime) : Convert.ToDateTime(r["Fecha"]);
            string tbaiId = Convert.ToString(r["TBAI_ID"] ?? "").Trim();
            string huellaPrev = Convert.ToString(r["TBAI_HUELLA"] ?? "").Trim();

            var doc = new XmlDocument();
            doc.PreserveWhitespace = true;

            var nsAnu = "urn:ticketbai:anulacion";
            var root = doc.CreateElement("AnulaTicketBai", nsAnu);
            doc.AppendChild(root);

            var cab = doc.CreateElement("Cabecera", nsAnu);
            root.AppendChild(cab);
            AppendText(doc, cab, nsAnu, "IDVersionTBAI", (ctx.TBaiVersion ?? "1.2.2").Trim());

            // Identificación de la factura original
            var idFac = doc.CreateElement("IDFactura", nsAnu);
            root.AppendChild(idFac);

            var em = doc.CreateElement("Emisor", nsAnu);
            idFac.AppendChild(em);
            AppendText(doc, em, nsAnu, "NIF", nifEmisor);
            AppendText(doc, em, nsAnu, "ApellidosNombreRazonSocial", nombreEmisor);

            var cabFac = doc.CreateElement("CabeceraFactura", nsAnu);
            idFac.AppendChild(cabFac);

            if (!string.IsNullOrWhiteSpace(serie))
                AppendText(doc, cabFac, nsAnu, "SerieFactura", serie);

            AppendText(doc, cabFac, nsAnu, "NumFactura", numero);
            AppendText(doc, cabFac, nsAnu, "FechaExpedicionFactura", fecha == default(DateTime) ? DateTime.Now.ToString("dd-MM-yyyy") : fecha.ToString("dd-MM-yyyy"));

            // Si existe IdTicketBai previo lo incluimos (best-effort)
            if (!string.IsNullOrWhiteSpace(tbaiId))
                AppendText(doc, root, nsAnu, "IDTicketBai", tbaiId);

            // Huella + Software (misma filosofía: contiene software garante)
            var huella = doc.CreateElement("HuellaTBAI", nsAnu);
            root.AppendChild(huella);

            var software = doc.CreateElement("Software", nsAnu);
            huella.AppendChild(software);

            AppendText(doc, software, nsAnu, "LicenciaTBAI", (ctx.TBaiLicenciaTBAI ?? "").Trim());

            var dev = doc.CreateElement("EntidadDesarrolladora", nsAnu);
            software.AppendChild(dev);
            AppendText(doc, dev, nsAnu, "NIF", (ctx.TBaiDeveloperNif ?? "").Trim());
            AppendText(doc, dev, nsAnu, "ApellidosNombreRazonSocial", (ctx.TBaiDeveloperNombre ?? "").Trim());

            AppendText(doc, software, nsAnu, "Nombre", (ctx.TBaiSoftwareNombre ?? "").Trim());
            AppendText(doc, software, nsAnu, "Version", (ctx.TBaiSoftwareVersion ?? "").Trim());

            AppendText(doc, huella, nsAnu, "NumSerieDispositivo", (ctx.TBaiDeviceSerial ?? Environment.MachineName).Trim());

            // Huella anterior (si existe)
            if (!string.IsNullOrWhiteSpace(huellaPrev))
                AppendText(doc, huella, nsAnu, "HuellaTBAI", huellaPrev);

            return doc.OuterXml;
        }

        private static void TryAppendEncadenamiento(AccessDb dbEmpresa, XmlElement huellaNode, string nsTbai, int empresaId, Factura f)
        {
            try
            {
                var dt = dbEmpresa.Query(@"
SELECT TOP 1 Serie, Numero, Fecha, TBAI_HUELLA
FROM FAC_Facturas
WHERE EmpresaId=? AND Id<>? AND TBAI_HUELLA IS NOT NULL AND TBAI_HUELLA<>'' 
ORDER BY Fecha DESC, Numero DESC, Id DESC",
                    AccessDb.P("@p1", empresaId),
                    AccessDb.P("@p2", f.Id)
                );

                if (dt.Rows.Count == 0) return;

                var r = dt.Rows[0];
                var seriePrev = Convert.ToString(r["Serie"] ?? "F");
                var numPrev = Convert.ToInt64(r["Numero"] ?? 0);
                var fechaPrev = Convert.ToDateTime(r["Fecha"] ?? DateTime.Now);
                var huellaPrev = Convert.ToString(r["TBAI_HUELLA"] ?? "").Trim();

                if (string.IsNullOrWhiteSpace(huellaPrev)) return;

                var doc = huellaNode.OwnerDocument;
                var enc = doc.CreateElement("EncadenamientoFacturaAnterior", nsTbai);
                huellaNode.AppendChild(enc);

                AppendText(doc, enc, nsTbai, "SerieFacturaAnterior", seriePrev.Trim());
                AppendText(doc, enc, nsTbai, "NumFacturaAnterior", numPrev.ToString(CultureInfo.InvariantCulture));
                AppendText(doc, enc, nsTbai, "FechaExpedicionFacturaAnterior", fechaPrev.ToString("dd-MM-yyyy"));
                AppendText(doc, enc, nsTbai, "HuellaTBAIAnterior", huellaPrev);
            }
            catch { }
        }

        private static void AppendText(XmlDocument doc, XmlElement parent, string ns, string name, string value)
        {
            var el = doc.CreateElement(name, ns);
            el.InnerText = value ?? "";
            parent.AppendChild(el);
        }

        private static void ExtractNifNombre(string input, out string nif, out string nombre)
        {
            nif = "";
            nombre = (input ?? "").Trim();

            if (string.IsNullOrWhiteSpace(nombre)) return;

            var m = Regex.Match(nombre.ToUpperInvariant(), @"\b[A-Z0-9]{8,15}\b");
            if (!m.Success) return;

            nif = m.Value.Trim();
            nombre = Regex.Replace(nombre, @"\b" + Regex.Escape(m.Value) + @"\b", "").Replace("-", " ").Replace("()", " ").Trim();
            if (string.IsNullOrWhiteSpace(nombre)) nombre = input.Trim();
        }
    }
}
