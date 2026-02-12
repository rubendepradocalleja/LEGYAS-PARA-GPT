using System;
using System.Data;
using LEGYAS.Core;
using LEGYAS.Data;

namespace LEGYAS.Taller
{
    public sealed class OrdenRepository
    {
        private readonly AccessDb _db;
        private readonly bool _useTL;

        public OrdenRepository(AccessDb db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            _useTL = AccessSchema.TableExists(_db, "TL_Ordenes");
        }

        
public long NextNumero()
{
    var table = _useTL ? "TL_Ordenes" : "T_Ordenes";

    long max = 0L;
    try
    {
        if (AccessSchema.ColumnExists(_db, table, "EmpresaId"))
        {
            int empresaId = EmpresaScope.EmpresaIdSafe;
            var o = _db.ExecuteScalar("SELECT Nz(Max(Numero),0) FROM " + table + " WHERE EmpresaId=?",
                AccessDb.P("@p1", empresaId));
            try { max = Convert.ToInt64(o); } catch { }
        }
        else
        {
            var o = _db.ExecuteScalar("SELECT Nz(Max(Numero),0) FROM " + table);
            try { max = Convert.ToInt64(o); } catch { }
        }
    }
    catch { }

    return max + 1;
}

        public DataTable ListOrdenes(string search)
        {
            if (!_useTL)
            {
                var sql =
                    "SELECT o.Id, o.Numero, o.FechaEntrada, o.FechaSalida, o.Estado, " +
                    "c.Nombre AS Cliente, v.Matricula, v.Marca, v.Modelo, o.Km " +
                    "FROM (T_Ordenes o " +
                    "LEFT JOIN T_Clientes c ON o.ClienteId = c.Id) " +
                    "LEFT JOIN T_Vehiculos v ON o.VehiculoId = v.Id ";

                if (!string.IsNullOrWhiteSpace(search))
                {
                    sql += "WHERE (c.Nombre LIKE ? OR v.Matricula LIKE ? OR v.Marca LIKE ? OR v.Modelo LIKE ? OR CStr(o.Numero) LIKE ?) ";
                    var q = "%" + search + "%";
                    return _db.Query(sql + "ORDER BY o.Numero DESC",
                        AccessDb.P("@p1", q),
                        AccessDb.P("@p2", q),
                        AccessDb.P("@p3", q),
                        AccessDb.P("@p4", q),
                        AccessDb.P("@p5", q));
                }

                return _db.Query(sql + "ORDER BY o.Numero DESC");
            }

            // TL_* (mapeando a columnas esperadas por UI/listados)
            var baseSql =
                "SELECT " +
                " Id, Numero, " +
                " FechaApertura AS FechaEntrada, " +
                " FechaCierre   AS FechaSalida, " +
                " Estado, " +
                " ClienteNombre AS Cliente, " +
                " VehiculoMatricula AS Matricula, " +
                " '' AS Marca, " +
                " VehiculoModelo AS Modelo, " +
                " Km " +
                "FROM TL_Ordenes WHERE EmpresaId=? ";

            if (!string.IsNullOrWhiteSpace(search))
            {
                baseSql += "AND (ClienteNombre LIKE ? OR VehiculoMatricula LIKE ? OR VehiculoModelo LIKE ? OR CStr(Numero) LIKE ?) ";
                var q = "%" + search + "%";
                return _db.Query(baseSql + "ORDER BY Numero DESC",
                    AccessDb.P("@e", EmpresaScope.EmpresaIdSafe),
                    AccessDb.P("@p1", q),
                    AccessDb.P("@p2", q),
                    AccessDb.P("@p3", q),
                    AccessDb.P("@p4", q));
            }

            return _db.Query(baseSql + "ORDER BY Numero DESC", AccessDb.P("@e", EmpresaScope.EmpresaIdSafe));
        }

        public DataRow LoadOrden(long id)
        {
            if (!_useTL)
            {
                var dt0 = _db.Query("SELECT * FROM T_Ordenes WHERE Id = ?", AccessDb.P("@p1", id));
                return dt0.Rows.Count > 0 ? dt0.Rows[0] : null;
            }

            // Importante: alias a nombres que usa OrdenEditorForm
            var dt = _db.Query(
                "SELECT " +
                " Id, Numero, " +
                " FechaApertura AS FechaEntrada, " +
                " FechaCierre   AS FechaSalida, " +
                " Estado, ClienteId, VehiculoId, Km, " +
                " Obs AS Observaciones " +
                "FROM TL_Ordenes WHERE EmpresaId=? AND Id=?",
                AccessDb.P("@e", EmpresaScope.EmpresaIdSafe),
                AccessDb.P("@p1", id));

            return dt.Rows.Count > 0 ? dt.Rows[0] : null;
        }

