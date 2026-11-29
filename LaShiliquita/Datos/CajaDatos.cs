using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Text;
using LaShiliquita.Entidades;

namespace LaShiliquita.Datos
{
    public class CajaDatos
    {
        private decimal Dec(object valor)
        {
            if (valor == null || valor == DBNull.Value)
            {
                return 0;
            }
            return Convert.ToDecimal(valor);
        }

        // ---------- Consultas de movimientos ----------

        // Tipos de movimiento con los ids indicados (ingresos manuales: 1 y 2; egresos manuales: 4, 5 y 6)
        public List<TipoMovimiento> ListarTipos(int[] ids)
        {
            List<TipoMovimiento> lista = new List<TipoMovimiento>();

            using (SqlConnection cn = Conexion.ObtenerConexion())
            {
                // Los ids son enteros fijos del programa, no texto del usuario
                string sql = "SELECT id_tipo_movimiento, nombre FROM tipos_movimiento WHERE id_tipo_movimiento IN (" +
                             string.Join(",", ids) + ") ORDER BY id_tipo_movimiento";

                SqlCommand cmd = new SqlCommand(sql, cn);
                cn.Open();

                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {
                        TipoMovimiento t = new TipoMovimiento();
                        t.IdTipoMovimiento = Convert.ToInt32(dr["id_tipo_movimiento"]);
                        t.Nombre = dr["nombre"].ToString();
                        lista.Add(t);
                    }
                }
            }

            return lista;
        }

        // Ingresos y egresos de una caja entre dos fechas (ambas incluidas), del mas reciente al mas antiguo.
        // filtro: 0 = todos, 1 = solo ingresos, 2 = solo egresos. Maximo 1000 filas.
        public List<MovimientoCaja> ListarMovimientos(int idCaja, DateTime desde, DateTime hasta, int filtro)
        {
            List<MovimientoCaja> lista = new List<MovimientoCaja>();

            using (SqlConnection cn = Conexion.ObtenerConexion())
            {
                string sql =
                    "SELECT TOP 1000 m.* FROM (" +
                    " SELECT 1 AS es_ingreso, i.id_ingreso AS id_mov, i.fecha_ingreso AS fecha, i.id_tipo_movimiento AS id_tipo, " +
                    "  t.nombre AS tipo, i.concepto, i.observacion, i.monto, u.nombres, u.apellidos, " +
                    "  CASE WHEN i.id_pago IS NULL THEN 'Manual' WHEN p.id_venta IS NOT NULL THEN 'Venta' ELSE 'Pedido' END AS origen " +
                    " FROM ingresos i " +
                    " LEFT JOIN tipos_movimiento t ON t.id_tipo_movimiento = i.id_tipo_movimiento " +
                    " LEFT JOIN usuarios u ON u.id_usuario = i.id_usuario " +
                    " LEFT JOIN pagos p ON p.id_pago = i.id_pago " +
                    " WHERE i.id_caja = @caja AND i.fecha_ingreso >= @desde AND i.fecha_ingreso < @hasta AND @filtro IN (0, 1) " +
                    " UNION ALL " +
                    " SELECT 0, e.id_egreso, e.fecha_egreso, e.id_tipo_movimiento, t.nombre, e.concepto, e.observacion, e.monto, " +
                    "  u.nombres, u.apellidos, " +
                    "  CASE WHEN e.id_compra IS NULL THEN 'Manual' ELSE 'Compra' END " +
                    " FROM egresos e " +
                    " LEFT JOIN tipos_movimiento t ON t.id_tipo_movimiento = e.id_tipo_movimiento " +
                    " LEFT JOIN usuarios u ON u.id_usuario = e.id_usuario " +
                    " WHERE e.id_caja = @caja AND e.fecha_egreso >= @desde AND e.fecha_egreso < @hasta AND @filtro IN (0, 2) " +
                    ") m ORDER BY m.fecha DESC, m.es_ingreso DESC, m.id_mov DESC";

                SqlCommand cmd = new SqlCommand(sql, cn);
                cmd.Parameters.AddWithValue("@caja", idCaja);
                cmd.Parameters.AddWithValue("@desde", desde.Date);
                cmd.Parameters.AddWithValue("@hasta", hasta.Date.AddDays(1));
                cmd.Parameters.AddWithValue("@filtro", filtro);
                cn.Open();

                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {
                        MovimientoCaja m = new MovimientoCaja();
                        m.EsIngreso = Convert.ToInt32(dr["es_ingreso"]) == 1;
                        m.IdMovimiento = Convert.ToInt32(dr["id_mov"]);
                        m.Fecha = Convert.ToDateTime(dr["fecha"]);
                        m.IdTipoMovimiento = Convert.ToInt32(dr["id_tipo"]);
                        m.TipoMovimiento = dr["tipo"].ToString();
                        m.Concepto = dr["concepto"].ToString();
                        m.Observacion = dr["observacion"].ToString();
                        m.Monto = Convert.ToDecimal(dr["monto"]);
                        m.Usuario = (dr["nombres"].ToString() + " " + dr["apellidos"].ToString()).Trim();
                        m.Origen = dr["origen"].ToString();
                        lista.Add(m);
                    }
                }
            }

