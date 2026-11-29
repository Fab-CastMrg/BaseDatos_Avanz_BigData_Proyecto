using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaShiliquita.Entidades
{
    // Un tipo de movimiento de caja (tabla tipos_movimiento): Venta, Pedido, Gasto operativo, etc.
    public class TipoMovimiento
    {
        public int IdTipoMovimiento { get; set; }
        public string Nombre { get; set; }
    }
}