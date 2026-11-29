using System;
using System.Collections.Generic;
using System.Globalization;
using LaShiliquita.Datos;
using LaShiliquita.Entidades;
using LaShiliquita.Utilidades;

namespace LaShiliquita.Negocio
{
    public class ReporteNegocio
    {
        // Indices de los reportes (el mismo orden que el arreglo Nombres)
        public const int VentasPorPeriodo = 0;
        public const int ProductosMasVendidos = 1;
        public const int ProductosMenosVendidos = 2;
        public const int VentasPorCategoria = 3;
        public const int VentasPorMetodoPago = 4;
        public const int IngresosYEgresos = 5;
        public const int InventarioActual = 6;
        public const int StockBajo = 7;
        public const int Produccion = 8;
        public const int RendimientoPorSede = 9;

        public static readonly string[] Nombres = new string[]
        {
            "Ventas por periodo (día, semana o mes)",
            "Productos más vendidos",
            "Productos menos vendidos",
            "Ventas por categoría de producto",
            "Ventas por método de pago",
            "Ingresos y egresos de caja por día",
            "Inventario actual por sede",
            "Productos y materias primas con stock bajo",
            "Producción por producto",
            "Rendimiento por sede"
        };

        public static readonly string[] Agrupaciones = new string[] { "Por día", "Por semana", "Por mes" };

        public const int CuantosProductos = 10;     // largo de los rankings de productos
        public const int MaximoDias = 1100;         // rango maximo de fechas (unos 3 años)

        private static readonly string[] Meses = new string[]
        {
            "enero", "febrero", "marzo", "abril", "mayo", "junio", "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre"
        };

        private ReporteDatos datos = new ReporteDatos();
        private InventarioNegocio inventarioNegocio = new InventarioNegocio();
        private MateriaPrimaNegocio materiaNegocio = new MateriaPrimaNegocio();

        // Gerente y Administrador (ver Sesion.TieneAcceso)
        public bool TieneAcceso()
        {
            return Sesion.TieneAcceso("Reportes");
        }

        public List<Sede> ObtenerSedesDisponibles()
        {
            if (!TieneAcceso())
            {
                return new List<Sede>();
            }
            return inventarioNegocio.ObtenerSedesDisponibles();
        }

        // Que controles usa cada reporte (la pantalla desactiva los que no aplican)
        public bool UsaFechas(int reporte)
        {
            return reporte != InventarioActual && reporte != StockBajo;
        }

        public bool UsaSede(int reporte)
        {
            return reporte != Produccion;
        }

        public bool UsaAgrupacion(int reporte)
        {
            return reporte == VentasPorPeriodo;
        }

        // Devuelve "" si el rango es valido; si no, el mensaje del problema
        public string ValidarRango(DateTime desde, DateTime hasta)
        {
            if (desde.Date > hasta.Date)
            {
                return "La fecha inicial no puede ser mayor que la fecha final.";
            }

            if ((hasta.Date - desde.Date).TotalDays > MaximoDias)
            {
                return "El rango de fechas es demasiado grande (máximo " + MaximoDias + " días).";
            }

            return "";
        }

        // ---------- Formato ----------

        private string Dinero(decimal valor)
        {
            return valor.ToString("0.00", CultureInfo.InvariantCulture);
        }

        private string Cantidad(decimal valor)
        {
            return valor.ToString("0.##", CultureInfo.InvariantCulture);
        }

        private string Porcentaje(decimal parte, decimal total)
        {
            if (total <= 0)
            {
                return "0.0%";
            }
            return (parte / total * 100).ToString("0.0", CultureInfo.InvariantCulture) + "%";
        }

        private string Promedio(decimal total, int cantidad)
        {
            if (cantidad <= 0)
            {
                return "0.00";
            }
            return Dinero(total / cantidad);
        }

        private string Fecha(DateTime fecha)
        {
            return fecha.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        }

        // ---------- Generar un reporte ----------

