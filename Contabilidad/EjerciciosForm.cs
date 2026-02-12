using System;
using System.Data;
using System.Windows.Forms;
using LEGYAS.Contabilidad;
using LEGYAS.Services;

namespace LEGYAS
{
    public partial class EjerciciosForm : Form
    {
        private readonly int _empresaId;

        public EjerciciosForm(int empresaId)
        {
            _empresaId = empresaId;
            InitializeComponent();
        }

        private void EjerciciosForm_Load(object sender, EventArgs e)
        {
            nudAnio.Value = DateTime.Today.Year;
            dtpInicio.Value = new DateTime(DateTime.Today.Year, 1, 1);
            dtpFin.Value = new DateTime(DateTime.Today.Year, 12, 31);

            CargarEjercicios();
            CargarBloqueoActual();

            // Asegura que el estado de botones se actualice al cambiar selección
            gridEjercicios.SelectionChanged -= gridEjercicios_SelectionChanged;
            gridEjercicios.SelectionChanged += gridEjercicios_SelectionChanged;
            ActualizarUIEstado();
        }

        private void gridEjercicios_SelectionChanged(object sender, EventArgs e)
        {
            ActualizarUIEstado();
        }

        private void btnRefrescar_Click(object sender, EventArgs e)
        {
            CargarEjercicios();
            CargarBloqueoActual();
            ActualizarUIEstado();
        }

