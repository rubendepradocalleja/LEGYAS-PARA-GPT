// Archivo: Recibos/RecibosRemesasPain008Service.cs
using System;
using System.Data;
using LEGYAS.Data;

namespace LEGYAS.Recibos
{
    public sealed class RecibosRemesasPain008Service
    {
        private readonly AccessDb _db;

        public RecibosRemesasPain008Service(AccessDb db)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            _db = db;
        }

        public long RegisterRemesa(int empresaId, string nombre, string tipo, string messageId, string paymentInfoId,
            decimal total, int numRecibos, string xmlPath, DataTable recibosSeleccionados)
        {
            if (empresaId <= 0) throw new InvalidOperationException("EmpresaId inválido.");
            if (recibosSeleccionados == null) throw new ArgumentNullException(nameof(recibosSeleccionados));

            RecibosRemesasBootstrapPlus.Ensure(_db);

            if (string.IsNullOrWhiteSpace(nombre))
                nombre = "Remesa " + DateTime.Today.ToString("yyyy-MM-dd");

            if (string.IsNullOrWhiteSpace(tipo))
                tipo = "SEPA_CORE";

            _db.ExecuteNonQuery(
                "INSERT INTO REC_Remesas (EmpresaId, Fecha, Nombre, Tipo, MessageId, PaymentInfoId, Total, NumRecibos, XmlPath, Estado) " +
                "VALUES (?,?,?,?,?,?,?,?,?,?)",
                AccessDb.P("@p1", empresaId),
                AccessDb.P("@p2", DateTime.Now),
                AccessDb.P("@p3", nombre),
                AccessDb.P("@p4", tipo),
                AccessDb.P("@p5", messageId ?? ""),
                AccessDb.P("@p6", paymentInfoId ?? ""),
                AccessDb.P("@p7", total),
                AccessDb.P("@p8", numRecibos),
                AccessDb.P("@p9", xmlPath ?? ""),
                AccessDb.P("@p10", "GENERADA")
            );

            long remesaId = LastIdentity(_db);

            foreach (DataRow r in recibosSeleccionados.Rows)
            {
                long reciboId = SafeLong(r, "Id");
                if (reciboId <= 0) continue;

                decimal imp = SafeDec(r, "Importe");
                long mandatoId = SafeLong(r, "MandatoId");
                long bancoId = SafeLong(r, "BancoId");

                _db.ExecuteNonQuery(
                    "INSERT INTO REC_RemesaLineas (RemesaId, ReciboId, Importe, MandatoId, BancoId) VALUES (?,?,?,?,?)",
                    AccessDb.P("@p1", remesaId),
                    AccessDb.P("@p2", reciboId),
                    AccessDb.P("@p3", imp),
                    AccessDb.P("@p4", mandatoId),
                    AccessDb.P("@p5", bancoId)
                );

                try
                {
                    _db.ExecuteNonQuery(
                        "UPDATE REC_Recibos SET RemesaId=?, FechaRemesa=? WHERE Id=?",
                        AccessDb.P("@p1", remesaId),
                        AccessDb.P("@p2", DateTime.Now),
                        AccessDb.P("@p3", reciboId)
                    );
                }
                catch { }
            }

            return remesaId;
        }

        private static long LastIdentity(AccessDb db)
        {
            try
            {
                var dt = db.Query("SELECT @@IDENTITY AS NewId");
                if (dt.Rows.Count == 0) return 0;
                return Convert.ToInt64(dt.Rows[0]["NewId"]);
            }
            catch { return 0; }
        }

        private static long SafeLong(DataRow r, string col)
        {
            try
            {
                if (!r.Table.Columns.Contains(col)) return 0;
                if (r[col] == DBNull.Value) return 0;
                return Convert.ToInt64(r[col]);
            }
            catch { return 0; }
        }

        private static decimal SafeDec(DataRow r, string col)
        {
            try
            {
                if (!r.Table.Columns.Contains(col)) return 0m;
                if (r[col] == DBNull.Value) return 0m;
                return Convert.ToDecimal(r[col]);
            }
            catch { return 0m; }
        }
    }
}
