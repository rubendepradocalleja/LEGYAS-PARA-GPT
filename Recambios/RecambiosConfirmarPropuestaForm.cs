using System.Windows.Forms;

namespace LEGYAS.Recambios
{
    public sealed class RecambiosConfirmarPropuestaForm : RecambiosSuministroHostForm
    {
        public RecambiosConfirmarPropuestaForm() : base("Recambios - Confirmación de Propuesta (Crear pedido/s)", selectTab: 0)
        {
            // Nota: el botón real “Crear pedido(s)” está dentro del circuito Reaprovisionamiento.
            // Aquí no duplicamos lógica: abrimos el circuito y el usuario confirma desde allí.
        }
    }
}