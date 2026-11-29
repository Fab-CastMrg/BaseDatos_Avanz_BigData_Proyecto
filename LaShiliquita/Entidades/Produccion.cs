using System;
using System.Collections.Generic;

namespace LaShiliquita.Entidades
{
    // Datos de una produccion que se va a registrar: crea un lote, suma al inventario de una sede
    // y descuenta la materia prima consumida
    public class Produccion
    {
        public int IdProducto { get; set; }
        public int IdPunto { get; set; }                 // sede destino del producto terminado
        public string CodigoLote { get; set; }
        public DateTime FechaProduccion { get; set; }
        public DateTime FechaVencimiento { get; set; }
        public decimal Cantidad { get; set; }            // unidades producidas (enteras)
        public string Observaciones { get; set; }
        public int IdUsuario { get; set; }               // lo completa ProduccionNegocio con la sesion

        public List<ConsumoMateria> Consumos { get; set; }

        public Produccion()
        {
            Consumos = new List<ConsumoMateria>();
        }
    }
}