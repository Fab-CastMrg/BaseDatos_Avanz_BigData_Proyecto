using System;
using System.Collections.Generic;
using System.Globalization;
using LaShiliquita.Datos;
using LaShiliquita.Entidades;
using LaShiliquita.Utilidades;

namespace LaShiliquita.Negocio
{
    public class ProduccionNegocio
    {
        public const int LargoMaximoCodigo = 50;
        public const int LargoMaximoObservaciones = 200;

        private ProduccionDatos datos = new ProduccionDatos();
        private InventarioNegocio inventarioNegocio = new InventarioNegocio();
        private MateriaPrimaNegocio materiaNegocio = new MateriaPrimaNegocio();

        // La produccion vive en el modulo "Materia prima y produccion", ya limitado por rol en
        // Sesion.TieneAcceso (Gerente, Administrador y Maestro Chocolatero)
        public bool TieneAcceso()
        {
            return Sesion.TieneAcceso("MateriaPrima");
        }

        // Gerente y Administrador eligen la sede destino; el Maestro Chocolatero usa la de su sesion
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

        // ---------- Consultas ----------

        // Productos (con su stock actual en la sede indicada)
        public List<ProductoVenta> ListarProductos(int idPunto)
        {
            if (!TieneAcceso())
            {
                return new List<ProductoVenta>();
            }
            return inventarioNegocio.ListarProductos(idPunto);
        }

        // Materias primas con su stock actual (para elegir el consumo y mostrar lo disponible)
        public List<MateriaPrima> ListarMaterias()
        {
            if (!TieneAcceso())
            {
                return new List<MateriaPrima>();
            }
            return materiaNegocio.ListarConStock();
        }

        public List<RecetaItem> ObtenerReceta(int idProducto)
        {
            if (!TieneAcceso())
            {
                return new List<RecetaItem>();
            }
            return datos.ListarReceta(idProducto);
        }

        // Propone el consumo de materia prima segun la receta: cantidad por unidad x unidades producidas,
        // redondeado a 2 decimales (minimo 0.01). Devuelve una lista vacia si el producto no tiene receta:
        // en ese caso el consumo se escribe a mano. La pantalla permite editar lo propuesto.
        public List<ConsumoMateria> ProponerConsumo(int idProducto, decimal cantidadProducida)
        {
            List<ConsumoMateria> consumos = new List<ConsumoMateria>();

            if (!TieneAcceso() || idProducto <= 0 || cantidadProducida <= 0)
            {
                return consumos;
            }

            List<RecetaItem> receta = datos.ListarReceta(idProducto);
            if (receta.Count == 0)
            {
                return consumos;
            }

            List<MateriaPrima> materias = materiaNegocio.ListarConStock();

            foreach (RecetaItem item in receta)
            {
                decimal cantidad = Math.Round(item.CantidadPorUnidad * cantidadProducida, 2, MidpointRounding.AwayFromZero);
                if (cantidad < 0.01m)
                {
                    cantidad = 0.01m;
                }

                decimal stock = 0;
                foreach (MateriaPrima m in materias)
                {
                    if (m.IdMateriaPrima == item.IdMateriaPrima)
                    {
                        stock = m.StockActual;
                    }
                }

                ConsumoMateria consumo = new ConsumoMateria();
                consumo.IdMateriaPrima = item.IdMateriaPrima;
                consumo.MateriaPrima = item.MateriaPrima;
                consumo.UnidadMedida = item.UnidadMedida;
                consumo.Cantidad = cantidad;
                consumo.StockDisponible = stock;
                consumos.Add(consumo);
            }

            return consumos;
        }

        // Codigo de lote sugerido con el formato de la empresa: LOT-AAAAMM-NN (NN = id del producto con dos digitos).
        // Si ese codigo ya existe se le agrega un sufijo (-2, -3...). La pantalla lo deja editable.
        public string SugerirCodigoLote(int idProducto, DateTime fechaProduccion)
        {
            string baseCodigo = "LOT-" + fechaProduccion.ToString("yyyyMM", CultureInfo.InvariantCulture) + "-" + idProducto.ToString("00", CultureInfo.InvariantCulture);
            string codigo = baseCodigo;
            int numero = 2;

            while (datos.ExisteCodigoLote(codigo) && numero <= 99)
            {
                codigo = baseCodigo + "-" + numero;
                numero++;
            }

            return codigo;
        }

        // Devuelve "" si el rango es valido; si no, el mensaje del problema
        public string ValidarRango(DateTime desde, DateTime hasta)
        {
            if (desde.Date > hasta.Date)
            {
                return "La fecha inicial no puede ser mayor que la fecha final.";
            }
            return "";
        }

        // Historial de lotes; idProducto = 0 para todos los productos
        public List<LoteProducido> ListarLotes(DateTime desde, DateTime hasta, int idProducto)
        {
            if (!TieneAcceso() || ValidarRango(desde, hasta) != "")
            {
                return new List<LoteProducido>();
            }
            return datos.ListarLotes(desde, hasta, idProducto);
        }

