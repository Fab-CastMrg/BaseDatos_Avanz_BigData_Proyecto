using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using LaShiliquita.Entidades;
using LaShiliquita.Utilidades;

namespace LaShiliquita.Datos
{
    public class DashboardDatos
    {
        private decimal Dec(object valor)
        {
            if (valor == null || valor == DBNull.Value)
            {
                return 0;
            }
            return Convert.ToDecimal(valor);
        }

        // Cifras de hoy (segun la fecha del servidor) y de stock de productos de una sede.
        // idCaja = 0 si no hay que calcular los ingresos. umbral = minimo que se usa cuando un producto no tiene stock_minimo.
        public ResumenDashboard ObtenerResumen(int idPunto, int idCaja, decimal umbral)
        {
            ResumenDashboard resumen = new ResumenDashboard();

            using (SqlConnection cn = Conexion.ObtenerConexion())
            {
                cn.Open();

                string sqlVentas =
                    "SELECT COUNT(*) AS cantidad, ISNULL(SUM(total), 0) AS monto FROM ventas " +
                    "WHERE id_punto = @punto AND fecha_venta >= CAST(GETDATE() AS DATE) " +
                    "AND fecha_venta < DATEADD(DAY, 1, CAST(GETDATE() AS DATE))";

                SqlCommand cmdVentas = new SqlCommand(sqlVentas, cn);
                cmdVentas.Parameters.AddWithValue("@punto", idPunto);

                using (SqlDataReader dr = cmdVentas.ExecuteReader())
                {
                    if (dr.Read())
                    {
                        resumen.VentasHoyCantidad = Convert.ToInt32(dr["cantidad"]);
                        resumen.VentasHoyMonto = Dec(dr["monto"]);
                    }
                }

                if (idCaja > 0)
                {
                    string sqlIngresos =
                        "SELECT ISNULL(SUM(monto), 0) FROM ingresos " +
                        "WHERE id_caja = @caja AND fecha_ingreso >= CAST(GETDATE() AS DATE) " +
                        "AND fecha_ingreso < DATEADD(DAY, 1, CAST(GETDATE() AS DATE))";

                    SqlCommand cmdIngresos = new SqlCommand(sqlIngresos, cn);
                    cmdIngresos.Parameters.AddWithValue("@caja", idCaja);
                    resumen.IngresosHoy = Dec(cmdIngresos.ExecuteScalar());
                }

                // Solo productos que tienen inventario en esa sede; stock = suma de todos sus lotes
                string sqlProductos =
                    "SELECT COUNT(CASE WHEN t.stock > 0 THEN 1 END) AS disponibles, " +
                    "COUNT(CASE WHEN t.stock < t.minimo THEN 1 END) AS bajos " +
                    "FROM (SELECT p.id_producto, SUM(i.cantidad) AS stock, ISNULL(p.stock_minimo, @umbral) AS minimo " +
                    "      FROM productos p INNER JOIN inventario i ON i.id_producto = p.id_producto AND i.id_punto = @punto " +
                    "      GROUP BY p.id_producto, p.stock_minimo) t";

                SqlCommand cmdProductos = new SqlCommand(sqlProductos, cn);
                cmdProductos.Parameters.AddWithValue("@punto", idPunto);
                cmdProductos.Parameters.AddWithValue("@umbral", umbral);

                using (SqlDataReader dr = cmdProductos.ExecuteReader())
                {
                    if (dr.Read())
                    {
                        resumen.ProductosDisponibles = Convert.ToInt32(dr["disponibles"]);
                        resumen.ProductosStockBajo = Convert.ToInt32(dr["bajos"]);
                    }
                }
            }

            return resumen;
        }

        // Ventas de cada uno de los ultimos "dias" dias (incluido hoy), con los dias sin ventas en cero
        public List<VentaDiaria> ListarVentasDiarias(int idPunto, int dias)
        {
            List<VentaDiaria> lista = new List<VentaDiaria>();

            using (SqlConnection cn = Conexion.ObtenerConexion())
            {
                cn.Open();

                SqlCommand cmdHoy = new SqlCommand("SELECT CAST(GETDATE() AS DATE)", cn);
                DateTime hoy = Convert.ToDateTime(cmdHoy.ExecuteScalar()).Date;
                DateTime primero = hoy.AddDays(-(dias - 1));

                string sql =
                    "SELECT CAST(fecha_venta AS DATE) AS dia, COUNT(*) AS cantidad, SUM(total) AS monto FROM ventas " +
                    "WHERE id_punto = @punto AND fecha_venta >= @desde AND fecha_venta < @hasta " +
                    "GROUP BY CAST(fecha_venta AS DATE)";

                SqlCommand cmd = new SqlCommand(sql, cn);
                cmd.Parameters.AddWithValue("@punto", idPunto);
                cmd.Parameters.AddWithValue("@desde", primero);
                cmd.Parameters.AddWithValue("@hasta", hoy.AddDays(1));

                Dictionary<DateTime, VentaDiaria> porDia = new Dictionary<DateTime, VentaDiaria>();

                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {
                        VentaDiaria v = new VentaDiaria();
                        v.Fecha = Convert.ToDateTime(dr["dia"]).Date;
                        v.Cantidad = Convert.ToInt32(dr["cantidad"]);
                        v.Total = Dec(dr["monto"]);
                        porDia[v.Fecha] = v;
                    }
                }

                for (int i = 0; i < dias; i++)
                {
                    DateTime dia = primero.AddDays(i);
                    VentaDiaria v;

                    if (!porDia.TryGetValue(dia, out v))
                    {
                        v = new VentaDiaria();
                        v.Fecha = dia;
                    }
                    lista.Add(v);
                }
            }

