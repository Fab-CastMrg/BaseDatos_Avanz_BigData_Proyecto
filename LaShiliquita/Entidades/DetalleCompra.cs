using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaShiliquita.Entidades
{
    // Una linea de una compra: una materia prima con su cantidad y precio
    public class DetalleCompra
    {
        public int IdMateriaPrima { get; set; }
        public string MateriaPrima { get; set; }
        public string UnidadMedida { get; set; }
        public decimal Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }

        public decimal Subtotal
        {
            get { return System.Math.Round(Cantidad * PrecioUnitario, 2, System.MidpointRounding.AwayFromZero); }
        }
    }
}