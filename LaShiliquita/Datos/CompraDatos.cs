using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using LaShiliquita.Entidades;

namespace LaShiliquita.Datos
{
    public class CompraDatos
    {
        // Historial de compras entre dos fechas (ambas incluidas), de la mas reciente a la mas antigua.
        // idProveedor = 0 trae todos los proveedores. Maximo 1000 filas.
        public List<Compra> ListarCompras(DateTime desde, DateTime hasta, int idProveedor)
        {
            List<Compra> lista = new List<Compra>();

            using (SqlConnection cn = Conexion.ObtenerConexion())
            {
                string sql =
                    "SELECT TOP 1000 c.id_compra, ISNULL(c.id_proveedor, 0) AS id_proveedor, p.razon_social, " +
                    "ISNULL(c.id_usuario, 0) AS id_usuario, u.nombres, u.apellidos, c.fecha_compra, " +
                    "c.tipo_comprobante, c.numero_comprobante, ISNULL(c.subtotal, 0) AS subtotal, " +
                    "ISNULL(c.total, 0) AS total, c.observaciones " +
                    "FROM compras c " +
                    "LEFT JOIN proveedores p ON p.id_proveedor = c.id_proveedor " +
                    "LEFT JOIN usuarios u ON u.id_usuario = c.id_usuario " +
                    "WHERE c.fecha_compra >= @desde AND c.fecha_compra < @hasta " +
                    "AND (@proveedor = 0 OR c.id_proveedor = @proveedor) " +
                    "ORDER BY c.fecha_compra DESC, c.id_compra DESC";

                SqlCommand cmd = new SqlCommand(sql, cn);
                cmd.Parameters.AddWithValue("@desde", desde.Date);
                cmd.Parameters.AddWithValue("@hasta", hasta.Date.AddDays(1));   // el dia final se incluye completo
                cmd.Parameters.AddWithValue("@proveedor", idProveedor);
                cn.Open();

                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {
                        Compra c = new Compra();
                        c.IdCompra = Convert.ToInt32(dr["id_compra"]);
                        c.IdProveedor = Convert.ToInt32(dr["id_proveedor"]);
                        c.Proveedor = dr["razon_social"].ToString();
                        c.IdUsuario = Convert.ToInt32(dr["id_usuario"]);
                        c.Usuario = (dr["nombres"].ToString() + " " + dr["apellidos"].ToString()).Trim();
                        c.Fecha = dr["fecha_compra"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(dr["fecha_compra"]);
                        c.TipoComprobante = dr["tipo_comprobante"].ToString();
                        c.NumeroComprobante = dr["numero_comprobante"].ToString();
                        c.Subtotal = Convert.ToDecimal(dr["subtotal"]);
                        c.Total = Convert.ToDecimal(dr["total"]);
                        c.Observaciones = dr["observaciones"].ToString();
                        lista.Add(c);
                    }
                }
            }

            return lista;
        }

        // Lineas de una compra ya guardada
        public List<DetalleCompra> ListarDetalle(int idCompra)
        {
            List<DetalleCompra> lista = new List<DetalleCompra>();

            using (SqlConnection cn = Conexion.ObtenerConexion())
            {
                string sql =
                    "SELECT d.id_materia_prima, m.nombre, m.unidad_medida, " +
                    "ISNULL(d.cantidad, 0) AS cantidad, ISNULL(d.precio_unitario, 0) AS precio_unitario " +
                    "FROM detalle_compra d " +
                    "LEFT JOIN materias_primas m ON m.id_materia_prima = d.id_materia_prima " +
                    "WHERE d.id_compra = @compra ORDER BY d.id_detalle_compra";

                SqlCommand cmd = new SqlCommand(sql, cn);
                cmd.Parameters.AddWithValue("@compra", idCompra);
                cn.Open();

                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {
                        DetalleCompra d = new DetalleCompra();
                        d.IdMateriaPrima = dr["id_materia_prima"] == DBNull.Value ? 0 : Convert.ToInt32(dr["id_materia_prima"]);
                        d.MateriaPrima = dr["nombre"].ToString();
                        d.UnidadMedida = dr["unidad_medida"].ToString();
                        d.Cantidad = Convert.ToDecimal(dr["cantidad"]);
                        d.PrecioUnitario = Convert.ToDecimal(dr["precio_unitario"]);
                        lista.Add(d);
                    }
                }
            }

            return lista;
        }