        public DataTable LoadTrabajos(long ordenId)
        {
            if (!_useTL)
                return _db.Query("SELECT * FROM T_OrdenTrabajos WHERE OrdenId = ? ORDER BY Id", AccessDb.P("@p1", ordenId));

            // Cargamos TL_* y rellenamos columnas esperadas por UI
            var dt = _db.Query("SELECT * FROM TL_OrdenTrabajos WHERE EmpresaId=? AND OrdenId=? ORDER BY Id",
                AccessDb.P("@e", EmpresaScope.EmpresaIdSafe),
                AccessDb.P("@p1", ordenId));
            EnsureCol(dt, "Concepto", typeof(string));
            EnsureCol(dt, "Horas", typeof(double));

            foreach (DataRow r in dt.Rows)
            {
                if (r.RowState == DataRowState.Deleted) continue;

                if (dt.Columns.Contains("Operacion"))
                    r["Concepto"] = Convert.ToString(r["Operacion"]);

                double horas = 0d;

                if (dt.Columns.Contains("Minutos") && r["Minutos"] != DBNull.Value)
                {
                    try { horas = Convert.ToDouble(r["Minutos"]) / 60d; } catch { horas = 0d; }
                }
                else if (dt.Columns.Contains("Horas") && r["Horas"] != DBNull.Value)
                {
                    try { horas = Convert.ToDouble(r["Horas"]); } catch { horas = 0d; }
                }

                r["Horas"] = horas;
                // Importe normalmente ya viene en TL_*; si no, lo calculas en la UI.
            }

            return dt;
        }

        public DataTable LoadPiezas(long ordenId)
        {
            if (!_useTL)
                return _db.Query("SELECT * FROM T_OrdenPiezas WHERE OrdenId = ? ORDER BY Id", AccessDb.P("@p1", ordenId));

            var dt = _db.Query("SELECT * FROM TL_OrdenPiezas WHERE EmpresaId=? AND OrdenId=? ORDER BY Id",
                AccessDb.P("@e", EmpresaScope.EmpresaIdSafe),
                AccessDb.P("@p1", ordenId));
            EnsureCol(dt, "Cantidad", typeof(double));

            foreach (DataRow r in dt.Rows)
            {
                if (r.RowState == DataRowState.Deleted) continue;

                double cant = 0d;
                if (dt.Columns.Contains("Unidades") && r["Unidades"] != DBNull.Value)
                {
                    try { cant = Convert.ToDouble(r["Unidades"]); } catch { cant = 0d; }
                }
                else if (dt.Columns.Contains("Cantidad") && r["Cantidad"] != DBNull.Value)
                {
                    try { cant = Convert.ToDouble(r["Cantidad"]); } catch { cant = 0d; }
                }

                r["Cantidad"] = cant;
            }

            return dt;
        }