        // Materia prima consumida por un lote
        public List<ConsumoMateria> ListarConsumo(int idLote)
        {
            if (!TieneAcceso())
            {
                return new List<ConsumoMateria>();
            }
            return datos.ListarConsumo(idLote);
        }

        // ---------- Registrar la produccion ----------

        // Valida y guarda la produccion. Devuelve "" si todo salio bien (y el id del lote en idLote);
        // si no, el mensaje del problema (idLote queda en 0). Un fallo de la BD lanza SqlException:
        // la pantalla debe capturarlo. La pantalla llena IdProducto, IdPunto, CodigoLote, FechaProduccion,
        // FechaVencimiento, Cantidad, Observaciones y Consumos; el usuario lo completa este metodo.
        public string RegistrarProduccion(Produccion produccion, out int idLote)
        {
            idLote = 0;

            if (Sesion.UsuarioActual == null || Sesion.SedeActual == null)
            {
                return "No hay una sesión activa.";
            }

            if (!TieneAcceso())
            {
                return "Tu rol no tiene permiso para registrar producción.";
            }

            if (!inventarioNegocio.SedePermitida(produccion.IdPunto))
            {
                return "No tienes acceso a esa sede.";
            }

            // El producto debe existir (se lee el catalogo de la sede)
            bool productoExiste = false;
            foreach (ProductoVenta p in inventarioNegocio.ListarProductos(produccion.IdPunto))
            {
                if (p.IdProducto == produccion.IdProducto)
                {
                    productoExiste = true;
                }
            }

            if (produccion.IdProducto <= 0 || !productoExiste)
            {
                return "Elige un producto.";
            }

            // Cantidad producida
            if (produccion.Cantidad <= 0)
            {
                return "La cantidad producida debe ser mayor que cero.";
            }

            if (produccion.Cantidad != Math.Truncate(produccion.Cantidad))
            {
                return "La cantidad producida debe ser un número entero de unidades.";
            }

            if (produccion.Cantidad > InventarioNegocio.CantidadMaxima)
            {
                return "La cantidad producida es demasiado grande (máximo " + InventarioNegocio.CantidadMaxima.ToString("0") + " por producción).";
            }

            // Codigo de lote
            produccion.CodigoLote = (produccion.CodigoLote == null) ? "" : produccion.CodigoLote.Trim();

            if (produccion.CodigoLote == "")
            {
                return "El código de lote es obligatorio.";
            }

            if (produccion.CodigoLote.Length > LargoMaximoCodigo)
            {
                return "El código de lote es demasiado largo (máximo " + LargoMaximoCodigo + " caracteres).";
            }

            if (datos.ExisteCodigoLote(produccion.CodigoLote))
            {
                return "Ya existe un lote con el código \"" + produccion.CodigoLote + "\".";
            }

            // Fechas (la tabla exige que el vencimiento sea posterior a la produccion)
            if (produccion.FechaProduccion.Date > DateTime.Today)
            {
                return "La fecha de producción no puede ser futura.";
            }

            if (produccion.FechaVencimiento.Date <= produccion.FechaProduccion.Date)
            {
                return "La fecha de vencimiento debe ser posterior a la fecha de producción.";
            }

            produccion.Observaciones = (produccion.Observaciones == null) ? "" : produccion.Observaciones.Trim();

            if (produccion.Observaciones.Length > LargoMaximoObservaciones)
            {
                return "Las observaciones son demasiado largas (máximo " + LargoMaximoObservaciones + " caracteres).";
            }

            // Consumo de materia prima: al menos una linea, sin repetir materias
            if (produccion.Consumos == null || produccion.Consumos.Count == 0)
            {
                return "Registra al menos una materia prima consumida.";
            }

            List<int> materiasVistas = new List<int>();

            foreach (ConsumoMateria c in produccion.Consumos)
            {
                string nombre = (c.MateriaPrima == null || c.MateriaPrima == "") ? "la materia prima" : "\"" + c.MateriaPrima + "\"";

                if (c.IdMateriaPrima <= 0)
                {
                    return "Hay una línea de consumo sin materia prima.";
                }

                if (materiasVistas.Contains(c.IdMateriaPrima))
                {
                    return "La materia prima " + nombre + " está repetida. Une las cantidades en una sola línea.";
                }
                materiasVistas.Add(c.IdMateriaPrima);

                if (c.Cantidad <= 0)
                {
                    return "La cantidad consumida de " + nombre + " debe ser mayor que cero.";
                }

                if (Math.Round(c.Cantidad, 2) != c.Cantidad)
                {
                    return "La cantidad consumida de " + nombre + " admite máximo 2 decimales.";
                }

                if (c.Cantidad > MateriaPrimaNegocio.CantidadMaxima)
                {
                    return "La cantidad consumida de " + nombre + " es demasiado grande.";
                }
            }

            produccion.IdUsuario = Sesion.UsuarioActual.IdUsuario;

            try
            {
                idLote = datos.RegistrarProduccion(produccion);
            }
            catch (InvalidOperationException ex)
            {
                // Stock de materia prima insuficiente o codigo de lote repetido: ya se hizo Rollback
                idLote = 0;
                return ex.Message;
            }

            return "";
        }
    }
}