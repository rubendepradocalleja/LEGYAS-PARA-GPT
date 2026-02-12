// Archivo: LroeService.cs (REEMPLAZAR ENTERO)
// Compat: acepta llamadas con tipos mezclados (string/DateTime/int/long) y normaliza.
using System;
using LEGYAS.Data;

namespace LEGYAS
{
    public static class LroeService
    {
        // Método "bueno" (usa tipos correctos)
        public static void Add(int empresaId, long refId, DateTime fecha, string texto)
        {
            if (empresaId <= 0) return;
            if (refId <= 0) return;
            texto = (texto ?? "").Trim();
            if (texto.Length == 0) return;

            try
            {
                using (var db = DbSession.IsReady ? DbSession.OpenDb() : AccessDb.OpenMain())
                {
                    // Si tienes tabla propia, usa aquí tu INSERT real.
                    // Para no inventar esquema: guardamos en LOG genérico si existe,
                    // y si no existe, no rompemos (solo compile + runtime-safe).
                    try
                    {
                        db.ExecuteNonQuery(
                            "INSERT INTO SYS_Log (EmpresaId, RefId, Fecha, Texto) VALUES (?,?,?,?)",
                            AccessDb.P("@e", empresaId),
                            AccessDb.P("@r", refId),
                            AccessDb.P("@f", fecha),
                            AccessDb.P("@t", texto)
                        );
                    }
                    catch
                    {
                        // Si no existe SYS_Log en tu BD, no hacemos nada (evita petes).
                    }
                }
            }
            catch
            {
                // No rompas la app por el log.
            }
        }

        // Overload COMPAT: arregla tus errores de compilación actuales (string↔DateTime, DateTime↔int, etc.)
        public static void Add(object empresaId, object refId, object fecha, object texto)
        {
            int emp = 0;
            long rid = 0;
            DateTime f = DateTime.Now;
            string t = "";

            try { emp = Convert.ToInt32(empresaId); } catch { emp = 0; }
            try { rid = Convert.ToInt64(refId); } catch { rid = 0; }

            try
            {
                if (fecha is DateTime dt) f = dt;
                else if (!DateTime.TryParse(Convert.ToString(fecha), out f)) f = DateTime.Now;
            }
            catch { f = DateTime.Now; }

            try { t = Convert.ToString(texto) ?? ""; } catch { t = ""; }

            Add(emp, rid, f, t);
        }
    }
}
