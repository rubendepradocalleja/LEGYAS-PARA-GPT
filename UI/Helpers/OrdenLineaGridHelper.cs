using System;
using System.Collections.Generic;
using System.Linq;
using LEGYAS.Model;

namespace LEGYAS.UI.Helpers
{
    public static class OrdenLineaGridHelper
    {
        public static readonly string[] Tipos = new[] { "MO", "PIEZA", "TEXTO" };

        public static void NormalizarYRecalcular(List<OrdenLinea> lineas, out decimal total, out decimal totalMO, out decimal totalMat)
        {
            if (lineas == null) lineas = new List<OrdenLinea>();

            // Normalizar, recalcular importes y ordenar "Orden"
            int i = 1;
            foreach (var l in lineas)
            {
                if (l == null) continue;

                l.Tipo = (l.Tipo ?? "TEXTO").Trim().ToUpperInvariant();
                if (l.Tipo != "MO" && l.Tipo != "PIEZA" && l.Tipo != "TEXTO") l.Tipo = "TEXTO";

                if (l.Cantidad < 0) l.Cantidad = 0;
                if (l.Precio < 0) l.Precio = 0;

                l.Importe = l.Cantidad * l.Precio;

                if (l.Orden <= 0) l.Orden = i;
                i++;
            }

            totalMO = lineas.Where(l => l != null && l.Tipo == "MO").Sum(l => l.Importe);
            totalMat = lineas.Where(l => l != null && l.Tipo == "PIEZA").Sum(l => l.Importe);
            total = totalMO + totalMat;
        }

        public static OrdenLinea NuevaLineaTexto()
        {
            return new OrdenLinea
            {
                Tipo = "TEXTO",
                Descripcion = "",
                Cantidad = 0m,
                Precio = 0m,
                Importe = 0m,
                Orden = 0
            };
        }

        public static OrdenLinea NuevaLineaMO()
        {
            return new OrdenLinea
            {
                Tipo = "MO",
                Descripcion = "Mano de obra",
                Cantidad = 1m,
                Precio = 0m,
                Importe = 0m,
                Orden = 0
            };
        }

        public static OrdenLinea NuevaLineaPieza()
        {
            return new OrdenLinea
            {
                Tipo = "PIEZA",
                Descripcion = "Recambio",
                Cantidad = 1m,
                Precio = 0m,
                Importe = 0m,
                Orden = 0
            };
        }
    }
}
