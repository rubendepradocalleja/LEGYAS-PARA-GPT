// Archivo: Recibos/RecibosValidacionesService.cs
using System;
using System.Data;
using LEGYAS.Bancos;
using LEGYAS.Data;

namespace LEGYAS.Recibos
{
    public static class RecibosValidacionesService
    {
        public static DataTable ValidarParaRemesa(AccessDb db, int empresaId, DataTable recibos)
        {
            var issues = new DataTable();
            issues.Columns.Add("ReciboId", typeof(long));
            issues.Columns.Add("Severidad"); // ERROR / WARN
            issues.Columns.Add("Mensaje");

            var bsvc = new BancosService(db);

            foreach (DataRow r in recibos.Rows)
            {
                long reciboId = SafeLong(r, "Id");
                bool domic = SafeBool(r, "Domiciliado", false);

                var estado = SafeStr(r, "Estado");
                if (!domic) continue;

                if (!(estado == "PENDIENTE" || estado == "EMITIDO"))
                    Add(issues, reciboId, "ERROR", "Estado inválido para remesa: " + estado);

                long remesaId = SafeLong(r, "RemesaId");
                if (remesaId > 0)
                    Add(issues, reciboId, "ERROR", "El recibo ya está en una remesa (RemesaId=" + remesaId + ").");

                decimal importe = SafeDec(r, "Importe");
                if (importe <= 0m)
                    Add(issues, reciboId, "ERROR", "Importe inválido o cero.");

                long mandatoId = SafeLong(r, "MandatoId");
                long bancoId = SafeLong(r, "BancoId");

                if (mandatoId <= 0) Add(issues, reciboId, "ERROR", "Recibo domiciliado sin MandatoId.");
                if (bancoId <= 0) Add(issues, reciboId, "ERROR", "Recibo domiciliado sin BancoId.");

                if (mandatoId > 0)
                {
                    try
                    {
                        var dtm = db.Query("SELECT TOP 1 * FROM B_Mandatos WHERE Id=?", AccessDb.P("@p1", mandatoId));
                        if (dtm.Rows.Count == 0)
                        {
                            Add(issues, reciboId, "ERROR", "MandatoId no existe.");
                        }
                        else
                        {
                            var m = dtm.Rows[0];
                            var iban = Convert.ToString(m["IBAN"]) ?? "";
                            if (!BancosService.IsValidIban(iban))
                                Add(issues, reciboId, "ERROR", "IBAN inválido en mandato.");

                            if (dtm.Columns.Contains("BIC"))
                            {
                                var bic = Convert.ToString(m["BIC"]) ?? "";
                                if (!BancosService.IsValidBic(bic))
                                    Add(issues, reciboId, "WARN", "BIC inválido o vacío en mandato.");
                            }

                            bool activo = true;
                            try { if (dtm.Columns.Contains("Activo")) activo = Convert.ToBoolean(m["Activo"]); } catch { }
                            if (!activo) Add(issues, reciboId, "ERROR", "Mandato no está activo.");
                        }
                    }
                    catch
                    {
                        Add(issues, reciboId, "WARN", "No se pudo validar mandato (schema antiguo).");
                    }
                }

                if (bancoId > 0)
                {
                    try
                    {
                        var dtb = db.Query("SELECT TOP 1 CuentaContable FROM B_Bancos WHERE Id=?", AccessDb.P("@p1", bancoId));
                        if (dtb.Rows.Count > 0 && dtb.Rows[0][0] != DBNull.Value)
                        {
                            var cta = Convert.ToString(dtb.Rows[0][0]) ?? "";
                            if (cta.Trim().Length == 0) Add(issues, reciboId, "WARN", "Banco sin CuentaContable.");
                        }
                        else Add(issues, reciboId, "WARN", "Banco sin CuentaContable.");
                    }
                    catch { }
                }
            }

            return issues;
        }

        private static void Add(DataTable dt, long reciboId, string sev, string msg)
        {
            var row = dt.NewRow();
            row["ReciboId"] = reciboId;
            row["Severidad"] = sev;
            row["Mensaje"] = msg;
            dt.Rows.Add(row);
        }

        private static string SafeStr(DataRow r, string col)
        {
            try
            {
                if (!r.Table.Columns.Contains(col)) return "";
                if (r[col] == DBNull.Value) return "";
                return (Convert.ToString(r[col]) ?? "").Trim().ToUpperInvariant();
            }
            catch { return ""; }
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

        private static bool SafeBool(DataRow r, string col, bool def)
        {
            try
            {
                if (!r.Table.Columns.Contains(col)) return def;
                if (r[col] == DBNull.Value) return def;
                return Convert.ToBoolean(r[col]);
            }
            catch { return def; }
        }
    }
}
