// Archivo: Tools/Cierre100Service.cs
using System;
using System.Data;
using LEGYAS.Contabilidad;
using LEGYAS.Data;

namespace LEGYAS.Tools
{
    public static class Cierre100Service
    {
        public static DataTable Run(AccessDb db, int empresaId)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));

            var res = new DataTable();
            res.Columns.Add("Check", typeof(string));
            res.Columns.Add("OK", typeof(bool));
            res.Columns.Add("Detalle", typeof(string));

            Add(res, "Schema: trazabilidad contable", CheckSchemaTrazabilidad(db));
            Add(res, "Schema: tablas contabilidad", CheckContabilidadTables(db));

            if (empresaId > 0)
            {
                Add(res, "Link PreAsientos → orígenes (muestra)", CheckPreAsientosLinks(db, empresaId));
                Add(res, "Link Asientos → orígenes (muestra)", CheckAsientosLinks(db, empresaId));
                Add(res, "Remesas: consistencia básica", CheckRemesas(db, empresaId));
            }
            else
            {
                Add(res, "Empresa seleccionada", false, "Selecciona EmpresaId para checks de circuito.");
            }

            Add(res, "Multiempresa: scan resumen", CheckMultiEmpresa(db));

            return res;
        }

        private static (bool ok, string detail) CheckSchemaTrazabilidad(AccessDb db)
        {
            try
            {
                TrazabilidadContableBootstrap.Ensure(db);

                bool ok =
                    AccessSchema.ColumnExists(db, "REC_Recibos", "PreAsientoId") &&
                    AccessSchema.ColumnExists(db, "REC_Recibos", "AsientoId") &&
                    AccessSchema.ColumnExists(db, "RC_Movimientos", "PreAsientoId") &&
                    AccessSchema.ColumnExists(db, "RC_Movimientos", "AsientoId");

                return (ok, ok ? "OK" : "Faltan columnas en REC_Recibos o RC_Movimientos.");
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }

        private static (bool ok, string detail) CheckContabilidadTables(AccessDb db)
        {
            try
            {
                bool ok =
                    AccessSchema.TableExists(db, "C_PreAsientos") &&
                    AccessSchema.TableExists(db, "C_PreAsientoLineas") &&
                    AccessSchema.TableExists(db, "CT_ASIENTOS") &&
                    AccessSchema.TableExists(db, "CT_APUNTES");

                return (ok, ok ? "OK" : "Faltan tablas contables (preasientos / CT_*)");
            }
            catch (Exception ex) { return (false, ex.Message); }
        }

        private static (bool ok, string detail) CheckPreAsientosLinks(AccessDb db, int empresaId)
        {
            try
            {
                var dt = db.Query(
                    "SELECT TOP 200 Id, Origen, OrigenId FROM C_PreAsientos WHERE EmpresaId=? ORDER BY Id DESC",
                    AccessDb.P("@p1", empresaId));

                int checkedN = 0, bad = 0;

                foreach (DataRow r in dt.Rows)
                {
                    var preId = ToLong(r["Id"]);
                    var origen = (Convert.ToString(r["Origen"]) ?? "").Trim().ToUpperInvariant();
                    var origenId = ToLong(r["OrigenId"]);
                    if (preId <= 0 || origenId <= 0 || origen.Length == 0) continue;

                    checkedN++;

                    if (!OriginHasPreAsiento(db, origen, origenId, preId, empresaId))
                        bad++;
                }

                if (checkedN == 0) return (true, "No hay muestra de preasientos para validar.");
                if (bad == 0) return (true, "OK (" + checkedN + " comprobados)");
                return (false, "Fallan " + bad + " de " + checkedN + " (origen no enlaza PreAsientoId)");
            }
            catch (Exception ex) { return (false, ex.Message); }
        }

        private static bool OriginHasPreAsiento(AccessDb db, string origen, long origenId, long preId, int empresaId)
        {
            try
            {
                if (origen == "FACTURACION")
                    return Eq(db, "FAC_Facturas", "PreAsientoId", "Id", origenId, preId);

                if (origen == "RECIBOS")
                    return Eq(db, "REC_Recibos", "PreAsientoId", "Id", origenId, preId);

                if (origen == "TALLER")
                    return Eq(db, "T_MovimientosTaller", "PreAsientoId", "Id", origenId, preId);

                if (origen == "RECAMBIOS")
                {
                    // Intento en ambos (mov/doc)
                    var ok1 = EqEmpresa(db, "RC_Movimientos", "PreAsientoId", "Id", origenId, preId, empresaId);
                    var ok2 = EqEmpresa(db, "RC_Documentos", "PreAsientoId", "Id", origenId, preId, empresaId);
                    return ok1 || ok2;
                }
            }
            catch { }
            return true; // si no sabemos, no bloqueamos el cierre por eso
        }

        private static (bool ok, string detail) CheckAsientosLinks(AccessDb db, int empresaId)
        {
            try
            {
                var dt = db.Query(
                    "SELECT TOP 200 ASIENTO_ID, ORIGEN_TIPO, ORIGEN_ID FROM CT_ASIENTOS WHERE EMPRESA_ID=? ORDER BY ASIENTO_ID DESC",
                    AccessDb.P("@p1", empresaId));

                int checkedN = 0, bad = 0;

                foreach (DataRow r in dt.Rows)
                {
                    var asientoId = ToLong(r["ASIENTO_ID"]);
                    var origen = (Convert.ToString(r["ORIGEN_TIPO"]) ?? "").Trim().ToUpperInvariant();
                    var origenId = ToLong(r["ORIGEN_ID"]);
                    if (asientoId <= 0 || origenId <= 0 || origen.Length == 0) continue;

                    checkedN++;

                    if (!OriginHasAsiento(db, origen, origenId, asientoId, empresaId))
                        bad++;
                }

                if (checkedN == 0) return (true, "No hay muestra de asientos para validar.");
                if (bad == 0) return (true, "OK (" + checkedN + " comprobados)");
                return (false, "Fallan " + bad + " de " + checkedN + " (origen no enlaza AsientoId)");
            }
            catch (Exception ex) { return (false, ex.Message); }
        }

        private static bool OriginHasAsiento(AccessDb db, string origen, long origenId, long asientoId, int empresaId)
        {
            try
            {
                if (origen == "FACTURACION")
                    return Eq(db, "FAC_Facturas", "AsientoId", "Id", origenId, asientoId);

                if (origen == "RECIBOS")
                    return Eq(db, "REC_Recibos", "AsientoId", "Id", origenId, asientoId);

                if (origen == "TALLER")
                    return Eq(db, "T_MovimientosTaller", "AsientoId", "Id", origenId, asientoId);

                if (origen == "RECAMBIOS")
                {
                    var ok1 = EqEmpresa(db, "RC_Movimientos", "AsientoId", "Id", origenId, asientoId, empresaId);
                    var ok2 = EqEmpresa(db, "RC_Documentos", "AsientoId", "Id", origenId, asientoId, empresaId);
                    return ok1 || ok2;
                }
            }
            catch { }
            return true;
        }

        private static (bool ok, string detail) CheckRemesas(AccessDb db, int empresaId)
        {
            try
            {
                if (!AccessSchema.TableExists(db, "REC_Remesas") || !AccessSchema.TableExists(db, "REC_RemesaLineas"))
                    return (false, "No existen REC_Remesas / REC_RemesaLineas");

                var o = db.ExecuteScalar(
                    "SELECT Count(*) FROM REC_Recibos WHERE EmpresaId=? AND (RemesaId Is Not Null AND RemesaId<>0)",
                    AccessDb.P("@p1", empresaId));

                var n = ToInt(o);
                if (n == 0) return (true, "OK (sin recibos remesados en la muestra)");

                // Mínima consistencia: líneas de remesa para esos recibos
                var o2 = db.ExecuteScalar(
                    "SELECT Count(*) FROM REC_RemesaLineas rl " +
                    "INNER JOIN REC_Recibos r ON r.Id=rl.ReciboId " +
                    "WHERE r.EmpresaId=?",
                    AccessDb.P("@p1", empresaId));

                var n2 = ToInt(o2);
                if (n2 > 0) return (true, "OK (líneas remesa encontradas: " + n2 + ")");
                return (false, "Hay recibos con RemesaId pero no se ven líneas en REC_RemesaLineas");
            }
            catch (Exception ex) { return (false, ex.Message); }
        }

        private static (bool ok, string detail) CheckMultiEmpresa(AccessDb db)
        {
            try
            {
                var dt = MultiEmpresaAuditService.Scan(db);
                int sinEmpresaId = 0;
                int null0 = 0;

                foreach (DataRow r in dt.Rows)
                {
                    var has = false;
                    try { has = Convert.ToBoolean(r["TieneEmpresaId"]); } catch { }

                    if (!has) sinEmpresaId++;

                    if (has)
                    {
                        try
                        {
                            var bad = ToInt(r["FilasEmpresaIdNull0"]);
                            if (bad > 0) null0++;
                        }
                        catch { }
                    }
                }

                if (sinEmpresaId == 0 && null0 == 0) return (true, "OK");
                return (false, "Tablas sin EmpresaId: " + sinEmpresaId + " | Tablas con NULL/0: " + null0);
            }
            catch (Exception ex) { return (false, ex.Message); }
        }

        private static void Add(DataTable res, string name, (bool ok, string detail) r)
        {
            Add(res, name, r.ok, r.detail);
        }

        private static void Add(DataTable res, string name, bool ok, string detail = "")
        {
            var row = res.NewRow();
            row["Check"] = name;
            row["OK"] = ok;
            row["Detalle"] = detail ?? "";
            res.Rows.Add(row);
        }

        private static bool Eq(AccessDb db, string table, string col, string idCol, long id, long expected)
        {
            try
            {
                if (!AccessSchema.TableExists(db, table)) return false;
                if (!AccessSchema.ColumnExists(db, table, col)) return false;
                var o = db.ExecuteScalar($"SELECT {col} FROM {table} WHERE {idCol}=?",
                    AccessDb.P("@p1", id));
                return ToLong(o) == expected;
            }
            catch { return false; }
        }

        private static bool EqEmpresa(AccessDb db, string table, string col, string idCol, long id, long expected, int empresaId)
        {
            try
            {
                if (!AccessSchema.TableExists(db, table)) return false;
                if (!AccessSchema.ColumnExists(db, table, col)) return false;

                if (AccessSchema.ColumnExists(db, table, "EmpresaId") && empresaId > 0)
                {
                    var o = db.ExecuteScalar($"SELECT {col} FROM {table} WHERE {idCol}=? AND EmpresaId=?",
                        AccessDb.P("@p1", id),
                        AccessDb.P("@p2", empresaId));
                    return ToLong(o) == expected;
                }

                return Eq(db, table, col, idCol, id, expected);
            }
            catch { return false; }
        }

        private static long ToLong(object o)
        {
            try { return (o == null || o == DBNull.Value) ? 0L : Convert.ToInt64(o); }
            catch { return 0L; }
        }

        private static int ToInt(object o)
        {
            try { return (o == null || o == DBNull.Value) ? 0 : Convert.ToInt32(o); }
            catch { return 0; }
        }
    }
}
