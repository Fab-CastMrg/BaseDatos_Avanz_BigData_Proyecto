using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaShiliquita.Entidades
{
    // Ventas de un dia (para el grafico de ultimos dias)
    public class VentaDiaria
    {
        public DateTime Fecha { get; set; }
        public int Cantidad { get; set; }     // numero de ventas
        public decimal Total { get; set; }    // suma de ventas.total
    }
}