using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Text;
using System.Xml;
using LEGYAS.Bancos;
using LEGYAS.Config;
using LEGYAS.Data;

namespace LEGYAS.Recibos
{
    public sealed class SepaPain008Builder
    {
        private readonly AccessDb _db;

        public SepaPain008Builder(AccessDb db)
        {
            _db = db;
        }

        public string BuildPain008Xml(int empresaId, DataTable recibosSeleccionados, out string messageId, out string paymentInfoId, out decimal total, out int count)
        {
            var ps = new ParametrosService(_db);
            ps.Ensure();

            // Creditor data (parametrizable)
            string creditorName = ps.GetString(empresaId, "SEPA_CREDITOR_NAME", "MI EMPRESA");
            string creditorIban = BancosService.NormalizeIban(ps.GetString(empresaId, "SEPA_CREDITOR_IBAN", ""));
            string creditorBic = BancosService.NormalizeBic(ps.GetString(empresaId, "SEPA_CREDITOR_BIC", ""));
            string creditorId = ps.GetString(empresaId, "SEPA_CREDITOR_ID", "ES00ZZZ000000000"); // Creditor Identifier
            string msgPrefix = ps.GetString(empresaId, "SEPA_MSG_PREFIX", "LEGYAS");
            string pmtPrefix = ps.GetString(empresaId, "SEPA_PMTINF_PREFIX", "LEGYASPMT");

            if (!BancosService.IsValidIban(creditorIban))
                throw new InvalidOperationException("SEPA_CREDITOR_IBAN inválido. Configúralo en Parámetros.");

            // IDs
            string stamp = DateTime.Now.ToString("yyyyMMddHHmmss");
            messageId = msgPrefix + "-" + stamp;
            paymentInfoId = pmtPrefix + "-" + stamp;

            // totals
            total = 0m;
            count = 0;

            // Preparar líneas (deudores)
            var items = new List<SepaItem>();
            foreach (DataRow r in recibosSeleccionados.Rows)
            {
                bool domic = SafeBool(r, "Domiciliado", false);
                if (!domic) continue;

                long reciboId = SafeLong(r, "Id");
                decimal imp = SafeDec(r, "Importe");
                string endToEnd = "R" + reciboId;

                long mandatoId = SafeLong(r, "MandatoId");
                if (mandatoId <= 0) throw new InvalidOperationException("Recibo " + reciboId + " sin MandatoId.");

                // Leer mandato
                var dtm = _db.Query("SELECT TOP 1 * FROM B_Mandatos WHERE Id=?", AccessDb.P("@p1", mandatoId));
                if (dtm.Rows.Count == 0) throw new InvalidOperationException("Mandato " + mandatoId + " no existe.");

                var m = dtm.Rows[0];
                string debtorName = GetStr(m, "Titular", GetStr(m, "Cliente", "CLIENTE"));
                string debtorIban = BancosService.NormalizeIban(GetStr(m, "IBAN", ""));
                string debtorBic = dtm.Columns.Contains("BIC") ? BancosService.NormalizeBic(GetStr(m, "BIC", "")) : "";
                string mandateRef = GetStr(m, "RefMandato", "M" + mandatoId);
                DateTime signDate = GetDate(m, "FechaFirma", DateTime.Today);

                if (!BancosService.IsValidIban(debtorIban))
                    throw new InvalidOperationException("IBAN inválido en mandato (recibo " + reciboId + ").");

                total += imp;
                count++;

                items.Add(new SepaItem
                {
                    ReciboId = reciboId,
                    Amount = imp,
                    EndToEndId = endToEnd,
                    DebtorName = debtorName,
                    DebtorIban = debtorIban,
                    DebtorBic = debtorBic,
                    MandateId = mandateRef,
                    MandateSignDate = signDate
                });
            }

            // XML writer
            var settings = new XmlWriterSettings
            {
                Indent = true,
                Encoding = Encoding.UTF8,
                OmitXmlDeclaration = false
            };

            var sb = new StringBuilder();
            using (var xw = XmlWriter.Create(sb, settings))
            {
                xw.WriteStartDocument();
                xw.WriteStartElement("Document", "urn:iso:std:iso:20022:tech:xsd:pain.008.001.02");
                xw.WriteStartElement("CstmrDrctDbtInitn");

                // Group Header
                xw.WriteStartElement("GrpHdr");
                xw.WriteElementString("MsgId", messageId);
                xw.WriteElementString("CreDtTm", DateTime.Now.ToString("s"));
                xw.WriteElementString("NbOfTxs", count.ToString(CultureInfo.InvariantCulture));
                xw.WriteElementString("CtrlSum", total.ToString("0.00", CultureInfo.InvariantCulture));
                xw.WriteStartElement("InitgPty");
                xw.WriteElementString("Nm", creditorName);
                xw.WriteEndElement(); // InitgPty
                xw.WriteEndElement(); // GrpHdr

                // Payment Info
                xw.WriteStartElement("PmtInf");
                xw.WriteElementString("PmtInfId", paymentInfoId);
                xw.WriteElementString("PmtMtd", "DD");
                xw.WriteElementString("NbOfTxs", count.ToString(CultureInfo.InvariantCulture));
                xw.WriteElementString("CtrlSum", total.ToString("0.00", CultureInfo.InvariantCulture));

                xw.WriteStartElement("PmtTpInf");
                xw.WriteStartElement("SvcLvl"); xw.WriteElementString("Cd", "SEPA"); xw.WriteEndElement();
                xw.WriteStartElement("LclInstrm"); xw.WriteElementString("Cd", "CORE"); xw.WriteEndElement();
                xw.WriteElementString("SeqTp", "RCUR");
                xw.WriteEndElement(); // PmtTpInf

                // Req'd Coll'n Dt (hoy + 2)
                xw.WriteElementString("ReqdColltnDt", DateTime.Today.AddDays(2).ToString("yyyy-MM-dd"));

                // Creditor
                xw.WriteStartElement("Cdtr");
                xw.WriteElementString("Nm", creditorName);
                xw.WriteEndElement();

                xw.WriteStartElement("CdtrAcct");
                xw.WriteStartElement("Id");
                xw.WriteStartElement("IBAN");
                xw.WriteString(creditorIban);
                xw.WriteEndElement(); // IBAN
                xw.WriteEndElement(); // Id
                xw.WriteEndElement(); // CdtrAcct

                if (creditorBic.Trim().Length > 0)
                {
                    xw.WriteStartElement("CdtrAgt");
                    xw.WriteStartElement("FinInstnId");
                    xw.WriteElementString("BIC", creditorBic);
                    xw.WriteEndElement();
                    xw.WriteEndElement();
                }

                xw.WriteElementString("ChrgBr", "SLEV");

                // Creditor Scheme Id
                xw.WriteStartElement("CdtrSchmeId");
                xw.WriteStartElement("Id");
                xw.WriteStartElement("PrvtId");
                xw.WriteStartElement("Othr");
                xw.WriteElementString("Id", creditorId);
                xw.WriteStartElement("SchmeNm");
                xw.WriteElementString("Prtry", "SEPA");
                xw.WriteEndElement();
                xw.WriteEndElement();
                xw.WriteEndElement();
                xw.WriteEndElement();
                xw.WriteEndElement();

                // Transactions
                foreach (var it in items)
                {
                    xw.WriteStartElement("DrctDbtTxInf");

                    xw.WriteStartElement("PmtId");
                    xw.WriteElementString("EndToEndId", it.EndToEndId);
                    xw.WriteEndElement();

                    xw.WriteStartElement("InstdAmt");
                    xw.WriteAttributeString("Ccy", "EUR");
                    xw.WriteString(it.Amount.ToString("0.00", CultureInfo.InvariantCulture));
                    xw.WriteEndElement();

                    xw.WriteStartElement("DrctDbtTx");
                    xw.WriteStartElement("MndtRltdInf");
                    xw.WriteElementString("MndtId", it.MandateId);
                    xw.WriteElementString("DtOfSgntr", it.MandateSignDate.ToString("yyyy-MM-dd"));
                    xw.WriteEndElement(); // MndtRltdInf
                    xw.WriteEndElement(); // DrctDbtTx

                    xw.WriteStartElement("DbtrAgt");
                    xw.WriteStartElement("FinInstnId");
                    if (it.DebtorBic.Trim().Length > 0)
                        xw.WriteElementString("BIC", it.DebtorBic);
                    else
                        xw.WriteElementString("Othr", "NOTPROVIDED");
                    xw.WriteEndElement();
                    xw.WriteEndElement();

                    xw.WriteStartElement("Dbtr");
                    xw.WriteElementString("Nm", it.DebtorName);
                    xw.WriteEndElement();

                    xw.WriteStartElement("DbtrAcct");
                    xw.WriteStartElement("Id");
                    xw.WriteStartElement("IBAN");
                    xw.WriteString(it.DebtorIban);
                    xw.WriteEndElement();
                    xw.WriteEndElement();
                    xw.WriteEndElement();

                    xw.WriteStartElement("RmtInf");
                    xw.WriteElementString("Ustrd", "Recibo " + it.ReciboId);
                    xw.WriteEndElement();

                    xw.WriteEndElement(); // DrctDbtTxInf
                }

                xw.WriteEndElement(); // PmtInf
                xw.WriteEndElement(); // CstmrDrctDbtInitn
                xw.WriteEndElement(); // Document
                xw.WriteEndDocument();
            }

            return sb.ToString();
        }