        // Genera el reporte indicado. idPunto = 0 es "todas las sedes" a las que el usuario tiene acceso.
        // agrupacion: 0 = dia, 1 = semana, 2 = mes (solo cuenta en "Ventas por periodo").
        // Devuelve "" si salio bien (y el resultado en "resultado"); si no, el mensaje del problema (resultado = null).
        // Un fallo de la BD lanza SqlException: la pantalla debe capturarlo.
        public string Generar(int reporte, DateTime desde, DateTime hasta, int idPunto, int agrupacion, out ReporteResultado resultado)
        {
            resultado = null;

            if (Sesion.UsuarioActual == null || Sesion.SedeActual == null)
            {
                return "No hay una sesión activa.";
            }

            if (!TieneAcceso())
            {
                return "Tu rol no tiene permiso para ver reportes.";
            }

            if (reporte < 0 || reporte >= Nombres.Length)
            {
                return "Elige un reporte.";
            }

            if (UsaFechas(reporte))
            {
                string errorRango = ValidarRango(desde, hasta);
                if (errorRango != "")
                {
                    return errorRango;
                }
            }

            // Sedes del reporte
            List<Sede> disponibles = ObtenerSedesDisponibles();
            List<Sede> sedes = new List<Sede>();

            foreach (Sede s in disponibles)
            {
                if (idPunto == 0 || s.IdPunto == idPunto)
                {
                    sedes.Add(s);
                }
            }

            if (sedes.Count == 0)
            {
                return "No tienes acceso a esa sede.";
            }

            int[] idsPunto = new int[sedes.Count];
            int[] idsCaja = new int[sedes.Count];
            for (int i = 0; i < sedes.Count; i++)
            {
                idsPunto[i] = sedes[i].IdPunto;
                idsCaja[i] = sedes[i].IdCaja;
            }

            string nombreSede = (sedes.Count == 1) ? sedes[0].Nombre : "Todas las sedes";
            string periodo = "Del " + Fecha(desde) + " al " + Fecha(hasta);

            ReporteResultado r = new ReporteResultado();
            r.Titulo = Nombres[reporte];

            switch (reporte)
            {
                case VentasPorPeriodo:
                    ArmarVentasPorPeriodo(r, idsPunto, desde, hasta, agrupacion);
                    r.Subtitulo = periodo + " · " + nombreSede + " · " + Agrupaciones[(agrupacion < 0 || agrupacion > 2) ? 0 : agrupacion];
                    break;

                case ProductosMasVendidos:
                    ArmarProductosVendidos(r, idsPunto, desde, hasta, false);
                    r.Subtitulo = periodo + " · " + nombreSede;
                    break;

                case ProductosMenosVendidos:
                    ArmarProductosVendidos(r, idsPunto, desde, hasta, true);
                    r.Subtitulo = periodo + " · " + nombreSede;
                    break;

                case VentasPorCategoria:
                    ArmarVentasPorCategoria(r, idsPunto, desde, hasta);
                    r.Subtitulo = periodo + " · " + nombreSede;
                    break;

                case VentasPorMetodoPago:
                    ArmarVentasPorMetodo(r, idsPunto, desde, hasta);
                    r.Subtitulo = periodo + " · " + nombreSede;
                    break;

                case IngresosYEgresos:
                    ArmarIngresosYEgresos(r, idsCaja, desde, hasta);
                    r.Subtitulo = periodo + " · " + nombreSede;
                    break;

                case InventarioActual:
                    ArmarInventario(r, idsPunto);
                    r.Subtitulo = "Stock a la fecha · " + nombreSede;
                    break;

                case StockBajo:
                    ArmarStockBajo(r, idsPunto);
                    r.Subtitulo = "Stock a la fecha · " + nombreSede;
                    break;

                case Produccion:
                    ArmarProduccion(r, desde, hasta);
                    r.Subtitulo = periodo + " · Toda la empresa";
                    break;

                case RendimientoPorSede:
                    ArmarRendimiento(r, sedes, idsPunto, idsCaja, desde, hasta);
                    r.Subtitulo = periodo + " · " + nombreSede;
                    break;
            }

            resultado = r;
            return "";
        }

