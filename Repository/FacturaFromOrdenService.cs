using System;
using System.Collections.Generic;
using System.Data.OleDb;
using LEGYAS.Data;
using LEGYAS.Config;
using LEGYAS.Model;


namespace LEGYAS.Repository
{
    /// <summary>
    /// Servicio: crea una factura a partir de una orden.
    /// Funciona si existen tablas/columnas configuradas en CatalogTables.
    /// </summary>
    public sealed class FacturaFromOrdenService
    {
        private readonly string _cs;


        public FacturaFromOrdenService(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentException("connectionString vacío", "connectionString");


            _cs = connectionString;
        }


        public int CrearFacturaDesdeOrden(Orden o, List<OrdenLinea> lineas)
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
                        using (var cmd = new OleDbCommand(
                        "INSERT INTO [" + CatalogTables.FacturaTabla + "] (EMPRESAID, FECHA, IDCLIENTE, ORIGEN_IDORDEN, TOTAL) VALUES (?,?,?,?,?)",
                        cn, tx))
                        {
                            cmd.Parameters.Add(AccessDb.P("?", o.EmpresaId));
                            cmd.Parameters.Add(AccessDb.P("?", DateTime.Now));
                            cmd.Parameters.Add(AccessDb.P("?", o.IdCliente));
                            cmd.Parameters.Add(AccessDb.P("?", o.IdOrden));
                            cmd.Parameters.Add(AccessDb.P("?", o.Total));
                            cmd.ExecuteNonQuery();
                        }


                        int idFactura;
                        using (var cmd = new OleDbCommand("SELECT @@IDENTITY", cn, tx))
                            idFactura = Convert.ToInt32(cmd.ExecuteScalar());


                        int orden = 1;
                        foreach (var li in lineas)
                        {
                            if (li == null) continue;


                            using (var cmd = new OleDbCommand(
                            "INSERT INTO [" + CatalogTables.FacturaLineasTabla + "] (IDFACT, TIPO, DESCRIPCION, CANTIDAD, PRECIO, IMPORTE, ORDEN) VALUES (?,?,?,?,?,?,?)",
                            cn, tx))
                            {
                                cmd.Parameters.Add(AccessDb.P("?", idFactura));
                                cmd.Parameters.Add(AccessDb.P("?", li.Tipo ?? "TEXTO"));
                                cmd.Parameters.Add(AccessDb.P("?", li.Descripcion ?? ""));
                                cmd.Parameters.Add(AccessDb.P("?", li.Cantidad));
                                cmd.Parameters.Add(AccessDb.P("?", li.Precio));
                                cmd.Parameters.Add(AccessDb.P("?", li.Importe));
                                cmd.Parameters.Add(AccessDb.P("?", orden));
                                cmd.ExecuteNonQuery();
                            }


                            orden++;
                        }


                        tx.Commit();
                        return idFactura;
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }
    }
}