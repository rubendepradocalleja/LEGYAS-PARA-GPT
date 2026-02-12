using System;
using System.Collections.Generic;
using System.Data;
using LEGYAS.Data;

namespace LEGYAS.Facturacion
{
    /// <summary>
    /// DTO Factura "compat VBSIR": SII / TicketBAI / Puentes / Forms.
    /// Dinero en decimal (como debe ser) + aliases esperados por código viejo.
    /// </summary>
    public sealed class Factura
    {
        public long Id { get; set; }
        public int EmpresaId { get; set; }

        public DateTime Fecha { get; set; } = DateTime.Today;
        public string Serie { get; set; } = "F";
        public int Numero { get; set; } // VBSIR lo maneja como int
        public string Estado { get; set; } = "BORRADOR";
        public string Ref { get; set; } = "";
        public string Observaciones { get; set; } = "";

        // Clasificación VBSIR
        public string Tipo { get; set; } = "";
        public string FormaPago { get; set; } = "";


        // Enlaces
        public long AlbaranId { get; set; }
        public long PedidoId { get; set; }
        public long OrdenTallerId { get; set; }

        // Cliente (modo "nuevo")
        public long ClienteId { get; set; }
        public string ClienteCodigo { get; set; } = "";
        public string ClienteNombre { get; set; } = "";
        public string ClienteNif { get; set; } = "";
        public string ClienteDireccion { get; set; } = "";
        public string ClienteCP { get; set; } = "";
        public string ClientePoblacion { get; set; } = "";
        public string ClienteProvincia { get; set; } = "";
        public string ClientePais { get; set; } = "ES";
        public string ClienteEmail { get; set; } = "";
        public string ClienteTelefono { get; set; } = "";

        // Totales (decimal)
        public decimal Base { get; set; }
        public decimal Iva { get; set; }
        public decimal Total { get; set; }
        public decimal RecargoEquivalencia { get; set; }

        // Rectificativas
        public bool EsRectificativa { get; set; }
        public string FacturaRectificada { get; set; } = "";
        public string MotivoRectificativa { get; set; } = "";

        // Líneas
        public List<FacturaLinea> Lineas { get; } = new List<FacturaLinea>();

        // -------------------------
        // ALIASES VBSIR (los que te estaban explotando)
        // -------------------------
        public string Cliente { get => ClienteNombre; set => ClienteNombre = value ?? ""; }
        public string Nombre { get => ClienteNombre; set => ClienteNombre = value ?? ""; }
        public string Nif { get => ClienteNif; set => ClienteNif = value ?? ""; }
        public string Direccion { get => ClienteDireccion; set => ClienteDireccion = value ?? ""; }
        public string CP { get => ClienteCP; set => ClienteCP = value ?? ""; }
        public string Poblacion { get => ClientePoblacion; set => ClientePoblacion = value ?? ""; }
        public string Provincia { get => ClienteProvincia; set => ClienteProvincia = value ?? ""; }
        public string Pais { get => ClientePais; set => ClientePais = string.IsNullOrWhiteSpace(value) ? "ES" : value; }

        public decimal BaseImponible { get => Base; set => Base = value; }

        /// <summary>
        /// Texto típico Serie-Numero para UI/Rectificativas
        /// </summary>
        public string NumeroTexto => $"{Serie}-{Numero:000000}";

        /// <summary>
        /// Bloqueo lógico: si está emitida/contabilizada, no se toca.
        /// (Si tu proyecto tiene otro criterio, se ajusta luego)
        /// </summary>
        public bool Inmutable
        {
            get
            {
                var e = (Estado ?? "").Trim().ToUpperInvariant();
                return e == "EMITIDA" || e == "CONTABILIZADA" || e == "ANULADA";
            }
        }

        public string SerieNumero => NumeroTexto;

        public void RecalcularTotales()
        {
            decimal b = 0m, i = 0m, t = 0m;
            foreach (var ln in Lineas)
            {
                ln.Recalcular();
                b += ln.BaseLinea;
                i += ln.IvaLinea;
                t += ln.TotalLinea;
            }
            Base = b;
            Iva = i;
            Total = t;
        }

