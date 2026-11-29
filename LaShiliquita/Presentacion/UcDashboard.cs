using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using LaShiliquita.Entidades;
using LaShiliquita.Negocio;
using LaShiliquita.Utilidades;
using Graficos = System.Windows.Forms.DataVisualization.Charting;

namespace LaShiliquita.Presentacion
{
    // Pantalla de inicio: tarjetas con las cifras del dia, grafico de ventas de los ultimos 7 dias,
    // dos graficos circulares (metodo de pago y categoria) y los ultimos movimientos de caja.
    // Necesita la referencia a System.Windows.Forms.DataVisualization.
    // La interfaz se construye por codigo (no usa el diseñador).
    public class UcDashboard : UserControl
    {
        private DashboardNegocio negocio = new DashboardNegocio();

        private bool cargando = false;   // evita reacciones en cadena al llenar la lista de sedes

        // Colores de las porciones de los graficos circulares (tonos chocolate y complementarios)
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

        private ComboBox cboSede;
        private Label lblMensaje;

        private FlowLayoutPanel flpTarjetas;
        private Label lblVentasValor;
        private Label lblVentasSub;
        private Panel pnlIngresos;
        private Label lblIngresosValor;
        private Label lblIngresosSub;
        private Label lblProductosValor;
        private Label lblProductosSub;
        private Panel pnlStockAcento;
        private Label lblStockValor;
        private Label lblStockSub;

        private Graficos.Chart chartVentas;
        private Graficos.Chart chartMetodo;
        private Graficos.Chart chartCategoria;
        private DataGridView dgvMovimientos;
        private Label lblSinCaja;

        public UcDashboard()
        {
            ConstruirInterfaz();
            this.Load += UcDashboard_Load;
        }

        // ---------- Construccion de la interfaz ----------