            return lista;
        }

        // Totales de la caja entre dos fechas (ambas incluidas)
        public ResumenCaja ObtenerTotales(int idCaja, DateTime desde, DateTime hasta)
        {
            ResumenCaja resumen = new ResumenCaja();

            using (SqlConnection cn = Conexion.ObtenerConexion())
            {
                cn.Open();

                string sqlIngresos =
                    "SELECT ISNULL(SUM(CASE WHEN id_pago IS NOT NULL THEN monto END), 0) AS ventas, " +
                    "ISNULL(SUM(CASE WHEN id_pago IS NULL THEN monto END), 0) AS otros " +
                    "FROM ingresos WHERE id_caja = @caja AND fecha_ingreso >= @desde AND fecha_ingreso < @hasta";

                SqlCommand cmdIngresos = new SqlCommand(sqlIngresos, cn);
                cmdIngresos.Parameters.AddWithValue("@caja", idCaja);
                cmdIngresos.Parameters.AddWithValue("@desde", desde.Date);
                cmdIngresos.Parameters.AddWithValue("@hasta", hasta.Date.AddDays(1));

                using (SqlDataReader dr = cmdIngresos.ExecuteReader())
                {
                    if (dr.Read())
                    {
                        resumen.IngresosVentas = Dec(dr["ventas"]);
                        resumen.OtrosIngresos = Dec(dr["otros"]);
                    }
                }

                string sqlEgresos = "SELECT ISNULL(SUM(monto), 0) FROM egresos " +
                                    "WHERE id_caja = @caja AND fecha_egreso >= @desde AND fecha_egreso < @hasta";

                SqlCommand cmdEgresos = new SqlCommand(sqlEgresos, cn);
                cmdEgresos.Parameters.AddWithValue("@caja", idCaja);
                cmdEgresos.Parameters.AddWithValue("@desde", desde.Date);
                cmdEgresos.Parameters.AddWithValue("@hasta", hasta.Date.AddDays(1));
                resumen.TotalEgresos = Dec(cmdEgresos.ExecuteScalar());
            }

            return resumen;
        }

        // ---------- Movimientos manuales ----------

        // Registra un ingreso o un egreso manual (la fecha es la del servidor). Devuelve su id.
        public int RegistrarMovimiento(MovimientoCaja m)
        {
            string sql;

            if (m.EsIngreso)
            {
                sql = "INSERT INTO ingresos (id_caja, id_tipo_movimiento, id_usuario, fecha_ingreso, monto, concepto, observacion) " +
                      "VALUES (@caja, @tipo, @usuario, GETDATE(), @monto, @concepto, @observacion); " +
                      "SELECT CAST(SCOPE_IDENTITY() AS INT);";
            }
            else
            {
                sql = "INSERT INTO egresos (id_caja, id_tipo_movimiento, id_usuario, fecha_egreso, monto, concepto, observacion) " +
                      "VALUES (@caja, @tipo, @usuario, GETDATE(), @monto, @concepto, @observacion); " +
                      "SELECT CAST(SCOPE_IDENTITY() AS INT);";
            }

            using (SqlConnection cn = Conexion.ObtenerConexion())
            {
                SqlCommand cmd = new SqlCommand(sql, cn);
                cmd.Parameters.AddWithValue("@caja", m.IdCaja);
                cmd.Parameters.AddWithValue("@tipo", m.IdTipoMovimiento);
                cmd.Parameters.AddWithValue("@usuario", m.IdUsuario);
                cmd.Parameters.AddWithValue("@monto", m.Monto);
                cmd.Parameters.AddWithValue("@concepto", m.Concepto);
                if (string.IsNullOrWhiteSpace(m.Observacion))
                {
                    cmd.Parameters.AddWithValue("@observacion", DBNull.Value);
                }
                else
                {
                    cmd.Parameters.AddWithValue("@observacion", m.Observacion);
                }

                cn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        // ---------- Cierre de caja ----------

        public DateTime ObtenerFechaServidor()
        {
            using (SqlConnection cn = Conexion.ObtenerConexion())
            {
                SqlCommand cmd = new SqlCommand("SELECT GETDATE()", cn);
                cn.Open();
                return Convert.ToDateTime(cmd.ExecuteScalar());
            }
        }

        // Saldo con el que se abrio la caja (tabla cajas)
        public decimal ObtenerSaldoInicialCaja(int idCaja)
        {
            using (SqlConnection cn = Conexion.ObtenerConexion())
            {
                SqlCommand cmd = new SqlCommand("SELECT saldo_inicial FROM cajas WHERE id_caja = @caja", cn);
                cmd.Parameters.AddWithValue("@caja", idCaja);
                cn.Open();

                object resultado = cmd.ExecuteScalar();
                if (resultado == null || resultado == DBNull.Value)
                {
                    throw new InvalidOperationException("No se encontró la caja de la sede.");
                }
                return Convert.ToDecimal(resultado);
            }
        }

        // Ultimo cierre de la caja (solo id, fecha de cierre y monto contado) o null si nunca se cerro
        public CierreCaja ObtenerUltimoCierre(int idCaja)
        {
            using (SqlConnection cn = Conexion.ObtenerConexion())
            {
                cn.Open();
                return LeerUltimoCierre(cn, null, idCaja);
            }
        }

        private CierreCaja LeerUltimoCierre(SqlConnection cn, SqlTransaction tran, int idCaja)
        {
            string sql = "SELECT TOP 1 id_cierre, fecha_cierre, monto_contado FROM cierres_caja " +
                         "WHERE id_caja = @caja ORDER BY fecha_cierre DESC, id_cierre DESC";

            SqlCommand cmd = new SqlCommand(sql, cn, tran);
            cmd.Parameters.AddWithValue("@caja", idCaja);

            using (SqlDataReader dr = cmd.ExecuteReader())
            {
                if (!dr.Read())
                {
                    return null;
                }

                CierreCaja c = new CierreCaja();
                c.IdCierre = Convert.ToInt32(dr["id_cierre"]);
                c.IdCaja = idCaja;
                c.FechaCierre = Convert.ToDateTime(dr["fecha_cierre"]);
                c.MontoContado = Dec(dr["monto_contado"]);
                return c;
            }
        }

        // Calcula (sin guardar) los totales del periodo (desde, hasta] de una caja
        public CierreCaja CalcularCierre(int idCaja, DateTime desde, DateTime hasta, decimal saldoInicial)
        {
            CierreCaja cierre = new CierreCaja();
            cierre.IdCaja = idCaja;
            cierre.FechaDesde = desde;
            cierre.FechaCierre = hasta;
            cierre.SaldoInicial = saldoInicial;

            using (SqlConnection cn = Conexion.ObtenerConexion())
            {
                cn.Open();
                CalcularTotales(cn, null, cierre);
            }

            return cierre;
        }

        // Normaliza el metodo de pago (texto libre): sin tildes, sin mayusculas ni espacios sobrantes
        private string ClaveMetodo(string metodo)
        {
            if (string.IsNullOrWhiteSpace(metodo))
            {
                return "manual";
            }

            string descompuesto = metodo.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
            StringBuilder sb = new StringBuilder();

            foreach (char c in descompuesto)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                {
                    sb.Append(c);
                }
            }

            string clave = sb.ToString();

            if (clave == "efectivo" || clave == "yape" || clave == "plin")
            {
                return clave;
            }

            if (clave.StartsWith("tarjeta"))
            {
                return "tarjeta";
            }

            return "otro";
        }

        // Llena los totales del periodo (FechaDesde, FechaCierre] a partir de ingresos y egresos de la caja.
        // Los ingresos enlazados a un pago se reparten por metodo de pago; los manuales y los de un metodo
        // desconocido van a "otros ingresos".
        private void CalcularTotales(SqlConnection cn, SqlTransaction tran, CierreCaja cierre)
        {
            string sqlIngresos =
                "SELECT p.metodo_pago, SUM(i.monto) AS total FROM ingresos i " +
                "LEFT JOIN pagos p ON p.id_pago = i.id_pago " +
                "WHERE i.id_caja = @caja AND i.fecha_ingreso > @desde AND i.fecha_ingreso <= @hasta " +
                "GROUP BY p.metodo_pago";

            SqlCommand cmdIngresos = new SqlCommand(sqlIngresos, cn, tran);
            cmdIngresos.Parameters.AddWithValue("@caja", cierre.IdCaja);
            cmdIngresos.Parameters.AddWithValue("@desde", cierre.FechaDesde);
            cmdIngresos.Parameters.AddWithValue("@hasta", cierre.FechaCierre);

            cierre.TotalEfectivo = 0;
            cierre.TotalYape = 0;
            cierre.TotalPlin = 0;
            cierre.TotalTarjeta = 0;
            cierre.OtrosIngresos = 0;

            using (SqlDataReader dr = cmdIngresos.ExecuteReader())
            {
                while (dr.Read())
                {
                    string metodo = (dr["metodo_pago"] == DBNull.Value) ? "" : dr["metodo_pago"].ToString();
                    decimal total = Dec(dr["total"]);

                    switch (ClaveMetodo(metodo))
                    {
                        case "efectivo":
                            cierre.TotalEfectivo += total;
                            break;
                        case "yape":
                            cierre.TotalYape += total;
                            break;
                        case "plin":
                            cierre.TotalPlin += total;
                            break;
                        case "tarjeta":
                            cierre.TotalTarjeta += total;
                            break;
                        default:
                            cierre.OtrosIngresos += total;
                            break;
                    }
                }
            }

            string sqlEgresos = "SELECT ISNULL(SUM(monto), 0) FROM egresos " +
                                "WHERE id_caja = @caja AND fecha_egreso > @desde AND fecha_egreso <= @hasta";

            SqlCommand cmdEgresos = new SqlCommand(sqlEgresos, cn, tran);
            cmdEgresos.Parameters.AddWithValue("@caja", cierre.IdCaja);
            cmdEgresos.Parameters.AddWithValue("@desde", cierre.FechaDesde);
            cmdEgresos.Parameters.AddWithValue("@hasta", cierre.FechaCierre);
            cierre.TotalEgresos = Dec(cmdEgresos.ExecuteScalar());
        }

        // Cierres de una caja con fecha de cierre entre dos fechas (ambas incluidas), del mas reciente al mas antiguo
        public List<CierreCaja> ListarCierres(int idCaja, DateTime desde, DateTime hasta)
        {
            List<CierreCaja> lista = new List<CierreCaja>();

            using (SqlConnection cn = Conexion.ObtenerConexion())
            {
                string sql =
                    "SELECT TOP 500 c.id_cierre, c.id_caja, c.id_usuario, c.fecha_desde, c.fecha_cierre, c.saldo_inicial, " +
                    "c.total_efectivo, c.total_yape, c.total_plin, c.total_tarjeta, c.otros_ingresos, c.total_egresos, " +
                    "c.monto_contado, c.observaciones, u.nombres, u.apellidos, pa.nombre AS sede " +
                    "FROM cierres_caja c " +
                    "LEFT JOIN usuarios u ON u.id_usuario = c.id_usuario " +
                    "LEFT JOIN cajas ca ON ca.id_caja = c.id_caja " +
                    "LEFT JOIN puntos_abastecimiento pa ON pa.id_punto = ca.id_punto " +
                    "WHERE c.id_caja = @caja AND c.fecha_cierre >= @desde AND c.fecha_cierre < @hasta " +
                    "ORDER BY c.fecha_cierre DESC, c.id_cierre DESC";

                SqlCommand cmd = new SqlCommand(sql, cn);
                cmd.Parameters.AddWithValue("@caja", idCaja);
                cmd.Parameters.AddWithValue("@desde", desde.Date);
                cmd.Parameters.AddWithValue("@hasta", hasta.Date.AddDays(1));
                cn.Open();

                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {
                        CierreCaja c = new CierreCaja();
                        c.IdCierre = Convert.ToInt32(dr["id_cierre"]);
                        c.IdCaja = Convert.ToInt32(dr["id_caja"]);
                        c.IdUsuario = (dr["id_usuario"] == DBNull.Value) ? 0 : Convert.ToInt32(dr["id_usuario"]);
                        c.FechaDesde = Convert.ToDateTime(dr["fecha_desde"]);
                        c.FechaCierre = Convert.ToDateTime(dr["fecha_cierre"]);
                        c.SaldoInicial = Dec(dr["saldo_inicial"]);
                        c.TotalEfectivo = Dec(dr["total_efectivo"]);
                        c.TotalYape = Dec(dr["total_yape"]);
                        c.TotalPlin = Dec(dr["total_plin"]);
                        c.TotalTarjeta = Dec(dr["total_tarjeta"]);
                        c.OtrosIngresos = Dec(dr["otros_ingresos"]);
                        c.TotalEgresos = Dec(dr["total_egresos"]);
                        c.MontoContado = Dec(dr["monto_contado"]);
                        c.Observaciones = dr["observaciones"].ToString();
                        c.Usuario = (dr["nombres"].ToString() + " " + dr["apellidos"].ToString()).Trim();
                        c.Sede = dr["sede"].ToString();
                        lista.Add(c);
                    }
                }
            }

            return lista;
        }

        // Guarda el cierre en una transaccion. "vistaPrevia" trae la caja, el usuario, el inicio del periodo,
        // el saldo inicial, el monto contado, las observaciones y los totales que la persona vio en pantalla.
        // Aqui se vuelven a calcular los totales hasta el momento actual del servidor:
        //   - si ya hay otro cierre mas reciente, o los totales cambiaron (hubo movimientos nuevos), no se guarda;
        //   - el cierre bloquea la caja para que dos cierres a la vez no se pisen.
        // Devuelve el id del cierre y deja en vistaPrevia la fecha de cierre y los totales guardados.
        // InvalidOperationException = mensaje para el usuario; SqlException = fallo de la base de datos.
        public int RegistrarCierre(CierreCaja vistaPrevia)
        {
            int idCierre = 0;

            using (SqlConnection cn = Conexion.ObtenerConexion())
            {
                cn.Open();
                SqlTransaction tran = cn.BeginTransaction();

                try
                {
                    // Bloquea la fila de la caja hasta terminar
                    SqlCommand cmdBloqueo = new SqlCommand("SELECT id_caja FROM cajas WITH (UPDLOCK, HOLDLOCK) WHERE id_caja = @caja", cn, tran);
                    cmdBloqueo.Parameters.AddWithValue("@caja", vistaPrevia.IdCaja);
                    if (cmdBloqueo.ExecuteScalar() == null)
                    {
                        throw new InvalidOperationException("No se encontró la caja de la sede.");
                    }

                    // Otro cierre pudo registrarse mientras se revisaba esta pantalla
                    CierreCaja ultimo = LeerUltimoCierre(cn, tran, vistaPrevia.IdCaja);
                    if (ultimo != null && ultimo.FechaCierre != vistaPrevia.FechaDesde)
                    {
                        throw new InvalidOperationException("Se registró otro cierre de esta caja mientras revisabas. Actualiza el cálculo e inténtalo de nuevo.");
                    }

                    SqlCommand cmdFecha = new SqlCommand("SELECT GETDATE()", cn, tran);
                    DateTime corte = Convert.ToDateTime(cmdFecha.ExecuteScalar());

                    if (corte <= vistaPrevia.FechaDesde)
                    {
                        throw new InvalidOperationException("La fecha de inicio del periodo debe ser anterior al momento del cierre.");
                    }

                    CierreCaja real = new CierreCaja();
                    real.IdCaja = vistaPrevia.IdCaja;
                    real.FechaDesde = vistaPrevia.FechaDesde;
                    real.FechaCierre = corte;
                    CalcularTotales(cn, tran, real);

                    if (real.TotalEfectivo == 0 && real.TotalYape == 0 && real.TotalPlin == 0 && real.TotalTarjeta == 0 &&
                        real.OtrosIngresos == 0 && real.TotalEgresos == 0)
                    {
                        throw new InvalidOperationException("No hay movimientos de caja en el periodo: no hay nada que cerrar.");
                    }

                    if (real.TotalEfectivo != vistaPrevia.TotalEfectivo || real.TotalYape != vistaPrevia.TotalYape ||
                        real.TotalPlin != vistaPrevia.TotalPlin || real.TotalTarjeta != vistaPrevia.TotalTarjeta ||
                        real.OtrosIngresos != vistaPrevia.OtrosIngresos || real.TotalEgresos != vistaPrevia.TotalEgresos)
                    {
                        throw new InvalidOperationException("Hubo movimientos nuevos en la caja mientras revisabas el cierre. Revisa los montos actualizados y vuelve a intentarlo.");
                    }

                    real.SaldoInicial = vistaPrevia.SaldoInicial;
                    real.MontoContado = vistaPrevia.MontoContado;

                    string sql =
                        "INSERT INTO cierres_caja (id_caja, id_usuario, fecha_desde, fecha_cierre, saldo_inicial, total_efectivo, total_yape, " +
                        "total_plin, total_tarjeta, otros_ingresos, total_egresos, saldo_esperado, monto_contado, diferencia, observaciones) " +
                        "VALUES (@caja, @usuario, @desde, @cierre, @saldoInicial, @efectivo, @yape, @plin, @tarjeta, @otros, @egresos, " +
                        "@esperado, @contado, @diferencia, @observaciones); " +
                        "SELECT CAST(SCOPE_IDENTITY() AS INT);";

                    SqlCommand cmd = new SqlCommand(sql, cn, tran);
                    cmd.Parameters.AddWithValue("@caja", vistaPrevia.IdCaja);
                    cmd.Parameters.AddWithValue("@usuario", vistaPrevia.IdUsuario);
                    cmd.Parameters.AddWithValue("@desde", real.FechaDesde);
                    cmd.Parameters.AddWithValue("@cierre", real.FechaCierre);
                    cmd.Parameters.AddWithValue("@saldoInicial", real.SaldoInicial);
                    cmd.Parameters.AddWithValue("@efectivo", real.TotalEfectivo);
                    cmd.Parameters.AddWithValue("@yape", real.TotalYape);
                    cmd.Parameters.AddWithValue("@plin", real.TotalPlin);
                    cmd.Parameters.AddWithValue("@tarjeta", real.TotalTarjeta);
                    cmd.Parameters.AddWithValue("@otros", real.OtrosIngresos);
                    cmd.Parameters.AddWithValue("@egresos", real.TotalEgresos);
                    cmd.Parameters.AddWithValue("@esperado", real.SaldoEsperado);
                    cmd.Parameters.AddWithValue("@contado", real.MontoContado);
                    cmd.Parameters.AddWithValue("@diferencia", real.Diferencia);
                    if (string.IsNullOrWhiteSpace(vistaPrevia.Observaciones))
                    {
                        cmd.Parameters.AddWithValue("@observaciones", DBNull.Value);
                    }
                    else
                    {
                        cmd.Parameters.AddWithValue("@observaciones", vistaPrevia.Observaciones);
                    }
                    idCierre = Convert.ToInt32(cmd.ExecuteScalar());

                    tran.Commit();

                    vistaPrevia.FechaCierre = corte;
                }
                catch
                {
                    tran.Rollback();
                    throw;
                }
            }

            return idCierre;
        }
    }
}