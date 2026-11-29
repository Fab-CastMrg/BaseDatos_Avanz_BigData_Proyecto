using System.Collections.Generic;

namespace LaShiliquita.Entidades
{
    // Resultado de un reporte ya formateado: una tabla (columnas, filas y totales como texto) y, si aplica,
    // los datos de un grafico. La pantalla de reportes, el CSV y el PDF muestran este mismo objeto.
    public class ReporteResultado
    {
        public const string SinGrafico = "";
        public const string GraficoBarras = "Barras";
        public const string GraficoLinea = "Linea";
        public const string GraficoPastel = "Pastel";
        public const string GraficoDona = "Dona";

        public string Titulo { get; set; }
        public string Subtitulo { get; set; }          // periodo y sede
        public string Nota { get; set; }               // aclaracion al pie ("" si no hay)

        public List<string> Columnas { get; set; }
        public List<bool> Numericas { get; set; }      // una por columna: true = se alinea a la derecha
        public List<string[]> Filas { get; set; }
        public string[] Totales { get; set; }          // fila de totales (mismo largo que Columnas) o null

        public string TipoGrafico { get; set; }        // una de las constantes de arriba
        public string TituloGrafico { get; set; }
        public List<PuntoGrafico> Grafico { get; set; }

        public ReporteResultado()
        {
            Titulo = "";
            Subtitulo = "";
            Nota = "";
            Columnas = new List<string>();
            Numericas = new List<bool>();
            Filas = new List<string[]>();
            Totales = null;
            TipoGrafico = SinGrafico;
            TituloGrafico = "";
            Grafico = new List<PuntoGrafico>();
        }

        public void AgregarColumna(string nombre, bool numerica)
        {
            Columnas.Add(nombre);
            Numericas.Add(numerica);
        }

        public void AgregarPunto(string etiqueta, decimal valor)
        {
            PuntoGrafico punto = new PuntoGrafico();
            punto.Etiqueta = etiqueta;
            punto.Valor = valor;
            Grafico.Add(punto);
        }
    }
}