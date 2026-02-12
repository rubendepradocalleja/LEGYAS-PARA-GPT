using System;

namespace LEGYAS.Services
{
    /// <summary>
    /// Servicio centralizado para registrar eventos en el histórico del expediente.
    /// NO depende de Session para evitar errores por diferencias entre proyectos.
    /// </summary>
    public static class HistoricoService
    {
        // Si no quieres usuario, se deja vacío; si luego lo tienes en sesión, podrás enchufarlo aquí.
        public static string UsuarioActual { get; set; } = "";

        private static void Registrar(int expedienteId, string tipo, string descripcion, DateTime? fecha = null)
        {
            try
            {
                DbHelper.InsertHistoricoExpediente(
                    expedienteId: expedienteId,
                    tipo: tipo ?? "",
                    descripcion: descripcion ?? "",
                    usuario: UsuarioActual ?? "",
                    fecha: fecha
                );
            }
            catch
            {
                // Nunca reventar la app por el histórico.
            }
        }

        public static void RegistrarCreacion(int expedienteId, string codigoExpediente = "")
        {
            string desc = string.IsNullOrWhiteSpace(codigoExpediente)
                ? "Creación de expediente"
                : "Creación de expediente: " + codigoExpediente;
            Registrar(expedienteId, "CREACION", desc, DateTime.Now);
        }

        public static void RegistrarEdicion(int expedienteId, string resumenCambios = "")
        {
            string desc = string.IsNullOrWhiteSpace(resumenCambios)
                ? "Edición de expediente"
                : "Edición de expediente: " + resumenCambios;
            Registrar(expedienteId, "EDICION", desc, DateTime.Now);
        }

        public static void RegistrarProximaActuacion(int expedienteId, DateTime? fechaProxima, string actuacion)
        {
            string f = fechaProxima.HasValue ? fechaProxima.Value.ToString("dd/MM/yyyy") : "(sin fecha)";
            string a = string.IsNullOrWhiteSpace(actuacion) ? "(sin actuación)" : actuacion.Trim();
            Registrar(expedienteId, "PROXIMA_ACTUACION", $"Próxima: {f} - {a}", DateTime.Now);
        }

        public static void RegistrarPendienteHecho(int expedienteId)
        {
            Registrar(expedienteId, "PENDIENTE_HECHO", "Pendiente marcado como hecho (limpia próxima actuación)", DateTime.Now);
        }

        public static void RegistrarDocumento(int expedienteId, string nombreArchivo, string tipoDoc = "")
        {
            string n = string.IsNullOrWhiteSpace(nombreArchivo) ? "(sin nombre)" : nombreArchivo.Trim();
            string t = string.IsNullOrWhiteSpace(tipoDoc) ? "" : (" [" + tipoDoc.Trim() + "]");
            Registrar(expedienteId, "DOCUMENTO", "Documento generado/añadido: " + n + t, DateTime.Now);
        }

        public static void RegistrarImportacion(int expedienteId, string origen = "VBSIR")
        {
            Registrar(expedienteId, "IMPORTACION", "Importado desde " + (origen ?? "legacy"), DateTime.Now);
        }
    }
}
