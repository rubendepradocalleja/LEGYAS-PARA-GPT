
using System;
using System.Data;

using LEGYAS.Data;

namespace LEGYAS.Services
{
    /// <summary>
    /// Numeración universal por (Tipo, Serie) usando C_Series.
    /// Compatible C# 7.3.
    /// </summary>
    public sealed class SeriesService
    {
        private readonly AccessDb _db;

        public SeriesService(AccessDb db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            EnsureSchema();
        }

        private void EnsureSchema()
        {
            _db.TryCreateTable(
                "CREATE TABLE C_Series (" +
                "Id AUTOINCREMENT PRIMARY KEY," +
                "Tipo TEXT(20)," +
                "Serie TEXT(10)," +
                "Siguiente LONG" +
                ")");
        }

        public long Next(string tipo, string serie)
        {
            tipo = (tipo ?? "").Trim().ToUpperInvariant();
            if (tipo.Length == 0) tipo = "GEN";
            serie = (serie ?? "").Trim().ToUpperInvariant();
            if (serie.Length == 0) serie = "A";

            // Buscamos registro
            var dt = _db.Query(
                "SELECT Id, Siguiente FROM C_Series WHERE Tipo=? AND Serie=?",
                AccessDb.P("@p1", tipo),
                AccessDb.P("@p2", serie)
            );

            if (dt.Rows.Count == 0)
            {
                _db.Execute(
                    "INSERT INTO C_Series (Tipo, Serie, Siguiente) VALUES (?,?,?)",
                    AccessDb.P("@p1", tipo),
                    AccessDb.P("@p2", serie),
                    AccessDb.P("@p3", 2L)
                );
                return 1L;
            }

            long id = Convert.ToInt64(dt.Rows[0]["Id"]);
            long next = Convert.ToInt64(dt.Rows[0]["Siguiente"] == DBNull.Value ? 1L : dt.Rows[0]["Siguiente"]);
            long issued = next;
            _db.Execute(
                "UPDATE C_Series SET Siguiente=? WHERE Id=?",
                AccessDb.P("@p1", next + 1),
                AccessDb.P("@p2", id)
            );
            return issued;
        }
    }
}
