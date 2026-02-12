using System;

namespace LEGYAS.Model
{
    public sealed class Orden
    {
        public int IdOrden { get; set; }
        public int EmpresaId { get; set; }
        public DateTime Fecha { get; set; }
        public int IdCliente { get; set; }
        public int IdVehiculo { get; set; }
        public string Estado { get; set; }
        public string Observaciones { get; set; }
        public decimal Total { get; set; }
        public decimal TotalMO { get; set; }
        public decimal TotalMaterial { get; set; }

        public Orden()
        {
            Fecha = DateTime.Now;
            Estado = "ABIERTA";
        }
    }
}
