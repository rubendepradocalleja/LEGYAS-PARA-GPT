using System.Data.OleDb;
using LEGYAS.Data;

namespace LEGYAS.Taller
{
    /// <summary>
    /// Crea tablas mínimas del módulo Taller en Access.
    /// Access no soporta IF NOT EXISTS: se intenta crear y si falla se ignora.
    /// </summary>
    public static class TallerDb
    {
        public static void EnsureTables()
        {
            using (var con = new OleDbConnection(DbSession.CurrentConnectionString))
            {
                con.Open();

                ExecIgnore(con, @"
CREATE TABLE T_Clientes (
    Id AUTOINCREMENT PRIMARY KEY,
    Codigo TEXT(50),
    Nombre TEXT(255),
    NIF TEXT(50),
    Telefono TEXT(50),
    Email TEXT(100),
    Direccion TEXT(255),
    Poblacion TEXT(100),
    Provincia TEXT(100),
    CP TEXT(20),
    Observaciones MEMO
)");

                ExecIgnore(con, @"
CREATE TABLE T_Vehiculos (
    Id AUTOINCREMENT PRIMARY KEY,
    ClienteId LONG,
    Matricula TEXT(20),
    Marca TEXT(50),
    Modelo TEXT(80),
    Bastidor TEXT(50),
    Km LONG,
    FechaMatriculacion DATETIME,
    Observaciones MEMO
)");

                ExecIgnore(con, "CREATE INDEX IX_T_Vehiculos_ClienteId ON T_Vehiculos (ClienteId)");

                ExecIgnore(con, @"
CREATE TABLE T_Ordenes (
    Id AUTOINCREMENT PRIMARY KEY,
    Numero LONG,
    FechaEntrada DATETIME,
    FechaSalida DATETIME,
    Estado TEXT(30),
    ClienteId LONG,
    VehiculoId LONG,
    Km LONG,
    Observaciones MEMO
)");

                ExecIgnore(con, "CREATE INDEX IX_T_Ordenes_ClienteId ON T_Ordenes (ClienteId)");
                ExecIgnore(con, "CREATE INDEX IX_T_Ordenes_VehiculoId ON T_Ordenes (VehiculoId)");

                ExecIgnore(con, @"
CREATE TABLE T_OrdenTrabajos (
    Id AUTOINCREMENT PRIMARY KEY,
    OrdenId LONG,
    OperarioId LONG,
    Concepto TEXT(255),
    Horas DOUBLE,
    PrecioHora DOUBLE,
    Importe DOUBLE
)");

                ExecIgnore(con, "CREATE INDEX IX_T_OrdenTrabajos_OrdenId ON T_OrdenTrabajos (OrdenId)");

                ExecIgnore(con, @"
CREATE TABLE T_OrdenPiezas (
    Id AUTOINCREMENT PRIMARY KEY,
    OrdenId LONG,
    PiezaId LONG,
    Descripcion TEXT(255),
    Cantidad DOUBLE,
    Precio DOUBLE,
    Importe DOUBLE
)");

                ExecIgnore(con, "CREATE INDEX IX_T_OrdenPiezas_OrdenId ON T_OrdenPiezas (OrdenId)");
            }
        }

        private static void ExecIgnore(OleDbConnection con, string sql)
        {
            try
            {
                using (var cmd = new OleDbCommand(sql, con))
                    cmd.ExecuteNonQuery();
            }
            catch { }
        }
    }
}
