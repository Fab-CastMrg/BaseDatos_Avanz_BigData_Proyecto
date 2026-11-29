using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using LaShiliquita.Entidades;
using LaShiliquita.Negocio;
using LaShiliquita.Utilidades;

namespace LaShiliquita.Presentacion
{
    // Modulo de caja, con tres pestañas:
    // Movimientos (ingresos y egresos, con registro manual), Cierre de caja (arqueo) e Historial de cierres.
    // La interfaz se construye por codigo (no usa el diseñador).
    public class UcCaja : UserControl
    {
        private CajaNegocio negocio = new CajaNegocio();

        private List<MovimientoCaja> movimientos = new List<MovimientoCaja>();
        private List<CierreCaja> cierres = new List<CierreCaja>();
        private CierreCaja cierreActual = null;   // calculo del cierre que se esta preparando

        // Rangos que se estan mostrando (se fijan al pulsar Buscar)
        private DateTime desdeMov;
        private DateTime hastaMov;
        private DateTime desdeCierres;
        private DateTime hastaCierres;

        private bool cargando = false;             // evita reacciones en cadena al llenar controles por codigo
        private bool calculoDesactualizado = false; // true si se cambio el inicio o el saldo inicial sin recalcular

        private ComboBox cboSede;
        private Label lblMensaje;
        private TabControl tabs;

        // Movimientos
        private DateTimePicker dtpDesde;
        private DateTimePicker dtpHasta;
        private ComboBox cboFiltro;
        private DataGridView dgvMovimientos;
        private Label lblTotales;
        private Label lblNotaMov;

        // Cierre
        private Label lblPeriodo;
        private Panel pnlPrimero;
        private DateTimePicker dtpPrimero;
        private NumericUpDown nudSaldoInicial;
        private DataGridView dgvResumen;
        private NumericUpDown nudContado;
        private Label lblDiferencia;
        private TextBox txtObservaciones;
        private Button btnCerrar;

        // Historial
        private DateTimePicker dtpCierreDesde;
        private DateTimePicker dtpCierreHasta;
        private DataGridView dgvCierres;
        private Label lblDetalleCierre;
        private Label lblNotaCierres;

        public UcCaja()
        {
            ConstruirInterfaz();
            this.Load += UcCaja_Load;
        }

        // ---------- Construccion de la interfaz ----------

        private void ConstruirInterfaz()
        {
            this.BackColor = Estilo.Fondo;

            // Mensajes (Bottom)
            lblMensaje = new Label();
            lblMensaje.Dock = DockStyle.Bottom;
            lblMensaje.Height = 28;
            lblMensaje.Font = Estilo.Fuente(9.5f);
            lblMensaje.ForeColor = Estilo.TextoSuave;
            lblMensaje.TextAlign = ContentAlignment.MiddleLeft;

            // Sede (Top)
            Panel pnlSede = new Panel();
            pnlSede.Dock = DockStyle.Top;
            pnlSede.Height = 42;

            Label lblSede = CrearEtiqueta("Sede:", 0, 12);

            cboSede = new ComboBox();
            cboSede.DropDownStyle = ComboBoxStyle.DropDownList;
            cboSede.DisplayMember = "Nombre";
            cboSede.Font = Estilo.Fuente(10);
            cboSede.Location = new Point(48, 8);
            cboSede.Width = 220;
            cboSede.SelectedIndexChanged += CboSede_SelectedIndexChanged;

            pnlSede.Controls.Add(lblSede);
            pnlSede.Controls.Add(cboSede);

            // Pestañas (Fill)
            tabs = new TabControl();
            tabs.Dock = DockStyle.Fill;
            tabs.Font = Estilo.Fuente(10);
            tabs.TabPages.Add(ConstruirPestanaMovimientos());
            tabs.TabPages.Add(ConstruirPestanaCierre());
            tabs.TabPages.Add(ConstruirPestanaHistorial());
            tabs.SelectedIndexChanged += Tabs_SelectedIndexChanged;

            // Fill primero, luego Bottom y al final Top
            this.Controls.Add(tabs);
            this.Controls.Add(lblMensaje);
            this.Controls.Add(pnlSede);
        }

