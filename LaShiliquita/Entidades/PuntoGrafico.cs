using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaShiliquita.Entidades
{
    // Un dato de un grafico: una etiqueta y su valor (una porcion del pastel, una barra...)
    public class PuntoGrafico
    {
        public string Etiqueta { get; set; }
        public decimal Valor { get; set; }
    }
}