using System;

namespace LEGYAS.Model
{
    public sealed class OrdenLinea
    {
        public int IdLinea { get; set; }
        public int IdOrden { get; set; }
        public string Tipo { get; set; }
        public string Descripcion { get; set; }
        public decimal Cantidad { get; set; }
        public decimal Precio { get; set; }
        public decimal Importe { get; set; }
        public int Orden { get; set; }
    }
}
