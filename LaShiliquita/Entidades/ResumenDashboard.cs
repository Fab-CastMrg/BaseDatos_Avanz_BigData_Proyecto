using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaShiliquita.Entidades
{
    // Cifras de las tarjetas del dashboard para una sede
    public class ResumenDashboard
    {
        public int VentasHoyCantidad { get; set; }
        public decimal VentasHoyMonto { get; set; }

        public bool VerIngresos { get; set; }          // true si el rol tiene acceso a Caja
        public decimal IngresosHoy { get; set; }

        public int ProductosDisponibles { get; set; }  // productos de la sede con stock mayor que cero
        public int ProductosStockBajo { get; set; }    // productos de la sede con stock menor que su minimo

        public bool VerMaterias { get; set; }          // true si el rol tiene acceso a Materia prima
        public int MateriasStockBajo { get; set; }
    }
}