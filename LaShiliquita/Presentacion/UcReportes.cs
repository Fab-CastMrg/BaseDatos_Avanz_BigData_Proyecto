using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using LaShiliquita.Entidades;
using LaShiliquita.Negocio;
using LaShiliquita.Utilidades;
using Graficos = System.Windows.Forms.DataVisualization.Charting;

namespace LaShiliquita.Presentacion
{
    // Modulo de reportes: se elige el reporte, el rango de fechas y la sede; se ve la tabla y el grafico,
    // y se puede exportar a CSV (Excel) o PDF.
    // Necesita la referencia a System.Windows.Forms.DataVisualization y el paquete PDFsharp (para el PDF).
    // La interfaz se construye por codigo (no usa el diseñador).
    public class UcReportes : UserControl
    {
        private ReporteNegocio negocio = new ReporteNegocio();

        private ReporteResultado resultadoActual = null;

        private bool cargando = false;   // evita reacciones en cadena al llenar los controles por codigo

        private ComboBox cboReporte;
        private DateTimePicker dtpDesde;
        private DateTimePicker dtpHasta;
        private ComboBox cboSede;
        private ComboBox cboAgrupacion;
        private Label lblDesde;
        private Label lblHasta;
        private Label lblSede;

        private Label lblTitulo;
        private Label lblSubtitulo;
        private DataGridView dgvTabla;
        private Panel pnlGrafico;
        private Graficos.Chart chart;
        private Label lblNota;
        private Label lblMensaje;

        public UcReportes()
        {
            ConstruirInterfaz();
            this.Load += UcReportes_Load;
        }

        // ---------- Construccion de la interfaz ----------

