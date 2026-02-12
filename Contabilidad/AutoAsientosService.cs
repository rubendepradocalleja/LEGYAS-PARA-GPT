using System;
using System.Data;
using System.Data.OleDb;

namespace LEGYAS.Services
{
    public static class AutoAsientosService
    {
        public const string TIPO_REGULARIZACION = "REGULARIZACION_PYG";
        public const string TIPO_CIERRE_BALANCE = "CIERRE_BALANCE";
        public const string TIPO_APERTURA = "APERTURA";

        public static void Ensure()
        {
            DbHelper.EnsureAutoAsientosTable("SAMOA.MDB");
        }

        public static void Registrar(int empresaId, int anio, string tipo, long asientoId, DateTime fecha, string concepto, string usuario, OleDbConnection cn, OleDbTransaction tx)
        {
            DbHelper.InsertAutoAsiento(empresaId, anio, tipo, asientoId, fecha, concepto, usuario, cn, tx);
        }

        public static DataTable Obtener(int empresaId, int anio, OleDbConnection cn, OleDbTransaction tx)
        {
            return DbHelper.GetAutoAsientos(empresaId, anio, cn, tx);
        }

        public static void Limpiar(int empresaId, int anio, OleDbConnection cn, OleDbTransaction tx)
        {
            DbHelper.DeleteAutoAsientos(empresaId, anio, cn, tx);
        }
    }
}
