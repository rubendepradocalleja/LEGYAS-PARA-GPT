using System;
using System.Data.OleDb;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace LEGYAS.Services
{
    public sealed class SifService
    {
        private readonly int _empresaId;
        private readonly string _modo; // "VERIFACTU" o "NO_VERIFACTU"

        public SifService(int empresaId, string modo)
        {
            _empresaId = empresaId;
            _modo = string.IsNullOrWhiteSpace(modo) ? "NO_VERIFACTU" : modo;
        }

        public sealed class ResultadoRf
        {
            public long RfId;
            public string HashActual;
            public string QrText;
            public string PayloadJson;
            public DateTime FechaHoraGeneracion;
        }

        public ResultadoRf GenerarRfAltaFactura(
            OleDbConnection cn,
            OleDbTransaction tx,
            long facturaId,
            string serie,
            long numero,
            string numeroTexto,
            DateTime fechaEmision,
            decimal baseImp,
            decimal ivaImp,
            decimal total,
            string nifEmisor,
            string nombreEmisor)
        {
            // 1) Chequeo previo del encadenamiento (recomendado por OM en modo NO_VERIFACTU)
            var hashPrevio = DbHelper.GetUltimoRfHash(_empresaId, cn, tx);

            // (Opcional) Puedes validar aquí que el último RF está correctamente encadenado.
            // Si detectas anomalía: DbHelper.InsertEventoSif(..., "ALERTA", "HASH_CHAIN_BROKEN", ...)

            // 2) Payload normalizado (el hash se calcula sobre esto)
            // OJO: En normativa real hay un "formato" de registro; aquí generamos un JSON estable.
            // No uses DateTime.ToString() sin cultura controlada.
            var gen = DateTime.Now;
            var payload = BuildStablePayloadJson(
                tipo: "ALTA",
                empresaId: _empresaId,
                facturaId: facturaId,
                serie: serie,
                numero: numero,
                numeroTexto: numeroTexto,
                fechaEmision: fechaEmision,
                fechaHoraGeneracion: gen,
                baseImp: baseImp,
                ivaImp: ivaImp,
                total: total,
                hashAnterior: hashPrevio,
                nifEmisor: nifEmisor,
                nombreEmisor: nombreEmisor,
                modo: _modo
            );

            // 3) Hash actual (SHA-256 hex)
            var hashActual = Sha256Hex(payload);

            // 4) QR (texto). IMPORTANTE: ajustar al formato exacto AEAT cuando lo vayamos a cerrar.
            // Por ahora dejamos un payload corto y trazable (id + hash).
            var qrText = BuildQrText(serie, numero, fechaEmision, total, nifEmisor, hashActual);

            // 5) Inserción RF
            long rfId = DbHelper.InsertRegistroFacturacion(
                empresaId: _empresaId,
                facturaId: facturaId,
                tipo: "ALTA",
                serie: serie,
                numero: numero,
                numeroTexto: numeroTexto,
                fechaEmision: fechaEmision,
                fechaHoraGeneracion: gen,
                hashAnterior: hashPrevio,
                hashActual: hashActual,
                modo: _modo,
                firmado: false,
                enviadoAeat: false,
                csvAeat: "",
                payloadJson: payload,
                qrText: qrText,
                cn: cn,
                tx: tx
            );

            return new ResultadoRf
            {
                RfId = rfId,
                HashActual = hashActual,
                QrText = qrText,
                PayloadJson = payload,
                FechaHoraGeneracion = gen
            };
        }

        private static string BuildStablePayloadJson(
            string tipo,
            int empresaId,
            long facturaId,
            string serie,
            long numero,
            string numeroTexto,
            DateTime fechaEmision,
            DateTime fechaHoraGeneracion,
            decimal baseImp,
            decimal ivaImp,
            decimal total,
            string hashAnterior,
            string nifEmisor,
            string nombreEmisor,
            string modo)
        {
            // JSON “manual” para evitar dependencias.
            // Cultura invariante y formato ISO.
            string fEm = fechaEmision.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            string fGen = fechaHoraGeneracion.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);

            // Numerales con punto decimal (Invariant)
            string b = baseImp.ToString("0.00", CultureInfo.InvariantCulture);
            string i = ivaImp.ToString("0.00", CultureInfo.InvariantCulture);
            string t = total.ToString("0.00", CultureInfo.InvariantCulture);

            // Escapes mínimos (si quieres, añade un helper JsonEscape)
            serie = serie ?? "";
            numeroTexto = numeroTexto ?? "";
            hashAnterior = hashAnterior ?? "";
            nifEmisor = nifEmisor ?? "";
            nombreEmisor = nombreEmisor ?? "";
            modo = modo ?? "";

            var sb = new StringBuilder(512);
            sb.Append("{");
            sb.Append("\"tipo\":\"").Append(tipo).Append("\",");
            sb.Append("\"empresaId\":").Append(empresaId).Append(",");
            sb.Append("\"facturaId\":").Append(facturaId).Append(",");
            sb.Append("\"serie\":\"").Append(serie).Append("\",");
            sb.Append("\"numero\":").Append(numero).Append(",");
            sb.Append("\"numeroTexto\":\"").Append(numeroTexto).Append("\",");
            sb.Append("\"fechaEmision\":\"").Append(fEm).Append("\",");
            sb.Append("\"fechaHoraGeneracion\":\"").Append(fGen).Append("\",");

            sb.Append("\"base\":").Append(b).Append(",");
            sb.Append("\"iva\":").Append(i).Append(",");
            sb.Append("\"total\":").Append(t).Append(",");

            sb.Append("\"hashAnterior\":\"").Append(hashAnterior).Append("\",");
            sb.Append("\"nifEmisor\":\"").Append(nifEmisor).Append("\",");
            sb.Append("\"nombreEmisor\":\"").Append(nombreEmisor).Append("\",");
            sb.Append("\"modo\":\"").Append(modo).Append("\"");
            sb.Append("}");

            return sb.ToString();
        }

        private static string Sha256Hex(string input)
        {
            if (input == null) input = "";
            using (var sha = SHA256.Create())
            {
                var bytes = Encoding.UTF8.GetBytes(input);
                var hash = sha.ComputeHash(bytes);
                var sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++)
                    sb.Append(hash[i].ToString("x2"));
                return sb.ToString();
            }
        }

        private static string BuildQrText(string serie, long numero, DateTime fechaEmision, decimal total, string nifEmisor, string hashActual)
        {
            // IMPORTANTÍSIMO:
            // El QR de AEAT tiene un formato oficial. Esto es un placeholder trazable.
            // Lo cerraremos con el formato definitivo (campos + URL/CSV) cuando implementemos remisión/validación final.
            string f = fechaEmision.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            string t = total.ToString("0.00", CultureInfo.InvariantCulture);
            serie = serie ?? "A";
            nifEmisor = nifEmisor ?? "";

            return "LEGYAS|S=" + serie + "|N=" + numero + "|F=" + f + "|T=" + t + "|NIF=" + nifEmisor + "|H=" + hashActual;
        }
    }
}