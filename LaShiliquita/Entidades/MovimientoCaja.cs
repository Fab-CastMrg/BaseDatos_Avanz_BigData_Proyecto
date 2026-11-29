using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaShiliquita.Entidades
{
    // Un ingreso o un egreso de caja. Sirve para listar el historial y para registrar movimientos manuales.
    public class MovimientoCaja
    {
        public bool EsIngreso { get; set; }
        public int IdMovimiento { get; set; }
        public DateTime Fecha { get; set; }
        public int IdTipoMovimiento { get; set; }
        public string TipoMovimiento { get; set; }
        public string Concepto { get; set; }
        public string Observacion { get; set; }
        public decimal Monto { get; set; }          // siempre positivo; EsIngreso indica si suma o resta
        public string Usuario { get; set; }
        public string Origen { get; set; }          // Venta, Pedido, Compra o Manual

        // Solo para registrar: la sede (la pantalla la llena) y el usuario/caja (los completa CajaNegocio)
        public int IdPunto { get; set; }
        public int IdCaja { get; set; }
        public int IdUsuario { get; set; }
    }
}