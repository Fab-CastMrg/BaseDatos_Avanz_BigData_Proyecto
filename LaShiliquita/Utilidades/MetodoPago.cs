using System.Globalization;
using System.Text;

namespace LaShiliquita.Utilidades
{
    // La columna pagos.metodo_pago es texto libre: esta ayuda la reduce a los nombres que usa el sistema
    public static class MetodoPago
    {
        public const string Efectivo = "Efectivo";
        public const string Yape = "Yape";
        public const string Plin = "Plin";
        public const string Tarjeta = "Tarjeta";
        public const string Otros = "Otros";

        // Orden en que se muestran en los graficos y tablas
        public static readonly string[] Todos = new string[] { Efectivo, Yape, Plin, Tarjeta, Otros };

        // Ignora mayusculas, tildes y espacios sobrantes; "Tarjeta de credito" y similares cuentan como Tarjeta.
        // Cualquier otro valor (o vacio) es "Otros".
        public static string Normalizar(string metodo)
        {
            if (string.IsNullOrWhiteSpace(metodo))
            {
                return Otros;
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

            if (clave == "efectivo")
            {
                return Efectivo;
            }
            if (clave == "yape")
            {
                return Yape;
            }
            if (clave == "plin")
            {
                return Plin;
            }
            if (clave.StartsWith("tarjeta"))
            {
                return Tarjeta;
            }

            return Otros;
        }
    }
}