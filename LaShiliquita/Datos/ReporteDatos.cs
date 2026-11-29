using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using LaShiliquita.Entidades;

namespace LaShiliquita.Datos
{
    // Consultas agregadas para los reportes. Cada metodo devuelve filas de valores ya tipados (object[]):
    // el orden de las columnas esta indicado en cada metodo. ReporteNegocio las convierte en texto.
    // Las listas de sedes/cajas se reciben como arreglos de enteros y se insertan en IN (...): son ids del programa.
    public class ReporteDatos
    {
        private decimal Dec(object valor)
        {
            if (valor == null || valor == DBNull.Value)
            {
                return 0;
            }
            return Convert.ToDecimal(valor);
        }

        // "1,2" (o "0" si no hay ids, para que el IN nunca quede vacio)
        private string Lista(int[] ids)
        {
            if (ids == null || ids.Length == 0)
            {
                return "0";
            }
            return string.Join(",", ids);
        }

        private List<object[]> Leer(string sql, int[] idsPunto, int[] idsCaja, DateTime desde, DateTime hasta, int n)
        {
            List<object[]> filas = new List<object[]>();

            using (SqlConnection cn = Conexion.ObtenerConexion())
            {
                SqlCommand cmd = new SqlCommand(sql, cn);
                cmd.CommandTimeout = 60;
                cmd.Parameters.AddWithValue("@desde", desde.Date);
                cmd.Parameters.AddWithValue("@hasta", hasta.Date.AddDays(1));
                cmd.Parameters.AddWithValue("@n", n);
                cn.Open();

                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {
                        object[] fila = new object[dr.FieldCount];
                        dr.GetValues(fila);
                        filas.Add(fila);
                    }
                }
            }

            return filas;
        }

        // Ventas agrupadas por dia, semana (empieza el lunes) o mes. agrupacion: 0 = dia, 1 = semana, 2 = mes.
        // Columnas: DateTime inicio del periodo, int cantidad de ventas, decimal total.
        public List<object[]> VentasPorPeriodo(int[] idsPunto, DateTime desde, DateTime hasta, int agrupacion)
        {
            string periodo;

            if (agrupacion == 1)
            {
                // El 01/01/1900 fue lunes: DATEDIFF(DAY, 0, fecha) % 7 = dias desde el lunes (no depende de DATEFIRST)
                periodo = "DATEADD(DAY, -(DATEDIFF(DAY, 0, fecha_venta) % 7), CAST(fecha_venta AS DATE))";
            }
            else if (agrupacion == 2)
            {
                periodo = "DATEFROMPARTS(YEAR(fecha_venta), MONTH(fecha_venta), 1)";
            }
            else
            {
                periodo = "CAST(fecha_venta AS DATE)";
            }

            string sql =
                "SELECT t.periodo, COUNT(*) AS cantidad, SUM(t.total) AS total FROM (" +
                " SELECT " + periodo + " AS periodo, total FROM ventas " +
                " WHERE id_punto IN (" + Lista(idsPunto) + ") AND fecha_venta >= @desde AND fecha_venta < @hasta" +
                ") t GROUP BY t.periodo ORDER BY t.periodo";

            List<object[]> crudas = Leer(sql, idsPunto, null, desde, hasta, 0);
            List<object[]> filas = new List<object[]>();

            foreach (object[] f in crudas)
            {
                filas.Add(new object[] { Convert.ToDateTime(f[0]), Convert.ToInt32(f[1]), Dec(f[2]) });
            }
            return filas;
        }

