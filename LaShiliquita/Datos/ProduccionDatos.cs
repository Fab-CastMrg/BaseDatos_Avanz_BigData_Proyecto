using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using LaShiliquita.Entidades;

namespace LaShiliquita.Datos
{
    public class ProduccionDatos
    {
        // ---------- Consultas ----------

        // Receta de un producto (vacia si la empresa aun no la ha definido)
        public List<RecetaItem> ListarReceta(int idProducto)
        {
            List<RecetaItem> lista = new List<RecetaItem>();

            using (SqlConnection cn = Conexion.ObtenerConexion())
            {
                string sql = "SELECT r.id_materia_prima, m.nombre, m.unidad_medida, r.cantidad_por_unidad " +
                             "FROM recetas r INNER JOIN materias_primas m ON m.id_materia_prima = r.id_materia_prima " +
                             "WHERE r.id_producto = @producto ORDER BY m.nombre";

                SqlCommand cmd = new SqlCommand(sql, cn);
                cmd.Parameters.AddWithValue("@producto", idProducto);
                cn.Open();

                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {
                        RecetaItem item = new RecetaItem();
                        item.IdMateriaPrima = Convert.ToInt32(dr["id_materia_prima"]);
                        item.MateriaPrima = dr["nombre"].ToString();
                        item.UnidadMedida = dr["unidad_medida"].ToString();
                        item.CantidadPorUnidad = Convert.ToDecimal(dr["cantidad_por_unidad"]);
                        lista.Add(item);
                    }
                }
            }

            return lista;
        }

        // true si ya existe un lote con ese codigo (la base no lo impide: se valida aqui)
        public bool ExisteCodigoLote(string codigo)
        {
            using (SqlConnection cn = Conexion.ObtenerConexion())
            {
                SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM lotes WHERE codigo_lote = @codigo", cn);
                cmd.Parameters.AddWithValue("@codigo", codigo);
                cn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        // Historial de lotes cuya fecha de produccion esta entre dos fechas (ambas incluidas),
        // del mas reciente al mas antiguo. idProducto = 0 trae todos los productos. Maximo 1000 filas.
        public List<LoteProducido> ListarLotes(DateTime desde, DateTime hasta, int idProducto)
        {
            List<LoteProducido> lista = new List<LoteProducido>();

            using (SqlConnection cn = Conexion.ObtenerConexion())
            {
                string sql =
                    "SELECT TOP 1000 l.id_lote, ISNULL(l.id_producto, 0) AS id_producto, p.nombre AS producto, l.codigo_lote, " +
                    "l.fecha_produccion, l.fecha_vencimiento, ISNULL(l.cantidad_producida, 0) AS cantidad, l.observaciones, " +
                    "u.nombres, u.apellidos, " +
                    "(SELECT TOP 1 pa.nombre FROM movimientos_inventario m " +
                    " INNER JOIN puntos_abastecimiento pa ON pa.id_punto = m.id_punto " +
                    " WHERE m.id_lote = l.id_lote AND m.tipo = 'PRODUCCION' ORDER BY m.id_movimiento) AS sede " +
                    "FROM lotes l " +
                    "LEFT JOIN productos p ON p.id_producto = l.id_producto " +
                    "LEFT JOIN usuarios u ON u.id_usuario = l.id_usuario " +
                    "WHERE l.fecha_produccion >= @desde AND l.fecha_produccion <= @hasta " +
                    "AND (@producto = 0 OR l.id_producto = @producto) " +
                    "ORDER BY l.fecha_produccion DESC, l.id_lote DESC";

                SqlCommand cmd = new SqlCommand(sql, cn);
                cmd.Parameters.AddWithValue("@desde", desde.Date);
                cmd.Parameters.AddWithValue("@hasta", hasta.Date);
                cmd.Parameters.AddWithValue("@producto", idProducto);
                cn.Open();

                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {
                        LoteProducido lote = new LoteProducido();
                        lote.IdLote = Convert.ToInt32(dr["id_lote"]);
                        lote.IdProducto = Convert.ToInt32(dr["id_producto"]);
                        lote.Producto = dr["producto"].ToString();
                        lote.CodigoLote = dr["codigo_lote"].ToString();
                        if (dr["fecha_produccion"] != DBNull.Value)
                        {
                            lote.FechaProduccion = Convert.ToDateTime(dr["fecha_produccion"]);
                        }
                        if (dr["fecha_vencimiento"] != DBNull.Value)
                        {
                            lote.FechaVencimiento = Convert.ToDateTime(dr["fecha_vencimiento"]);
                        }
                        lote.CantidadProducida = Convert.ToDecimal(dr["cantidad"]);
                        lote.Observaciones = dr["observaciones"].ToString();
                        lote.Usuario = (dr["nombres"].ToString() + " " + dr["apellidos"].ToString()).Trim();
                        lote.Sede = dr["sede"].ToString();
                        lista.Add(lote);
                    }
                }
            }

            return lista;
        }

        // Materia prima consumida por un lote (cantidades en positivo). Vacia en los lotes anteriores al sistema.
        public List<ConsumoMateria> ListarConsumo(int idLote)
        {
            List<ConsumoMateria> lista = new List<ConsumoMateria>();

            using (SqlConnection cn = Conexion.ObtenerConexion())
            {
                string sql = "SELECT mm.id_materia_prima, m.nombre, m.unidad_medida, -mm.cantidad AS cantidad " +
                             "FROM movimientos_materia_prima mm " +
                             "INNER JOIN materias_primas m ON m.id_materia_prima = mm.id_materia_prima " +
                             "WHERE mm.id_lote = @lote AND mm.tipo = 'CONSUMO_PRODUCCION' " +
                             "ORDER BY mm.id_movimiento_mp";

                SqlCommand cmd = new SqlCommand(sql, cn);
                cmd.Parameters.AddWithValue("@lote", idLote);
                cn.Open();

                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {
                        ConsumoMateria c = new ConsumoMateria();
                        c.IdMateriaPrima = Convert.ToInt32(dr["id_materia_prima"]);
                        c.MateriaPrima = dr["nombre"].ToString();
                        c.UnidadMedida = dr["unidad_medida"].ToString();
                        c.Cantidad = Convert.ToDecimal(dr["cantidad"]);
                        lista.Add(c);
                    }
                }
            }

            return lista;
        }