        private sealed class SepaItem
        {
            public long ReciboId;
            public decimal Amount;
            public string EndToEndId;
            public string DebtorName;
            public string DebtorIban;
            public string DebtorBic;
            public string MandateId;
            public DateTime MandateSignDate;
        }

        private static long SafeLong(DataRow r, string col)
        {
            try { return r.Table.Columns.Contains(col) && r[col] != DBNull.Value ? Convert.ToInt64(r[col]) : 0; }
            catch { return 0; }
        }

        private static decimal SafeDec(DataRow r, string col)
        {
            try { return r.Table.Columns.Contains(col) && r[col] != DBNull.Value ? Convert.ToDecimal(r[col]) : 0m; }
            catch { return 0m; }
        }

        private static bool SafeBool(DataRow r, string col, bool def)
        {
            try { return r.Table.Columns.Contains(col) && r[col] != DBNull.Value ? Convert.ToBoolean(r[col]) : def; }
            catch { return def; }
        }

        private static string GetStr(DataRow r, string col, string def)
        {
            try { return r.Table.Columns.Contains(col) && r[col] != DBNull.Value ? Convert.ToString(r[col]) : def; }
            catch { return def; }
        }

        private static DateTime GetDate(DataRow r, string col, DateTime def)
        {
            try { return r.Table.Columns.Contains(col) && r[col] != DBNull.Value ? Convert.ToDateTime(r[col]) : def; }
            catch { return def; }
        }
    }
}
