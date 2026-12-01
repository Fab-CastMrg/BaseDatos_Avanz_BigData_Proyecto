using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using LaShiliquita.Entidades;
using LaShiliquita.Utilidades;
using Graficos = System.Windows.Forms.DataVisualization.Charting;

namespace LaShiliquita.Presentacion
{
    // Dibuja el grafico de un ReporteResultado, tanto en pantalla (UcReportes) como en una imagen (PDF).
    // Necesita la referencia a System.Windows.Forms.DataVisualization.
    public static class GraficoReporte
    {
        private static readonly Color[] Paleta = new Color[]
        {
            Color.FromArgb(111, 78, 55),
            Color.FromArgb(214, 140, 69),
            Color.FromArgb(176, 137, 104),
            Color.FromArgb(232, 196, 148),
            Color.FromArgb(139, 90, 43),
            Color.FromArgb(94, 129, 107),
            Color.FromArgb(192, 108, 90),
            Color.FromArgb(148, 163, 184)
        };

        // Grafico vacio con su area y su leyenda
        public static Graficos.Chart Crear()
        {
            Graficos.Chart chart = new Graficos.Chart();
            chart.BackColor = Color.White;

            // El control Chart lanza una excepcion si el diseño le asigna una altura de 0 al armar la pantalla
            chart.MinimumSize = new Size(120, 120);

            Graficos.ChartArea area = new Graficos.ChartArea("area");
            area.BackColor = Color.White;
            chart.ChartAreas.Add(area);

            Graficos.Legend leyenda = new Graficos.Legend("leyenda");
            leyenda.Docking = Graficos.Docking.Bottom;
            leyenda.Alignment = StringAlignment.Center;
            leyenda.TableStyle = Graficos.LegendTableStyle.Wide;
            leyenda.Font = Estilo.Fuente(10);
            leyenda.BackColor = Color.White;
            leyenda.Enabled = false;
            chart.Legends.Add(leyenda);

            return chart;
        }

        private static string Num(decimal valor)
        {
            return valor.ToString("0.##", CultureInfo.InvariantCulture);
        }

        // Llena el grafico con los datos del reporte (barras, linea, pastel o dona)
        public static void Cargar(Graficos.Chart chart, ReporteResultado r, bool conTitulo)
        {
            chart.Series.Clear();
            chart.Titles.Clear();

            Graficos.ChartArea area = chart.ChartAreas[0];
            Graficos.Legend leyenda = chart.Legends[0];

            bool circular = (r.TipoGrafico == ReporteResultado.GraficoPastel || r.TipoGrafico == ReporteResultado.GraficoDona);
            leyenda.Enabled = circular;

            // Los graficos circulares ocupan casi todo el espacio; la leyenda va abajo
            if (circular)
            {
                area.Position = new Graficos.ElementPosition(2, 8, 96, 74);
                area.InnerPlotPosition = new Graficos.ElementPosition(8, 6, 84, 88);
            }
            else
            {
                area.Position.Auto = true;
                area.InnerPlotPosition.Auto = true;
            }

            if (conTitulo && r.TituloGrafico != "")
            {
                Graficos.Title titulo = chart.Titles.Add(r.TituloGrafico);
                titulo.Font = Estilo.FuenteNegrita(10);
                titulo.ForeColor = Estilo.Texto;
            }

            if (r.Grafico.Count == 0)
            {
                Graficos.Title aviso = chart.Titles.Add("Sin datos en el periodo");
                aviso.Font = Estilo.Fuente(10);
                aviso.ForeColor = Estilo.TextoSuave;
                return;
            }

            Graficos.Series serie = new Graficos.Series("Datos");
            serie.Font = Estilo.Fuente(9);

            decimal total = 0;
            foreach (PuntoGrafico p in r.Grafico)
            {
                total += p.Valor;
            }

            if (circular)
            {
                serie.ChartType = (r.TipoGrafico == ReporteResultado.GraficoDona) ? Graficos.SeriesChartType.Doughnut : Graficos.SeriesChartType.Pie;
                serie.Legend = "leyenda";
                serie["PieLabelStyle"] = "Outside";
                serie.Font = Estilo.FuenteNegrita(10);
                serie.ToolTip = "#VALX: S/ #VAL{N2} (#PERCENT{P1})";
                serie["PieLineColor"] = "Gray";
                if (r.TipoGrafico == ReporteResultado.GraficoDona)
                {
                    serie["DoughnutRadius"] = "50";
                }

                for (int i = 0; i < r.Grafico.Count; i++)
                {
                    PuntoGrafico p = r.Grafico[i];
                    int indice = serie.Points.AddXY(p.Etiqueta, (double)p.Valor);

                    Graficos.DataPoint punto = serie.Points[indice];
                    punto.Color = Paleta[i % Paleta.Length];
                    punto.BorderColor = Color.White;
                    punto.BorderWidth = 2;
                    punto.LegendText = p.Etiqueta;

                    decimal porcentaje = (total > 0) ? Math.Round(p.Valor / total * 100, 0) : 0;
                    punto.Label = (porcentaje >= 4) ? porcentaje.ToString("0", CultureInfo.InvariantCulture) + "%" : "";
                }
            }
            else
            {
                bool linea = (r.TipoGrafico == ReporteResultado.GraficoLinea);
                int cantidad = r.Grafico.Count;

                area.AxisX.MajorGrid.Enabled = false;
                area.AxisX.Interval = (cantidad <= 31) ? 1 : 0;
                area.AxisX.LabelStyle.Font = Estilo.Fuente(8.5f);
                area.AxisX.LabelStyle.Angle = (cantidad > 6) ? -45 : 0;
                area.AxisY.MajorGrid.LineColor = Color.Gainsboro;
                area.AxisY.LabelStyle.Font = Estilo.Fuente(9);

                if (linea)
                {
                    serie.ToolTip = "#VALX: #VAL{N2}";
                    serie.ChartType = Graficos.SeriesChartType.Line;
                    serie.BorderWidth = 3;
                    serie.Color = Estilo.Caramelo;
                }
                else
                {
                    serie.ToolTip = "#VALX: #VAL{N2}";
                    serie.ChartType = Graficos.SeriesChartType.Column;
                    serie.Color = Estilo.Caramelo;
                    serie["PointWidth"] = "0.6";
                }

                foreach (PuntoGrafico p in r.Grafico)
                {
                    int indice = serie.Points.AddXY(p.Etiqueta, (double)p.Valor);
                    Graficos.DataPoint punto = serie.Points[indice];

                    if (p.Etiqueta == "Egresos")
                    {
                        punto.Color = Estilo.Error;
                    }

                    // Con muchos puntos las etiquetas de valor se amontonan
                    punto.Label = (cantidad <= 12 && p.Valor != 0) ? Num(p.Valor) : "";
                }
            }

            chart.Series.Add(serie);
        }

        // Imagen PNG del grafico (para insertarla en el PDF)
        public static Bitmap Imagen(ReporteResultado r, int ancho, int alto)
        {
            Graficos.Chart chart = Crear();

            try
            {
                chart.Size = new Size(ancho, alto);
                Cargar(chart, r, true);

                using (MemoryStream ms = new MemoryStream())
                {
                    chart.SaveImage(ms, Graficos.ChartImageFormat.Png);
                    ms.Position = 0;

                    // Se copia para que el Bitmap no dependa del flujo de memoria
                    using (Image original = Image.FromStream(ms))
                    {
                        return new Bitmap(original);
                    }
                }
            }
            finally
            {
                chart.Dispose();
            }
        }
    }
}