        private void ConstruirInterfaz()
        {
            this.BackColor = Estilo.Fondo;

            // Tabla (Fill)
            dgvTabla = new DataGridView();
            dgvTabla.Dock = DockStyle.Fill;
            dgvTabla.ReadOnly = true;
            dgvTabla.AllowUserToAddRows = false;
            dgvTabla.AllowUserToDeleteRows = false;
            dgvTabla.AllowUserToResizeRows = false;
            dgvTabla.MultiSelect = false;
            dgvTabla.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvTabla.RowHeadersVisible = false;
            dgvTabla.BackgroundColor = Color.White;
            dgvTabla.BorderStyle = BorderStyle.None;
            dgvTabla.Font = Estilo.Fuente(10);
            dgvTabla.RowTemplate.Height = 30;
            dgvTabla.EnableHeadersVisualStyles = false;
            dgvTabla.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgvTabla.ColumnHeadersHeight = 34;
            dgvTabla.ColumnHeadersDefaultCellStyle.BackColor = Estilo.Cafe;
            dgvTabla.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgvTabla.ColumnHeadersDefaultCellStyle.SelectionBackColor = Estilo.Cafe;
            dgvTabla.DefaultCellStyle.SelectionBackColor = Estilo.Caramelo;
            dgvTabla.DefaultCellStyle.SelectionForeColor = Color.White;

            // Grafico (Right): solo se ve si el reporte tiene grafico
            chart = GraficoReporte.Crear();
            chart.Dock = DockStyle.Fill;
            chart.Cursor = Cursors.Hand;
            chart.DoubleClick += Chart_DoubleClick;

            pnlGrafico = new Panel();
            pnlGrafico.Dock = DockStyle.Right;
            pnlGrafico.Width = 600;
            pnlGrafico.Padding = new Padding(10);
            pnlGrafico.BackColor = Color.White;
            pnlGrafico.Visible = false;
            pnlGrafico.Controls.Add(chart);

            // Mensajes y nota (Bottom)
            lblNota = new Label();
            lblNota.Dock = DockStyle.Bottom;
            lblNota.Height = 40;
            lblNota.Font = Estilo.Fuente(9);
            lblNota.ForeColor = Estilo.TextoSuave;
            lblNota.TextAlign = ContentAlignment.MiddleLeft;

            lblMensaje = new Label();
            lblMensaje.Dock = DockStyle.Bottom;
            lblMensaje.Height = 28;
            lblMensaje.Font = Estilo.Fuente(9.5f);
            lblMensaje.ForeColor = Estilo.TextoSuave;
            lblMensaje.TextAlign = ContentAlignment.MiddleLeft;

            // Titulo y subtitulo del reporte (Top)
            Panel pnlTitulo = new Panel();
            pnlTitulo.Dock = DockStyle.Top;
            pnlTitulo.Height = 62;

            lblTitulo = new Label();
            lblTitulo.AutoSize = false;
            lblTitulo.Location = new Point(0, 6);
            lblTitulo.Size = new Size(900, 28);
            lblTitulo.Font = Estilo.FuenteNegrita(13);
            lblTitulo.ForeColor = Estilo.Texto;

            lblSubtitulo = new Label();
            lblSubtitulo.AutoSize = false;
            lblSubtitulo.Location = new Point(0, 34);
            lblSubtitulo.Size = new Size(900, 22);
            lblSubtitulo.Font = Estilo.Fuente(10);
            lblSubtitulo.ForeColor = Estilo.TextoSuave;

            pnlTitulo.Controls.Add(lblTitulo);
            pnlTitulo.Controls.Add(lblSubtitulo);

            // Filtros y acciones (Top)
            Panel pnlFiltros = new Panel();
            pnlFiltros.Dock = DockStyle.Top;
            pnlFiltros.Height = 90;

            Label lblReporte = CrearEtiqueta("Reporte:", 0, 13);

            cboReporte = new ComboBox();
            cboReporte.DropDownStyle = ComboBoxStyle.DropDownList;
            cboReporte.Font = Estilo.Fuente(10);
            cboReporte.Location = new Point(64, 9);
            cboReporte.Width = 400;
            foreach (string nombre in ReporteNegocio.Nombres)
            {
                cboReporte.Items.Add(nombre);
            }

            Button btnGenerar = CrearBoton("Generar", 480, 6, 100, 32, Estilo.Caramelo, Color.White);
            btnGenerar.Click += BtnGenerar_Click;

            Button btnCsv = CrearBoton("Exportar CSV", 592, 6, 130, 32, Color.White, Estilo.Texto);
            ConContorno(btnCsv, Estilo.TextoSuave);
            btnCsv.Click += BtnCsv_Click;

            Button btnPdf = CrearBoton("Exportar PDF", 734, 6, 130, 32, Color.White, Estilo.Texto);
            ConContorno(btnPdf, Estilo.TextoSuave);
            btnPdf.Click += BtnPdf_Click;

            lblDesde = CrearEtiqueta("Desde:", 0, 56);

            dtpDesde = new DateTimePicker();
            dtpDesde.Format = DateTimePickerFormat.Short;
            dtpDesde.Font = Estilo.Fuente(10);
            dtpDesde.Location = new Point(48, 52);
            dtpDesde.Width = 110;
            dtpDesde.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

            lblHasta = CrearEtiqueta("Hasta:", 172, 56);

            dtpHasta = new DateTimePicker();
            dtpHasta.Format = DateTimePickerFormat.Short;
            dtpHasta.Font = Estilo.Fuente(10);
            dtpHasta.Location = new Point(218, 52);
            dtpHasta.Width = 110;
            dtpHasta.Value = DateTime.Today;

            lblSede = CrearEtiqueta("Sede:", 344, 56);

            cboSede = new ComboBox();
            cboSede.DropDownStyle = ComboBoxStyle.DropDownList;
            cboSede.DisplayMember = "Nombre";
            cboSede.Font = Estilo.Fuente(10);
            cboSede.Location = new Point(390, 52);
            cboSede.Width = 190;

            cboAgrupacion = new ComboBox();
            cboAgrupacion.DropDownStyle = ComboBoxStyle.DropDownList;
            cboAgrupacion.Font = Estilo.Fuente(10);
            cboAgrupacion.Location = new Point(592, 52);
            cboAgrupacion.Width = 130;
            foreach (string agrupacion in ReporteNegocio.Agrupaciones)
            {
                cboAgrupacion.Items.Add(agrupacion);
            }
            cboAgrupacion.SelectedIndex = 0;

            pnlFiltros.Controls.Add(lblReporte);
            pnlFiltros.Controls.Add(cboReporte);
            pnlFiltros.Controls.Add(btnGenerar);
            pnlFiltros.Controls.Add(btnCsv);
            pnlFiltros.Controls.Add(btnPdf);
            pnlFiltros.Controls.Add(lblDesde);
            pnlFiltros.Controls.Add(dtpDesde);
            pnlFiltros.Controls.Add(lblHasta);
            pnlFiltros.Controls.Add(dtpHasta);
            pnlFiltros.Controls.Add(lblSede);
            pnlFiltros.Controls.Add(cboSede);
            pnlFiltros.Controls.Add(cboAgrupacion);

            // Fill primero, luego Right, los Bottom y al final los Top (el ultimo agregado queda en el borde)
            this.Controls.Add(dgvTabla);
            this.Controls.Add(pnlGrafico);
            this.Controls.Add(lblNota);
            this.Controls.Add(lblMensaje);
            this.Controls.Add(pnlTitulo);
            this.Controls.Add(pnlFiltros);

            this.Resize += delegate { AjustarAnchoGrafico(); };
        }

