using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Linq;
using LEGYAS.Core;

namespace LEGYAS.Recibos
{
    public static class RecibosRemesasConciliacionService
    {
        private const string DB = "SAMOA.MDB";

        public static void EnsureSchema()
        {
            // Multiempresa base
            MultiEmpresaBootstrap.Ensure();

            TryExecute(@"
CREATE TABLE REC_Remesas (
    Id AUTOINCREMENT PRIMARY KEY,
    EmpresaId LONG,
    Fecha DATETIME,
    BancoId LONG,
    Nombre TEXT(120),
    Total CURRENCY,
    Estado TEXT(20),
    FechaEnvio DATETIME
)");

            TryExecute(@"
CREATE TABLE REC_RemesaLineas (
    Id AUTOINCREMENT PRIMARY KEY,
    EmpresaId LONG,
    RemesaId LONG,
    ReciboId LONG,
    Importe CURRENCY
)");

            // Asegurar EmpresaId en recibos también (source of truth)
            TryAddColumn("REC_Recibos", "EmpresaId", "LONG");

            // Campos funcionales
            TryAddColumn("REC_Recibos", "RemesaId", "LONG");
            TryAddColumn("REC_Recibos", "FechaRemesa", "DATETIME");
            TryAddColumn("REC_Recibos", "FechaCobro", "DATETIME");
            TryAddColumn("REC_Recibos", "FechaImpago", "DATETIME");
            TryAddColumn("REC_Recibos", "MotivoImpago", "TEXT(255)");

            // Backfill empresa
            var emp = EmpresaContext.EmpresaId;
            TryExecute("UPDATE REC_Recibos SET EmpresaId=" + emp + " WHERE EmpresaId Is Null");
            TryExecute("UPDATE REC_Remesas SET EmpresaId=" + emp + " WHERE EmpresaId Is Null");
            TryExecute("UPDATE REC_RemesaLineas SET EmpresaId=" + emp + " WHERE EmpresaId Is Null");

            // Índices
            TryExecute("CREATE INDEX IX_REC_Recibos_EmpresaId ON REC_Recibos (EmpresaId)");
            TryExecute("CREATE INDEX IX_REC_Remesas_EmpresaId ON REC_Remesas (EmpresaId)");
            TryExecute("CREATE INDEX IX_REC_RemesaLineas_EmpresaId ON REC_RemesaLineas (EmpresaId)");
        }

        public static DataTable GetBancos()
        {
            return DbHelper.ExecuteQuery(DB, "SELECT Id, Codigo, Nombre, CuentaContable, Activo FROM B_Bancos ORDER BY Codigo");
        }

        public static DataTable GetRecibosPendientes(long? bancoId, DateTime? desdeVto, DateTime? hastaVto)
        {
            var emp = EmpresaContext.EmpresaId;

            var dt = DbHelper.ExecuteQuery(DB,
                "SELECT Id, FechaVencimiento, Cliente, Importe, Estado, BancoId, FacturaId " +
                "FROM REC_Recibos " +
                "WHERE EmpresaId=? AND (Estado Is Null OR Estado='' OR UCASE(Estado)='PENDIENTE')",
                new OleDbParameter("@p1", emp)
            );

            var rows = dt.Rows.Cast<DataRow>().ToList();

            if (bancoId.HasValue)
                rows = rows.Where(r => r["BancoId"] != DBNull.Value && Convert.ToInt64(r["BancoId"]) == bancoId.Value).ToList();

            if (desdeVto.HasValue && dt.Columns.Contains("FechaVencimiento"))
                rows = rows.Where(r => r["FechaVencimiento"] != DBNull.Value && Convert.ToDateTime(r["FechaVencimiento"]) >= desdeVto.Value.Date).ToList();

            if (hastaVto.HasValue && dt.Columns.Contains("FechaVencimiento"))
                rows = rows.Where(r => r["FechaVencimiento"] != DBNull.Value && Convert.ToDateTime(r["FechaVencimiento"]) <= hastaVto.Value.Date).ToList();

            var res = dt.Clone();
            foreach (var r in rows) res.ImportRow(r);
            return res;
        }

        public static long CrearRemesa(long? bancoId, string nombre, DateTime fechaEnvio, IEnumerable<long> reciboIds)
        {
            var emp = EmpresaContext.EmpresaId;

            var ids = (reciboIds ?? new long[0]).Distinct().ToList();
            if (ids.Count == 0) throw new InvalidOperationException("No hay recibos seleccionados.");

            using (var cn = DbHelper.OpenConnection(DB))
            using (var tx = cn.BeginTransaction())
            {
                try
                {
                    // importes
                    var inList = string.Join(",", ids.Select(x => x.ToString()));
                    var dtImp = new DataTable();
                    using (var cmd = new OleDbCommand("SELECT Id, Importe FROM REC_Recibos WHERE EmpresaId=? AND Id IN (" + inList + ")", cn, tx))
                    {
                        cmd.Parameters.Add(new OleDbParameter("@p1", emp));
                        using (var da = new OleDbDataAdapter(cmd))
                            da.Fill(dtImp);
                    }

                    var map = new Dictionary<long, decimal>();
                    decimal total = 0m;

                    foreach (DataRow r in dtImp.Rows)
                    {
                        var id = Convert.ToInt64(r["Id"]);
                        var imp = (r["Importe"] == DBNull.Value) ? 0m : Convert.ToDecimal(r["Importe"]);
                        map[id] = imp;
                        total += imp;
                    }

                    object banObj = bancoId.HasValue ? (object)bancoId.Value : DBNull.Value;

                    using (var cmdIns = new OleDbCommand(
                        "INSERT INTO REC_Remesas (EmpresaId, Fecha, BancoId, Nombre, Total, Estado, FechaEnvio) VALUES (?,?,?,?,?,?,?)",
                        cn, tx))
                    {
                        cmdIns.Parameters.Add(new OleDbParameter("@p1", emp));
                        cmdIns.Parameters.Add(new OleDbParameter("@p2", fechaEnvio));
                        cmdIns.Parameters.Add(new OleDbParameter("@p3", banObj));
                        cmdIns.Parameters.Add(new OleDbParameter("@p4", (nombre ?? "").Trim()));
                        cmdIns.Parameters.Add(new OleDbParameter("@p5", total));
                        cmdIns.Parameters.Add(new OleDbParameter("@p6", RecibosEstados.REMESADO));
                        cmdIns.Parameters.Add(new OleDbParameter("@p7", fechaEnvio));
                        cmdIns.ExecuteNonQuery();
                    }

                    long remesaId;
                    using (var cmdId = new OleDbCommand("SELECT @@IDENTITY", cn, tx))
                        remesaId = Convert.ToInt64(cmdId.ExecuteScalar());

                    foreach (var id in ids)
                    {
                        decimal imp = map.ContainsKey(id) ? map[id] : 0m;

                        using (var cmdLin = new OleDbCommand(
                            "INSERT INTO REC_RemesaLineas (EmpresaId, RemesaId, ReciboId, Importe) VALUES (?,?,?,?)",
                            cn, tx))
                        {
                            cmdLin.Parameters.Add(new OleDbParameter("@p1", emp));
                            cmdLin.Parameters.Add(new OleDbParameter("@p2", remesaId));
                            cmdLin.Parameters.Add(new OleDbParameter("@p3", id));
                            cmdLin.Parameters.Add(new OleDbParameter("@p4", imp));
                            cmdLin.ExecuteNonQuery();
                        }

                        using (var cmdUpd = new OleDbCommand(
                            "UPDATE REC_Recibos SET Estado=?, RemesaId=?, FechaRemesa=? WHERE EmpresaId=? AND Id=?",
                            cn, tx))
                        {
                            cmdUpd.Parameters.Add(new OleDbParameter("@p1", RecibosEstados.REMESADO));
                            cmdUpd.Parameters.Add(new OleDbParameter("@p2", remesaId));
                            cmdUpd.Parameters.Add(new OleDbParameter("@p3", fechaEnvio));
                            cmdUpd.Parameters.Add(new OleDbParameter("@p4", emp));
                            cmdUpd.Parameters.Add(new OleDbParameter("@p5", id));
                            cmdUpd.ExecuteNonQuery();
                        }
                    }

                    tx.Commit();
                    return remesaId;
                }
                catch
                {
                    try { tx.Rollback(); } catch { }
                    throw;
                }
            }
        }

        public static DataTable ListRemesas()
        {
            var emp = EmpresaContext.EmpresaId;
            return DbHelper.ExecuteQuery(DB,
                "SELECT Id, Fecha, BancoId, Nombre, Total, Estado, FechaEnvio " +
                "FROM REC_Remesas WHERE EmpresaId=? ORDER BY Id DESC",
                new OleDbParameter("@p1", emp)
            );
        }

        public static DataTable GetRemesaLineas(long remesaId)
        {
            var emp = EmpresaContext.EmpresaId;
            return DbHelper.ExecuteQuery(DB,
                "SELECT l.Id, l.RemesaId, l.ReciboId, l.Importe, r.Cliente, r.FechaVencimiento, r.Estado " +
                "FROM REC_RemesaLineas l LEFT JOIN REC_Recibos r ON r.Id=l.ReciboId " +
                "WHERE l.EmpresaId=? AND l.RemesaId=? ORDER BY l.Id",
                new OleDbParameter("@p1", emp),
                new OleDbParameter("@p2", remesaId)
            );
        }

        private static void TryAddColumn(string table, string col, string type)
        {
            try { DbHelper.ExecuteNonQuery(DB, "ALTER TABLE " + table + " ADD COLUMN " + col + " " + type); } catch { }
        }

        private static void TryExecute(string sql)
        {
            try { DbHelper.ExecuteNonQuery(DB, sql); } catch { }
        }
    }
}
