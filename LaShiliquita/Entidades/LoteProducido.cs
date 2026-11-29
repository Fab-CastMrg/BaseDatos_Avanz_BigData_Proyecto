using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaShiliquita.Entidades
{
    // Una fila del historial de produccion (un lote)
    public class LoteProducido
    {
        public int IdLote { get; set; }
        public int IdProducto { get; set; }
        public string Producto { get; set; }
        public string CodigoLote { get; set; }
        public DateTime? FechaProduccion { get; set; }
        public DateTime? FechaVencimiento { get; set; }
        public decimal CantidadProducida { get; set; }
        public string Observaciones { get; set; }
        public string Usuario { get; set; }    // "" si el lote no tiene usuario
        public string Sede { get; set; }       // sede destino; "" en los lotes anteriores al sistema
    }
}