        private void ConstruirInterfaz()
        {
            this.BackColor = Estilo.Fondo;

            // Mensajes (Bottom)
            lblMensaje = new Label();
            lblMensaje.Dock = DockStyle.Bottom;
            lblMensaje.Height = 26;
            lblMensaje.Font = Estilo.Fuente(9.5f);
            lblMensaje.ForeColor = Estilo.TextoSuave;
            lblMensaje.TextAlign = ContentAlignment.MiddleLeft;

            // Sede, saludo y boton de actualizar (Top)
            Panel pnlSede = new Panel();
            pnlSede.Dock = DockStyle.Top;
            pnlSede.Height = 46;

            Label lblSede = new Label();
            lblSede.Text = "Sede:";
            lblSede.AutoSize = true;
            lblSede.Location = new Point(0, 14);
            lblSede.Font = Estilo.Fuente(10);
            lblSede.ForeColor = Estilo.Texto;

            cboSede = new ComboBox();
            cboSede.DropDownStyle = ComboBoxStyle.DropDownList;
            cboSede.DisplayMember = "Nombre";
            cboSede.Font = Estilo.Fuente(10);
            cboSede.Location = new Point(48, 10);
            cboSede.Width = 220;
            cboSede.SelectedIndexChanged += CboSede_SelectedIndexChanged;

            Button btnActualizar = new Button();
            btnActualizar.Text = "Actualizar";
            btnActualizar.Location = new Point(284, 8);
            btnActualizar.Size = new Size(110, 32);
            btnActualizar.FlatStyle = FlatStyle.Flat;
            btnActualizar.FlatAppearance.BorderSize = 1;
            btnActualizar.FlatAppearance.BorderColor = Estilo.TextoSuave;
            btnActualizar.BackColor = Color.White;
            btnActualizar.ForeColor = Estilo.Texto;
            btnActualizar.Font = Estilo.FuenteNegrita(10);
            btnActualizar.Cursor = Cursors.Hand;
            btnActualizar.Click += BtnActualizar_Click;

            Label lblSaludo = new Label();
            lblSaludo.Text = "Bienvenido, " + Sesion.UsuarioActual.Nombres;
            lblSaludo.AutoSize = true;
            lblSaludo.Location = new Point(420, 12);
            lblSaludo.Font = Estilo.FuenteNegrita(12);
            lblSaludo.ForeColor = Estilo.Cafe;

            pnlSede.Controls.Add(lblSede);
            pnlSede.Controls.Add(cboSede);
            pnlSede.Controls.Add(btnActualizar);
            pnlSede.Controls.Add(lblSaludo);

            // Tarjetas con las cifras (Top)
            flpTarjetas = new FlowLayoutPanel();
            flpTarjetas.Dock = DockStyle.Top;
            flpTarjetas.Height = 112;
            flpTarjetas.WrapContents = false;
            flpTarjetas.Padding = new Padding(0, 4, 0, 4);

            Panel acento;   // la franja de color solo se guarda en la tarjeta de stock bajo, que cambia de color

            Panel tarjetaVentas = CrearTarjeta("Ventas de hoy", Estilo.Caramelo, out lblVentasValor, out lblVentasSub, out acento);
            pnlIngresos = CrearTarjeta("Ingresos de hoy", Estilo.Cafe, out lblIngresosValor, out lblIngresosSub, out acento);
            Panel tarjetaProductos = CrearTarjeta("Productos disponibles", Estilo.CafeClaro, out lblProductosValor, out lblProductosSub, out acento);
            Panel tarjetaStock = CrearTarjeta("Stock bajo", Estilo.Error, out lblStockValor, out lblStockSub, out pnlStockAcento);

            flpTarjetas.Controls.Add(tarjetaVentas);
            flpTarjetas.Controls.Add(pnlIngresos);
            flpTarjetas.Controls.Add(tarjetaProductos);
            flpTarjetas.Controls.Add(tarjetaStock);

            // Cuadricula de 2 x 2 con los graficos y los movimientos (Fill)
            TableLayoutPanel tabla = new TableLayoutPanel();
            tabla.Dock = DockStyle.Fill;
            tabla.ColumnCount = 2;
            tabla.RowCount = 2;
            tabla.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            tabla.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            tabla.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            tabla.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

            chartVentas = CrearChart(false);
            chartMetodo = CrearChart(true);
            chartCategoria = CrearChart(true);
            dgvMovimientos = CrearGridMovimientos();

            lblSinCaja = new Label();
            lblSinCaja.Dock = DockStyle.Fill;
            lblSinCaja.Font = Estilo.Fuente(10);
            lblSinCaja.ForeColor = Estilo.TextoSuave;
            lblSinCaja.TextAlign = ContentAlignment.MiddleCenter;
            lblSinCaja.Text = "Tu rol no tiene acceso a la caja.";
            lblSinCaja.Visible = false;

            Panel contenidoMovimientos = new Panel();
            contenidoMovimientos.Dock = DockStyle.Fill;
            contenidoMovimientos.Controls.Add(dgvMovimientos);
            contenidoMovimientos.Controls.Add(lblSinCaja);

            tabla.Controls.Add(CrearPanelGrafico("Ventas de los últimos 7 días (S/)", chartVentas), 0, 0);
            tabla.Controls.Add(CrearPanelGrafico("Ventas por método de pago (últimos 30 días)", chartMetodo), 1, 0);
            tabla.Controls.Add(CrearPanelGrafico("Ventas por categoría (últimos 30 días)", chartCategoria), 0, 1);
            tabla.Controls.Add(CrearPanelGrafico("Últimos movimientos de caja", contenidoMovimientos), 1, 1);

            // Fill primero, luego Bottom y al final los Top (el ultimo agregado queda mas arriba)
            this.Controls.Add(tabla);
            this.Controls.Add(lblMensaje);
            this.Controls.Add(flpTarjetas);
            this.Controls.Add(pnlSede);
        }

        // Tarjeta de una cifra: franja de color a la izquierda, titulo, valor grande y subtitulo
        private Panel CrearTarjeta(string titulo, Color acento, out Label valor, out Label subtitulo, out Panel franja)
        {
            Panel tarjeta = new Panel();
            tarjeta.Size = new Size(250, 96);
            tarjeta.Margin = new Padding(0, 0, 12, 0);
            tarjeta.BackColor = Color.White;

            franja = new Panel();
            franja.Dock = DockStyle.Left;
            franja.Width = 6;
            franja.BackColor = acento;

            Label lblTitulo = new Label();
            lblTitulo.Text = titulo;
            lblTitulo.AutoSize = false;
            lblTitulo.Location = new Point(18, 10);
            lblTitulo.Size = new Size(224, 20);
            lblTitulo.Font = Estilo.Fuente(9.5f);
            lblTitulo.ForeColor = Estilo.TextoSuave;

            valor = new Label();
            valor.AutoSize = false;
            valor.Location = new Point(18, 30);
            valor.Size = new Size(224, 36);
            valor.Font = Estilo.FuenteNegrita(18);
            valor.ForeColor = Estilo.Texto;
            valor.Text = "-";

            subtitulo = new Label();
            subtitulo.AutoSize = false;
            subtitulo.Location = new Point(18, 68);
            subtitulo.Size = new Size(224, 20);
            subtitulo.Font = Estilo.Fuente(9);
            subtitulo.ForeColor = Estilo.TextoSuave;

            tarjeta.Controls.Add(franja);
            tarjeta.Controls.Add(lblTitulo);
            tarjeta.Controls.Add(valor);
            tarjeta.Controls.Add(subtitulo);

            return tarjeta;
        }