            return lista;
        }

        // Ventas de los ultimos "dias" dias repartidas por metodo de pago (solo los que tienen monto)
        public List<PuntoGrafico> ListarVentasPorMetodo(int idPunto, int dias)
        {
            Dictionary<string, decimal> acumulado = new Dictionary<string, decimal>();

            using (SqlConnection cn = Conexion.ObtenerConexion())
            {
                string sql =
                    "SELECT p.metodo_pago, SUM(p.monto) AS total FROM pagos p " +
                    "INNER JOIN ventas v ON v.id_venta = p.id_venta " +
                    "WHERE v.id_punto = @punto AND v.fecha_venta >= DATEADD(DAY, -(@dias - 1), CAST(GETDATE() AS DATE)) " +
                    "GROUP BY p.metodo_pago";

                SqlCommand cmd = new SqlCommand(sql, cn);
                cmd.Parameters.AddWithValue("@punto", idPunto);
                cmd.Parameters.AddWithValue("@dias", dias);
                cn.Open();

                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {
                        string nombre = MetodoPago.Normalizar(dr["metodo_pago"].ToString());
                        decimal total = Dec(dr["total"]);

                        if (acumulado.ContainsKey(nombre))
                        {
                            acumulado[nombre] += total;
                        }
                        else
                        {
                            acumulado[nombre] = total;
                        }
                    }
                }
            }

            // En el orden fijo del sistema
            List<PuntoGrafico> lista = new List<PuntoGrafico>();

            foreach (string nombre in MetodoPago.Todos)
            {
                decimal valor;
                if (acumulado.TryGetValue(nombre, out valor) && valor > 0)
                {
                    PuntoGrafico punto = new PuntoGrafico();
                    punto.Etiqueta = nombre;
                    punto.Valor = valor;
                    lista.Add(punto);
                }
            }

            return lista;
        }

        // Ventas de los ultimos "dias" dias repartidas por categoria de producto (de mayor a menor)
        public List<PuntoGrafico> ListarVentasPorCategoria(int idPunto, int dias)
        {
            List<PuntoGrafico> lista = new List<PuntoGrafico>();

            using (SqlConnection cn = Conexion.ObtenerConexion())
            {
                string sql =
                    "SELECT ISNULL(c.nombre, 'Sin categoría') AS categoria, SUM(d.subtotal) AS total " +
                    "FROM detalle_venta d " +
                    "INNER JOIN ventas v ON v.id_venta = d.id_venta " +
                    "INNER JOIN productos pr ON pr.id_producto = d.id_producto " +
                    "LEFT JOIN categorias_producto c ON c.id_categoria = pr.id_categoria " +
                    "WHERE v.id_punto = @punto AND v.fecha_venta >= DATEADD(DAY, -(@dias - 1), CAST(GETDATE() AS DATE)) " +
                    "GROUP BY c.nombre ORDER BY SUM(d.subtotal) DESC";

                SqlCommand cmd = new SqlCommand(sql, cn);
                cmd.Parameters.AddWithValue("@punto", idPunto);
                cmd.Parameters.AddWithValue("@dias", dias);
                cn.Open();

                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {
                        decimal total = Dec(dr["total"]);
                        if (total > 0)
                        {
                            PuntoGrafico punto = new PuntoGrafico();
                            punto.Etiqueta = dr["categoria"].ToString();
                            punto.Valor = total;
                            lista.Add(punto);
                        }
                    }
                }
            }

            return lista;
        }

        // Ultimos movimientos (ingresos y egresos) de una caja, del mas reciente al mas antiguo
        public List<MovimientoCaja> ListarMovimientosRecientes(int idCaja, int cantidad)
        {
            List<MovimientoCaja> lista = new List<MovimientoCaja>();

            using (SqlConnection cn = Conexion.ObtenerConexion())
            {
                string sql =
                    "SELECT TOP (@cantidad) m.* FROM (" +
                    " SELECT 1 AS es_ingreso, i.id_ingreso AS id_mov, i.fecha_ingreso AS fecha, i.concepto, i.monto " +
                    " FROM ingresos i WHERE i.id_caja = @caja " +
                    " UNION ALL " +
                    " SELECT 0, e.id_egreso, e.fecha_egreso, e.concepto, e.monto " +
                    " FROM egresos e WHERE e.id_caja = @caja " +
                    ") m ORDER BY m.fecha DESC, m.es_ingreso DESC, m.id_mov DESC";

                SqlCommand cmd = new SqlCommand(sql, cn);
                cmd.Parameters.AddWithValue("@caja", idCaja);
                cmd.Parameters.AddWithValue("@cantidad", cantidad);
                cn.Open();

                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {
                        MovimientoCaja m = new MovimientoCaja();
                        m.EsIngreso = Convert.ToInt32(dr["es_ingreso"]) == 1;
                        m.IdMovimiento = Convert.ToInt32(dr["id_mov"]);
                        m.Fecha = Convert.ToDateTime(dr["fecha"]);
                        m.Concepto = dr["concepto"].ToString();
                        m.Monto = Convert.ToDecimal(dr["monto"]);
                        lista.Add(m);
                    }
                }
            }

            return lista;
        }
    }
}