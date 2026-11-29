using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using LaShiliquita.Entidades;

namespace LaShiliquita.Datos
{
    public class ProveedorDatos
    {
        // Proveedores con su cantidad de compras. filtro "" trae todos; si no, busca en razon social, RUC y contacto.
        public List<Proveedor> Listar(string filtro)
        {
            List<Proveedor> lista = new List<Proveedor>();

            using (SqlConnection cn = Conexion.ObtenerConexion())
            {
                string sql =
                    "SELECT p.id_proveedor, p.razon_social, p.ruc, p.contacto, p.telefono, p.correo, p.direccion, " +
                    "(SELECT COUNT(*) FROM compras c WHERE c.id_proveedor = p.id_proveedor) AS cantidad_compras " +
                    "FROM proveedores p " +
                    "WHERE (@filtro = '' OR p.razon_social LIKE @patron OR p.ruc LIKE @patron OR p.contacto LIKE @patron) " +
                    "ORDER BY p.razon_social";

                SqlCommand cmd = new SqlCommand(sql, cn);
                cmd.Parameters.AddWithValue("@filtro", filtro);
                cmd.Parameters.AddWithValue("@patron", "%" + filtro + "%");
                cn.Open();

                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {
                        Proveedor p = new Proveedor();
                        p.IdProveedor = Convert.ToInt32(dr["id_proveedor"]);
                        p.RazonSocial = dr["razon_social"].ToString();
                        p.Ruc = dr["ruc"].ToString();
                        p.Contacto = dr["contacto"].ToString();
                        p.Telefono = dr["telefono"].ToString();
                        p.Correo = dr["correo"].ToString();
                        p.Direccion = dr["direccion"].ToString();
                        p.CantidadCompras = Convert.ToInt32(dr["cantidad_compras"]);
                        lista.Add(p);
                    }
                }
            }

            return lista;
        }

        // true si ya existe otro proveedor con ese RUC (idExcluir = el que se edita, 0 si es nuevo)
        public bool ExisteRuc(string ruc, int idExcluir)
        {
            using (SqlConnection cn = Conexion.ObtenerConexion())
            {
                SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM proveedores WHERE ruc = @ruc AND id_proveedor <> @id", cn);
                cmd.Parameters.AddWithValue("@ruc", ruc);
                cmd.Parameters.AddWithValue("@id", idExcluir);
                cn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        // Inserta un proveedor y devuelve su id
        public int Insertar(Proveedor p)
        {
            using (SqlConnection cn = Conexion.ObtenerConexion())
            {
                string sql = "INSERT INTO proveedores (razon_social, ruc, contacto, telefono, correo, direccion) " +
                             "VALUES (@razon, @ruc, @contacto, @telefono, @correo, @direccion); " +
                             "SELECT CAST(SCOPE_IDENTITY() AS INT);";
                SqlCommand cmd = new SqlCommand(sql, cn);
                AgregarParametros(cmd, p);
                cn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        public void Actualizar(Proveedor p)
        {
            using (SqlConnection cn = Conexion.ObtenerConexion())
            {
                string sql = "UPDATE proveedores SET razon_social = @razon, ruc = @ruc, contacto = @contacto, " +
                             "telefono = @telefono, correo = @correo, direccion = @direccion WHERE id_proveedor = @id";
                SqlCommand cmd = new SqlCommand(sql, cn);
                AgregarParametros(cmd, p);
                cmd.Parameters.AddWithValue("@id", p.IdProveedor);
                cn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        // Cuantas compras tiene el proveedor
        public int ContarCompras(int idProveedor)
        {
            using (SqlConnection cn = Conexion.ObtenerConexion())
            {
                SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM compras WHERE id_proveedor = @id", cn);
                cmd.Parameters.AddWithValue("@id", idProveedor);
                cn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        public void Eliminar(int idProveedor)
        {
            using (SqlConnection cn = Conexion.ObtenerConexion())
            {
                SqlCommand cmd = new SqlCommand("DELETE FROM proveedores WHERE id_proveedor = @id", cn);
                cmd.Parameters.AddWithValue("@id", idProveedor);
                cn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        // Los campos opcionales vacios se guardan como NULL
        private void AgregarParametros(SqlCommand cmd, Proveedor p)
        {
            cmd.Parameters.AddWithValue("@razon", p.RazonSocial);
            cmd.Parameters.AddWithValue("@ruc", ValorONulo(p.Ruc));
            cmd.Parameters.AddWithValue("@contacto", ValorONulo(p.Contacto));
            cmd.Parameters.AddWithValue("@telefono", ValorONulo(p.Telefono));
            cmd.Parameters.AddWithValue("@correo", ValorONulo(p.Correo));
            cmd.Parameters.AddWithValue("@direccion", ValorONulo(p.Direccion));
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