        public long InsertOrden(long numero, DateTime fechaEntrada, DateTime? fechaSalida, string estado,
            long? clienteId, long? vehiculoId, long? km, string obs)
        {
            if (!_useTL)
            {
                _db.ExecuteNonQuery(
                    "INSERT INTO T_Ordenes (Numero, FechaEntrada, FechaSalida, Estado, ClienteId, VehiculoId, Km, Observaciones) VALUES (?, ?, ?, ?, ?, ?, ?, ?)",
                    AccessDb.P("@p1", numero),
                    AccessDb.P("@p2", fechaEntrada),
                    AccessDb.P("@p3", (object)fechaSalida ?? DBNull.Value),
                    AccessDb.P("@p4", estado),
                    AccessDb.P("@p5", (object)clienteId ?? DBNull.Value),
                    AccessDb.P("@p6", (object)vehiculoId ?? DBNull.Value),
                    AccessDb.P("@p7", (object)km ?? DBNull.Value),
                    AccessDb.P("@p8", obs));

                return ToLong(_db.ExecuteScalar("SELECT @@IDENTITY"));
            }

            int empresaId = EmpresaScope.EmpresaIdSafe;

            // Relleno “informativo” para listados (sin depender de joins)
            var cliNombre = TryGetClienteNombre(clienteId);
            var vehMat = TryGetVehiculoMatricula(vehiculoId);
            var vehModelo = TryGetVehiculoModelo(vehiculoId);

            _db.ExecuteNonQuery(
                "INSERT INTO TL_Ordenes (EmpresaId, Numero, FechaApertura, FechaCierre, Estado, ClienteId, VehiculoId, Km, Obs, ClienteNombre, VehiculoMatricula, VehiculoModelo) " +
                "VALUES (?,?,?,?,?,?,?,?,?,?,?,?)",
                AccessDb.P("@p1", empresaId),
                AccessDb.P("@p2", numero),
                AccessDb.P("@p3", fechaEntrada),
                AccessDb.P("@p4", (object)fechaSalida ?? DBNull.Value),
                AccessDb.P("@p5", estado),
                AccessDb.P("@p6", (object)clienteId ?? DBNull.Value),
                AccessDb.P("@p7", (object)vehiculoId ?? DBNull.Value),
                AccessDb.P("@p8", (object)km ?? DBNull.Value),
                AccessDb.P("@p9", obs ?? ""),
                AccessDb.P("@p10", cliNombre ?? ""),
                AccessDb.P("@p11", vehMat ?? ""),
                AccessDb.P("@p12", vehModelo ?? "")
            );

            return ToLong(_db.ExecuteScalar("SELECT @@IDENTITY"));
        }

        public void UpdateOrden(long id, DateTime fechaEntrada, DateTime? fechaSalida, string estado,
            long? clienteId, long? vehiculoId, long? km, string obs)
        {
            if (!_useTL)
            {
                _db.ExecuteNonQuery(
                    "UPDATE T_Ordenes SET FechaEntrada=?, FechaSalida=?, Estado=?, ClienteId=?, VehiculoId=?, Km=?, Observaciones=? WHERE Id=?",
                    AccessDb.P("@p1", fechaEntrada),
                    AccessDb.P("@p2", (object)fechaSalida ?? DBNull.Value),
                    AccessDb.P("@p3", estado),
                    AccessDb.P("@p4", (object)clienteId ?? DBNull.Value),
                    AccessDb.P("@p5", (object)vehiculoId ?? DBNull.Value),
                    AccessDb.P("@p6", (object)km ?? DBNull.Value),
                    AccessDb.P("@p7", obs),
                    AccessDb.P("@p8", id));
                return;
            }

            // TL_*
            var cliNombre = TryGetClienteNombre(clienteId);
            var vehMat = TryGetVehiculoMatricula(vehiculoId);
            var vehModelo = TryGetVehiculoModelo(vehiculoId);

            _db.ExecuteNonQuery(
                "UPDATE TL_Ordenes SET FechaApertura=?, FechaCierre=?, Estado=?, ClienteId=?, VehiculoId=?, Km=?, Obs=?, ClienteNombre=?, VehiculoMatricula=?, VehiculoModelo=? WHERE Id=?",
                AccessDb.P("@p1", fechaEntrada),
                AccessDb.P("@p2", (object)fechaSalida ?? DBNull.Value),
                AccessDb.P("@p3", estado),
                AccessDb.P("@p4", (object)clienteId ?? DBNull.Value),
                AccessDb.P("@p5", (object)vehiculoId ?? DBNull.Value),
                AccessDb.P("@p6", (object)km ?? DBNull.Value),
                AccessDb.P("@p7", obs ?? ""),
                AccessDb.P("@p8", cliNombre ?? ""),
                AccessDb.P("@p9", vehMat ?? ""),
                AccessDb.P("@p10", vehModelo ?? ""),
                AccessDb.P("@p11", id)
            );
        }

