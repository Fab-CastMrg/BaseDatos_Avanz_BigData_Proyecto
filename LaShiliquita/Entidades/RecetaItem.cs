using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaShiliquita.Entidades
{
    // Una linea de receta: materia prima necesaria para producir UNA unidad de un producto
    public class RecetaItem
    {
        public int IdMateriaPrima { get; set; }
        public string MateriaPrima { get; set; }
        public string UnidadMedida { get; set; }
        public decimal CantidadPorUnidad { get; set; }   // hasta 4 decimales, como en la tabla recetas
    }
}