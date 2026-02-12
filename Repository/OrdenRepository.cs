using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using LEGYAS.Data;
using LEGYAS.Model;

namespace LEGYAS.Repository
{
    /// <summary>
    /// Repositorio de Órdenes (RORDEN) + líneas (RORDENLI).
    /// - Insert / Update transaccional
    /// - Load por IDORDEN
    /// Compatible C# 7.3.
    /// </summary>
    public sealed class OrdenRepository
    {
        private readonly string _cs;

        public OrdenRepository(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentException("connectionString vacío", "connectionString");

            _cs = connectionString;
        }

        public Orden LoadOrden(int idOrden)
        {
            using (var cn = new OleDbConnection(_cs))
            {
                cn.Open();
                using (var cmd = new OleDbCommand(
                    "SELECT IDORDEN, EMPRESAID, FECHA, IDCLIENTE, IDVEHICULO, ESTADO, OBSERVACIONES, TOTAL, TOTALMO, TOTALMAT " +
                    "FROM RORDEN WHERE IDORDEN = ?",
                    cn))
                {
                    cmd.Parameters.Add(AccessDb.P("?", idOrden));

                    using (var rd = cmd.ExecuteReader())
                    {
                        if (!rd.Read())
                            return null;

                        var o = new Orden();
                        o.IdOrden = ToInt(rd["IDORDEN"]);
                        o.EmpresaId = ToInt(rd["EMPRESAID"]);
                        o.Fecha = ToDate(rd["FECHA"]);
                        o.IdCliente = ToInt(rd["IDCLIENTE"]);
                        o.IdVehiculo = ToInt(rd["IDVEHICULO"]);
                        o.Estado = ToStr(rd["ESTADO"], "ABIERTA");
                        o.Observaciones = ToStr(rd["OBSERVACIONES"], "");
                        o.Total = ToDec(rd["TOTAL"]);
                        o.TotalMO = ToDec(rd["TOTALMO"]);
                        o.TotalMaterial = ToDec(rd["TOTALMAT"]);
                        return o;
                    }
                }
            }
        }

        public List<OrdenLinea> LoadLineas(int idOrden)
        {
            var list = new List<OrdenLinea>();

            using (var cn = new OleDbConnection(_cs))
            {
                cn.Open();
                using (var cmd = new OleDbCommand(
                    "SELECT IDLINEA, IDORDEN, TIPO, DESCRIPCION, CANTIDAD, PRECIO, IMPORTE, ORDEN " +
                    "FROM RORDENLI WHERE IDORDEN = ? ORDER BY ORDEN, IDLINEA",
                    cn))
                {
                    cmd.Parameters.Add(AccessDb.P("?", idOrden));

                    using (var rd = cmd.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            var li = new OrdenLinea();
                            li.IdLinea = ToInt(rd["IDLINEA"]);
                            li.IdOrden = ToInt(rd["IDORDEN"]);
                            li.Tipo = ToStr(rd["TIPO"], "TEXTO");
                            li.Descripcion = ToStr(rd["DESCRIPCION"], "");
                            li.Cantidad = ToDec(rd["CANTIDAD"]);
                            li.Precio = ToDec(rd["PRECIO"]);
                            li.Importe = ToDec(rd["IMPORTE"]);
                            li.Orden = ToInt(rd["ORDEN"]);
                            list.Add(li);
                        }
                    }
                }
            }

            return list;
        }