        private TabPage ConstruirPestanaMovimientos()
        {
            TabPage pagina = new TabPage("Movimientos");
            pagina.UseVisualStyleBackColor = false;
            pagina.BackColor = Estilo.Fondo;
            pagina.Padding = new Padding(8);

            // Tabla (Fill)
            dgvMovimientos = CrearGrid();
            dgvMovimientos.Columns.Add(CrearColumna("Fecha", 125, false));
            dgvMovimientos.Columns.Add(CrearColumna("Tipo", 80, false));
            dgvMovimientos.Columns.Add(CrearColumna("Categoría", 130, false));
            DataGridViewTextBoxColumn colConcepto = CrearColumna("Concepto", 180, false);
            colConcepto.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            colConcepto.MinimumWidth = 180;
            dgvMovimientos.Columns.Add(colConcepto);
            dgvMovimientos.Columns.Add(CrearColumna("Monto", 110, true));
            dgvMovimientos.Columns.Add(CrearColumna("Origen", 80, false));
            dgvMovimientos.Columns.Add(CrearColumna("Usuario", 130, false));
            dgvMovimientos.Columns.Add(CrearColumna("Observación", 170, false));

            // Totales y nota (Bottom): primero los totales y despues la nota, que queda mas abajo
            lblTotales = new Label();
            lblTotales.Dock = DockStyle.Bottom;
            lblTotales.Height = 30;
            lblTotales.Font = Estilo.FuenteNegrita(10);
            lblTotales.ForeColor = Estilo.Texto;
            lblTotales.TextAlign = ContentAlignment.MiddleLeft;

            lblNotaMov = new Label();
            lblNotaMov.Dock = DockStyle.Bottom;
            lblNotaMov.Height = 24;
            lblNotaMov.Font = Estilo.Fuente(9);
            lblNotaMov.ForeColor = Estilo.TextoSuave;
            lblNotaMov.TextAlign = ContentAlignment.MiddleLeft;

            // Filtros y acciones (Top)
            Panel pnlFiltros = new Panel();
            pnlFiltros.Dock = DockStyle.Top;
            pnlFiltros.Height = 84;

            Label lblDesde = CrearEtiqueta("Desde:", 0, 13);

            dtpDesde = new DateTimePicker();
            dtpDesde.Format = DateTimePickerFormat.Short;
            dtpDesde.Font = Estilo.Fuente(10);
            dtpDesde.Location = new Point(48, 8);
            dtpDesde.Width = 110;
            dtpDesde.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

            Label lblHasta = CrearEtiqueta("Hasta:", 172, 13);

            dtpHasta = new DateTimePicker();
            dtpHasta.Format = DateTimePickerFormat.Short;
            dtpHasta.Font = Estilo.Fuente(10);
            dtpHasta.Location = new Point(218, 8);
            dtpHasta.Width = 110;
            dtpHasta.Value = DateTime.Today;

            Button btnBuscar = CrearBoton("Buscar", 342, 6, 90, 32, Estilo.Caramelo, Color.White);
            btnBuscar.Click += BtnBuscarMov_Click;

            Button btnIngreso = CrearBoton("Nuevo ingreso", 446, 6, 140, 32, Color.White, Estilo.Texto);
            ConContorno(btnIngreso, Estilo.TextoSuave);
            btnIngreso.Click += BtnNuevoIngreso_Click;

            Button btnEgreso = CrearBoton("Nuevo egreso", 592, 6, 130, 32, Color.White, Estilo.Texto);
            ConContorno(btnEgreso, Estilo.TextoSuave);
            btnEgreso.Click += BtnNuevoEgreso_Click;

            cboFiltro = new ComboBox();
            cboFiltro.DropDownStyle = ComboBoxStyle.DropDownList;
            cboFiltro.Font = Estilo.Fuente(10);
            cboFiltro.Location = new Point(0, 48);
            cboFiltro.Width = 200;
            cboFiltro.Items.Add("Ingresos y egresos");
            cboFiltro.Items.Add("Solo ingresos");
            cboFiltro.Items.Add("Solo egresos");
            cboFiltro.SelectedIndex = 0;
            cboFiltro.SelectedIndexChanged += CboFiltro_SelectedIndexChanged;

            pnlFiltros.Controls.Add(lblDesde);
            pnlFiltros.Controls.Add(dtpDesde);
            pnlFiltros.Controls.Add(lblHasta);
            pnlFiltros.Controls.Add(dtpHasta);
            pnlFiltros.Controls.Add(btnBuscar);
            pnlFiltros.Controls.Add(btnIngreso);
            pnlFiltros.Controls.Add(btnEgreso);
            pnlFiltros.Controls.Add(cboFiltro);

            pagina.Controls.Add(dgvMovimientos);
            pagina.Controls.Add(lblTotales);
            pagina.Controls.Add(lblNotaMov);
            pagina.Controls.Add(pnlFiltros);

            return pagina;
        }

