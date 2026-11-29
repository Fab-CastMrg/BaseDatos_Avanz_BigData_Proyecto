using System;
using System.Collections.Generic;
using LaShiliquita.Datos;
using LaShiliquita.Entidades;
using LaShiliquita.Utilidades;

namespace LaShiliquita.Negocio
{
    public class DashboardNegocio
    {
        public const int DiasGraficoVentas = 7;        // grafico de barras/linea de ventas diarias
        public const int DiasGraficosCirculares = 30;  // periodo de los graficos de pastel
        public const int CantidadMovimientos = 8;      // movimientos recientes que se listan

        // Minimo que se usa para el "stock bajo" de un producto que no tiene stock_minimo en la tabla productos
        public const decimal UmbralStockProducto = 10m;

        private DashboardDatos datos = new DashboardDatos();
        private InventarioNegocio inventarioNegocio = new InventarioNegocio();
        private MateriaPrimaNegocio materiaNegocio = new MateriaPrimaNegocio();

        // Dashboard, Ventas e Inventario estan abiertos a todos los roles (ver Sesion.TieneAcceso)
        public bool TieneAcceso()
        {
            return Sesion.TieneAcceso("Dashboard");
        }

        // Gerente y Administrador eligen la sede; los demas ven la de su sesion
        public bool PuedeElegirSede()
        {
            return inventarioNegocio.PuedeElegirSede();
        }

        public List<Sede> ObtenerSedesDisponibles()
        {
            if (!TieneAcceso())
            {
                return new List<Sede>();
            }
            return inventarioNegocio.ObtenerSedesDisponibles();
        }

        // La sede si el usuario puede verla; null si no
        private Sede BuscarSede(int idPunto)
        {
            foreach (Sede sede in ObtenerSedesDisponibles())
            {
                if (sede.IdPunto == idPunto)
                {
                    return sede;
                }
            }
            return null;
        }

        // Las tarjetas del dashboard. Los ingresos y las materias primas solo se calculan si el rol tiene acceso
        // a Caja y a Materia prima; si no, VerIngresos / VerMaterias quedan en false.
        public ResumenDashboard ObtenerResumen(int idPunto)
        {
            Sede sede = BuscarSede(idPunto);
            if (sede == null)
            {
                return new ResumenDashboard();
            }

            bool verIngresos = Sesion.TieneAcceso("Caja");
            bool verMaterias = Sesion.TieneAcceso("MateriaPrima");

            ResumenDashboard resumen = datos.ObtenerResumen(sede.IdPunto, verIngresos ? sede.IdCaja : 0, UmbralStockProducto);
            resumen.VerIngresos = verIngresos;
            resumen.VerMaterias = verMaterias;

            if (verMaterias)
            {
                // El stock de materia prima es global (no por sede)
                int bajas = 0;
                foreach (MateriaPrima m in materiaNegocio.ListarConStock())
                {
                    if (m.EsStockBajo)
                    {
                        bajas++;
                    }
                }
                resumen.MateriasStockBajo = bajas;
            }

            return resumen;
        }

        // Ventas de los ultimos 7 dias (incluido hoy), un dato por dia
        public List<VentaDiaria> ListarVentasUltimosDias(int idPunto)
        {
            Sede sede = BuscarSede(idPunto);
            if (sede == null)
            {
                return new List<VentaDiaria>();
            }
            return datos.ListarVentasDiarias(sede.IdPunto, DiasGraficoVentas);
        }

        // Pastel: ventas de los ultimos 30 dias por metodo de pago
        public List<PuntoGrafico> ListarVentasPorMetodo(int idPunto)
        {
            Sede sede = BuscarSede(idPunto);
            if (sede == null)
            {
                return new List<PuntoGrafico>();
            }
            return datos.ListarVentasPorMetodo(sede.IdPunto, DiasGraficosCirculares);
        }

        // Pastel: ventas de los ultimos 30 dias por categoria de producto
        public List<PuntoGrafico> ListarVentasPorCategoria(int idPunto)
        {
            Sede sede = BuscarSede(idPunto);
            if (sede == null)
            {
                return new List<PuntoGrafico>();
            }
            return datos.ListarVentasPorCategoria(sede.IdPunto, DiasGraficosCirculares);
        }

        // Ultimos movimientos de la caja de la sede (vacio si el rol no tiene acceso a Caja)
        public List<MovimientoCaja> ListarMovimientosRecientes(int idPunto)
        {
            Sede sede = BuscarSede(idPunto);
            if (sede == null || !Sesion.TieneAcceso("Caja"))
            {
                return new List<MovimientoCaja>();
            }
            return datos.ListarMovimientosRecientes(sede.IdCaja, CantidadMovimientos);
        }
    }
}