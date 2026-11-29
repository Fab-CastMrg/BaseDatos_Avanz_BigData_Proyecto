using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System;
using System.Collections.Generic;

namespace LaShiliquita.Entidades
{
    // Compra de materias primas a un proveedor
    public class Compra
    {
        public int IdCompra { get; set; }
        public int IdProveedor { get; set; }
        public string Proveedor { get; set; }     // razon social, solo para mostrar
        public int IdUsuario { get; set; }
        public string Usuario { get; set; }       // solo para mostrar
        public DateTime Fecha { get; set; }
        public string TipoComprobante { get; set; }
        public string NumeroComprobante { get; set; }
        public decimal Subtotal { get; set; }
        public decimal Total { get; set; }        // igual al subtotal: compras no lleva IGV aparte
        public string Observaciones { get; set; }

        public List<DetalleCompra> Detalles { get; set; }

        public Compra()
        {
            Detalles = new List<DetalleCompra>();
        }
    }
}
