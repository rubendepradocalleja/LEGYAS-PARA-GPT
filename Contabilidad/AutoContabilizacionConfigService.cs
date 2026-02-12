// Archivo: Contabilidad/AutoContabilizacionConfigService.cs
using System;
using System.Data;
using LEGYAS.Data;

namespace LEGYAS.Contabilidad
{
    /// <summary>
    /// Reglas detalladas de auto-contabilización (circuito C_* en BD principal).
    /// NOTA: este servicio es compatible con legacy CT_AutoContab_Reglas (migración automática).
    /// </summary>
    public sealed class AutoContabilizacionConfigService
    {
        private const string TableName = "C_AutoContab_Reglas";
        private const string LegacyTableName = "CT_AutoContab_Reglas";

        private readonly AccessDb _db;

        public AutoContabilizacionConfigService(AccessDb db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            Ensure();
        }

        public void Ensure()
        {
            AccessSchema.TryCreateTable(_db, $@"
CREATE TABLE {TableName}(
    Id AUTOINCREMENT PRIMARY KEY,
    EmpresaId INTEGER,
    Modulo TEXT(20),
    Tipo TEXT(40),
    Activa YESNO,
    CuentaDebe TEXT(20),
    CuentaHaber TEXT(20),
    CuentaIva TEXT(20),
    Nota MEMO
)");

            AccessSchema.TryCreateIndex(_db, "IX_C_AutoContab_Reglas_EmpresaId", TableName, "EmpresaId");
            AccessSchema.TryCreateIndex(_db, "IX_C_AutoContab_Reglas_ModTipo", TableName, "EmpresaId, Modulo, Tipo");

            TryMigrateLegacy();
        }

        private void TryMigrateLegacy()
        {
            try
            {
                if (!AccessSchema.TableExists(_db, LegacyTableName)) return;

                // Copiar solo los que no existan en la tabla nueva
                try
                {
                    _db.ExecuteNonQuery($@"
INSERT INTO {TableName} (EmpresaId, Modulo, Tipo, Activa, CuentaDebe, CuentaHaber, CuentaIva, Nota)
SELECT t.EmpresaId, t.Modulo, t.Tipo, t.Activa, t.CuentaDebe, t.CuentaHaber, t.CuentaIva, t.Nota
FROM {LegacyTableName} AS t
LEFT JOIN {TableName} AS n
    ON n.EmpresaId=t.EmpresaId AND n.Modulo=t.Modulo AND n.Tipo=t.Tipo
WHERE n.Id IS NULL");
                }
                catch { }

                // Borrar legacy (evitar duplicidades)
                try { _db.ExecuteNonQuery($"DROP TABLE {LegacyTableName}"); } catch { }
            }
            catch { }
        }

        public DataTable GetRules(int empresaId)
        {
            return _db.Query(
                $"SELECT Id, EmpresaId, Modulo, Tipo, Activa, CuentaDebe, CuentaHaber, CuentaIva, Nota " +
                $"FROM {TableName} WHERE EmpresaId=? ORDER BY Modulo, Tipo",
                AccessDb.P("@p1", empresaId)
            );
        }

        public void Upsert(int empresaId, string modulo, string tipo, bool activa, string cDebe, string cHaber, string cIva, string nota)
        {
            modulo = (modulo ?? "").Trim().ToUpperInvariant();
            tipo = (tipo ?? "").Trim().ToUpperInvariant();

            var dt = _db.Query(
                $"SELECT Id FROM {TableName} WHERE EmpresaId=? AND Modulo=? AND Tipo=?",
                AccessDb.P("@p1", empresaId),
                AccessDb.P("@p2", modulo),
                AccessDb.P("@p3", tipo)
            );

            if (dt.Rows.Count > 0)
            {
                var id = Convert.ToInt32(dt.Rows[0]["Id"]);
                _db.Execute(
                    $"UPDATE {TableName} SET Activa=?, CuentaDebe=?, CuentaHaber=?, CuentaIva=?, Nota=? WHERE Id=?",
                    AccessDb.P("@p1", activa),
                    AccessDb.P("@p2", cDebe),
                    AccessDb.P("@p3", cHaber),
                    AccessDb.P("@p4", cIva),
                    AccessDb.P("@p5", nota),
                    AccessDb.P("@p6", id)
                );
            }
            else
            {
                _db.Execute(
                    $"INSERT INTO {TableName} (EmpresaId, Modulo, Tipo, Activa, CuentaDebe, CuentaHaber, CuentaIva, Nota) VALUES (?,?,?,?,?,?,?,?)",
                    AccessDb.P("@p1", empresaId),
                    AccessDb.P("@p2", modulo),
                    AccessDb.P("@p3", tipo),
                    AccessDb.P("@p4", activa),
                    AccessDb.P("@p5", cDebe),
                    AccessDb.P("@p6", cHaber),
                    AccessDb.P("@p7", cIva),
                    AccessDb.P("@p8", nota)
                );
            }
        }

        public void Delete(int id)
        {
            if (id <= 0) return;
            _db.Execute($"DELETE FROM {TableName} WHERE Id=?", AccessDb.P("@p1", id));
        }
    }
}
