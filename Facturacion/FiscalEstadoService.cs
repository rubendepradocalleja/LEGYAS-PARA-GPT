using System;
using System.Data.OleDb;

namespace LEGYAS.Facturacion
{
    public static class FiscalEstadoService
    {
        private const string MDB = "SAMOA.MDB";

        public sealed class EstadoFiscal
        {
            public string EstadoSii { get; set; }
            public string EstadoTbai { get; set; }

            public bool BloqueaEdicion
            {
                get { return EsBloqueante(EstadoSii) || EsBloqueante(EstadoTbai); }
            }

            private static bool EsBloqueante(string estado)
            {
                if (string.IsNullOrWhiteSpace(estado)) return false;

                return estado.Equals("PENDIENTE", StringComparison.OrdinalIgnoreCase)
                    || estado.Equals("ENVIADO", StringComparison.OrdinalIgnoreCase)
                    || estado.Equals("ERROR", StringComparison.OrdinalIgnoreCase);
            }

            public override string ToString()
            {
                string sii = string.IsNullOrWhiteSpace(EstadoSii) ? "-" : EstadoSii;
                string tbai = string.IsNullOrWhiteSpace(EstadoTbai) ? "-" : EstadoTbai;
                return "SII:" + sii + " | TBAI:" + tbai;
            }
        }

        public static EstadoFiscal GetEstado(long empresaId, long facturaId)
        {
            var r = new EstadoFiscal();

            using (var cn = DbHelper.OpenConnection(MDB))
            {
                r.EstadoSii = GetUltimoEstado(cn, "FC_SII_ENVIO", empresaId, facturaId);
                r.EstadoTbai = GetUltimoEstado(cn, "FC_TBAI_ENVIO", empresaId, facturaId);
            }

            return r;
        }

        private static string GetUltimoEstado(OleDbConnection cn, string tabla, long empresaId, long facturaId)
        {
            // Access: TOP 1 + ORDER BY ID DESC
            using (var cmd = new OleDbCommand(
                "SELECT TOP 1 [ESTADO] FROM [" + tabla + "] WHERE [EMPRESA_ID]=? AND [FACTURA_ID]=? ORDER BY [ID] DESC", cn))
            {
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Integer, Value = (int)empresaId });
                cmd.Parameters.Add(new OleDbParameter { OleDbType = OleDbType.Integer, Value = (int)facturaId });

                object val = cmd.ExecuteScalar();
                if (val == null || val == DBNull.Value) return null;
                return Convert.ToString(val);
            }
        }
    }
}