        // Productos por unidades vendidas. ascendente = true: los menos vendidos (incluye los que no vendieron).
        // Columnas: string producto, decimal unidades, decimal monto.
        public List<object[]> ProductosVendidos(int[] idsPunto, DateTime desde, DateTime hasta, bool ascendente, int cuantos)
        {
            string sql =
                "SELECT TOP (@n) p.nombre, ISNULL(SUM(d.cantidad), 0) AS unidades, ISNULL(SUM(d.subtotal), 0) AS monto " +
                "FROM productos p LEFT JOIN (detalle_venta d INNER JOIN ventas v ON v.id_venta = d.id_venta " +
                "AND v.id_punto IN (" + Lista(idsPunto) + ") AND v.fecha_venta >= @desde AND v.fecha_venta < @hasta) " +
                "ON d.id_producto = p.id_producto " +
                "GROUP BY p.id_producto, p.nombre " +
                (ascendente ? "" : "HAVING ISNULL(SUM(d.cantidad), 0) > 0 ") +
                "ORDER BY ISNULL(SUM(d.cantidad), 0) " + (ascendente ? "ASC" : "DESC") + ", p.nombre";

            List<object[]> crudas = Leer(sql, idsPunto, null, desde, hasta, cuantos);
            List<object[]> filas = new List<object[]>();

            foreach (object[] f in crudas)
            {
                filas.Add(new object[] { f[0].ToString(), Dec(f[1]), Dec(f[2]) });
            }
            return filas;
        }

        // Stock de productos por sede (suma de lotes). Solo productos con inventario en la sede.
        // Columnas: string sede, string producto, string categoria, decimal stock, decimal? minimo (null si no tiene).
        public List<object[]> InventarioPorSede(int[] idsPunto)
        {
            string sql =
                "SELECT pa.nombre AS sede, p.nombre AS producto, ISNULL(c.nombre, 'Sin categoría') AS categoria, " +
                "SUM(i.cantidad) AS stock, p.stock_minimo AS minimo " +
                "FROM inventario i " +
                "INNER JOIN productos p ON p.id_producto = i.id_producto " +
                "INNER JOIN puntos_abastecimiento pa ON pa.id_punto = i.id_punto " +
                "LEFT JOIN categorias_producto c ON c.id_categoria = p.id_categoria " +
                "WHERE i.id_punto IN (" + Lista(idsPunto) + ") " +
                "GROUP BY pa.nombre, p.id_producto, p.nombre, c.nombre, p.stock_minimo " +
                "ORDER BY pa.nombre, p.nombre";

            List<object[]> crudas = Leer(sql, idsPunto, null, DateTime.Today, DateTime.Today, 0);
            List<object[]> filas = new List<object[]>();

            foreach (object[] f in crudas)
            {
                object minimo = (f[4] == DBNull.Value) ? null : (object)Convert.ToDecimal(f[4]);
                filas.Add(new object[] { f[0].ToString(), f[1].ToString(), f[2].ToString(), Dec(f[3]), minimo });
            }
            return filas;
        }

        // Suma de ingresos o egresos de las cajas por dia. Columnas: DateTime dia, decimal total.
        public List<object[]> MovimientosPorDia(int[] idsCaja, DateTime desde, DateTime hasta, bool ingresos)
        {
            string tabla = ingresos ? "ingresos" : "egresos";
            string fecha = ingresos ? "fecha_ingreso" : "fecha_egreso";

            string sql =
                "SELECT CAST(" + fecha + " AS DATE) AS dia, SUM(monto) AS total FROM " + tabla + " " +
                "WHERE id_caja IN (" + Lista(idsCaja) + ") AND " + fecha + " >= @desde AND " + fecha + " < @hasta " +
                "GROUP BY CAST(" + fecha + " AS DATE) ORDER BY dia";

            List<object[]> crudas = Leer(sql, null, idsCaja, desde, hasta, 0);
            List<object[]> filas = new List<object[]>();

            foreach (object[] f in crudas)
            {
                filas.Add(new object[] { Convert.ToDateTime(f[0]).Date, Dec(f[1]) });
            }
            return filas;
        }

        // Produccion por producto en un rango de fechas. Columnas: string producto, int lotes, decimal unidades.
        public List<object[]> ProduccionPorProducto(DateTime desde, DateTime hasta)
        {
            string sql =
                "SELECT p.nombre, COUNT(*) AS lotes, ISNULL(SUM(l.cantidad_producida), 0) AS unidades " +
                "FROM lotes l INNER JOIN productos p ON p.id_producto = l.id_producto " +
                "WHERE l.fecha_produccion >= @desde AND l.fecha_produccion < @hasta " +
                "GROUP BY p.id_producto, p.nombre ORDER BY SUM(l.cantidad_producida) DESC, p.nombre";

            List<object[]> crudas = Leer(sql, null, null, desde, hasta, 0);
            List<object[]> filas = new List<object[]>();

            foreach (object[] f in crudas)
            {
                filas.Add(new object[] { f[0].ToString(), Convert.ToInt32(f[1]), Dec(f[2]) });
            }
            return filas;
        }

