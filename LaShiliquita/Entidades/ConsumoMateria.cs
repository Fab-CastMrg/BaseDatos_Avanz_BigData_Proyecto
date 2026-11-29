using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaShiliquita.Entidades
{
    // Materia prima consumida (o por consumir) en una produccion
    public class ConsumoMateria
    {
        public int IdMateriaPrima { get; set; }
        public string MateriaPrima { get; set; }
        public string UnidadMedida { get; set; }
        public decimal Cantidad { get; set; }          // siempre positiva; al guardar se registra como movimiento negativo
        public decimal StockDisponible { get; set; }   // solo para mostrar en pantalla
    }
}