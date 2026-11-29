using System;
using System.Collections.Generic;
using LaShiliquita.Datos;
using LaShiliquita.Entidades;
using LaShiliquita.Utilidades;

namespace LaShiliquita.Negocio
{
    public class CajaNegocio
    {
        public const int LargoMaximoConcepto = 150;
        public const int LargoMaximoObservacion = 200;
        public const decimal MontoMaximo = 1000000m;

        // Tipos de movimiento permitidos al registrar a mano.
        // El tipo 3 (compra de materia prima) solo lo genera el modulo de compras.
        public static readonly int[] TiposIngresoManual = new int[] { 1, 2 };
        public static readonly int[] TiposEgresoManual = new int[] { 4, 5, 6 };

        private CajaDatos datos = new CajaDatos();
        private InventarioNegocio inventarioNegocio = new InventarioNegocio();

        // Gerente, Administrador y Vendedor (ver Sesion.TieneAcceso)
        public bool TieneAcceso()
        {
            return Sesion.TieneAcceso("Caja");
        }

        // Gerente y Administrador eligen la sede; los demas usan la de su sesion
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

        // Id de la caja de una sede si el usuario puede usarla; 0 si no
        private int CajaDe(int idPunto)
        {
            if (!TieneAcceso())
            {
                return 0;
            }

            foreach (Sede sede in inventarioNegocio.ObtenerSedesDisponibles())
            {
                if (sede.IdPunto == idPunto)
                {
                    return sede.IdCaja;
                }
            }
            return 0;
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

        // ---------- Movimientos ----------

        public List<TipoMovimiento> ListarTiposIngreso()
        {
            if (!TieneAcceso())
            {
                return new List<TipoMovimiento>();
            }
            return datos.ListarTipos(TiposIngresoManual);
        }

        public List<TipoMovimiento> ListarTiposEgreso()
        {
            if (!TieneAcceso())
            {
                return new List<TipoMovimiento>();
            }
            return datos.ListarTipos(TiposEgresoManual);
        }

        // filtro: 0 = ingresos y egresos, 1 = solo ingresos, 2 = solo egresos
        public List<MovimientoCaja> ListarMovimientos(int idPunto, DateTime desde, DateTime hasta, int filtro)
        {
            int idCaja = CajaDe(idPunto);

            if (idCaja == 0 || ValidarRango(desde, hasta) != "")
            {
                return new List<MovimientoCaja>();
            }
            return datos.ListarMovimientos(idCaja, desde, hasta, filtro);
        }

        public ResumenCaja ObtenerTotales(int idPunto, DateTime desde, DateTime hasta)
        {
            int idCaja = CajaDe(idPunto);

            if (idCaja == 0 || ValidarRango(desde, hasta) != "")
            {
                return new ResumenCaja();
            }
            return datos.ObtenerTotales(idCaja, desde, hasta);
        }

        // Valida y registra un ingreso o egreso manual. Devuelve "" si salio bien; si no, el mensaje del problema.
        // La pantalla llena EsIngreso, IdPunto, IdTipoMovimiento, Concepto, Observacion y Monto.
        // Un fallo de la BD lanza SqlException: la pantalla debe capturarlo.
        public string RegistrarMovimiento(MovimientoCaja movimiento)
        {
            if (Sesion.UsuarioActual == null || Sesion.SedeActual == null)
            {
                return "No hay una sesión activa.";
            }

            if (!TieneAcceso())
            {
                return "Tu rol no tiene permiso para usar la caja.";
            }

            int idCaja = CajaDe(movimiento.IdPunto);
            if (idCaja == 0)
            {
                return "No tienes acceso a la caja de esa sede.";
            }

            int[] permitidos = movimiento.EsIngreso ? TiposIngresoManual : TiposEgresoManual;
            if (Array.IndexOf(permitidos, movimiento.IdTipoMovimiento) < 0)
            {
                return "Elige el tipo de movimiento.";
            }

            movimiento.Concepto = (movimiento.Concepto == null) ? "" : movimiento.Concepto.Trim();
            movimiento.Observacion = (movimiento.Observacion == null) ? "" : movimiento.Observacion.Trim();

            if (movimiento.Concepto == "")
            {
                return "El concepto es obligatorio.";
            }

            if (movimiento.Concepto.Length > LargoMaximoConcepto)
            {
                return "El concepto es demasiado largo (máximo " + LargoMaximoConcepto + " caracteres).";
            }

            if (movimiento.Observacion.Length > LargoMaximoObservacion)
            {
                return "La observación es demasiado larga (máximo " + LargoMaximoObservacion + " caracteres).";
            }

            if (movimiento.Monto <= 0)
            {
                return "El monto debe ser mayor que cero.";
            }

            if (Math.Round(movimiento.Monto, 2) != movimiento.Monto)
            {
                return "El monto admite máximo 2 decimales.";
            }

            if (movimiento.Monto > MontoMaximo)
            {
                return "El monto es demasiado grande (máximo S/ " + MontoMaximo.ToString("0") + ").";
            }

            movimiento.IdCaja = idCaja;
            movimiento.IdUsuario = Sesion.UsuarioActual.IdUsuario;

            movimiento.IdMovimiento = datos.RegistrarMovimiento(movimiento);
            return "";
        }

        // ---------- Cierre de caja ----------

        // Calcula (sin guardar) el cierre del periodo abierto de la sede.
        // - Si la caja ya tuvo cierres: el periodo empieza en el ultimo cierre y el saldo inicial es su monto contado
        //   (desdeManual y saldoManual se ignoran).
        // - Si es el primer cierre: se usan desdeManual y saldoManual; si vienen vacios, el inicio es hoy a las 00:00
        //   y el saldo inicial es el de la caja. Asi no se cuentan las ventas de ejemplo anteriores.
        // Devuelve "" si salio bien (y el cierre en "cierre"); si no, el mensaje del problema (cierre = null).
        public string PrepararCierre(int idPunto, DateTime? desdeManual, decimal? saldoManual, out CierreCaja cierre)
        {
            cierre = null;

            int idCaja = CajaDe(idPunto);
            if (idCaja == 0)
            {
                return "No tienes acceso a la caja de esa sede.";
            }

            DateTime ahora = datos.ObtenerFechaServidor();
            CierreCaja ultimo = datos.ObtenerUltimoCierre(idCaja);

            DateTime desde;
            decimal saldoInicial;
            bool primero = (ultimo == null);

            if (primero)
            {
                desde = desdeManual.HasValue ? desdeManual.Value : ahora.Date;
                saldoInicial = saldoManual.HasValue ? saldoManual.Value : datos.ObtenerSaldoInicialCaja(idCaja);

                if (desde >= ahora)
                {
                    return "La fecha de inicio del periodo debe ser anterior al momento actual.";
                }

                if (saldoInicial < 0)
                {
                    return "El saldo inicial no puede ser negativo.";
                }

                if (Math.Round(saldoInicial, 2) != saldoInicial)
                {
                    return "El saldo inicial admite máximo 2 decimales.";
                }

                if (saldoInicial > MontoMaximo)
                {
                    return "El saldo inicial es demasiado grande.";
                }
            }
            else
            {
                desde = ultimo.FechaCierre;
                saldoInicial = ultimo.MontoContado;
            }

            cierre = datos.CalcularCierre(idCaja, desde, ahora, saldoInicial);
            cierre.IdPunto = idPunto;
            cierre.EsPrimerCierre = primero;
            return "";
        }

        // Valida y guarda el cierre calculado por PrepararCierre. La pantalla solo agrega MontoContado y Observaciones.
        // Devuelve "" si salio bien (y el id del cierre en idCierre); si no, el mensaje del problema.
        // Si la caja cambio mientras se revisaba, el mensaje lo dice y la pantalla debe volver a calcular.
        // Un fallo de la BD lanza SqlException: la pantalla debe capturarlo.
        public string RegistrarCierre(CierreCaja cierre, out int idCierre)
        {
            idCierre = 0;

            if (Sesion.UsuarioActual == null || Sesion.SedeActual == null)
            {
                return "No hay una sesión activa.";
            }

            if (!TieneAcceso())
            {
                return "Tu rol no tiene permiso para usar la caja.";
            }

            int idCaja = CajaDe(cierre.IdPunto);
            if (idCaja == 0 || idCaja != cierre.IdCaja)
            {
                return "No tienes acceso a la caja de esa sede.";
            }

            if (cierre.MontoContado < 0)
            {
                return "El monto contado no puede ser negativo.";
            }

            if (Math.Round(cierre.MontoContado, 2) != cierre.MontoContado)
            {
                return "El monto contado admite máximo 2 decimales.";
            }

            if (cierre.MontoContado > MontoMaximo)
            {
                return "El monto contado es demasiado grande.";
            }

            cierre.Observaciones = (cierre.Observaciones == null) ? "" : cierre.Observaciones.Trim();

            if (cierre.Observaciones.Length > LargoMaximoObservacion)
            {
                return "Las observaciones son demasiado largas (máximo " + LargoMaximoObservacion + " caracteres).";
            }

            cierre.IdUsuario = Sesion.UsuarioActual.IdUsuario;

            try
            {
                idCierre = datos.RegistrarCierre(cierre);
            }
            catch (InvalidOperationException ex)
            {
                idCierre = 0;
                return ex.Message;
            }

            cierre.IdCierre = idCierre;
            return "";
        }

        // Cierres anteriores de la sede (por fecha de cierre)
        public List<CierreCaja> ListarCierres(int idPunto, DateTime desde, DateTime hasta)
        {
            int idCaja = CajaDe(idPunto);

            if (idCaja == 0 || ValidarRango(desde, hasta) != "")
            {
                return new List<CierreCaja>();
            }
            return datos.ListarCierres(idCaja, desde, hasta);
        }
    }
}