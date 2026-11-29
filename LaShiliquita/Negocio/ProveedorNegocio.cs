using System.Collections.Generic;
using LaShiliquita.Datos;
using LaShiliquita.Entidades;
using LaShiliquita.Utilidades;

namespace LaShiliquita.Negocio
{
    public class ProveedorNegocio
    {
        private ProveedorDatos datos = new ProveedorDatos();

        // El modulo "Proveedores" ya esta limitado por rol en Sesion.TieneAcceso (Gerente y Administrador)
        public bool TieneAcceso()
        {
            return Sesion.TieneAcceso("Proveedores");
        }

        // filtro "" trae todos los proveedores
        public List<Proveedor> Listar(string filtro)
        {
            if (!TieneAcceso())
            {
                return new List<Proveedor>();
            }
            return datos.Listar(filtro == null ? "" : filtro.Trim());
        }

        // Valida y guarda un proveedor (nuevo si IdProveedor es 0, existente si no).
        // Devuelve "" si todo salio bien (y en uno nuevo deja el id en proveedor.IdProveedor);
        // si no, el mensaje del problema. Un fallo de la BD lanza SqlException.
        public string GuardarProveedor(Proveedor p)
        {
            if (!TieneAcceso())
            {
                return "Tu rol no tiene permiso para modificar proveedores.";
            }

            p.RazonSocial = Limpiar(p.RazonSocial);
            p.Ruc = Limpiar(p.Ruc);
            p.Contacto = Limpiar(p.Contacto);
            p.Telefono = Limpiar(p.Telefono);
            p.Correo = Limpiar(p.Correo);
            p.Direccion = Limpiar(p.Direccion);

            if (p.RazonSocial == "")
            {
                return "La razón social es obligatoria.";
            }

            if (p.RazonSocial.Length > 150)
            {
                return "La razón social es demasiado larga (máximo 150 caracteres).";
            }

            if (p.Ruc == "")
            {
                return "El RUC es obligatorio.";
            }

            if (p.Ruc.Length != 11 || !SoloDigitos(p.Ruc))
            {
                return "El RUC debe tener 11 dígitos.";
            }

            if (p.Contacto.Length > 100)
            {
                return "El contacto es demasiado largo (máximo 100 caracteres).";
            }

            if (p.Telefono.Length > 20)
            {
                return "El teléfono es demasiado largo (máximo 20 caracteres).";
            }

            if (p.Correo.Length > 100)
            {
                return "El correo es demasiado largo (máximo 100 caracteres).";
            }

            if (p.Correo != "" && (p.Correo.IndexOf('@') < 1 || p.Correo.IndexOf(' ') >= 0))
            {
                return "El correo no tiene un formato válido.";
            }

            if (p.Direccion.Length > 200)
            {
                return "La dirección es demasiado larga (máximo 200 caracteres).";
            }

            // La base no impide RUC repetidos, por eso se revisa aqui
            if (datos.ExisteRuc(p.Ruc, p.IdProveedor))
            {
                return "Ya existe un proveedor con ese RUC.";
            }

            if (p.IdProveedor == 0)
            {
                p.IdProveedor = datos.Insertar(p);
            }
            else
            {
                datos.Actualizar(p);
            }

            return "";
        }

        // Solo se elimina un proveedor que no tiene compras. Devuelve "" si salio bien o el mensaje del problema.
        public string EliminarProveedor(Proveedor p)
        {
            if (!TieneAcceso())
            {
                return "Tu rol no tiene permiso para eliminar proveedores.";
            }

            int compras = datos.ContarCompras(p.IdProveedor);
            if (compras > 0)
            {
                return "No se puede eliminar: el proveedor tiene " + compras + " compra(s) registrada(s).";
            }

            datos.Eliminar(p.IdProveedor);
            return "";
        }

        private string Limpiar(string texto)
        {
            return (texto == null) ? "" : texto.Trim();
        }

        private bool SoloDigitos(string texto)
        {
            foreach (char c in texto)
            {
                if (c < '0' || c > '9')
                {
                    return false;
                }
            }
            return true;
        }
    }
}