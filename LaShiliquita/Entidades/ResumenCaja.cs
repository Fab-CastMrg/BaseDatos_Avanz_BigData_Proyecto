using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaShiliquita.Entidades
{
    // Totales de la caja en un rango de fechas
    public class ResumenCaja
    {
        public decimal IngresosVentas { get; set; }   // ingresos cobrados por ventas y pedidos (enlazados a un pago)
        public decimal OtrosIngresos { get; set; }    // ingresos manuales (sin pago)
        public decimal TotalEgresos { get; set; }

        public decimal TotalIngresos
        {
            get { return IngresosVentas + OtrosIngresos; }
        }

        public decimal Saldo
        {
            get { return TotalIngresos - TotalEgresos; }
        }
    }
}