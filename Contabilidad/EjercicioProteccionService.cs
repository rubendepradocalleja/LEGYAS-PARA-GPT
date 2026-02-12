using System;
using System.Data;
using System.Windows.Forms;
using System.Data.OleDb;

namespace LEGYAS.Services
{
    public static class EjercicioProteccionService
    {
        /// <summary>
        /// Devuelve true si se puede continuar con la operación. Si el ejercicio tiene huella (auto-asientos),
        /// solicita confirmación al usuario.
        /// </summary>
        public static bool ConfirmarOperacionSiHayHuella(int empresaId, int anio, string operacion, IWin32Window owner)
        {
            try
            {
                AutoAsientosService.Ensure();

                int total = ContarHuella(empresaId, anio);
                if (total <= 0) return true;

                string msg =
                    "ATENCIÓN: el ejercicio " + anio + " ya tiene huella (asientos automáticos registrados): " + total + Environment.NewLine +
                    Environment.NewLine +
                    "Operación: " + operacion + Environment.NewLine +
                    Environment.NewLine +
                    "¿Quieres continuar igualmente?";
                return MessageBox.Show(owner, msg, "Confirmación requerida", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes;
            }
            catch
            {
                // Si por lo que sea falla la comprobación, no bloqueamos al usuario.
                return true;
            }
        }

        public static int ContarHuella(int empresaId, int anio)
        {
            using (OleDbConnection cn = DbHelper.OpenConnection("SAMOA.MDB"))
            {
                DataTable dt = AutoAsientosService.Obtener(empresaId, anio, cn, null);
                return dt?.Rows?.Count ?? 0;
            }
        }
    }
}