        private TabPage ConstruirPestanaCierre()
        {
            TabPage pagina = new TabPage("Cierre de caja");
            pagina.UseVisualStyleBackColor = false;
            pagina.BackColor = Estilo.Fondo;
            pagina.Padding = new Padding(8);

            // Panel con barras de desplazamiento por si la ventana es pequeña
            Panel contenedor = new Panel();
            contenedor.Dock = DockStyle.Fill;
            contenedor.AutoScroll = true;

            lblPeriodo = new Label();
            lblPeriodo.Font = Estilo.FuenteNegrita(10.5f);
            lblPeriodo.ForeColor = Estilo.Texto;
            lblPeriodo.Location = new Point(0, 8);
            lblPeriodo.Size = new Size(900, 26);
            lblPeriodo.TextAlign = ContentAlignment.MiddleLeft;

            // Solo en el primer cierre de la caja: inicio del periodo y saldo inicial editables
            pnlPrimero = new Panel();
            pnlPrimero.Location = new Point(0, 42);
            pnlPrimero.Size = new Size(900, 76);
            pnlPrimero.Visible = false;

            Label lblInfoPrimero = new Label();
            lblInfoPrimero.Font = Estilo.Fuente(9.5f);
            lblInfoPrimero.ForeColor = Estilo.TextoSuave;
            lblInfoPrimero.Location = new Point(0, 0);
            lblInfoPrimero.Size = new Size(900, 22);
            lblInfoPrimero.Text = "Primer cierre de esta caja: indica desde cuándo cuentas y con cuánto efectivo empezaste.";

            Label lblInicio = CrearEtiqueta("Inicio del periodo", 0, 28);
            lblInicio.Font = Estilo.Fuente(9.5f);
            lblInicio.ForeColor = Estilo.TextoSuave;

            dtpPrimero = new DateTimePicker();
            dtpPrimero.Format = DateTimePickerFormat.Custom;
            dtpPrimero.CustomFormat = "dd/MM/yyyy HH:mm";
            dtpPrimero.Font = Estilo.Fuente(10);
            dtpPrimero.Location = new Point(0, 48);
            dtpPrimero.Width = 190;
            dtpPrimero.ValueChanged += PrimerCierre_Changed;

            Label lblSaldo = CrearEtiqueta("Saldo inicial en efectivo (S/)", 210, 28);
            lblSaldo.Font = Estilo.Fuente(9.5f);
            lblSaldo.ForeColor = Estilo.TextoSuave;

            nudSaldoInicial = new NumericUpDown();
            nudSaldoInicial.DecimalPlaces = 2;
            nudSaldoInicial.ThousandsSeparator = false;
            nudSaldoInicial.Minimum = 0;
            nudSaldoInicial.Maximum = CajaNegocio.MontoMaximo;
            nudSaldoInicial.Increment = 1;
            nudSaldoInicial.Font = Estilo.Fuente(10.5f);
            nudSaldoInicial.TextAlign = HorizontalAlignment.Right;
            nudSaldoInicial.Location = new Point(210, 48);
            nudSaldoInicial.Width = 170;
            nudSaldoInicial.ValueChanged += PrimerCierre_Changed;

            pnlPrimero.Controls.Add(lblInfoPrimero);
            pnlPrimero.Controls.Add(lblInicio);
            pnlPrimero.Controls.Add(dtpPrimero);
            pnlPrimero.Controls.Add(lblSaldo);
            pnlPrimero.Controls.Add(nudSaldoInicial);

            // Resumen del periodo (tabla de solo lectura sin encabezado)
            dgvResumen = CrearGrid();
            dgvResumen.Dock = DockStyle.None;
            dgvResumen.Location = new Point(0, 126);
            dgvResumen.Size = new Size(470, 244);
            dgvResumen.ColumnHeadersVisible = false;
            dgvResumen.RowTemplate.Height = 30;
            dgvResumen.ScrollBars = ScrollBars.None;
            dgvResumen.BorderStyle = BorderStyle.FixedSingle;
            DataGridViewTextBoxColumn colConcepto = CrearColumna("Concepto", 300, false);
            colConcepto.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            dgvResumen.Columns.Add(colConcepto);
            dgvResumen.Columns.Add(CrearColumna("Importe", 140, true));

            // Arqueo
            Label lblContado = CrearEtiqueta("Dinero contado en caja (S/)", 500, 126);
            lblContado.Font = Estilo.Fuente(9.5f);
            lblContado.ForeColor = Estilo.TextoSuave;

            nudContado = new NumericUpDown();
            nudContado.DecimalPlaces = 2;
            nudContado.ThousandsSeparator = false;
            nudContado.Minimum = 0;
            nudContado.Maximum = CajaNegocio.MontoMaximo;
            nudContado.Increment = 1;
            nudContado.Font = Estilo.Fuente(12);
            nudContado.TextAlign = HorizontalAlignment.Right;
            nudContado.Location = new Point(500, 148);
            nudContado.Width = 220;
            nudContado.ValueChanged += NudContado_ValueChanged;

            lblDiferencia = new Label();
            lblDiferencia.Font = Estilo.FuenteNegrita(12);
            lblDiferencia.ForeColor = Estilo.TextoSuave;
            lblDiferencia.Location = new Point(500, 188);
            lblDiferencia.Size = new Size(400, 50);

            Label lblObs = CrearEtiqueta("Observaciones (opcional)", 500, 244);
            lblObs.Font = Estilo.Fuente(9.5f);
            lblObs.ForeColor = Estilo.TextoSuave;

            txtObservaciones = new TextBox();
            txtObservaciones.Font = Estilo.Fuente(10);
            txtObservaciones.Location = new Point(500, 266);
            txtObservaciones.Width = 400;
            txtObservaciones.MaxLength = CajaNegocio.LargoMaximoObservacion;

            btnCerrar = CrearBoton("Cerrar caja", 500, 306, 200, 40, Estilo.Caramelo, Color.White);
            btnCerrar.Click += BtnCerrar_Click;

            Button btnActualizar = CrearBoton("Actualizar cálculo", 712, 306, 188, 40, Color.White, Estilo.Texto);
            ConContorno(btnActualizar, Estilo.TextoSuave);
            btnActualizar.Click += BtnActualizar_Click;

            contenedor.Controls.Add(lblPeriodo);
            contenedor.Controls.Add(pnlPrimero);
            contenedor.Controls.Add(dgvResumen);
            contenedor.Controls.Add(lblContado);
            contenedor.Controls.Add(nudContado);
            contenedor.Controls.Add(lblDiferencia);
            contenedor.Controls.Add(lblObs);
            contenedor.Controls.Add(txtObservaciones);
            contenedor.Controls.Add(btnCerrar);
            contenedor.Controls.Add(btnActualizar);

            pagina.Controls.Add(contenedor);

            return pagina;
        }