        // El grafico ocupa cerca de la mitad del ancho disponible (la tabla conserva el resto)
        private void AjustarAnchoGrafico()
        {
            int ancho = (int)(this.Width * 0.5);
            if (ancho < 520)
            {
                ancho = 520;
            }
            if (ancho > this.Width - 380)
            {
                ancho = Math.Max(300, this.Width - 380);
            }
            pnlGrafico.Width = ancho;
        }

        // Doble clic en el grafico: se abre en una ventana grande para analizarlo con calma
        private void Chart_DoubleClick(object sender, EventArgs e)
        {
            if (resultadoActual == null || resultadoActual.TipoGrafico == ReporteResultado.SinGrafico || resultadoActual.Grafico.Count == 0)
            {
                return;
            }

            using (Form ventana = new Form())
            {
                ventana.Text = resultadoActual.Titulo;
                ventana.StartPosition = FormStartPosition.CenterParent;
                ventana.Size = new Size(1100, 760);
                ventana.BackColor = Color.White;

                Graficos.Chart grande = GraficoReporte.Crear();
                grande.Dock = DockStyle.Fill;
                ventana.Controls.Add(grande);
                GraficoReporte.Cargar(grande, resultadoActual, true);

                ventana.ShowDialog(this);
            }
        }

        // ---------- Ayudas para crear controles ----------

        private Label CrearEtiqueta(string texto, int x, int y)
        {
            Label etiqueta = new Label();
            etiqueta.Text = texto;
            etiqueta.AutoSize = true;
            etiqueta.Location = new Point(x, y);
            etiqueta.Font = Estilo.Fuente(10);
            etiqueta.ForeColor = Estilo.Texto;
            return etiqueta;
        }

        private Button CrearBoton(string texto, int x, int y, int ancho, int alto, Color fondo, Color letra)
        {
            Button boton = new Button();
            boton.Text = texto;
            boton.Location = new Point(x, y);
            boton.Size = new Size(ancho, alto);
            boton.FlatStyle = FlatStyle.Flat;
            boton.FlatAppearance.BorderSize = 0;
            boton.BackColor = fondo;
            boton.ForeColor = letra;
            boton.Font = Estilo.FuenteNegrita(10);
            boton.Cursor = Cursors.Hand;
            return boton;
        }

        private void ConContorno(Button boton, Color color)
        {
            boton.FlatAppearance.BorderSize = 1;
            boton.FlatAppearance.BorderColor = color;
        }