        public void SaveLineTrabajos(DataTable dt, long ordenId)
        {
            if (!_useTL)
            {
                _db.ExecuteNonQuery("DELETE FROM T_OrdenTrabajos WHERE OrdenId = ?", AccessDb.P("@p1", ordenId));

                foreach (DataRow r in dt.Rows)
                {
                    if (r.RowState == DataRowState.Deleted) continue;

                    var concepto = Convert.ToString(r["Concepto"]);
                    if (string.IsNullOrWhiteSpace(concepto)) continue;

                    var operarioId = ToLongNullable(r["OperarioId"]);
                    var horas = ToDouble(r["Horas"]);
                    var precio = ToDecimal(r["PrecioHora"]);
                    var importe = ToDecimal(r["Importe"]);
                    if (importe == 0m) importe = (decimal)horas * precio;

                    _db.ExecuteNonQuery(
                        "INSERT INTO T_OrdenTrabajos (OrdenId, OperarioId, Concepto, Horas, PrecioHora, Importe) VALUES (?,?,?,?,?,?)",
                        AccessDb.P("@p1", ordenId),
                        AccessDb.P("@p2", (object)operarioId ?? DBNull.Value),
                        AccessDb.P("@p3", concepto),
                        AccessDb.P("@p4", horas),
                        AccessDb.P("@p5", precio),
                        AccessDb.P("@p6", importe));
                }

                return;
            }

            int empresaId = EmpresaScope.EmpresaIdSafe;

            _db.ExecuteNonQuery("DELETE FROM TL_OrdenTrabajos WHERE OrdenId = ?", AccessDb.P("@p1", ordenId));

            foreach (DataRow r in dt.Rows)
            {
                if (r.RowState == DataRowState.Deleted) continue;

                var concepto = Convert.ToString(r["Concepto"]);
                if (string.IsNullOrWhiteSpace(concepto)) continue;

                var operarioId = ToLongNullable(r["OperarioId"]);
                var horas = ToDouble(r["Horas"]);
                var minutos = (long)Math.Round(horas * 60d, 0);
                if (minutos < 0) minutos = 0;

                var precio = ToDecimal(r["PrecioHora"]);
                var importe = ToDecimal(r["Importe"]);
                if (importe == 0m) importe = (decimal)horas * precio;

                _db.ExecuteNonQuery(
                    "INSERT INTO TL_OrdenTrabajos (EmpresaId, OrdenId, OperarioId, Operacion, Minutos, PrecioHora, Importe, Fecha) VALUES (?,?,?,?,?,?,?,?)",
                    AccessDb.P("@p1", empresaId),
                    AccessDb.P("@p2", ordenId),
                    AccessDb.P("@p3", (object)operarioId ?? DBNull.Value),
                    AccessDb.P("@p4", concepto),
                    AccessDb.P("@p5", minutos),
                    AccessDb.P("@p6", precio),
                    AccessDb.P("@p7", importe),
                    AccessDb.P("@p8", DateTime.Today)
                );
            }

            TryUpdateTotalsTL(ordenId);
        }

        public void SaveLinePiezas(DataTable dt, long ordenId)
        {
            if (!_useTL)
            {
                _db.ExecuteNonQuery("DELETE FROM T_OrdenPiezas WHERE OrdenId = ?", AccessDb.P("@p1", ordenId));

                foreach (DataRow r in dt.Rows)
                {
                    if (r.RowState == DataRowState.Deleted) continue;

                    var desc = Convert.ToString(r["Descripcion"]);
                    if (string.IsNullOrWhiteSpace(desc)) continue;

                    var piezaId = ToLongNullable(r["PiezaId"]);
                    var cantidad = ToDouble(r["Cantidad"]);
                    var precio = ToDecimal(r["Precio"]);
                    var importe = ToDecimal(r["Importe"]);
                    if (importe == 0m) importe = (decimal)cantidad * precio;

                    _db.ExecuteNonQuery(
                        "INSERT INTO T_OrdenPiezas (OrdenId, PiezaId, Descripcion, Cantidad, Precio, Importe) VALUES (?,?,?,?,?,?)",
                        AccessDb.P("@p1", ordenId),
                        AccessDb.P("@p2", (object)piezaId ?? DBNull.Value),
                        AccessDb.P("@p3", desc),
                        AccessDb.P("@p4", cantidad),
                        AccessDb.P("@p5", precio),
                        AccessDb.P("@p6", importe));
                }

                return;
            }

            int empresaId = EmpresaScope.EmpresaIdSafe;

            _db.ExecuteNonQuery("DELETE FROM TL_OrdenPiezas WHERE OrdenId = ?", AccessDb.P("@p1", ordenId));

            foreach (DataRow r in dt.Rows)
            {
                if (r.RowState == DataRowState.Deleted) continue;

                var desc = Convert.ToString(r["Descripcion"]);
                if (string.IsNullOrWhiteSpace(desc)) continue;

                var cantidad = ToDouble(r["Cantidad"]);
                var precio = ToDecimal(r["Precio"]);
                var importe = ToDecimal(r["Importe"]);
                if (importe == 0m) importe = (decimal)cantidad * precio;

                _db.ExecuteNonQuery(
                    "INSERT INTO TL_OrdenPiezas (EmpresaId, OrdenId, Referencia, Descripcion, Unidades, Precio, Importe, Fecha) VALUES (?,?,?,?,?,?,?,?)",
                    AccessDb.P("@p1", empresaId),
                    AccessDb.P("@p2", ordenId),
                    AccessDb.P("@p3", ""), // Referencia (si no hay selector de pieza aquí)
                    AccessDb.P("@p4", desc),
                    AccessDb.P("@p5", cantidad),
                    AccessDb.P("@p6", precio),
                    AccessDb.P("@p7", importe),
                    AccessDb.P("@p8", DateTime.Today)
                );
            }

            TryUpdateTotalsTL(ordenId);
        }

