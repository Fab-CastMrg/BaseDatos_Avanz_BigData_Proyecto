using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaShiliquita.Entidades
{
    // Cierre y arqueo de una caja. Se usa como vista previa (antes de guardar) y como registro guardado.
    public class CierreCaja
    {
        public int IdCierre { get; set; }
        public int IdCaja { get; set; }
        public int IdPunto { get; set; }              // sede de la caja (la pantalla la llena al cerrar)
        public string Sede { get; set; }
        public int IdUsuario { get; set; }
        public string Usuario { get; set; }

        public DateTime FechaDesde { get; set; }      // inicio del periodo (no incluido)
        public DateTime FechaCierre { get; set; }     // fin del periodo (incluido)

        public decimal SaldoInicial { get; set; }
        public decimal TotalEfectivo { get; set; }
        public decimal TotalYape { get; set; }
        public decimal TotalPlin { get; set; }
        public decimal TotalTarjeta { get; set; }
        public decimal OtrosIngresos { get; set; }
        public decimal TotalEgresos { get; set; }
        public decimal MontoContado { get; set; }
        public string Observaciones { get; set; }

        // true si la caja aun no tiene ningun cierre: el saldo inicial y la fecha de inicio se pueden indicar a mano
        public bool EsPrimerCierre { get; set; }

        // Solo el efectivo (y los otros ingresos) entran a la caja fisica; Yape, Plin y tarjeta se informan aparte
        public decimal SaldoEsperado
        {
            get { return SaldoInicial + TotalEfectivo + OtrosIngresos - TotalEgresos; }
        }

        public decimal Diferencia
        {
            get { return MontoContado - SaldoEsperado; }
        }

        public decimal TotalDigital
        {
            get { return TotalYape + TotalPlin + TotalTarjeta; }
        }
    }
}