        // Cuadro blanco con un titulo y un contenido (grafico o tabla) que ocupa el resto
        private Panel CrearPanelGrafico(string titulo, Control contenido)
        {
            Panel panel = new Panel();
            panel.Dock = DockStyle.Fill;
            panel.Margin = new Padding(0, 6, 10, 4);
            panel.Padding = new Padding(10);
            panel.BackColor = Color.White;

            contenido.Dock = DockStyle.Fill;

            Label lblTitulo = new Label();
            lblTitulo.Text = titulo;
            lblTitulo.Dock = DockStyle.Top;
            lblTitulo.Height = 26;
            lblTitulo.Font = Estilo.FuenteNegrita(10);
            lblTitulo.ForeColor = Estilo.Texto;
            lblTitulo.TextAlign = ContentAlignment.MiddleLeft;

            // Fill primero y Top despues
            panel.Controls.Add(contenido);
            panel.Controls.Add(lblTitulo);

            return panel;
        }

        // Grafico vacio con su area y, si es circular, su leyenda a la derecha
        private Graficos.Chart CrearChart(bool circular)
        {
            Graficos.Chart chart = new Graficos.Chart();
            chart.BackColor = Color.White;

            // El control Chart lanza una excepcion si el diseño le asigna una altura de 0 al armar la pantalla
            chart.MinimumSize = new Size(120, 120);

            Graficos.ChartArea area = new Graficos.ChartArea("area");
            area.BackColor = Color.White;

            if (!circular)
            {
                area.AxisX.MajorGrid.Enabled = false;
                area.AxisX.Interval = 1;
                area.AxisX.LabelStyle.Font = Estilo.Fuente(9);
                area.AxisY.MajorGrid.LineColor = Color.Gainsboro;
                area.AxisY.LabelStyle.Font = Estilo.Fuente(9);
                area.AxisY.LabelStyle.Format = "0";
            }

            chart.ChartAreas.Add(area);

            if (circular)
            {
                Graficos.Legend leyenda = new Graficos.Legend("leyenda");
                leyenda.Docking = Graficos.Docking.Right;
                leyenda.Font = Estilo.Fuente(9);
                leyenda.BackColor = Color.White;
                chart.Legends.Add(leyenda);
            }

            return chart;
        }

        private DataGridView CrearGridMovimientos()
        {
            DataGridView dgv = new DataGridView();
            dgv.Dock = DockStyle.Fill;
            dgv.ReadOnly = true;
            dgv.AllowUserToAddRows = false;
            dgv.AllowUserToDeleteRows = false;
            dgv.AllowUserToResizeRows = false;
            dgv.MultiSelect = false;
            dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgv.RowHeadersVisible = false;
            dgv.BackgroundColor = Color.White;
            dgv.BorderStyle = BorderStyle.None;
            dgv.Font = Estilo.Fuente(9.5f);
            dgv.RowTemplate.Height = 28;
            dgv.EnableHeadersVisualStyles = false;
            dgv.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgv.ColumnHeadersHeight = 30;
            dgv.ColumnHeadersDefaultCellStyle.BackColor = Estilo.Cafe;
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgv.ColumnHeadersDefaultCellStyle.SelectionBackColor = Estilo.Cafe;
            dgv.DefaultCellStyle.SelectionBackColor = Estilo.Caramelo;
            dgv.DefaultCellStyle.SelectionForeColor = Color.White;

            DataGridViewTextBoxColumn colFecha = new DataGridViewTextBoxColumn();
            colFecha.HeaderText = "Fecha";
            colFecha.Width = 110;
            colFecha.SortMode = DataGridViewColumnSortMode.NotSortable;
            dgv.Columns.Add(colFecha);

            DataGridViewTextBoxColumn colConcepto = new DataGridViewTextBoxColumn();
            colConcepto.HeaderText = "Concepto";
            colConcepto.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            colConcepto.MinimumWidth = 120;
            colConcepto.SortMode = DataGridViewColumnSortMode.NotSortable;
            dgv.Columns.Add(colConcepto);

            DataGridViewTextBoxColumn colMonto = new DataGridViewTextBoxColumn();
            colMonto.HeaderText = "Monto";
            colMonto.Width = 100;
            colMonto.SortMode = DataGridViewColumnSortMode.NotSortable;
            colMonto.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            colMonto.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            dgv.Columns.Add(colMonto);

            return dgv;
        }