        // ---------- Reportes ----------

        private string EtiquetaPeriodo(DateTime inicio, int agrupacion)
        {
            if (agrupacion == 1)
            {
                DateTime fin = inicio.AddDays(6);
                return Fecha(inicio) + " al " + Fecha(fin);
            }

            if (agrupacion == 2)
            {
                return Meses[inicio.Month - 1] + " " + inicio.Year;
            }

            return Fecha(inicio);
        }

        private void ArmarVentasPorPeriodo(ReporteResultado r, int[] idsPunto, DateTime desde, DateTime hasta, int agrupacion)
        {
            if (agrupacion < 0 || agrupacion > 2)
            {
                agrupacion = 0;
            }

            List<object[]> filas = datos.VentasPorPeriodo(idsPunto, desde, hasta, agrupacion);

            r.AgregarColumna(agrupacion == 1 ? "Semana (lunes a domingo)" : (agrupacion == 2 ? "Mes" : "Día"), false);
            r.AgregarColumna("N° de ventas", true);
            r.AgregarColumna("Total (S/)", true);
            r.AgregarColumna("Ticket promedio (S/)", true);

            int totalVentas = 0;
            decimal totalMonto = 0;

            foreach (object[] f in filas)
            {
                string etiqueta = EtiquetaPeriodo((DateTime)f[0], agrupacion);
                int cantidad = (int)f[1];
                decimal monto = (decimal)f[2];

                r.Filas.Add(new string[] { etiqueta, cantidad.ToString(CultureInfo.InvariantCulture), Dinero(monto), Promedio(monto, cantidad) });
                r.AgregarPunto(etiqueta, monto);

                totalVentas += cantidad;
                totalMonto += monto;
            }

            r.Totales = new string[] { "Total", totalVentas.ToString(CultureInfo.InvariantCulture), Dinero(totalMonto), Promedio(totalMonto, totalVentas) };

            r.TipoGrafico = (filas.Count <= 31) ? ReporteResultado.GraficoBarras : ReporteResultado.GraficoLinea;
            r.TituloGrafico = "Ventas (S/)";
        }

        private void ArmarProductosVendidos(ReporteResultado r, int[] idsPunto, DateTime desde, DateTime hasta, bool ascendente)
        {
            List<object[]> filas = datos.ProductosVendidos(idsPunto, desde, hasta, ascendente, CuantosProductos);

            r.AgregarColumna("Producto", false);
            r.AgregarColumna("Unidades vendidas", true);
            r.AgregarColumna("Ventas (S/)", true);

            foreach (object[] f in filas)
            {
                string producto = (string)f[0];
                decimal unidades = (decimal)f[1];
                decimal monto = (decimal)f[2];

                r.Filas.Add(new string[] { producto, Cantidad(unidades), Dinero(monto) });
                r.AgregarPunto(producto, unidades);
            }

            r.TipoGrafico = ReporteResultado.GraficoBarras;
            r.TituloGrafico = "Unidades vendidas";
            r.Nota = ascendente
                ? "Los " + CuantosProductos + " productos con menos unidades vendidas; incluye los que no vendieron nada en el periodo."
                : "Los " + CuantosProductos + " productos con más unidades vendidas en el periodo.";
        }

