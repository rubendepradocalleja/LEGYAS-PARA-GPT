using System;
using System.Data;
using System.Data.OleDb;
using LEGYAS.Data;

namespace LEGYAS.Taller
{
    /// <summary>
    /// Repositorio de una Orden (cabecera + trabajos + piezas) para Access/OleDb.
    /// Compatible C# 7.3.
    /// </summary>
    public sealed class TallerOrderRepo : IDisposable
    {
        private readonly OleDbConnection _con;

        private OleDbDataAdapter _adOrden;
        private OleDbDataAdapter _adTrabajos;
        private OleDbDataAdapter _adPiezas;

        public DataTable OrdenTable { get; private set; }
        public DataTable TrabajosTable { get; private set; }
        public DataTable PiezasTable { get; private set; }

        public TallerOrderRepo()
        {
            _con = new OleDbConnection(DbSession.CurrentConnectionString);
            _con.Open();
        }

        public int GetNextNumero()
        {
            using (var cmd = new OleDbCommand("SELECT Nz(Max(Numero),0) FROM T_Ordenes", _con))
            {
                var v = cmd.ExecuteScalar();
                var n = (v == null || v == DBNull.Value) ? 0 : Convert.ToInt32(v);
                return n + 1;
            }
        }

        public void Load(int? ordenId)
        {
            LoadOrden(ordenId);
            int id = GetOrdenIdOrZero();
            LoadTrabajos(id);
            LoadPiezas(id);
        }

        private void LoadOrden(int? ordenId)
        {
            OrdenTable = new DataTable("T_Ordenes");

            if (ordenId.HasValue && ordenId.Value > 0)
            {
                _adOrden = new OleDbDataAdapter("SELECT * FROM T_Ordenes WHERE Id = ?", _con);

                // ✅ FIX: evitar AddWithValue (Access/OleDb infiere mal tipos en ciertos casos)
                _adOrden.SelectCommand.Parameters.Add(AccessDb.P("@p1", ordenId.Value));
            }
            else
            {
                _adOrden = new OleDbDataAdapter("SELECT * FROM T_Ordenes WHERE 1=0", _con);
            }

            var cb = new OleDbCommandBuilder(_adOrden);
            _adOrden.Fill(OrdenTable);

            if (!ordenId.HasValue || ordenId.Value <= 0)
            {
                var r = OrdenTable.NewRow();
                r["Numero"] = GetNextNumero();
                r["FechaEntrada"] = DateTime.Now;
                r["Estado"] = "ABIERTA";
                OrdenTable.Rows.Add(r);
            }
        }

        private void LoadTrabajos(int ordenId)
        {
            TrabajosTable = new DataTable("T_OrdenTrabajos");
            _adTrabajos = new OleDbDataAdapter("SELECT * FROM T_OrdenTrabajos WHERE OrdenId = ?", _con);

            // ✅ FIX: evitar AddWithValue
            _adTrabajos.SelectCommand.Parameters.Add(AccessDb.P("@p1", ordenId));

            var cb = new OleDbCommandBuilder(_adTrabajos);
            _adTrabajos.Fill(TrabajosTable);
        }

        private void LoadPiezas(int ordenId)
        {
            PiezasTable = new DataTable("T_OrdenPiezas");
            _adPiezas = new OleDbDataAdapter("SELECT * FROM T_OrdenPiezas WHERE OrdenId = ?", _con);

            // ✅ FIX: evitar AddWithValue
            _adPiezas.SelectCommand.Parameters.Add(AccessDb.P("@p1", ordenId));

            var cb = new OleDbCommandBuilder(_adPiezas);
            _adPiezas.Fill(PiezasTable);
        }

        public int GetOrdenIdOrZero()
        {
            if (OrdenTable == null || OrdenTable.Rows.Count == 0) return 0;
            var r = OrdenTable.Rows[0];
            if (r["Id"] == DBNull.Value) return 0;
            return Convert.ToInt32(r["Id"]);
        }

        public void RecalcImportes()
        {
            if (TrabajosTable != null)
            {
                foreach (DataRow r in TrabajosTable.Rows)
                {
                    if (r.RowState == DataRowState.Deleted) continue;
                    double horas = ToDouble(r["Horas"]);
                    double ph = ToDouble(r["PrecioHora"]);
                    r["Importe"] = horas * ph;
                }
            }

            if (PiezasTable != null)
            {
                foreach (DataRow r in PiezasTable.Rows)
                {
                    if (r.RowState == DataRowState.Deleted) continue;
                    double cant = ToDouble(r["Cantidad"]);
                    double precio = ToDouble(r["Precio"]);
                    r["Importe"] = cant * precio;
                }
            }
        }

        public void SaveAll()
        {
            if (OrdenTable == null) throw new InvalidOperationException("Orden no cargada.");

            // Guardar orden primero (para obtener Id si es nueva)
            _adOrden.Update(OrdenTable);
            OrdenTable.AcceptChanges();

            int ordenId = GetOrdenIdOrZero();
            if (ordenId <= 0)
                ordenId = Convert.ToInt32(OrdenTable.Rows[0]["Id"]);

            // Asegurar OrdenId en líneas nuevas
            if (TrabajosTable != null)
            {
                foreach (DataRow r in TrabajosTable.Rows)
                    if (r.RowState == DataRowState.Added) r["OrdenId"] = ordenId;
            }
            if (PiezasTable != null)
            {
                foreach (DataRow r in PiezasTable.Rows)
                    if (r.RowState == DataRowState.Added) r["OrdenId"] = ordenId;
            }

            RecalcImportes();

            if (TrabajosTable != null)
            {
                _adTrabajos.Update(TrabajosTable);
                TrabajosTable.AcceptChanges();
            }

            if (PiezasTable != null)
            {
                _adPiezas.Update(PiezasTable);
                PiezasTable.AcceptChanges();
            }
        }

        public void Dispose()
        {
            try { if (_adOrden != null) _adOrden.Dispose(); } catch { }
            try { if (_adTrabajos != null) _adTrabajos.Dispose(); } catch { }
            try { if (_adPiezas != null) _adPiezas.Dispose(); } catch { }
            try { if (_con != null) _con.Dispose(); } catch { }
        }

        private static double ToDouble(object v)
        {
            if (v == null || v == DBNull.Value) return 0d;
            double d;
            if (double.TryParse(Convert.ToString(v), out d)) return d;
            try { return Convert.ToDouble(v); } catch { return 0d; }
        }
    }
}