        private TabPage ConstruirPestanaHistorial()
        {
            TabPage pagina = new TabPage("Historial de cierres");
            pagina.UseVisualStyleBackColor = false;
            pagina.BackColor = Estilo.Fondo;
            pagina.Padding = new Padding(8);

            // Tabla (Fill)
            dgvCierres = CrearGrid();
            dgvCierres.Columns.Add(CrearColumna("N°", 60, true));
            dgvCierres.Columns.Add(CrearColumna("Cierre", 130, false));
            dgvCierres.Columns.Add(CrearColumna("Periodo desde", 130, false));
            dgvCierres.Columns.Add(CrearColumna("Saldo esperado", 120, true));
            dgvCierres.Columns.Add(CrearColumna("Contado", 110, true));
            dgvCierres.Columns.Add(CrearColumna("Diferencia", 110, true));
            DataGridViewTextBoxColumn colUsuario = CrearColumna("Usuario", 140, false);
            colUsuario.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            colUsuario.MinimumWidth = 140;
            dgvCierres.Columns.Add(colUsuario);
            dgvCierres.SelectionChanged += DgvCierres_SelectionChanged;

            // Detalle y nota (Bottom): primero el detalle y despues la nota, que queda mas abajo
            lblDetalleCierre = new Label();
            lblDetalleCierre.Dock = DockStyle.Bottom;
            lblDetalleCierre.Height = 112;
            lblDetalleCierre.Font = Estilo.Fuente(10);
            lblDetalleCierre.ForeColor = Estilo.Texto;
            lblDetalleCierre.Padding = new Padding(0, 6, 0, 0);
            lblDetalleCierre.Text = "Selecciona un cierre para ver su detalle.";

            lblNotaCierres = new Label();
            lblNotaCierres.Dock = DockStyle.Bottom;
            lblNotaCierres.Height = 24;
            lblNotaCierres.Font = Estilo.Fuente(9);
            lblNotaCierres.ForeColor = Estilo.TextoSuave;
            lblNotaCierres.TextAlign = ContentAlignment.MiddleLeft;

            // Filtros (Top)
            Panel pnlFiltros = new Panel();
            pnlFiltros.Dock = DockStyle.Top;
            pnlFiltros.Height = 46;

            Label lblDesde = CrearEtiqueta("Desde:", 0, 13);

            dtpCierreDesde = new DateTimePicker();
            dtpCierreDesde.Format = DateTimePickerFormat.Short;
            dtpCierreDesde.Font = Estilo.Fuente(10);
            dtpCierreDesde.Location = new Point(48, 8);
            dtpCierreDesde.Width = 110;
            dtpCierreDesde.Value = DateTime.Today.AddDays(-90);

            Label lblHasta = CrearEtiqueta("Hasta:", 172, 13);

            dtpCierreHasta = new DateTimePicker();
            dtpCierreHasta.Format = DateTimePickerFormat.Short;
            dtpCierreHasta.Font = Estilo.Fuente(10);
            dtpCierreHasta.Location = new Point(218, 8);
            dtpCierreHasta.Width = 110;
            dtpCierreHasta.Value = DateTime.Today;

            Button btnBuscar = CrearBoton("Buscar", 342, 6, 90, 32, Estilo.Caramelo, Color.White);
            btnBuscar.Click += BtnBuscarCierres_Click;

            pnlFiltros.Controls.Add(lblDesde);
            pnlFiltros.Controls.Add(dtpCierreDesde);
            pnlFiltros.Controls.Add(lblHasta);
            pnlFiltros.Controls.Add(dtpCierreHasta);
            pnlFiltros.Controls.Add(btnBuscar);

            pagina.Controls.Add(dgvCierres);
            pagina.Controls.Add(lblDetalleCierre);
            pagina.Controls.Add(lblNotaCierres);
            pagina.Controls.Add(pnlFiltros);

            return pagina;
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

        private DataGridView CrearGrid()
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
            dgv.Font = Estilo.Fuente(10);
            dgv.RowTemplate.Height = 30;
            dgv.EnableHeadersVisualStyles = false;
            dgv.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgv.ColumnHeadersHeight = 34;
            dgv.ColumnHeadersDefaultCellStyle.BackColor = Estilo.Cafe;
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgv.ColumnHeadersDefaultCellStyle.SelectionBackColor = Estilo.Cafe;
            dgv.DefaultCellStyle.SelectionBackColor = Estilo.Caramelo;
            dgv.DefaultCellStyle.SelectionForeColor = Color.White;
            return dgv;
        }