        // ---------- Registrar la produccion ----------

        // Guarda la produccion completa en UNA transaccion:
        //   1. crea el lote (lotes);
        //   2. suma el producto terminado al inventario de la sede (inventario) con su movimiento PRODUCCION;
        //   3. por cada materia prima consumida, valida el stock y registra un movimiento CONSUMO_PRODUCCION
        //      negativo enlazado al lote.
        // Devuelve el id_lote. Si algo falla se hace Rollback y se relanza la excepcion
        // (InvalidOperationException = mensaje para el usuario; SqlException = fallo de la base de datos).
        public int RegistrarProduccion(Produccion produccion)
        {
            int idLote = 0;
            MateriaPrimaDatos materiaDatos = new MateriaPrimaDatos();
            string motivo = "Producción lote " + produccion.CodigoLote;

            using (SqlConnection cn = Conexion.ObtenerConexion())
            {
                cn.Open();
                SqlTransaction tran = cn.BeginTransaction();

                try
                {
                    // El codigo de lote no se puede repetir (se bloquea para que dos producciones a la vez no lo repitan)
                    SqlCommand cmdCodigo = new SqlCommand("SELECT COUNT(*) FROM lotes WITH (UPDLOCK, HOLDLOCK) WHERE codigo_lote = @codigo", cn, tran);
                    cmdCodigo.Parameters.AddWithValue("@codigo", produccion.CodigoLote);

                    if (Convert.ToInt32(cmdCodigo.ExecuteScalar()) > 0)
                    {
                        throw new InvalidOperationException("Ya existe un lote con el código \"" + produccion.CodigoLote + "\".");
                    }

                    // 1. Lote
                    string sqlLote = "INSERT INTO lotes (id_producto, codigo_lote, fecha_produccion, fecha_vencimiento, cantidad_producida, observaciones, id_usuario) " +
                                     "VALUES (@producto, @codigo, @produccion, @vencimiento, @cantidad, @observaciones, @usuario); " +
                                     "SELECT CAST(SCOPE_IDENTITY() AS INT);";
                    SqlCommand cmdLote = new SqlCommand(sqlLote, cn, tran);
                    cmdLote.Parameters.AddWithValue("@producto", produccion.IdProducto);
                    cmdLote.Parameters.AddWithValue("@codigo", produccion.CodigoLote);
                    cmdLote.Parameters.AddWithValue("@produccion", produccion.FechaProduccion.Date);
                    cmdLote.Parameters.AddWithValue("@vencimiento", produccion.FechaVencimiento.Date);
                    cmdLote.Parameters.AddWithValue("@cantidad", produccion.Cantidad);
                    if (string.IsNullOrWhiteSpace(produccion.Observaciones))
                    {
                        cmdLote.Parameters.AddWithValue("@observaciones", DBNull.Value);
                    }
                    else
                    {
                        cmdLote.Parameters.AddWithValue("@observaciones", produccion.Observaciones);
                    }
                    cmdLote.Parameters.AddWithValue("@usuario", produccion.IdUsuario);
                    idLote = Convert.ToInt32(cmdLote.ExecuteScalar());

                    // 2. Producto terminado: el lote es nuevo, asi que siempre es una fila nueva de inventario
                    string sqlInventario = "INSERT INTO inventario (id_producto, id_punto, cantidad, fecha_actualizacion, id_lote) " +
                                           "VALUES (@producto, @punto, @cantidad, GETDATE(), @lote)";
                    SqlCommand cmdInventario = new SqlCommand(sqlInventario, cn, tran);
                    cmdInventario.Parameters.AddWithValue("@producto", produccion.IdProducto);
                    cmdInventario.Parameters.AddWithValue("@punto", produccion.IdPunto);
                    cmdInventario.Parameters.AddWithValue("@cantidad", produccion.Cantidad);
                    cmdInventario.Parameters.AddWithValue("@lote", idLote);
                    cmdInventario.ExecuteNonQuery();

                    string sqlMovimiento = "INSERT INTO movimientos_inventario (id_producto, id_punto, id_lote, tipo, cantidad, motivo, id_usuario) " +
                                           "VALUES (@producto, @punto, @lote, 'PRODUCCION', @cantidad, @motivo, @usuario)";
                    SqlCommand cmdMovimiento = new SqlCommand(sqlMovimiento, cn, tran);
                    cmdMovimiento.Parameters.AddWithValue("@producto", produccion.IdProducto);
                    cmdMovimiento.Parameters.AddWithValue("@punto", produccion.IdPunto);
                    cmdMovimiento.Parameters.AddWithValue("@lote", idLote);
                    cmdMovimiento.Parameters.AddWithValue("@cantidad", produccion.Cantidad);
                    cmdMovimiento.Parameters.AddWithValue("@motivo", motivo);
                    cmdMovimiento.Parameters.AddWithValue("@usuario", produccion.IdUsuario);
                    cmdMovimiento.ExecuteNonQuery();

                    // 3. Materia prima consumida (rechaza la produccion si alguna no alcanza)
                    foreach (ConsumoMateria consumo in produccion.Consumos)
                    {
                        materiaDatos.ValidarStockDisponible(cn, tran, consumo.IdMateriaPrima, consumo.Cantidad);
                        materiaDatos.RegistrarMovimiento(cn, tran, consumo.IdMateriaPrima, 0, idLote, "CONSUMO_PRODUCCION",
                                                         -consumo.Cantidad, motivo, produccion.IdUsuario);
                    }

                    tran.Commit();
                }
                catch
                {
                    tran.Rollback();
                    throw;
                }
            }

            return idLote;
        }
    }
}