        private void Mensaje(string texto, bool esError)
        {
            lblMensaje.ForeColor = esError ? Estilo.Error : Estilo.TextoSuave;
            lblMensaje.Text = texto;
        }

        // ---------- Carga ----------

        private void UcReportes_Load(object sender, EventArgs e)
        {
            cargando = true;

            // "Todas las sedes" y las sedes a las que puede acceder el usuario
            Sede todas = new Sede();
            todas.IdPunto = 0;
            todas.Nombre = "Todas las sedes";
            cboSede.Items.Add(todas);

            foreach (Sede sede in negocio.ObtenerSedesDisponibles())
            {
                cboSede.Items.Add(sede);
            }
            cboSede.SelectedIndex = 0;

            cboReporte.SelectedIndex = 0;
            AplicarControles();

            cboReporte.SelectedIndexChanged += CboReporte_SelectedIndexChanged;

            cargando = false;

            GenerarReporte();
        }

        private void CboReporte_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cargando)
            {
                return;
            }

            AplicarControles();
            GenerarReporte();
        }

        // Activa solo los filtros que usa el reporte elegido
        private void AplicarControles()
        {
            int reporte = cboReporte.SelectedIndex;

            bool usaFechas = negocio.UsaFechas(reporte);
            dtpDesde.Enabled = usaFechas;
            dtpHasta.Enabled = usaFechas;
            lblDesde.Enabled = usaFechas;
            lblHasta.Enabled = usaFechas;

            bool usaSede = negocio.UsaSede(reporte);
            cboSede.Enabled = usaSede;
            lblSede.Enabled = usaSede;

            cboAgrupacion.Visible = negocio.UsaAgrupacion(reporte);
        }

        private void BtnGenerar_Click(object sender, EventArgs e)
        {
            GenerarReporte();
        }

        private void GenerarReporte()
        {
            int reporte = cboReporte.SelectedIndex;
            Sede sede = cboSede.SelectedItem as Sede;
            int idPunto = (sede == null) ? 0 : sede.IdPunto;

            ReporteResultado resultado;
            string error;

            try
            {
                error = negocio.Generar(reporte, dtpDesde.Value, dtpHasta.Value, idPunto, cboAgrupacion.SelectedIndex, out resultado);
            }
            catch (SqlException ex)
            {
                Mensaje("No se pudo generar el reporte: " + ex.Message, true);
                return;
            }

            if (error != "")
            {
                Mensaje(error, true);
                return;
            }

            resultadoActual = resultado;
            Mensaje("", false);
            MostrarResultado();
        }

        // ---------- Mostrar el resultado ----------

        private void MostrarResultado()
        {
            ReporteResultado r = resultadoActual;

            lblTitulo.Text = r.Titulo;
            lblSubtitulo.Text = r.Subtitulo;
            lblNota.Text = r.Nota;

            dgvTabla.Rows.Clear();
            dgvTabla.Columns.Clear();

            for (int i = 0; i < r.Columnas.Count; i++)
            {
                DataGridViewTextBoxColumn columna = new DataGridViewTextBoxColumn();
                columna.HeaderText = r.Columnas[i];
                columna.SortMode = DataGridViewColumnSortMode.NotSortable;

                if (i == 0)
                {
                    columna.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                    columna.MinimumWidth = 150;
                }
                else
                {
                    columna.AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
                }

                if (r.Numericas[i])
                {
                    columna.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    columna.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
                }

                dgvTabla.Columns.Add(columna);
            }

            foreach (string[] fila in r.Filas)
            {
                int indice = dgvTabla.Rows.Add((object[])fila);

                if (Array.IndexOf(fila, "Stock bajo") >= 0)
                {
                    dgvTabla.Rows[indice].DefaultCellStyle.BackColor = Color.FromArgb(254, 226, 226);
                }
            }

            if (r.Totales != null)
            {
                int indice = dgvTabla.Rows.Add((object[])r.Totales);
                dgvTabla.Rows[indice].DefaultCellStyle.Font = Estilo.FuenteNegrita(10);
                dgvTabla.Rows[indice].DefaultCellStyle.BackColor = Color.FromArgb(240, 234, 226);
            }

            dgvTabla.ClearSelection();

            bool hayGrafico = (r.TipoGrafico != ReporteResultado.SinGrafico);
            pnlGrafico.Visible = hayGrafico;

            if (hayGrafico)
            {
                GraficoReporte.Cargar(chart, r, true);
            }

            if (r.Filas.Count == 0)
            {
                Mensaje("El reporte no tiene datos para los filtros elegidos.", false);
            }
        }

        // ---------- Exportar ----------

        private string NombreArchivo()
        {
            string nombre = resultadoActual.Titulo + " " + DateTime.Today.ToString("yyyyMMdd", CultureInfo.InvariantCulture);

            foreach (char c in Path.GetInvalidFileNameChars())
            {
                nombre = nombre.Replace(c, '-');
            }
            return nombre;
        }

        private string PedirRuta(string filtro, string extension)
        {
            using (SaveFileDialog dialogo = new SaveFileDialog())
            {
                dialogo.Filter = filtro;
                dialogo.DefaultExt = extension;
                dialogo.AddExtension = true;
                dialogo.OverwritePrompt = true;
                dialogo.FileName = NombreArchivo();
                dialogo.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

                if (dialogo.ShowDialog(this.FindForm()) != DialogResult.OK)
                {
                    return "";
                }
                return dialogo.FileName;
            }
        }

        private void BtnCsv_Click(object sender, EventArgs e)
        {
            if (resultadoActual == null)
            {
                Mensaje("Primero genera un reporte.", true);
                return;
            }

            string ruta = PedirRuta("Archivo CSV (*.csv)|*.csv", "csv");
            if (ruta == "")
            {
                return;
            }

            try
            {
                ExportadorReporte.GuardarCsv(resultadoActual, ruta);
            }
            catch (IOException ex)
            {
                Mensaje("No se pudo guardar el CSV (¿está abierto en otro programa?): " + ex.Message, true);
                return;
            }
            catch (UnauthorizedAccessException ex)
            {
                Mensaje("No tienes permiso para guardar en esa carpeta: " + ex.Message, true);
                return;
            }

            Mensaje("CSV guardado en: " + ruta, false);
        }

        private void BtnPdf_Click(object sender, EventArgs e)
        {
            if (resultadoActual == null)
            {
                Mensaje("Primero genera un reporte.", true);
                return;
            }

            string ruta = PedirRuta("Archivo PDF (*.pdf)|*.pdf", "pdf");
            if (ruta == "")
            {
                return;
            }

            Bitmap imagen = null;

            try
            {
                if (resultadoActual.TipoGrafico != ReporteResultado.SinGrafico && resultadoActual.Grafico.Count > 0)
                {
                    imagen = GraficoReporte.Imagen(resultadoActual, 900, 420);
                }

                ExportadorReporte.GuardarPdf(resultadoActual, ruta, imagen);
            }
            catch (Exception ex)
            {
                // Aqui se capturan los fallos de archivo (en uso, sin permiso) y los de la libreria de PDF
                Mensaje("No se pudo generar el PDF: " + ex.Message, true);
                return;
            }
            finally
            {
                if (imagen != null)
                {
                    imagen.Dispose();
                }
            }

            Mensaje("PDF guardado en: " + ruta, false);

            if (MessageBox.Show(this.FindForm(), "El PDF se guardó correctamente.\n\n¿Quieres abrirlo ahora?", "Reporte en PDF",
                                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                try
                {
                    Process.Start(ruta);
                }
                catch (Exception ex)
                {
                    Mensaje("No se pudo abrir el PDF: " + ex.Message, true);
                }
            }
        }
    }
}