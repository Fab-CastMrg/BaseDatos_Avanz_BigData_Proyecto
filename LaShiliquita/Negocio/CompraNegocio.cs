using System;
using System.Collections.Generic;
using LaShiliquita.Datos;
using LaShiliquita.Entidades;
using LaShiliquita.Utilidades;

namespace LaShiliquita.Negocio
{
    public class CompraNegocio
    {
        // id_tipo_movimiento = 3 es "Compra de materia prima" en la tabla tipos_movimiento
        public const int IdTipoMovimientoCompra = 3;

        public static readonly string[] TiposComprobante = { "Boleta", "Factura", "Recibo", "Sin comprobante" };

        // Topes para evitar errores de digitacion (las columnas admiten hasta 99,999,999.99)
        public const decimal CantidadMaxima = 1000000m;
        public const decimal PrecioMaximo = 100000m;
        public const decimal TotalMaximo = 10000000m;

        private CompraDatos datos = new CompraDatos();
        private ProveedorDatos proveedorDatos = new ProveedorDatos();

        // El modulo "Proveedores" ya esta limitado por rol en Sesion.TieneAcceso (Gerente y Administrador)
        public bool TieneAcceso()
        {
            return Sesion.TieneAcceso("Proveedores");
        }

        // ---------- Consultas ----------

        // Devuelve "" si el rango es valido; si no, el mensaje del problema
        public string ValidarRango(DateTime desde, DateTime hasta)
        {
            if (desde.Date > hasta.Date)
            {
                return "La fecha inicial no puede ser mayor que la fecha final.";
            }
            return "";
        }

        // idProveedor = 0 para todos los proveedores
        public List<Compra> ListarCompras(DateTime desde, DateTime hasta, int idProveedor)
        {
            if (!TieneAcceso() || ValidarRango(desde, hasta) != "")
            {
                return new List<Compra>();
            }
            return datos.ListarCompras(desde, hasta, idProveedor);
        }

        public List<DetalleCompra> ListarDetalle(int idCompra)
        {
            if (!TieneAcceso())
            {
                return new List<DetalleCompra>();
            }
            return datos.ListarDetalle(idCompra);
        }

        // Total de una lista de lineas (suma de los subtotales de cada linea)
        public decimal CalcularTotal(List<DetalleCompra> detalles)
        {
            decimal total = 0;

            foreach (DetalleCompra d in detalles)
            {
                total = total + d.Subtotal;
            }

            return total;
        }

        // ---------- Registrar la compra ----------

        // Valida y guarda la compra. Devuelve "" si todo salio bien (y el numero de compra en idCompra);
        // si no, el mensaje del problema (idCompra queda en 0). Un fallo de la BD lanza SqlException:
        // la pantalla debe capturarlo. El egreso se registra en la caja de la sede de la sesion (pago al contado).
        // Quedan en compra los datos que la pantalla llena: IdProveedor, TipoComprobante, NumeroComprobante,
        // Observaciones y Detalles; el resto lo completa este metodo.
        public string RegistrarCompra(Compra compra, out int idCompra)
        {
            idCompra = 0;

            if (Sesion.UsuarioActual == null || Sesion.SedeActual == null)
            {
                return "No hay una sesión activa.";
            }

            if (!TieneAcceso())
            {
                return "Tu rol no tiene permiso para registrar compras.";
            }

            if (compra.IdProveedor <= 0)
            {
                return "Elige un proveedor.";
            }

            // Datos del proveedor (para el concepto del egreso); tambien confirma que existe
            string nombreProveedor = "";
            foreach (Proveedor p in proveedorDatos.Listar(""))
            {
                if (p.IdProveedor == compra.IdProveedor)
                {
                    nombreProveedor = p.RazonSocial;
                }
            }

            if (nombreProveedor == "")
            {
                return "El proveedor elegido ya no existe.";
            }

            compra.TipoComprobante = (compra.TipoComprobante == null) ? "" : compra.TipoComprobante.Trim();
            compra.NumeroComprobante = (compra.NumeroComprobante == null) ? "" : compra.NumeroComprobante.Trim();
            compra.Observaciones = (compra.Observaciones == null) ? "" : compra.Observaciones.Trim();

            if (Array.IndexOf(TiposComprobante, compra.TipoComprobante) < 0)
            {
                return "Elige el tipo de comprobante.";
            }

            if (compra.TipoComprobante == "Sin comprobante")
            {
                compra.NumeroComprobante = "";
            }
            else if (compra.NumeroComprobante == "")
            {
                return "Escribe el número del comprobante.";
            }

            if (compra.NumeroComprobante.Length > 50)
            {
                return "El número de comprobante es demasiado largo (máximo 50 caracteres).";
            }

            if (compra.Observaciones.Length > 200)
            {
                return "Las observaciones son demasiado largas (máximo 200 caracteres).";
            }

            if (compra.Detalles == null || compra.Detalles.Count == 0)
            {
                return "Agrega al menos una materia prima a la compra.";
            }

            List<int> materiasVistas = new List<int>();

            foreach (DetalleCompra d in compra.Detalles)
            {
                string nombre = (d.MateriaPrima == null || d.MateriaPrima == "") ? "la materia prima" : "\"" + d.MateriaPrima + "\"";

                if (d.IdMateriaPrima <= 0)
                {
                    return "Hay una línea sin materia prima.";
                }

                if (materiasVistas.Contains(d.IdMateriaPrima))
                {
                    return "La materia prima " + nombre + " está repetida. Une las cantidades en una sola línea.";
                }
                materiasVistas.Add(d.IdMateriaPrima);

                if (d.Cantidad <= 0)
                {
                    return "La cantidad de " + nombre + " debe ser mayor que cero.";
                }

                if (Math.Round(d.Cantidad, 2) != d.Cantidad)
                {
                    return "La cantidad de " + nombre + " admite máximo 2 decimales.";
                }

                if (d.Cantidad > CantidadMaxima)
                {
                    return "La cantidad de " + nombre + " es demasiado grande.";
                }

                if (d.PrecioUnitario <= 0)
                {
                    return "El precio unitario de " + nombre + " debe ser mayor que cero.";
                }

                if (Math.Round(d.PrecioUnitario, 2) != d.PrecioUnitario)
                {
                    return "El precio de " + nombre + " admite máximo 2 decimales.";
                }

                if (d.PrecioUnitario > PrecioMaximo)
                {
                    return "El precio de " + nombre + " es demasiado grande.";
                }
            }

            decimal total = CalcularTotal(compra.Detalles);

            if (total <= 0)
            {
                return "El total de la compra debe ser mayor que cero.";
            }

            if (total > TotalMaximo)
            {
                return "El total de la compra es demasiado grande (máximo S/ " + TotalMaximo.ToString("0") + ").";
            }

            compra.IdUsuario = Sesion.UsuarioActual.IdUsuario;
            compra.Subtotal = total;
            compra.Total = total;

            try
            {
                idCompra = datos.RegistrarCompra(compra, nombreProveedor, Sesion.SedeActual.IdCaja, IdTipoMovimientoCompra);
            }
            catch (InvalidOperationException ex)
            {
                idCompra = 0;
                return ex.Message;
            }

            return "";
        }
    }
}