        private DataGridViewTextBoxColumn CrearColumna(string titulo, int ancho, bool alineadaDerecha)
        {
            DataGridViewTextBoxColumn columna = new DataGridViewTextBoxColumn();
            columna.HeaderText = titulo;
            columna.Width = ancho;
            columna.SortMode = DataGridViewColumnSortMode.NotSortable;
            if (alineadaDerecha)
            {
                columna.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                columna.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            }
            return columna;
        }

        // Dinero con punto decimal y dos decimales
        private string Soles(decimal valor)
        {
            return "S/ " + valor.ToString("0.00", CultureInfo.InvariantCulture);
        }

        private string SolesConSigno(decimal valor)
        {
            if (valor > 0)
            {
                return "+" + Soles(valor);
            }
            if (valor < 0)
            {
                return "-" + Soles(-valor);
            }
            return Soles(0);
        }

        private string FechaHora(DateTime fecha)
        {
            return fecha.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
        }

        private void Mensaje(string texto, bool esError)
        {
            lblMensaje.ForeColor = esError ? Estilo.Error : Estilo.TextoSuave;
            lblMensaje.Text = texto;
        }

        private Sede SedeElegida()
        {
            return cboSede.SelectedItem as Sede;
        }

        private int IndiceSeleccionado(DataGridView dgv)
        {
            if (dgv.SelectedRows.Count == 0)
            {
                return -1;
            }
            return dgv.SelectedRows[0].Index;
        }

        // ---------- Carga ----------

        private void UcCaja_Load(object sender, EventArgs e)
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

            desdeMov = dtpDesde.Value.Date;
            hastaMov = dtpHasta.Value.Date;
            desdeCierres = dtpCierreDesde.Value.Date;
            hastaCierres = dtpCierreHasta.Value.Date;

            RecargarTodo();
        }