        private void ArmarVentasPorCategoria(ReporteResultado r, int[] idsPunto, DateTime desde, DateTime hasta)
        {
            List<object[]> filas = datos.VentasPorCategoria(idsPunto, desde, hasta);

            decimal total = 0;
            foreach (object[] f in filas)
            {
                total += (decimal)f[1];
            }

            r.AgregarColumna("Categoría", false);
            r.AgregarColumna("Ventas (S/)", true);
            r.AgregarColumna("Participación", true);

            foreach (object[] f in filas)
            {
                string categoria = (string)f[0];
                decimal monto = (decimal)f[1];

                r.Filas.Add(new string[] { categoria, Dinero(monto), Porcentaje(monto, total) });
                r.AgregarPunto(categoria, monto);
            }

            r.Totales = new string[] { "Total", Dinero(total), (total > 0) ? "100.0%" : "0.0%" };
            r.TipoGrafico = ReporteResultado.GraficoPastel;
            r.TituloGrafico = "Participación por categoría";
            r.Nota = "Suma de los importes de cada producto vendido (antes de descuentos por venta).";
        }

        private void ArmarVentasPorMetodo(ReporteResultado r, int[] idsPunto, DateTime desde, DateTime hasta)
        {
            List<object[]> filas = datos.VentasPorMetodo(idsPunto, desde, hasta);

            // Se juntan las variantes de texto de un mismo metodo
            Dictionary<string, decimal> acumulado = new Dictionary<string, decimal>();
            decimal total = 0;

            foreach (object[] f in filas)
            {
                string metodo = MetodoPago.Normalizar((string)f[0]);
                decimal monto = (decimal)f[1];

                if (acumulado.ContainsKey(metodo))
                {
                    acumulado[metodo] += monto;
                }
                else
                {
                    acumulado[metodo] = monto;
                }
                total += monto;
            }

            r.AgregarColumna("Método de pago", false);
            r.AgregarColumna("Ventas (S/)", true);
            r.AgregarColumna("Participación", true);

            foreach (string metodo in MetodoPago.Todos)
            {
                decimal monto;
                if (acumulado.TryGetValue(metodo, out monto) && monto > 0)
                {
                    r.Filas.Add(new string[] { metodo, Dinero(monto), Porcentaje(monto, total) });
                    r.AgregarPunto(metodo, monto);
                }
            }

            r.Totales = new string[] { "Total", Dinero(total), (total > 0) ? "100.0%" : "0.0%" };
            r.TipoGrafico = ReporteResultado.GraficoDona;
            r.TituloGrafico = "Participación por método de pago";
        }

        private void ArmarIngresosYEgresos(ReporteResultado r, int[] idsCaja, DateTime desde, DateTime hasta)
        {
            List<object[]> ingresos = datos.MovimientosPorDia(idsCaja, desde, hasta, true);
            List<object[]> egresos = datos.MovimientosPorDia(idsCaja, desde, hasta, false);

            // dia -> {ingresos, egresos}
            SortedDictionary<DateTime, decimal[]> porDia = new SortedDictionary<DateTime, decimal[]>();

            foreach (object[] f in ingresos)
            {
                DateTime dia = (DateTime)f[0];
                if (!porDia.ContainsKey(dia))
                {
                    porDia[dia] = new decimal[2];
                }
                porDia[dia][0] += (decimal)f[1];
            }

            foreach (object[] f in egresos)
            {
                DateTime dia = (DateTime)f[0];
                if (!porDia.ContainsKey(dia))
                {
                    porDia[dia] = new decimal[2];
                }
                porDia[dia][1] += (decimal)f[1];
            }

            r.AgregarColumna("Día", false);
            r.AgregarColumna("Ingresos (S/)", true);
            r.AgregarColumna("Egresos (S/)", true);
            r.AgregarColumna("Saldo del día (S/)", true);

            decimal totalIngresos = 0;
            decimal totalEgresos = 0;

            foreach (KeyValuePair<DateTime, decimal[]> par in porDia)
            {
                decimal ing = par.Value[0];
                decimal egr = par.Value[1];

                r.Filas.Add(new string[] { Fecha(par.Key), Dinero(ing), Dinero(egr), Dinero(ing - egr) });

                totalIngresos += ing;
                totalEgresos += egr;
            }

            r.Totales = new string[] { "Total", Dinero(totalIngresos), Dinero(totalEgresos), Dinero(totalIngresos - totalEgresos) };

            r.AgregarPunto("Ingresos", totalIngresos);
            r.AgregarPunto("Egresos", totalEgresos);
            r.TipoGrafico = ReporteResultado.GraficoBarras;
            r.TituloGrafico = "Ingresos y egresos del periodo (S/)";
            r.Nota = "Solo aparecen los días con movimientos. Incluye ventas, compras y movimientos manuales.";
        }