        // Ventas por sede en un rango de fechas. Columnas: int idPunto, int cantidad, decimal total.
        public List<object[]> VentasPorSede(int[] idsPunto, DateTime desde, DateTime hasta)
        {
            string sql =
                "SELECT id_punto, COUNT(*) AS cantidad, SUM(total) AS total FROM ventas " +
                "WHERE id_punto IN (" + Lista(idsPunto) + ") AND fecha_venta >= @desde AND fecha_venta < @hasta " +
                "GROUP BY id_punto";

            List<object[]> crudas = Leer(sql, idsPunto, null, desde, hasta, 0);
            List<object[]> filas = new List<object[]>();

            foreach (object[] f in crudas)
            {
                filas.Add(new object[] { Convert.ToInt32(f[0]), Convert.ToInt32(f[1]), Dec(f[2]) });
            }
            return filas;
        }

        // Total de ingresos o egresos por caja en un rango de fechas. Columnas: int idCaja, decimal total.
        public List<object[]> TotalPorCaja(int[] idsCaja, DateTime desde, DateTime hasta, bool ingresos)
        {
            string tabla = ingresos ? "ingresos" : "egresos";
            string fecha = ingresos ? "fecha_ingreso" : "fecha_egreso";

            string sql =
                "SELECT id_caja, SUM(monto) AS total FROM " + tabla + " " +
                "WHERE id_caja IN (" + Lista(idsCaja) + ") AND " + fecha + " >= @desde AND " + fecha + " < @hasta " +
                "GROUP BY id_caja";

            List<object[]> crudas = Leer(sql, null, idsCaja, desde, hasta, 0);
            List<object[]> filas = new List<object[]>();

            foreach (object[] f in crudas)
            {
                filas.Add(new object[] { Convert.ToInt32(f[0]), Dec(f[1]) });
            }
            return filas;
        }

        // Ventas por categoria de producto. Columnas: string categoria, decimal total.
        public List<object[]> VentasPorCategoria(int[] idsPunto, DateTime desde, DateTime hasta)
        {
            string sql =
                "SELECT ISNULL(c.nombre, 'Sin categoría') AS categoria, SUM(d.subtotal) AS total " +
                "FROM detalle_venta d " +
                "INNER JOIN ventas v ON v.id_venta = d.id_venta " +
                "INNER JOIN productos pr ON pr.id_producto = d.id_producto " +
                "LEFT JOIN categorias_producto c ON c.id_categoria = pr.id_categoria " +
                "WHERE v.id_punto IN (" + Lista(idsPunto) + ") AND v.fecha_venta >= @desde AND v.fecha_venta < @hasta " +
                "GROUP BY c.nombre ORDER BY SUM(d.subtotal) DESC";

            List<object[]> crudas = Leer(sql, idsPunto, null, desde, hasta, 0);
            List<object[]> filas = new List<object[]>();

            foreach (object[] f in crudas)
            {
                filas.Add(new object[] { f[0].ToString(), Dec(f[1]) });
            }
            return filas;
        }

        // Ventas por metodo de pago tal como estan escritos en la base. Columnas: string metodo, decimal total.
        public List<object[]> VentasPorMetodo(int[] idsPunto, DateTime desde, DateTime hasta)
        {
            string sql =
                "SELECT p.metodo_pago, SUM(p.monto) AS total FROM pagos p " +
                "INNER JOIN ventas v ON v.id_venta = p.id_venta " +
                "WHERE v.id_punto IN (" + Lista(idsPunto) + ") AND v.fecha_venta >= @desde AND v.fecha_venta < @hasta " +
                "GROUP BY p.metodo_pago";

            List<object[]> crudas = Leer(sql, idsPunto, null, desde, hasta, 0);
            List<object[]> filas = new List<object[]>();

            foreach (object[] f in crudas)
            {
                filas.Add(new object[] { f[0].ToString(), Dec(f[1]) });
            }
            return filas;
        }
    }
}