        private void CboSede_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cargando)
            {
                return;
            }
            RecargarTodo();
        }

        // Al cambiar de sede se vuelve a leer todo y se descarta el calculo de cierre de la sede anterior
        private void RecargarTodo()
        {
            cierreActual = null;
            Mensaje("", false);

            CargarMovimientos();
            CargarCierres();
            CalcularCierre(false);
        }

        private void Tabs_SelectedIndexChanged(object sender, EventArgs e)
        {
            // Al entrar a Cierre de caja se actualizan las cifras
            if (tabs.SelectedIndex == 1)
            {
                CalcularCierre(true);
            }
        }

        // ---------- Movimientos ----------

        private void BtnBuscarMov_Click(object sender, EventArgs e)
        {
            string error = negocio.ValidarRango(dtpDesde.Value, dtpHasta.Value);
            if (error != "")
            {
                Mensaje(error, true);
                return;
            }

            desdeMov = dtpDesde.Value.Date;
            hastaMov = dtpHasta.Value.Date;
            Mensaje("", false);
            CargarMovimientos();
        }

        private void CboFiltro_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cargando)
            {
                return;
            }
            CargarMovimientos();
        }

        private void CargarMovimientos()
        {
            Sede sede = SedeElegida();
            if (sede == null)
            {
                return;
            }

            ResumenCaja resumen;

            try
            {
                movimientos = negocio.ListarMovimientos(sede.IdPunto, desdeMov, hastaMov, cboFiltro.SelectedIndex);
                resumen = negocio.ObtenerTotales(sede.IdPunto, desdeMov, hastaMov);
            }
            catch (SqlException ex)
            {
                Mensaje("No se pudieron cargar los movimientos: " + ex.Message, true);
                return;
            }

            dgvMovimientos.Rows.Clear();

            foreach (MovimientoCaja m in movimientos)
            {
                string tipo = m.EsIngreso ? "Ingreso" : "Egreso";
                string monto = m.EsIngreso ? Soles(m.Monto) : "-" + Soles(m.Monto);

                int fila = dgvMovimientos.Rows.Add(FechaHora(m.Fecha), tipo, m.TipoMovimiento, m.Concepto, monto,
                                                   m.Origen, m.Usuario, m.Observacion);

                if (!m.EsIngreso)
                {
                    dgvMovimientos.Rows[fila].Cells[4].Style.ForeColor = Estilo.Error;
                }
            }

            lblTotales.Text = "Ingresos " + Soles(resumen.TotalIngresos) + " (ventas " + Soles(resumen.IngresosVentas) +
                              " · otros " + Soles(resumen.OtrosIngresos) + ")     Egresos " + Soles(resumen.TotalEgresos) +
                              "     Saldo del periodo " + SolesConSigno(resumen.Saldo);

            if (movimientos.Count >= 1000)
            {
                lblNotaMov.Text = "Se muestran los 1000 movimientos más recientes; los totales incluyen todos. Acota las fechas para ver otros.";
            }
            else
            {
                lblNotaMov.Text = movimientos.Count + " movimiento(s).";
            }
        }

        private void BtnNuevoIngreso_Click(object sender, EventArgs e)
        {
            AbrirMovimiento(true);
        }

        private void BtnNuevoEgreso_Click(object sender, EventArgs e)
        {
            AbrirMovimiento(false);
        }

        private void AbrirMovimiento(bool esIngreso)
        {
            Sede sede = SedeElegida();
            if (sede == null)
            {
                return;
            }

            FrmMovimientoCaja ventana = new FrmMovimientoCaja(esIngreso, sede);

            if (ventana.ShowDialog(this.FindForm()) == DialogResult.OK)
            {
                CargarMovimientos();
                Mensaje(esIngreso ? "Ingreso registrado." : "Egreso registrado.", false);
            }
        }

        // ---------- Cierre de caja ----------

        private void PrimerCierre_Changed(object sender, EventArgs e)
        {
            if (cargando)
            {
                return;
            }

            calculoDesactualizado = true;
            Mensaje("Cambiaste el inicio o el saldo inicial: pulsa \"Actualizar cálculo\" antes de cerrar.", false);
        }

        private void NudContado_ValueChanged(object sender, EventArgs e)
        {
            MostrarDiferencia();
        }

        private void BtnActualizar_Click(object sender, EventArgs e)
        {
            Mensaje("", false);
            CalcularCierre(true);
        }

        // Calcula el cierre del periodo abierto. usarManual = true toma el inicio y el saldo inicial escritos
        // en pantalla (solo cuenta en el primer cierre de la caja).
        private void CalcularCierre(bool usarManual)
        {
            Sede sede = SedeElegida();
            if (sede == null)
            {
                return;
            }

            DateTime? desde = null;
            decimal? saldo = null;

            if (usarManual && cierreActual != null && cierreActual.EsPrimerCierre)
            {
                desde = dtpPrimero.Value;
                saldo = nudSaldoInicial.Value;
            }

            CierreCaja nuevo;
            string error;

            try
            {
                error = negocio.PrepararCierre(sede.IdPunto, desde, saldo, out nuevo);
            }
            catch (SqlException ex)
            {
                Mensaje("No se pudo calcular el cierre: " + ex.Message, true);
                return;
            }

            if (error != "")
            {
                Mensaje(error, true);
                return;
            }

            cierreActual = nuevo;
            calculoDesactualizado = false;
            MostrarCierre();
        }

        private void MostrarCierre()
        {
            if (cierreActual == null)
            {
                return;
            }

            cargando = true;

            lblPeriodo.Text = "Periodo: " + FechaHora(cierreActual.FechaDesde) + "  →  " + FechaHora(cierreActual.FechaCierre) + " (ahora)";

            pnlPrimero.Visible = cierreActual.EsPrimerCierre;
            if (cierreActual.EsPrimerCierre)
            {
                dtpPrimero.Value = cierreActual.FechaDesde;
                nudSaldoInicial.Value = cierreActual.SaldoInicial;
            }

            dgvResumen.Rows.Clear();
            dgvResumen.Rows.Add("Saldo inicial", Soles(cierreActual.SaldoInicial));
            dgvResumen.Rows.Add("+ Ventas cobradas en efectivo", Soles(cierreActual.TotalEfectivo));
            dgvResumen.Rows.Add("+ Otros ingresos", Soles(cierreActual.OtrosIngresos));
            dgvResumen.Rows.Add("- Egresos", Soles(cierreActual.TotalEgresos));
            dgvResumen.Rows.Add("= Saldo esperado en caja", Soles(cierreActual.SaldoEsperado));
            dgvResumen.Rows.Add("Yape (informativo)", Soles(cierreActual.TotalYape));
            dgvResumen.Rows.Add("Plin (informativo)", Soles(cierreActual.TotalPlin));
            dgvResumen.Rows.Add("Tarjeta (informativo)", Soles(cierreActual.TotalTarjeta));

            dgvResumen.Rows[4].DefaultCellStyle.Font = Estilo.FuenteNegrita(10);
            for (int i = 5; i <= 7; i++)
            {
                dgvResumen.Rows[i].DefaultCellStyle.ForeColor = Estilo.TextoSuave;
            }
            dgvResumen.ClearSelection();

            cargando = false;

            MostrarDiferencia();
        }

        private void MostrarDiferencia()
        {
            if (cierreActual == null)
            {
                lblDiferencia.Text = "";
                return;
            }

            decimal diferencia = nudContado.Value - cierreActual.SaldoEsperado;

            if (diferencia == 0)
            {
                lblDiferencia.ForeColor = Estilo.TextoSuave;
                lblDiferencia.Text = "Diferencia: " + Soles(0) + "\nLa caja cuadra.";
            }
            else if (diferencia > 0)
            {
                lblDiferencia.ForeColor = Estilo.Error;
                lblDiferencia.Text = "Diferencia: " + SolesConSigno(diferencia) + "\nSobra dinero respecto a lo esperado.";
            }
            else
            {
                lblDiferencia.ForeColor = Estilo.Error;
                lblDiferencia.Text = "Diferencia: " + SolesConSigno(diferencia) + "\nFalta dinero respecto a lo esperado.";
            }
        }

        private void BtnCerrar_Click(object sender, EventArgs e)
        {
            Sede sede = SedeElegida();

            if (sede == null || cierreActual == null)
            {
                Mensaje("Primero calcula el cierre.", true);
                return;
            }

            if (calculoDesactualizado)
            {
                Mensaje("Cambiaste el inicio o el saldo inicial: pulsa \"Actualizar cálculo\" antes de cerrar.", true);
                return;
            }

            string pregunta = "Se cerrará la caja de " + sede.Nombre + " hasta este momento.\n\n" +
                              "Saldo esperado: " + Soles(cierreActual.SaldoEsperado) + "\n" +
                              "Dinero contado: " + Soles(nudContado.Value) + "\n" +
                              "Diferencia: " + SolesConSigno(nudContado.Value - cierreActual.SaldoEsperado) + "\n\n" +
                              "Esta acción no se puede deshacer. ¿Continuar?";

            if (MessageBox.Show(this.FindForm(), pregunta, "Cerrar caja", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            // Se deshabilita mientras procesa para evitar cierres duplicados por doble clic
            btnCerrar.Enabled = false;

            try
            {
                cierreActual.MontoContado = nudContado.Value;
                cierreActual.Observaciones = txtObservaciones.Text;

                int idCierre = 0;
                string error;

                try
                {
                    error = negocio.RegistrarCierre(cierreActual, out idCierre);
                }
                catch (SqlException ex)
                {
                    MessageBox.Show("No se pudo registrar el cierre. No se guardó nada.\n\n" + ex.Message,
                                    "Error de base de datos", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                if (error != "")
                {
                    // Si la caja cambio mientras se revisaba, se muestran las cifras actualizadas junto al mensaje
                    CalcularCierre(true);
                    Mensaje(error, true);
                    return;
                }

                decimal diferencia = cierreActual.Diferencia;

                MessageBox.Show(this.FindForm(),
                                "Cierre N° " + idCierre + " registrado.\n\nDiferencia: " + SolesConSigno(diferencia),
                                "Caja cerrada", MessageBoxButtons.OK, MessageBoxIcon.Information);

                nudContado.Value = 0;
                txtObservaciones.Text = "";
                cierreActual = null;

                CalcularCierre(false);
                CargarCierres();
                Mensaje("Cierre N° " + idCierre + " registrado.", false);
            }
            finally
            {
                btnCerrar.Enabled = true;
            }
        }

        // ---------- Historial de cierres ----------

        private void BtnBuscarCierres_Click(object sender, EventArgs e)
        {
            string error = negocio.ValidarRango(dtpCierreDesde.Value, dtpCierreHasta.Value);
            if (error != "")
            {
                Mensaje(error, true);
                return;
            }

            desdeCierres = dtpCierreDesde.Value.Date;
            hastaCierres = dtpCierreHasta.Value.Date;
            Mensaje("", false);
            CargarCierres();
        }

        private void CargarCierres()
        {
            Sede sede = SedeElegida();
            if (sede == null)
            {
                return;
            }

            try
            {
                cierres = negocio.ListarCierres(sede.IdPunto, desdeCierres, hastaCierres);
            }
            catch (SqlException ex)
            {
                Mensaje("No se pudo cargar el historial de cierres: " + ex.Message, true);
                return;
            }

            // Evita que SelectionChanged arme el detalle de cada fila mientras se llena la tabla
            cargando = true;
            dgvCierres.Rows.Clear();

            foreach (CierreCaja c in cierres)
            {
                int fila = dgvCierres.Rows.Add(c.IdCierre, FechaHora(c.FechaCierre), FechaHora(c.FechaDesde), Soles(c.SaldoEsperado),
                                               Soles(c.MontoContado), SolesConSigno(c.Diferencia), c.Usuario);

                if (c.Diferencia != 0)
                {
                    dgvCierres.Rows[fila].Cells[5].Style.ForeColor = Estilo.Error;
                }
            }
            cargando = false;

            lblNotaCierres.Text = cierres.Count + " cierre(s).";

            if (cierres.Count > 0)
            {
                dgvCierres.ClearSelection();
                dgvCierres.Rows[0].Selected = true;
            }

            MostrarDetalleCierre();
        }

        private void DgvCierres_SelectionChanged(object sender, EventArgs e)
        {
            if (cargando)
            {
                return;
            }
            MostrarDetalleCierre();
        }

        private void MostrarDetalleCierre()
        {
            int indice = IndiceSeleccionado(dgvCierres);

            if (indice < 0 || indice >= cierres.Count)
            {
                lblDetalleCierre.Text = "Selecciona un cierre para ver su detalle.";
                return;
            }

            CierreCaja c = cierres[indice];

            string observaciones = string.IsNullOrWhiteSpace(c.Observaciones) ? "-" : c.Observaciones;

            lblDetalleCierre.Text =
                "Cierre N° " + c.IdCierre + " · " + c.Sede + " · " + c.Usuario + "\n" +
                "Periodo: " + FechaHora(c.FechaDesde) + " → " + FechaHora(c.FechaCierre) + "\n" +
                "Saldo inicial " + Soles(c.SaldoInicial) + "  +  Efectivo " + Soles(c.TotalEfectivo) + "  +  Otros ingresos " +
                Soles(c.OtrosIngresos) + "  -  Egresos " + Soles(c.TotalEgresos) + "  =  Esperado " + Soles(c.SaldoEsperado) + "\n" +
                "Yape " + Soles(c.TotalYape) + "   Plin " + Soles(c.TotalPlin) + "   Tarjeta " + Soles(c.TotalTarjeta) + "   (informativo)\n" +
                "Contado " + Soles(c.MontoContado) + "   Diferencia " + SolesConSigno(c.Diferencia) + "   Observaciones: " + observaciones;
        }
    }
}