        // ---------- Formato ----------

        private string Soles(decimal valor)
        {
            return "S/ " + valor.ToString("0.00", CultureInfo.InvariantCulture);
        }

        private void Mensaje(string texto, bool esError)
        {
            lblMensaje.ForeColor = esError ? Estilo.Error : Estilo.TextoSuave;
            lblMensaje.Text = texto;
        }

        // ---------- Carga ----------

        private void UcDashboard_Load(object sender, EventArgs e)
        {
            // Sedes a las que puede acceder el usuario (Gerente y Administrador: ambas; los demas: la suya)
            cargando = true;

            List<Sede> sedes = negocio.ObtenerSedesDisponibles();
            int indice = 0;

            for (int i = 0; i < sedes.Count; i++)
            {
                cboSede.Items.Add(sedes[i]);
                if (sedes[i].IdPunto == Sesion.SedeActual.IdPunto)
                {
                    indice = i;
                }
            }

            if (sedes.Count > 0)
            {
                cboSede.SelectedIndex = indice;
            }
            cboSede.Enabled = sedes.Count > 1;

            cargando = false;

            CargarDatos();
        }

        private void CboSede_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cargando)
            {
                return;
            }
            CargarDatos();
        }

        private void BtnActualizar_Click(object sender, EventArgs e)
        {
            CargarDatos();
        }

        private void CargarDatos()
        {
            Sede sede = cboSede.SelectedItem as Sede;
            if (sede == null)
            {
                Mensaje("No tienes una sede disponible para el resumen.", true);
                return;
            }

            ResumenDashboard resumen;
            List<VentaDiaria> ventas;
            List<PuntoGrafico> porMetodo;
            List<PuntoGrafico> porCategoria;
            List<MovimientoCaja> movimientos;

            try
            {
                resumen = negocio.ObtenerResumen(sede.IdPunto);
                ventas = negocio.ListarVentasUltimosDias(sede.IdPunto);
                porMetodo = negocio.ListarVentasPorMetodo(sede.IdPunto);
                porCategoria = negocio.ListarVentasPorCategoria(sede.IdPunto);
                movimientos = negocio.ListarMovimientosRecientes(sede.IdPunto);
            }
            catch (SqlException ex)
            {
                Mensaje("No se pudo cargar el resumen: " + ex.Message, true);
                return;
            }

            Mensaje("Resumen de " + sede.Nombre + ", actualizado a las " + DateTime.Now.ToString("HH:mm", CultureInfo.InvariantCulture) + ".", false);

            MostrarTarjetas(resumen, sede);
            MostrarVentasDiarias(ventas);
            MostrarCircular(chartMetodo, porMetodo, true);
            MostrarCircular(chartCategoria, porCategoria, false);
            MostrarMovimientos(movimientos, resumen.VerIngresos);
        }

        private void MostrarTarjetas(ResumenDashboard resumen, Sede sede)
        {
            lblVentasValor.Text = Soles(resumen.VentasHoyMonto);
            lblVentasSub.Text = resumen.VentasHoyCantidad + (resumen.VentasHoyCantidad == 1 ? " venta" : " ventas");

            pnlIngresos.Visible = resumen.VerIngresos;
            lblIngresosValor.Text = Soles(resumen.IngresosHoy);
            lblIngresosSub.Text = "en la caja de " + sede.Nombre;

            lblProductosValor.Text = resumen.ProductosDisponibles.ToString();
            lblProductosSub.Text = "con stock en esta sede";

            lblStockValor.Text = resumen.ProductosStockBajo.ToString();

            if (resumen.VerMaterias)
            {
                lblStockSub.Text = "productos · " + resumen.MateriasStockBajo + (resumen.MateriasStockBajo == 1 ? " materia prima" : " materias primas");
            }
            else
            {
                lblStockSub.Text = "productos bajo el mínimo";
            }

            bool hayAlerta = resumen.ProductosStockBajo > 0 || (resumen.VerMaterias && resumen.MateriasStockBajo > 0);
            pnlStockAcento.BackColor = hayAlerta ? Estilo.Error : Estilo.TextoSuave;
            lblStockValor.ForeColor = hayAlerta ? Estilo.Error : Estilo.Texto;
        }

        // ---------- Graficos ----------

        private string NombreDia(DateTime fecha)
        {
            string[] dias = new string[] { "dom", "lun", "mar", "mié", "jue", "vie", "sáb" };
            return dias[(int)fecha.DayOfWeek] + " " + fecha.Day.ToString("00");
        }

        // Barras con las ventas de cada dia; los dias sin ventas quedan en cero y sin etiqueta
        private void MostrarVentasDiarias(List<VentaDiaria> ventas)
        {
            chartVentas.Series.Clear();
            chartVentas.Titles.Clear();

            Graficos.Series serie = new Graficos.Series("Ventas");
            serie.ChartType = Graficos.SeriesChartType.Column;
            serie.Color = Estilo.Caramelo;
            serie.Font = Estilo.Fuente(9);
            serie["PointWidth"] = "0.6";

            decimal total = 0;

            foreach (VentaDiaria v in ventas)
            {
                int indice = serie.Points.AddXY(NombreDia(v.Fecha), (double)v.Total);
                serie.Points[indice].Label = (v.Total > 0) ? v.Total.ToString("0", CultureInfo.InvariantCulture) : "";
                total += v.Total;
            }

            chartVentas.Series.Add(serie);

            if (total == 0)
            {
                Graficos.Title aviso = chartVentas.Titles.Add("Sin ventas en los últimos 7 días");
                aviso.Font = Estilo.Fuente(10);
                aviso.ForeColor = Estilo.TextoSuave;
            }
        }

        // Pastel (o dona) con el reparto de un total; porciones muy pequeñas no llevan etiqueta
        private void MostrarCircular(Graficos.Chart chart, List<PuntoGrafico> datos, bool esDona)
        {
            chart.Series.Clear();
            chart.Titles.Clear();

            decimal total = 0;
            foreach (PuntoGrafico p in datos)
            {
                total += p.Valor;
            }

            if (datos.Count == 0 || total <= 0)
            {
                Graficos.Title aviso = chart.Titles.Add("Sin ventas en los últimos 30 días");
                aviso.Font = Estilo.Fuente(10);
                aviso.ForeColor = Estilo.TextoSuave;
                return;
            }

            Graficos.Series serie = new Graficos.Series("Reparto");
            serie.ChartType = esDona ? Graficos.SeriesChartType.Doughnut : Graficos.SeriesChartType.Pie;
            serie.Legend = "leyenda";
            serie.Font = Estilo.Fuente(9);
            serie["PieLabelStyle"] = "Outside";
            serie["PieLineColor"] = "Gray";
            if (esDona)
            {
                serie["DoughnutRadius"] = "50";
            }

            for (int i = 0; i < datos.Count; i++)
            {
                PuntoGrafico p = datos[i];
                int indice = serie.Points.AddXY(p.Etiqueta, (double)p.Valor);

                Graficos.DataPoint punto = serie.Points[indice];
                punto.Color = Paleta[i % Paleta.Length];
                punto.BorderColor = Color.White;
                punto.BorderWidth = 2;
                punto.LegendText = p.Etiqueta + " · " + Soles(p.Valor);

                decimal porcentaje = Math.Round(p.Valor / total * 100, 0);
                punto.Label = (porcentaje >= 3) ? porcentaje.ToString("0", CultureInfo.InvariantCulture) + "%" : "";
            }

            chart.Series.Add(serie);
        }

        // ---------- Movimientos recientes ----------

        private void MostrarMovimientos(List<MovimientoCaja> movimientos, bool verCaja)
        {
            dgvMovimientos.Rows.Clear();

            dgvMovimientos.Visible = verCaja;
            lblSinCaja.Visible = !verCaja;

            if (!verCaja)
            {
                return;
            }

            foreach (MovimientoCaja m in movimientos)
            {
                string monto = m.EsIngreso ? "+" + Soles(m.Monto) : "-" + Soles(m.Monto);

                int fila = dgvMovimientos.Rows.Add(m.Fecha.ToString("dd/MM HH:mm", CultureInfo.InvariantCulture), m.Concepto, monto);

                if (!m.EsIngreso)
                {
                    dgvMovimientos.Rows[fila].Cells[2].Style.ForeColor = Estilo.Error;
                }
            }

            dgvMovimientos.ClearSelection();
        }
    }
}