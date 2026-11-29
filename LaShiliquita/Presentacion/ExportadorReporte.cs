using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using LaShiliquita.Entidades;
using LaShiliquita.Utilidades;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace LaShiliquita.Presentacion
{
    // Guarda un ReporteResultado en un archivo CSV (para Excel) o PDF.
    // El PDF usa el paquete NuGet PDFsharp 1.50.5147.
    public static class ExportadorReporte
    {
        // ---------- CSV ----------

        // Texto entre comillas si tiene coma, comilla o salto de linea
        private static string CampoCsv(string valor)
        {
            if (valor == null)
            {
                return "";
            }

            if (valor.IndexOfAny(new char[] { ',', '"', '\r', '\n' }) >= 0)
            {
                return "\"" + valor.Replace("\"", "\"\"") + "\"";
            }
            return valor;
        }

        private static string LineaCsv(IList<string> campos)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < campos.Count; i++)
            {
                if (i > 0)
                {
                    sb.Append(',');
                }
                sb.Append(CampoCsv(campos[i]));
            }
            return sb.ToString();
        }

        // CSV en UTF-8 con BOM (Excel muestra bien las tildes), separado por comas y con punto decimal
        public static void GuardarCsv(ReporteResultado r, string ruta)
        {
            using (StreamWriter escritor = new StreamWriter(ruta, false, new UTF8Encoding(true)))
            {
                escritor.WriteLine(CampoCsv(r.Titulo));
                escritor.WriteLine(CampoCsv(r.Subtitulo));
                escritor.WriteLine();
                escritor.WriteLine(LineaCsv(r.Columnas));

                foreach (string[] fila in r.Filas)
                {
                    escritor.WriteLine(LineaCsv(fila));
                }

                if (r.Totales != null)
                {
                    escritor.WriteLine(LineaCsv(r.Totales));
                }

                if (r.Nota != "")
                {
                    escritor.WriteLine();
                    escritor.WriteLine(CampoCsv(r.Nota));
                }
            }
        }

        // ---------- PDF ----------

        // Guarda el reporte en un PDF A4 horizontal: encabezado, tabla (con salto de pagina), totales, nota y grafico.
        // "grafico" puede ser null si el reporte no tiene grafico.
        public static void GuardarPdf(ReporteResultado r, string ruta, Image grafico)
        {
            HojaPdf hoja = new HojaPdf(r.Titulo);

            try
            {
                hoja.Encabezado(r);
                hoja.Tabla(r);

                if (r.Nota != "")
                {
                    hoja.Parrafo(r.Nota);
                }

                if (grafico != null)
                {
                    hoja.Imagen(grafico);
                }

                hoja.Cerrar();
                hoja.Documento.Save(ruta);
            }
            finally
            {
                hoja.Liberar();
            }
        }

        // Ayuda para escribir paginas: lleva la pagina actual, la posicion vertical y las fuentes
        private class HojaPdf
        {
            private const double Margen = 40;
            private const double AltoFila = 18;
            private const double Relleno = 6;

            public PdfDocument Documento;

            private PdfPage pagina;
            private XGraphics gfx;
            private double y;
            private int numeroPagina = 0;
            private bool cerrado = false;

            private XFont fuente = new XFont("Arial", 9, XFontStyle.Regular);
            private XFont negrita = new XFont("Arial", 9, XFontStyle.Bold);
            private XFont fuenteTitulo = new XFont("Arial", 16, XFontStyle.Bold);
            private XFont fuenteMarca = new XFont("Arial", 10, XFontStyle.Bold);
            private XFont fuentePequena = new XFont("Arial", 8, XFontStyle.Regular);

            private XBrush cafe = new XSolidBrush(XColor.FromArgb(111, 78, 55));
            private XBrush zebra = new XSolidBrush(XColor.FromArgb(248, 244, 238));
            private XBrush totales = new XSolidBrush(XColor.FromArgb(236, 227, 214));
            private XBrush rojoClaro = new XSolidBrush(XColor.FromArgb(254, 226, 226));

            private List<XImage> imagenesPdf = new List<XImage>();
            private List<string> archivosTemporales = new List<string>();

            private double[] anchos = null;
            private string[] encabezados = null;
            private bool[] numericas = null;

            public HojaPdf(string titulo)
            {
                Documento = new PdfDocument();
                Documento.Info.Title = titulo;
                Documento.Info.Author = "La Shiliquita";
                NuevaPagina();
            }

            // Las medidas de la pagina son XUnit: se pasan a double antes de operar con ellas
            private double AnchoPagina
            {
                get { double ancho = pagina.Width; return ancho; }
            }

            private double AltoPagina
            {
                get { double alto = pagina.Height; return alto; }
            }

            private double AnchoUtil
            {
                get { return AnchoPagina - 2 * Margen; }
            }

            private double Limite
            {
                get { return AltoPagina - Margen - 14; }
            }

            private void NuevaPagina()
            {
                if (gfx != null)
                {
                    Pie();
                    gfx.Dispose();
                }

                pagina = Documento.AddPage();
                pagina.Size = PdfSharp.PageSize.A4;
                pagina.Orientation = PdfSharp.PageOrientation.Landscape;
                gfx = XGraphics.FromPdfPage(pagina);
                numeroPagina++;
                y = Margen;
            }

            private void Pie()
            {
                gfx.DrawString("La Shiliquita · Página " + numeroPagina, fuentePequena, XBrushes.Gray,
                               new XRect(Margen, AltoPagina - Margen, AnchoUtil, 12), XStringFormats.TopRight);
            }

            // Cierra la ultima pagina (escribe su pie)
            public void Cerrar()
            {
                if (!cerrado)
                {
                    Pie();
                    gfx.Dispose();
                    gfx = null;
                    cerrado = true;
                }
            }

            public void Liberar()
            {
                if (gfx != null)
                {
                    gfx.Dispose();
                    gfx = null;
                }
                Documento.Dispose();

                foreach (XImage xi in imagenesPdf)
                {
                    xi.Dispose();
                }
                imagenesPdf.Clear();

                foreach (string ruta in archivosTemporales)
                {
                    try
                    {
                        File.Delete(ruta);
                    }
                    catch (IOException)
                    {
                        // Un temporal que no se pueda borrar no afecta al PDF
                    }
                }
                archivosTemporales.Clear();
            }

            // Recorta con "..." un texto que no cabe en el ancho dado
            private string Ajustar(string texto, XFont f, double ancho)
            {
                if (texto == null)
                {
                    return "";
                }

                if (gfx.MeasureString(texto, f).Width <= ancho)
                {
                    return texto;
                }

                string recortado = texto;
                while (recortado.Length > 1 && gfx.MeasureString(recortado + "...", f).Width > ancho)
                {
                    recortado = recortado.Substring(0, recortado.Length - 1);
                }
                return recortado + "...";
            }

            public void Encabezado(ReporteResultado r)
            {
                gfx.DrawString("LA SHILIQUITA", fuenteMarca, cafe, new XRect(Margen, y, AnchoUtil, 14), XStringFormats.TopLeft);
                y += 18;

                gfx.DrawString(Ajustar(r.Titulo, fuenteTitulo, AnchoUtil), fuenteTitulo, XBrushes.Black,
                               new XRect(Margen, y, AnchoUtil, 22), XStringFormats.TopLeft);
                y += 26;

                gfx.DrawString(Ajustar(r.Subtitulo, fuente, AnchoUtil), fuente, XBrushes.Gray,
                               new XRect(Margen, y, AnchoUtil, 14), XStringFormats.TopLeft);
                y += 14;

                string quien = (Sesion.UsuarioActual == null) ? "" : Sesion.UsuarioActual.NombreCompleto + " · ";
                gfx.DrawString("Generado por " + quien + DateTime.Now.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture),
                               fuentePequena, XBrushes.Gray, new XRect(Margen, y, AnchoUtil, 12), XStringFormats.TopLeft);
                y += 22;
            }

            // Ancho de cada columna segun su contenido; si no caben en la hoja se reducen en proporcion
            private void CalcularAnchos(ReporteResultado r)
            {
                int n = r.Columnas.Count;
                anchos = new double[n];
                encabezados = r.Columnas.ToArray();
                numericas = r.Numericas.ToArray();

                for (int i = 0; i < n; i++)
                {
                    anchos[i] = gfx.MeasureString(r.Columnas[i], negrita).Width;
                }

                foreach (string[] fila in r.Filas)
                {
                    for (int i = 0; i < n; i++)
                    {
                        anchos[i] = Math.Max(anchos[i], gfx.MeasureString(fila[i], fuente).Width);
                    }
                }

                if (r.Totales != null)
                {
                    for (int i = 0; i < n; i++)
                    {
                        anchos[i] = Math.Max(anchos[i], gfx.MeasureString(r.Totales[i], negrita).Width);
                    }
                }

                double suma = 0;
                for (int i = 0; i < n; i++)
                {
                    anchos[i] = Math.Min(anchos[i] + 2 * Relleno, 260);
                    suma += anchos[i];
                }

                if (suma > AnchoUtil)
                {
                    double factor = AnchoUtil / suma;
                    for (int i = 0; i < n; i++)
                    {
                        anchos[i] = anchos[i] * factor;
                    }
                }
            }

            private void Fila(string[] celdas, XFont f, XBrush fondo, XBrush letra)
            {
                double x = Margen;

                if (fondo != null)
                {
                    double total = 0;
                    for (int i = 0; i < anchos.Length; i++)
                    {
                        total += anchos[i];
                    }
                    gfx.DrawRectangle(fondo, x, y, total, AltoFila);
                }

                for (int i = 0; i < anchos.Length; i++)
                {
                    string texto = Ajustar(celdas[i], f, anchos[i] - 2 * Relleno);

                    if (numericas[i])
                    {
                        gfx.DrawString(texto, f, letra, new XRect(x, y + 4, anchos[i] - Relleno, AltoFila), XStringFormats.TopRight);
                    }
                    else
                    {
                        gfx.DrawString(texto, f, letra, new XRect(x + Relleno, y + 4, anchos[i] - Relleno, AltoFila), XStringFormats.TopLeft);
                    }
                    x += anchos[i];
                }

                y += AltoFila;
            }

            public void Tabla(ReporteResultado r)
            {
                CalcularAnchos(r);

                Fila(encabezados, negrita, cafe, XBrushes.White);

                int contador = 0;

                foreach (string[] fila in r.Filas)
                {
                    if (y + AltoFila > Limite)
                    {
                        NuevaPagina();
                        Fila(encabezados, negrita, cafe, XBrushes.White);
                    }

                    bool bajo = Array.IndexOf(fila, "Stock bajo") >= 0;
                    XBrush fondo = bajo ? rojoClaro : ((contador % 2 == 1) ? zebra : null);

                    Fila(fila, fuente, fondo, XBrushes.Black);
                    contador++;
                }

                if (r.Totales != null)
                {
                    if (y + AltoFila > Limite)
                    {
                        NuevaPagina();
                        Fila(encabezados, negrita, cafe, XBrushes.White);
                    }
                    Fila(r.Totales, negrita, totales, XBrushes.Black);
                }

                y += 10;
            }

            // Texto largo repartido en varias lineas
            public void Parrafo(string texto)
            {
                string[] palabras = texto.Split(' ');
                string linea = "";

                foreach (string palabra in palabras)
                {
                    string prueba = (linea == "") ? palabra : linea + " " + palabra;

                    if (gfx.MeasureString(prueba, fuente).Width > AnchoUtil && linea != "")
                    {
                        EscribirLinea(linea);
                        linea = palabra;
                    }
                    else
                    {
                        linea = prueba;
                    }
                }

                if (linea != "")
                {
                    EscribirLinea(linea);
                }

                y += 8;
            }

            private void EscribirLinea(string linea)
            {
                if (y + 14 > Limite)
                {
                    NuevaPagina();
                }

                gfx.DrawString(linea, fuente, XBrushes.Gray, new XRect(Margen, y, AnchoUtil, 14), XStringFormats.TopLeft);
                y += 13;
            }

            // Inserta el grafico (respeta la proporcion) y pasa de pagina si no cabe
            public void Imagen(Image imagen)
            {
                double ancho = Math.Min(AnchoUtil, 520);
                double alto = ancho * imagen.Height / imagen.Width;

                if (y + alto > Limite)
                {
                    NuevaPagina();
                }

                // Se pasa por un archivo PNG temporal (XImage.FromFile existe en todas las versiones de PDFsharp).
                // La imagen y el archivo se liberan en Liberar(), despues de guardar el PDF.
                string temporal = Path.Combine(Path.GetTempPath(), "shiliquita_" + Guid.NewGuid().ToString("N") + ".png");
                imagen.Save(temporal, System.Drawing.Imaging.ImageFormat.Png);
                archivosTemporales.Add(temporal);

                XImage xi = XImage.FromFile(temporal);
                imagenesPdf.Add(xi);
                gfx.DrawImage(xi, Margen, y, ancho, alto);

                y += alto + 8;
            }
        }
    }
}