        private void ArmarInventario(ReporteResultado r, int[] idsPunto)
        {
            List<object[]> filas = datos.InventarioPorSede(idsPunto);

            r.AgregarColumna("Sede", false);
            r.AgregarColumna("Producto", false);
            r.AgregarColumna("Categoría", false);
            r.AgregarColumna("Stock", true);
            r.AgregarColumna("Mínimo", true);
            r.AgregarColumna("Estado", false);

            int bajos = 0;

            foreach (object[] f in filas)
            {
                decimal stock = (decimal)f[3];
                bool tieneMinimo = (f[4] != null);
                decimal minimo = tieneMinimo ? (decimal)f[4] : DashboardNegocio.UmbralStockProducto;
                bool bajo = stock < minimo;

                if (bajo)
                {
                    bajos++;
                }

                r.Filas.Add(new string[] { (string)f[0], (string)f[1], (string)f[2], Cantidad(stock),
                                           tieneMinimo ? Cantidad(minimo) : "-", bajo ? "Stock bajo" : "" });
            }

            r.Nota = filas.Count + " producto(s) en inventario, " + bajos + " con stock bajo. Los productos sin mínimo propio se evalúan contra " +
                     Cantidad(DashboardNegocio.UmbralStockProducto) + " unidades.";
        }

        private void ArmarStockBajo(ReporteResultado r, int[] idsPunto)
        {
            r.AgregarColumna("Tipo", false);
            r.AgregarColumna("Nombre", false);
            r.AgregarColumna("Sede", false);
            r.AgregarColumna("Stock", true);
            r.AgregarColumna("Mínimo", true);

            foreach (object[] f in datos.InventarioPorSede(idsPunto))
            {
                decimal stock = (decimal)f[3];
                bool tieneMinimo = (f[4] != null);
                decimal minimo = tieneMinimo ? (decimal)f[4] : DashboardNegocio.UmbralStockProducto;

                if (stock < minimo)
                {
                    r.Filas.Add(new string[] { "Producto", (string)f[1], (string)f[0], Cantidad(stock),
                                               tieneMinimo ? Cantidad(minimo) : Cantidad(minimo) + " (referencia)" });
                }
            }

            if (Sesion.TieneAcceso("MateriaPrima"))
            {
                foreach (MateriaPrima m in materiaNegocio.ListarConStock())
                {
                    if (m.EsStockBajo)
                    {
                        // El stock de materia prima es global (no por sede)
                        r.Filas.Add(new string[] { "Materia prima", m.Nombre, "Todas (global)",
                                                   Cantidad(m.StockActual) + " " + m.UnidadMedida, Cantidad(m.StockMinimo) + " " + m.UnidadMedida });
                    }
                }
            }

            r.Nota = (r.Filas.Count == 0)
                ? "No hay productos ni materias primas por debajo del mínimo."
                : r.Filas.Count + " elemento(s) por debajo del mínimo. Los productos sin mínimo propio usan " +
                  Cantidad(DashboardNegocio.UmbralStockProducto) + " unidades como referencia.";
        }

