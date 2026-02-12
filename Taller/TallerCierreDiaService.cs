// Archivo: Taller/TallerCierreDiaService.cs  (NUEVO)
using System;
using System.Data;
using LEGYAS.Data;

namespace LEGYAS.Taller
{
    public sealed class TallerCierreDiaService
    {
        private readonly AccessDb _db;
        private readonly int _empresaId;

        public TallerCierreDiaService(AccessDb db, int empresaId)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            _empresaId = empresaId <= 0 ? throw new InvalidOperationException("Empresa no seleccionada.") : empresaId;

            TallerBootstrap.Ensure(_db);
        }

        public DataTable Resumen(DateTime desde, DateTime hasta)
        {
            var dt = new DataTable();
            dt.Columns.Add("Concepto", typeof(string));
            dt.Columns.Add("Valor", typeof(string));

            var p1 = AccessDb.P("@p1", desde);
            var p2 = AccessDb.P("@p2", hasta);

            var opened = _db.Query(
                "SELECT COUNT(*) AS N FROM TL_Ordenes WHERE EmpresaId=? AND FechaApertura BETWEEN ? AND ?",
                AccessDb.P("@e", _empresaId), p1, p2
            );
            var closed = _db.Query(
                "SELECT COUNT(*) AS N FROM TL_Ordenes WHERE EmpresaId=? AND FechaCierre BETWEEN ? AND ?",
                AccessDb.P("@e", _empresaId), p1, p2
            );
            var total = _db.Query(
                "SELECT SUM(NZ(Total,0)) AS S FROM TL_Ordenes WHERE EmpresaId=? AND FechaCierre BETWEEN ? AND ?",
                AccessDb.P("@e", _empresaId), p1, p2
            );

            dt.Rows.Add("Órdenes abiertas (rango)", Convert.ToString(opened.Rows[0]["N"]));
            dt.Rows.Add("Órdenes cerradas (rango)", Convert.ToString(closed.Rows[0]["N"]));
            dt.Rows.Add("Total facturable (cierres)", Convert.ToDecimal(total.Rows[0]["S"]).ToString("0.00"));

            var mo = _db.Query(
                "SELECT SUM(NZ(Importe,0)) AS S FROM TL_OrdenTrabajos WHERE EmpresaId=? AND Fecha BETWEEN ? AND ?",
                AccessDb.P("@e", _empresaId), p1, p2
            );
            var mat = _db.Query(
                "SELECT SUM(NZ(Importe,0)) AS S FROM TL_OrdenPiezas WHERE EmpresaId=? AND Fecha BETWEEN ? AND ?",
                AccessDb.P("@e", _empresaId), p1, p2
            );

            dt.Rows.Add("Mano de obra (imputaciones)", Convert.ToDecimal(mo.Rows[0]["S"]).ToString("0.00"));
            dt.Rows.Add("Materiales (piezas)", Convert.ToDecimal(mat.Rows[0]["S"]).ToString("0.00"));

            return dt;
        }

        public DataTable OrdenesCerradas(DateTime desde, DateTime hasta)
        {
            return _db.Query(
                "SELECT Id, Serie, Numero, FechaApertura, FechaCierre, Estado, ClienteNombre, VehiculoMatricula, Total " +
                "FROM TL_Ordenes WHERE EmpresaId=? AND FechaCierre BETWEEN ? AND ? ORDER BY FechaCierre, Id",
                AccessDb.P("@e", _empresaId),
                AccessDb.P("@p1", desde),
                AccessDb.P("@p2", hasta)
            );
        }

        public DataTable Comprobaciones(DateTime desde, DateTime hasta)
        {
            // “cajas rojas” típicas del cierre: incoherencias
            return _db.Query(
                "SELECT Id, Serie, Numero, Estado, FechaApertura, FechaCierre, Total, ClienteNombre, VehiculoMatricula " +
                "FROM TL_Ordenes " +
                "WHERE EmpresaId=? AND (" +
                " (FechaCierre BETWEEN ? AND ? AND (Estado IS NULL OR Estado='' OR Estado NOT IN ('CERRADA','FACTURADA','ANULADA'))) " +
                " OR (FechaApertura > FechaCierre) " +
                " OR (FechaCierre BETWEEN ? AND ? AND NZ(Total,0)=0)" +
                ") ORDER BY FechaCierre, Id",
                AccessDb.P("@e", _empresaId),
                AccessDb.P("@p1", desde), AccessDb.P("@p2", hasta),
                AccessDb.P("@p3", desde), AccessDb.P("@p4", hasta)
            );
        }
    }
}