        /// <summary>
        /// Guarda una orden:
        /// - Si IdOrden == 0 => INSERT + @@IDENTITY + INSERT líneas
        /// - Si IdOrden > 0  => UPDATE cabecera + DELETE líneas + INSERT líneas
        /// TODO futuro: optimizar líneas (diff).
        /// </summary>
        public int SaveOrden(Orden o, List<OrdenLinea> lineas)
        {
            if (o == null) throw new ArgumentNullException("o");
            if (lineas == null) lineas = new List<OrdenLinea>();

            using (var cn = new OleDbConnection(_cs))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction())
                {
                    try
                    {
                        if (o.IdOrden <= 0)
                        {
                            InsertOrdenTx(cn, tx, o);
                            o.IdOrden = GetIdentityTx(cn, tx);
                        }
                        else
                        {
                            UpdateOrdenTx(cn, tx, o);
                            DeleteLineasTx(cn, tx, o.IdOrden);
                        }

                        InsertLineasTx(cn, tx, o.IdOrden, lineas);

                        tx.Commit();
                        return o.IdOrden;
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }

        private void InsertOrdenTx(OleDbConnection cn, OleDbTransaction tx, Orden o)
        {
            using (var cmd = new OleDbCommand(
                "INSERT INTO RORDEN (EMPRESAID, FECHA, IDCLIENTE, IDVEHICULO, ESTADO, OBSERVACIONES, TOTAL, TOTALMO, TOTALMAT) " +
                "VALUES (?,?,?,?,?,?,?,?,?)",
                cn, tx))
            {
                cmd.Parameters.Add(AccessDb.P("?", o.EmpresaId));
                cmd.Parameters.Add(AccessDb.P("?", o.Fecha));
                cmd.Parameters.Add(AccessDb.P("?", o.IdCliente));
                cmd.Parameters.Add(AccessDb.P("?", o.IdVehiculo));
                cmd.Parameters.Add(AccessDb.P("?", o.Estado ?? "ABIERTA"));
                cmd.Parameters.Add(AccessDb.P("?", o.Observaciones ?? ""));
                cmd.Parameters.Add(AccessDb.P("?", o.Total));
                cmd.Parameters.Add(AccessDb.P("?", o.TotalMO));
                cmd.Parameters.Add(AccessDb.P("?", o.TotalMaterial));
                cmd.ExecuteNonQuery();
            }
        }

        private void UpdateOrdenTx(OleDbConnection cn, OleDbTransaction tx, Orden o)
        {
            using (var cmd = new OleDbCommand(
                "UPDATE RORDEN SET " +
                "EMPRESAID = ?, FECHA = ?, IDCLIENTE = ?, IDVEHICULO = ?, ESTADO = ?, OBSERVACIONES = ?, TOTAL = ?, TOTALMO = ?, TOTALMAT = ? " +
                "WHERE IDORDEN = ?",
                cn, tx))
            {
                cmd.Parameters.Add(AccessDb.P("?", o.EmpresaId));
                cmd.Parameters.Add(AccessDb.P("?", o.Fecha));
                cmd.Parameters.Add(AccessDb.P("?", o.IdCliente));
                cmd.Parameters.Add(AccessDb.P("?", o.IdVehiculo));
                cmd.Parameters.Add(AccessDb.P("?", o.Estado ?? "ABIERTA"));
                cmd.Parameters.Add(AccessDb.P("?", o.Observaciones ?? ""));
                cmd.Parameters.Add(AccessDb.P("?", o.Total));
                cmd.Parameters.Add(AccessDb.P("?", o.TotalMO));
                cmd.Parameters.Add(AccessDb.P("?", o.TotalMaterial));
                cmd.Parameters.Add(AccessDb.P("?", o.IdOrden));
                cmd.ExecuteNonQuery();
            }
        }

        private void DeleteLineasTx(OleDbConnection cn, OleDbTransaction tx, int idOrden)
        {
            using (var cmd = new OleDbCommand("DELETE FROM RORDENLI WHERE IDORDEN = ?", cn, tx))
            {
                cmd.Parameters.Add(AccessDb.P("?", idOrden));
                cmd.ExecuteNonQuery();
            }
        }

        private void InsertLineasTx(OleDbConnection cn, OleDbTransaction tx, int idOrden, List<OrdenLinea> lineas)
        {
            int i = 1;
            foreach (var li in lineas)
            {
                if (li == null) continue;

                var tipo = (li.Tipo ?? "TEXTO").Trim().ToUpperInvariant();
                if (tipo != "MO" && tipo != "PIEZA" && tipo != "TEXTO")
                    tipo = "TEXTO";

                li.IdOrden = idOrden;
                li.Orden = li.Orden <= 0 ? i : li.Orden;

                // Recalculo defensivo (por si viene mal)
                li.Importe = li.Cantidad * li.Precio;

                using (var cmd = new OleDbCommand(
                    "INSERT INTO RORDENLI (IDORDEN, TIPO, DESCRIPCION, CANTIDAD, PRECIO, IMPORTE, ORDEN) " +
                    "VALUES (?,?,?,?,?,?,?)",
                    cn, tx))
                {
                    cmd.Parameters.Add(AccessDb.P("?", idOrden));
                    cmd.Parameters.Add(AccessDb.P("?", tipo));
                    cmd.Parameters.Add(AccessDb.P("?", li.Descripcion ?? ""));
                    cmd.Parameters.Add(AccessDb.P("?", li.Cantidad));
                    cmd.Parameters.Add(AccessDb.P("?", li.Precio));
                    cmd.Parameters.Add(AccessDb.P("?", li.Importe));
                    cmd.Parameters.Add(AccessDb.P("?", li.Orden));
                    cmd.ExecuteNonQuery();
                }

                i++;
            }
        }

        private int GetIdentityTx(OleDbConnection cn, OleDbTransaction tx)
        {
            using (var cmd = new OleDbCommand("SELECT @@IDENTITY", cn, tx))
            {
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        private static int ToInt(object v)
        {
            if (v == null || v == DBNull.Value) return 0;
            return Convert.ToInt32(v);
        }

        private static decimal ToDec(object v)
        {
            if (v == null || v == DBNull.Value) return 0m;
            return Convert.ToDecimal(v);
        }

        private static DateTime ToDate(object v)
        {
            if (v == null || v == DBNull.Value) return DateTime.Now;
            return Convert.ToDateTime(v);
        }

        private static string ToStr(object v, string fallback)
        {
            if (v == null || v == DBNull.Value) return fallback;
            var s = Convert.ToString(v);
            return string.IsNullOrWhiteSpace(s) ? fallback : s;
        }
        // Compat: algunos forms antiguos usan OrdenRepository(AccessDb db, bool preferTlTables)
        public OrdenRepository(AccessDb db, bool preferTlTables) : this(ResolveConnectionString(db))
        {
            // preferTlTables queda reservado para implementaciones que eligen TL_* si existen
        }

        private static string ResolveConnectionString(AccessDb db)
        {
            try
            {
                if (db != null)
                {
                    var cs = db.ConnectionString;
                    if (!string.IsNullOrWhiteSpace(cs)) return cs;

                    var p = db.DbPath;
                    if (!string.IsNullOrWhiteSpace(p) && System.IO.File.Exists(p))
                        return AccessConnectionFactory.BuildForFile(p);
                }
            }
            catch { }

            return DbSession.CurrentConnectionString;
        }
    }
}
