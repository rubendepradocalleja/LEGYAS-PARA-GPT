using System;
using System.Data;
using LEGYAS.Contabilidad;

namespace LEGYAS.Services
{
    public static class EjercicioEstadoService
    {
        public static bool TryGetEstado(int empresaId, int anio, out string estado)
        {
            estado = null;
            try
            {
                DataRow row = EjercicioService.ObtenerEjercicio(empresaId, anio);
                if (row == null) return false;

                object v = row["ESTADO"];
                if (v == null || v == DBNull.Value) return false;

                estado = Convert.ToString(v);
                return !string.IsNullOrWhiteSpace(estado);
            }
            catch
            {
                estado = null;
                return false;
            }
        }

        public static bool EstaCerrado(int empresaId, int anio)
        {
            if (!TryGetEstado(empresaId, anio, out string estado)) return false;
            return string.Equals(estado, "CERRADO", StringComparison.OrdinalIgnoreCase);
        }

        public static bool EstaAbierto(int empresaId, int anio)
        {
            if (!TryGetEstado(empresaId, anio, out string estado)) return false;
            return string.Equals(estado, "ABIERTO", StringComparison.OrdinalIgnoreCase);
        }
    }
}