        private void ArmarProduccion(ReporteResultado r, DateTime desde, DateTime hasta)
        {
            List<object[]> filas = datos.ProduccionPorProducto(desde, hasta);

            r.AgregarColumna("Producto", false);
            r.AgregarColumna("Lotes producidos", true);
            r.AgregarColumna("Unidades producidas", true);

            int totalLotes = 0;
            decimal totalUnidades = 0;

            foreach (object[] f in filas)
            {
                string producto = (string)f[0];
                int lotes = (int)f[1];
                decimal unidades = (decimal)f[2];

                r.Filas.Add(new string[] { producto, lotes.ToString(CultureInfo.InvariantCulture), Cantidad(unidades) });
                r.AgregarPunto(producto, unidades);

                totalLotes += lotes;
                totalUnidades += unidades;
            }

            r.Totales = new string[] { "Total", totalLotes.ToString(CultureInfo.InvariantCulture), Cantidad(totalUnidades) };
            r.TipoGrafico = ReporteResultado.GraficoBarras;
            r.TituloGrafico = "Unidades producidas";
            r.Nota = "La producción no se filtra por sede: se cuentan los lotes de toda la empresa en el periodo.";
        }

        private void ArmarRendimiento(ReporteResultado r, List<Sede> sedes, int[] idsPunto, int[] idsCaja, DateTime desde, DateTime hasta)
        {
            Dictionary<int, int> cantidadPorSede = new Dictionary<int, int>();
            Dictionary<int, decimal> ventasPorSede = new Dictionary<int, decimal>();
            Dictionary<int, decimal> ingresosPorCaja = new Dictionary<int, decimal>();
            Dictionary<int, decimal> egresosPorCaja = new Dictionary<int, decimal>();

            foreach (object[] f in datos.VentasPorSede(idsPunto, desde, hasta))
            {
                cantidadPorSede[(int)f[0]] = (int)f[1];
                ventasPorSede[(int)f[0]] = (decimal)f[2];
            }

            foreach (object[] f in datos.TotalPorCaja(idsCaja, desde, hasta, true))
            {
                ingresosPorCaja[(int)f[0]] = (decimal)f[1];
            }

            foreach (object[] f in datos.TotalPorCaja(idsCaja, desde, hasta, false))
            {
                egresosPorCaja[(int)f[0]] = (decimal)f[1];
            }

            r.AgregarColumna("Sede", false);
            r.AgregarColumna("N° de ventas", true);
            r.AgregarColumna("Ventas (S/)", true);
            r.AgregarColumna("Ticket promedio (S/)", true);
            r.AgregarColumna("Ingresos de caja (S/)", true);
            r.AgregarColumna("Egresos de caja (S/)", true);
            r.AgregarColumna("Saldo de caja (S/)", true);

            int totalCantidad = 0;
            decimal totalVentas = 0;
            decimal totalIngresos = 0;
            decimal totalEgresos = 0;

            foreach (Sede sede in sedes)
            {
                int cantidad = 0;
                decimal ventas = 0;
                decimal ingresos = 0;
                decimal egresos = 0;

                cantidadPorSede.TryGetValue(sede.IdPunto, out cantidad);
                ventasPorSede.TryGetValue(sede.IdPunto, out ventas);
                ingresosPorCaja.TryGetValue(sede.IdCaja, out ingresos);
                egresosPorCaja.TryGetValue(sede.IdCaja, out egresos);

                r.Filas.Add(new string[] { sede.Nombre, cantidad.ToString(CultureInfo.InvariantCulture), Dinero(ventas), Promedio(ventas, cantidad),
                                           Dinero(ingresos), Dinero(egresos), Dinero(ingresos - egresos) });
                r.AgregarPunto(sede.Nombre, ventas);

                totalCantidad += cantidad;
                totalVentas += ventas;
                totalIngresos += ingresos;
                totalEgresos += egresos;
            }

            r.Totales = new string[] { "Total", totalCantidad.ToString(CultureInfo.InvariantCulture), Dinero(totalVentas), Promedio(totalVentas, totalCantidad),
                                       Dinero(totalIngresos), Dinero(totalEgresos), Dinero(totalIngresos - totalEgresos) };

            r.TipoGrafico = ReporteResultado.GraficoPastel;
            r.TituloGrafico = "Participación de cada sede en las ventas";
            r.Nota = "Los ingresos y egresos de caja corresponden al mismo rango de fechas.";
        }
    }
}