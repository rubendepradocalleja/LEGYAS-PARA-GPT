using System;
using System.Data.OleDb;
using LEGYAS;

namespace LEGYAS.Facturacion
{
    /// <summary>
    /// Auditoría interna (antifraude / trazabilidad) en el MDB local.
    /// - Mantiene compatibilidad: permite uso por instancia (Add) y uso estático (Log).
    /// - Crea la tabla FC_AUDIT_LOG si no existe.
    /// </summary>
    public class AuditLogService
    {
        private const string DefaultMdb = "SAMOA.MDB";
        private readonly string _mdb;

        public AuditLogService() : this(DefaultMdb) { }

        public AuditLogService(string mdb)
        {
            _mdb = string.IsNullOrWhiteSpace(mdb) ? DefaultMdb : mdb;
            EnsureTable();
        }

        public static void Log(string area, string accion, string entidad, int? entidadId, string detalle)
            => Log(DefaultMdb, area, accion, entidad, entidadId, detalle);

        public static void Log(string mdb, string area, string accion, string entidad, int? entidadId, string detalle)
        {
            try
            {
                var svc = new AuditLogService(mdb);
                svc.Add(area, accion, entidad, entidadId, detalle);
            }
            catch
            {
                // Auditoría nunca debe romper la operativa
            }
        }

        public void Add(string area, string accion, string entidad, int? entidadId, string detalle)
        {
            try
            {
                EnsureTable();

                DbHelper.ExecuteNonQuery(_mdb,
                    "INSERT INTO FC_AUDIT_LOG (FECHA, AREA, ACCION, ENTIDAD, ENTIDAD_ID, USUARIO, MAQUINA, DETALLE) VALUES (?,?,?,?,?,?,?,?)",
                    new OleDbParameter("@p1", DateTime.Now),
                    new OleDbParameter("@p2", (object)(area ?? "")),
                    new OleDbParameter("@p3", (object)(accion ?? "")),
                    new OleDbParameter("@p4", (object)(entidad ?? "")),
                    new OleDbParameter("@p5", (object)(entidadId.HasValue ? (object)entidadId.Value : DBNull.Value)),
                    new OleDbParameter("@p6", (object)(Environment.UserName ?? "")),
                    new OleDbParameter("@p7", (object)(Environment.MachineName ?? "")),
                    new OleDbParameter("@p8", (object)(detalle ?? ""))
                );
            }
            catch
            {
                // Auditoría nunca debe romper la operativa
            }
        }

        private void EnsureTable()
        {
            try
            {
                DbHelper.ExecuteNonQuery(_mdb, @"
CREATE TABLE FC_AUDIT_LOG(
    ID AUTOINCREMENT PRIMARY KEY,
    FECHA DATETIME,
    AREA TEXT(50),
    ACCION TEXT(50),
    ENTIDAD TEXT(80),
    ENTIDAD_ID INTEGER,
    USUARIO TEXT(80),
    MAQUINA TEXT(80),
    DETALLE MEMO
)");
            }
            catch
            {
                // si ya existe, ignoramos
            }
        }
    }
}