        private void btnAbrir_Click(object sender, EventArgs e)
        {
            try
            {
                int anio = (int)nudAnio.Value;
                DateTime inicio = dtpInicio.Value.Date;
                DateTime fin = dtpFin.Value.Date;
                bool generarApertura = chkGenerarApertura.Checked;

                EjercicioService.AbrirEjercicio(_empresaId, anio, inicio, fin);

                if (generarApertura)
                {
                    MessageBox.Show(this,
                        "La opción 'Generar apertura' se aplicará cuando se ejecute un cierre con apertura (cierre en cadena).",
                        "Información", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }

                CargarEjercicios();
                ActualizarUIEstado();

                MessageBox.Show("Ejercicio abierto.", "Ejercicios", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo abrir el ejercicio." + Environment.NewLine + Environment.NewLine + ex.Message,
                    "Abrir ejercicio", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCerrar_Click(object sender, EventArgs e)
        {
            try
            {
                int? anio = GetAnioSeleccionado();
                if (!anio.HasValue)
                {
                    MessageBox.Show("Seleccione un ejercicio en la lista.", "Cerrar ejercicio",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                // BLOQUEO DURO: solo si está ABIERTO
                if (EjercicioEstadoService.EstaCerrado(_empresaId, anio.Value))
                {
                    MessageBox.Show("El ejercicio ya está CERRADO. Para modificarlo use DESHACER o REVERSO.",
                        "Ejercicio cerrado", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string msg = "Cerrar el ejercicio " + anio.Value + "?" + Environment.NewLine + Environment.NewLine +
                             "Se bloqueará automáticamente hasta la FECHA_FIN del ejercicio.";
                DialogResult r = MessageBox.Show(msg, "Cerrar ejercicio", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (r != DialogResult.Yes) return;

                string motivo = (txtMotivo.Text ?? "").Trim();
                string usuario = (txtUsuario.Text ?? "").Trim();

                EjercicioService.CerrarEjercicioYBloquearHastaFin(_empresaId, anio.Value, motivo, usuario);

                CargarEjercicios();
                CargarBloqueoActual();
                ActualizarUIEstado();

                MessageBox.Show("Ejercicio cerrado y periodo bloqueado.", "Ejercicios",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo cerrar el ejercicio." + Environment.NewLine + Environment.NewLine + ex.Message,
                    "Cerrar ejercicio", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCierreCompleto_Click(object sender, EventArgs e)
        {
            try
            {
                int? anio = GetAnioSeleccionado();
                if (!anio.HasValue)
                {
                    MessageBox.Show("Seleccione un ejercicio en la lista.", "Cierre completo",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                // BLOQUEO DURO: solo si está ABIERTO
                if (EjercicioEstadoService.EstaCerrado(_empresaId, anio.Value))
                {
                    MessageBox.Show("El ejercicio ya está CERRADO. No se puede ejecutar cierre completo.",
                        "Ejercicio cerrado", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string msg = "Ejecutar CIERRE COMPLETO del ejercicio " + anio.Value + "?" + Environment.NewLine + Environment.NewLine +
                             "Incluye:" + Environment.NewLine +
                             "- Regularización PyG (6/7 -> 129)" + Environment.NewLine +
                             "- Asiento de cierre" + Environment.NewLine +
                             "- Marcar ejercicio como CERRADO y bloquear hasta FECHA_FIN";
                DialogResult r = MessageBox.Show(msg, "Cierre completo", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (r != DialogResult.Yes) return;

                string usuario = (txtUsuario.Text ?? "").Trim();
                decimal resultado = CierreEjercicioService.CerrarEjercicioCompleto(_empresaId, anio.Value, usuario);

                CargarEjercicios();
                CargarBloqueoActual();
                ActualizarUIEstado();

                MessageBox.Show("Cierre completo realizado." + Environment.NewLine +
                                "Resultado: " + resultado.ToString("N2"),
                    "Cierre completo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo realizar el cierre completo." + Environment.NewLine + Environment.NewLine + ex.Message,
                    "Cierre completo", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCierreCadena_Click(object sender, EventArgs e)
        {
            try
            {
                int? anio = GetAnioSeleccionado();
                if (!anio.HasValue)
                {
                    MessageBox.Show("Seleccione un ejercicio en la lista.", "Cierre + Apertura",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                // BLOQUEO DURO: solo si está ABIERTO
                if (EjercicioEstadoService.EstaCerrado(_empresaId, anio.Value))
                {
                    MessageBox.Show("El ejercicio ya está CERRADO. No se puede ejecutar cierre en cadena.",
                        "Ejercicio cerrado", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string msg = "Ejecutar CIERRE + APERTURA siguiente del ejercicio " + anio.Value + "?" + Environment.NewLine + Environment.NewLine +
                             "Incluye:" + Environment.NewLine +
                             "- Regularización PyG" + Environment.NewLine +
                             "- Cierre del ejercicio" + Environment.NewLine +
                             "- Apertura automática del siguiente ejercicio";
                DialogResult r = MessageBox.Show(msg, "Cierre + Apertura", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (r != DialogResult.Yes) return;

                string usuario = (txtUsuario.Text ?? "").Trim();
                decimal resultado = CierreBalanceAperturaService.CerrarConCierreBalanceYAperturaSiguiente(_empresaId, anio.Value, usuario);

                // resultado informativo


                CargarEjercicios();
                CargarBloqueoActual();
                ActualizarUIEstado();

                MessageBox.Show("Cierre + apertura realizados." + Environment.NewLine +
                                "Resultado: " + resultado.ToString("N2"), "Cierre + Apertura",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo realizar el cierre en cadena." + Environment.NewLine + Environment.NewLine + ex.Message,
                    "Cierre + Apertura", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnDeshacerCierre_Click(object sender, EventArgs e)
        {
            try
            {
                int? anio = GetAnioSeleccionado();
                if (!anio.HasValue)
                {
                    MessageBox.Show("Seleccione un ejercicio en la lista.", "Deshacer cierre",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                // BLOQUEO DURO: solo si está CERRADO
                if (!EjercicioEstadoService.EstaCerrado(_empresaId, anio.Value))
                {
                    MessageBox.Show("El ejercicio está ABIERTO. No hay cierre que deshacer.",
                        "Ejercicio abierto", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                DialogResult r = MessageBox.Show("Deshacer el cierre del ejercicio " + anio.Value + "?",
                    "Deshacer cierre", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (r != DialogResult.Yes) return;

                string usuario = (txtUsuario.Text ?? "").Trim();
                DeshacerCierreService.DeshacerCierre(_empresaId, anio.Value, usuario);

                CargarEjercicios();
                CargarBloqueoActual();
                ActualizarUIEstado();

                MessageBox.Show("Cierre deshecho.", "Deshacer cierre", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo deshacer el cierre." + Environment.NewLine + Environment.NewLine + ex.Message,
                    "Deshacer cierre", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnReversoCierre_Click(object sender, EventArgs e)
        {
            try
            {
                int? anio = GetAnioSeleccionado();
                if (!anio.HasValue)
                {
                    MessageBox.Show("Seleccione un ejercicio en la lista.", "Reverso de cierre",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                // BLOQUEO DURO: solo si está CERRADO
                if (!EjercicioEstadoService.EstaCerrado(_empresaId, anio.Value))
                {
                    MessageBox.Show("El ejercicio está ABIERTO. No se puede generar reverso.",
                        "Ejercicio abierto", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                DialogResult r = MessageBox.Show("Generar reverso del cierre del ejercicio " + anio.Value + "?",
                    "Reverso de cierre", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (r != DialogResult.Yes) return;

                string usuario = (txtUsuario.Text ?? "").Trim();
                ReversoCierreService.GenerarReversoCierre(_empresaId, anio.Value, usuario);

                MessageBox.Show("Reverso generado.", "Reverso de cierre", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo generar el reverso." + Environment.NewLine + Environment.NewLine + ex.Message,
                    "Reverso de cierre", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnHuella_Click(object sender, EventArgs e)
        {
            try
            {
                int? anio = GetAnioSeleccionado();
                if (!anio.HasValue)
                {
                    MessageBox.Show("Seleccione un ejercicio en la lista.", "Huella",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                using (var f = new AutoAsientosForm(_empresaId, anio.Value))
                    f.ShowDialog(this);
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo abrir la huella." + Environment.NewLine + Environment.NewLine + ex.Message,
                    "Huella", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnBloquear_Click(object sender, EventArgs e)
        {
            try
            {
                DateTime hasta = dtpBloquearHasta.Value.Date;
                string motivo = (txtMotivo.Text ?? "").Trim();
                string usuario = (txtUsuario.Text ?? "").Trim();

                EjercicioService.EstablecerBloqueo(_empresaId, hasta, motivo, usuario);
                CargarBloqueoActual();

                MessageBox.Show("Bloqueo guardado.", "Bloqueos", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo guardar el bloqueo." + Environment.NewLine + Environment.NewLine + ex.Message,
                    "Bloqueos", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCerrarVentana_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void CargarEjercicios()
        {
            DataTable dt = EjercicioService.ListarEjercicios(_empresaId);
            gridEjercicios.AutoGenerateColumns = false;
            gridEjercicios.DataSource = dt;
        }

        private void CargarBloqueoActual()
        {
            DateTime? hasta = EjercicioService.ObtenerBloqueoHasta(_empresaId);
            lblBloqueoActual.Text = hasta.HasValue ? hasta.Value.ToShortDateString() : "(sin bloqueo)";
        }

        private int? GetAnioSeleccionado()
        {
            try
            {
                if (gridEjercicios.CurrentRow == null) return null;
                var drv = gridEjercicios.CurrentRow.DataBoundItem as DataRowView;
                if (drv == null) return null;
                if (drv.Row["ANIO"] == DBNull.Value) return null;
                return Convert.ToInt32(drv.Row["ANIO"]);
            }
            catch { return null; }
        }

        private string GetEstadoSeleccionado()
        {
            try
            {
                if (gridEjercicios.CurrentRow == null) return null;
                var drv = gridEjercicios.CurrentRow.DataBoundItem as DataRowView;
                if (drv == null) return null;
                return Convert.ToString(drv.Row["ESTADO"] ?? "");
            }
            catch { return null; }
        }

        private void ActualizarUIEstado()
        {
            int? anio = GetAnioSeleccionado();
            if (!anio.HasValue)
            {
                btnCerrar.Enabled = false;
                btnCierreCompleto.Enabled = false;
                btnCierreCadena.Enabled = false;
                btnDeshacerCierre.Enabled = false;
                btnReversoCierre.Enabled = false;
                btnHuella.Enabled = false;
                return;
            }

            bool cerrado = EjercicioEstadoService.EstaCerrado(_empresaId, anio.Value);

            // BLOQUEO DURO por estado:
            btnCerrar.Enabled = !cerrado;
            btnCierreCompleto.Enabled = !cerrado;
            btnCierreCadena.Enabled = !cerrado;

            btnDeshacerCierre.Enabled = cerrado;
            btnReversoCierre.Enabled = cerrado;

            // Huella siempre accesible
            btnHuella.Enabled = true;
        }
    }
}