        private void TryUpdateTotalsTL(long ordenId)
        {
            try
            {
                if (!_useTL) return;

                decimal mo = 0m;
                decimal pz = 0m;

                try
                {
                    var dtMo = _db.Query("SELECT Nz(Sum(Importe),0) AS S FROM TL_OrdenTrabajos WHERE OrdenId=?", AccessDb.P("@p1", ordenId));
                    if (dtMo.Rows.Count > 0) mo = ToDecimal(dtMo.Rows[0]["S"]);
                }
                catch { }

                try
                {
                    var dtPz = _db.Query("SELECT Nz(Sum(Importe),0) AS S FROM TL_OrdenPiezas WHERE OrdenId=?", AccessDb.P("@p1", ordenId));
                    if (dtPz.Rows.Count > 0) pz = ToDecimal(dtPz.Rows[0]["S"]);
                }
                catch { }

                _db.ExecuteNonQuery(
                    "UPDATE TL_Ordenes SET TotalMO=?, TotalMAT=?, Total=? WHERE Id=?",
                    AccessDb.P("@p1", mo),
                    AccessDb.P("@p2", pz),
                    AccessDb.P("@p3", mo + pz),
                    AccessDb.P("@p4", ordenId)
                );
            }
            catch { }
        }

        private string TryGetClienteNombre(long? clienteId)
        {
            if (clienteId == null || clienteId.Value <= 0) return "";
            try
            {
                var o = _db.ExecuteScalar("SELECT TOP 1 Nombre FROM T_Clientes WHERE Id=?", AccessDb.P("@p1", clienteId.Value));
                return Convert.ToString(o) ?? "";
            }
            catch { return ""; }
        }

        private string TryGetVehiculoMatricula(long? vehiculoId)
        {
            if (vehiculoId == null || vehiculoId.Value <= 0) return "";
            try
            {
                var o = _db.ExecuteScalar("SELECT TOP 1 Matricula FROM T_Vehiculos WHERE Id=?", AccessDb.P("@p1", vehiculoId.Value));
                return Convert.ToString(o) ?? "";
            }
            catch { return ""; }
        }

        private string TryGetVehiculoModelo(long? vehiculoId)
        {
            if (vehiculoId == null || vehiculoId.Value <= 0) return "";
            try
            {
                var o = _db.ExecuteScalar("SELECT TOP 1 Modelo FROM T_Vehiculos WHERE Id=?", AccessDb.P("@p1", vehiculoId.Value));
                return Convert.ToString(o) ?? "";
            }
            catch { return ""; }
        }

        private static void EnsureCol(DataTable dt, string name, Type type)
        {
            if (dt == null) return;
            if (!dt.Columns.Contains(name))
                dt.Columns.Add(new DataColumn(name, type));
        }

        private static long ToLong(object o)
        {
            long n;
            long.TryParse(Convert.ToString(o), out n);
            return n;
        }

        private static long? ToLongNullable(object o)
        {
            if (o == null || o == DBNull.Value) return null;
            long n;
            if (long.TryParse(Convert.ToString(o), out n)) return n;
            return null;
        }

        private static double ToDouble(object o)
        {
            if (o == null || o == DBNull.Value) return 0;
            double n;
            if (double.TryParse(Convert.ToString(o), out n)) return n;
            return 0;
        }

        private static decimal ToDecimal(object o)
        {
            if (o == null || o == DBNull.Value) return 0m;
            decimal n;
            if (decimal.TryParse(Convert.ToString(o), out n)) return n;
            return 0m;
        }
    }
}
