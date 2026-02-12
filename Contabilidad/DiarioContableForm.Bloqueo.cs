// DiarioContableForm.Bloqueo.cs
using System;
using System.Windows.Forms;
using LEGYAS.Services;

namespace LEGYAS
{
    public partial class DiarioContableForm : Form
    {
        private bool _bloqueoAplicado;

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            if (_bloqueoAplicado) return;
            _bloqueoAplicado = true;

            // Reaplicar al cambiar el rango (por si el usuario cambia de año)
            try
            {
                dtpDesde.ValueChanged += (_, __) => AplicarBloqueoDuroPorEjercicio();
                dtpHasta.ValueChanged += (_, __) => AplicarBloqueoDuroPorEjercicio();
            }
            catch { /* controles pueden no existir en algunas variantes */ }

            AplicarBloqueoDuroPorEjercicio();
        }

        private void AplicarBloqueoDuroPorEjercicio()
        {
            int anio;
            try { anio = dtpDesde.Value.Year; }
            catch { return; }

            bool cerrado;
            try { cerrado = EjercicioEstadoService.EstaCerrado(_empresaId, anio); }
            catch { cerrado = false; }

            // Diario: siempre consulta OK. Bloqueamos acciones que crean/alteran.
            try { BloqueoUIService.SetEnabled(btnAsientoManual, !cerrado); } catch { }
            try { BloqueoUIService.SetEnabled(btnRegenerarSaldos, !cerrado); } catch { }

            // El grid puede quedarse editable en otros builds: lo forzamos
            try { BloqueoUIService.SetReadOnly(dgvDiario, true); } catch { }

            // Feedback mínimo al usuario
            try
            {
                if (cerrado)
                    BloqueoUIService.SetText(lblTotal, (lblTotal.Text ?? "") + "   (Ejercicio " + anio + " CERRADO 🔒)");
            }
            catch { }

            // Si el usuario intenta abrir asiento manual estando cerrado y el botón no se deshabilitó por algún tema, lo prevenimos.
            try
            {
                btnAsientoManual.Click -= BtnAsientoManual_Click_Bloqueo;
                btnAsientoManual.Click += BtnAsientoManual_Click_Bloqueo;
            }
            catch { }

            void BtnAsientoManual_Click_Bloqueo(object sender, EventArgs ev)
            {
                if (!EjercicioEstadoService.EstaCerrado(_empresaId, anio)) return;
                BloqueoUIService.ShowBloqueo(this, "No se pueden crear/modificar asientos en el ejercicio " + anio + " porque está CERRADO.");
                try { ((Control)sender).Focus(); } catch { }
            }
        }
    }
}