        // =========================
        // Carga desde BD (tabla base actual)
        // =========================
        public static Factura LoadFromDb(AccessDb db, long facturaId)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));

            var cab = db.Query("SELECT * FROM FAC_Facturas WHERE Id=" + facturaId);
            if (cab.Rows.Count == 0) throw new InvalidOperationException("Factura no existe en FAC_Facturas.");

            var f = FromRow(cab.Rows[0]);

            var lin = db.Query("SELECT * FROM FAC_FacturaLineas WHERE FacturaId=" + facturaId + " ORDER BY Orden, Id");
            foreach (DataRow r in lin.Rows)
                f.Lineas.Add(FacturaLinea.FromRow(r));

            f.RecalcularTotales();
            return f;
        }

        public static Factura FromRow(DataRow r)
        {
            var f = new Factura();

            f.Id = GetLong(r, "Id", 0);
            f.EmpresaId = (int)GetLong(r, "EmpresaId", 0);
            f.Fecha = GetDate(r, "Fecha", DateTime.Today);
            f.Serie = GetStr(r, "Serie", "F");
            f.Numero = (int)GetLong(r, "Numero", 0);
            f.Estado = GetStr(r, "Estado", "BORRADOR");
            f.Ref = GetStr(r, "Ref", "");
            f.Observaciones = GetStr(r, "Observaciones", "");

            f.Base = GetDec(r, "Base", 0m);
            f.Iva = GetDec(r, "Iva", 0m);
            f.Total = GetDec(r, "Total", 0m);

            f.AlbaranId = GetLong(r, "AlbaranId", 0);

            // Señales circuito (si existen)
            f.OrdenTallerId = GetLong(r, "OrdenTallerId", 0);
            f.PedidoId = GetLong(r, "PedidoId", 0);


            // En tu esquema actual: Cliente guardado como texto
            f.ClienteNombre = GetStr(r, "Cliente", "");

            // Campos extendidos (si existen)
            f.ClienteId = GetLong(r, "ClienteId", 0);
            f.ClienteCodigo = GetStr(r, "ClienteCodigo", "");
            f.ClienteNif = GetStr(r, "ClienteNif", "");
            f.ClienteDireccion = GetStr(r, "ClienteDireccion", "");
            f.ClienteCP = GetStr(r, "ClienteCP", "");
            f.ClientePoblacion = GetStr(r, "ClientePoblacion", "");
            f.ClienteProvincia = GetStr(r, "ClienteProvincia", "");
            f.ClientePais = GetStr(r, "ClientePais", "ES");
            f.ClienteEmail = GetStr(r, "ClienteEmail", "");
            f.ClienteTelefono = GetStr(r, "ClienteTelefono", "");

            f.Tipo = GetStr(r, "Tipo", "");
            f.FormaPago = GetStr(r, "FormaPago", "");


            return f;
        }

        private static string GetStr(DataRow r, string col, string def)
        {
            try
            {
                if (r.Table.Columns.Contains(col) && r[col] != DBNull.Value)
                {
                    var s = Convert.ToString(r[col]) ?? "";
                    return string.IsNullOrWhiteSpace(s) ? def : s;
                }
            }
            catch { }
            return def;
        }

        private static long GetLong(DataRow r, string col, long def)
        {
            try
            {
                if (r.Table.Columns.Contains(col) && r[col] != DBNull.Value)
                    return Convert.ToInt64(r[col]);
            }
            catch { }
            return def;
        }

        private static decimal GetDec(DataRow r, string col, decimal def)
        {
            try
            {
                if (r.Table.Columns.Contains(col) && r[col] != DBNull.Value)
                    return Convert.ToDecimal(r[col]);
            }
            catch { }
            return def;
        }

        private static DateTime GetDate(DataRow r, string col, DateTime def)
        {
            try
            {
                if (r.Table.Columns.Contains(col) && r[col] != DBNull.Value)
                {
                    if (DateTime.TryParse(Convert.ToString(r[col]), out var d)) return d;
                }
            }
            catch { }
            return def;
        }
    }

    public sealed class FacturaLinea
    {
        public long Id { get; set; }

        // VBSIR lo pedía en varios sitios
        public int Orden { get; set; }

        public long ArticuloId { get; set; }
        public string Concepto { get; set; } = "";

        public decimal Cantidad { get; set; }
        public decimal Precio { get; set; }
        public decimal DtoPct { get; set; }
        public decimal IvaPct { get; set; }

        // Alias esperado por código viejo
        public decimal PrecioUnitario { get => Precio; set => Precio = value; }

        public decimal BaseLinea { get; set; }
        public decimal IvaLinea { get; set; }
        public decimal TotalLinea { get; set; }

        public void Recalcular()
        {
            var bruto = Precio * Cantidad;
            var dto = bruto * (DtoPct / 100m);
            var neto = bruto - dto;
            var iva = neto * (IvaPct / 100m);
            BaseLinea = neto;
            IvaLinea = iva;
            TotalLinea = neto + iva;
        }

        public static FacturaLinea FromRow(DataRow r)
        {
            var ln = new FacturaLinea();
            ln.Id = GetLong(r, "Id", 0);
            ln.Orden = (int)GetLong(r, "Orden", 0);
            ln.ArticuloId = GetLong(r, "ArticuloId", 0);
            ln.Concepto = GetStr(r, "Concepto", "");
            ln.Cantidad = GetDec(r, "Cantidad", 0m);
            ln.Precio = GetDec(r, "Precio", 0m);
            ln.DtoPct = GetDec(r, "DtoPct", 0m);
            ln.IvaPct = GetDec(r, "IvaPct", 0m);

            ln.Recalcular();
            return ln;
        }

        private static string GetStr(DataRow r, string col, string def)
        {
            try
            {
                if (r.Table.Columns.Contains(col) && r[col] != DBNull.Value)
                {
                    var s = Convert.ToString(r[col]) ?? "";
                    return string.IsNullOrWhiteSpace(s) ? def : s;
                }
            }
            catch { }
            return def;
        }

        private static long GetLong(DataRow r, string col, long def)
        {
            try
            {
                if (r.Table.Columns.Contains(col) && r[col] != DBNull.Value)
                    return Convert.ToInt64(r[col]);
            }
            catch { }
            return def;
        }

        private static decimal GetDec(DataRow r, string col, decimal def)
        {
            try
            {
                if (r.Table.Columns.Contains(col) && r[col] != DBNull.Value)
                    return Convert.ToDecimal(r[col]);
            }
            catch { }
            return def;
        }
    }
}