        // Guarda la compra completa en UNA transaccion: compras, detalle_compra, un movimiento COMPRA de
        // materia prima por linea y el egreso en la caja indicada (enlazado por id_compra).
        // Devuelve el id_compra. Si algo falla se hace Rollback y se relanza la excepcion
        // (InvalidOperationException = mensaje para el usuario; SqlException = fallo de la base de datos).
        public int RegistrarCompra(Compra compra, string nombreProveedor, int idCaja, int idTipoMovimiento)
        {
            int idCompra = 0;
            MateriaPrimaDatos materiaDatos = new MateriaPrimaDatos();

            using (SqlConnection cn = Conexion.ObtenerConexion())
            {
                cn.Open();
                SqlTransaction tran = cn.BeginTransaction();

                try
                {
                    // 1. Cabecera
                    string sqlCompra = "INSERT INTO compras (id_proveedor, id_usuario, fecha_compra, tipo_comprobante, numero_comprobante, subtotal, total, observaciones) " +
                                       "VALUES (@proveedor, @usuario, GETDATE(), @tipo, @numero, @subtotal, @total, @observaciones); " +
                                       "SELECT CAST(SCOPE_IDENTITY() AS INT);";
                    SqlCommand cmdCompra = new SqlCommand(sqlCompra, cn, tran);
                    cmdCompra.Parameters.AddWithValue("@proveedor", compra.IdProveedor);
                    cmdCompra.Parameters.AddWithValue("@usuario", compra.IdUsuario);
                    cmdCompra.Parameters.AddWithValue("@tipo", compra.TipoComprobante);
                    cmdCompra.Parameters.AddWithValue("@numero", ValorONulo(compra.NumeroComprobante));
                    cmdCompra.Parameters.AddWithValue("@subtotal", compra.Subtotal);
                    cmdCompra.Parameters.AddWithValue("@total", compra.Total);
                    cmdCompra.Parameters.AddWithValue("@observaciones", ValorONulo(compra.Observaciones));
                    idCompra = Convert.ToInt32(cmdCompra.ExecuteScalar());

                    // 2 y 3. Cada linea: detalle y movimiento de materia prima (suma al stock)
                    foreach (DetalleCompra d in compra.Detalles)
                    {
                        string sqlDetalle = "INSERT INTO detalle_compra (id_compra, id_materia_prima, cantidad, precio_unitario, subtotal) " +
                                            "VALUES (@compra, @materia, @cantidad, @precio, @subtotal)";
                        SqlCommand cmdDetalle = new SqlCommand(sqlDetalle, cn, tran);
                        cmdDetalle.Parameters.AddWithValue("@compra", idCompra);
                        cmdDetalle.Parameters.AddWithValue("@materia", d.IdMateriaPrima);
                        cmdDetalle.Parameters.AddWithValue("@cantidad", d.Cantidad);
                        cmdDetalle.Parameters.AddWithValue("@precio", d.PrecioUnitario);
                        cmdDetalle.Parameters.AddWithValue("@subtotal", d.Subtotal);
                        cmdDetalle.ExecuteNonQuery();

                        materiaDatos.RegistrarMovimiento(cn, tran, d.IdMateriaPrima, idCompra, 0, "COMPRA",
                                                         d.Cantidad, "Compra " + idCompra, compra.IdUsuario);
                    }

                    // 4. Egreso en la caja (concepto de maximo 150 caracteres)
                    string concepto = "Compra " + idCompra + " - " + nombreProveedor;
                    if (concepto.Length > 150)
                    {
                        concepto = concepto.Substring(0, 150);
                    }

                    string sqlEgreso = "INSERT INTO egresos (id_caja, id_tipo_movimiento, id_compra, id_usuario, fecha_egreso, monto, concepto) " +
                                       "VALUES (@caja, @tipo, @compra, @usuario, GETDATE(), @monto, @concepto)";
                    SqlCommand cmdEgreso = new SqlCommand(sqlEgreso, cn, tran);
                    cmdEgreso.Parameters.AddWithValue("@caja", idCaja);
                    cmdEgreso.Parameters.AddWithValue("@tipo", idTipoMovimiento);
                    cmdEgreso.Parameters.AddWithValue("@compra", idCompra);
                    cmdEgreso.Parameters.AddWithValue("@usuario", compra.IdUsuario);
                    cmdEgreso.Parameters.AddWithValue("@monto", compra.Total);
                    cmdEgreso.Parameters.AddWithValue("@concepto", concepto);
                    cmdEgreso.ExecuteNonQuery();

                    tran.Commit();
                }
                catch
                {
                    tran.Rollback();
                    throw;
                }
            }

            return idCompra;
        }

        private object ValorONulo(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto))
            {
                return DBNull.Value;
            }
            return texto;
        }
    }
}