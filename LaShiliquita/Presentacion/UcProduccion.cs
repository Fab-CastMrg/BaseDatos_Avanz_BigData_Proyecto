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
    // Pestaña "Produccion" del modulo de materia prima: historial de lotes producidos,
    // detalle de la materia prima consumida por el lote elegido y acceso a "Nueva produccion".
    // Avisa con el evento ProduccionRegistrada para que el stock y los movimientos se refresquen.
    public class UcProduccion : UserControl
    {
        public event EventHandler ProduccionRegistrada;

        private ProduccionNegocio negocio = new ProduccionNegocio();

        private List<LoteProducido> lotes = new List<LoteProducido>();

        // Rango y producto que se estan mostrando (se fijan al pulsar Buscar)
        private DateTime desdeConsultado;
        private DateTime hastaConsultado;

        private bool cargando = false;

        private DateTimePicker dtpDesde;
        private DateTimePicker dtpHasta;
        private ComboBox cboProducto;
        private DataGridView dgvLotes;
        private DataGridView dgvConsumo;
        private Label lblDetalle;
        private Label lblNota;
        private Label lblMensaje;

        public UcProduccion()
        {
            ConstruirInterfaz();
            this.Load += UcProduccion_Load;
        }

        // ---------- Construccion de la interfaz ----------

        private void ConstruirInterfaz()
        {
            this.BackColor = Estilo.Fondo;

            // Tabla de lotes (Fill)
            dgvLotes = CrearGrid();
            dgvLotes.Columns.Add(CrearColumna("Producción", 95, false));
            dgvLotes.Columns.Add(CrearColumna("Lote", 120, false));
            DataGridViewTextBoxColumn colProducto = CrearColumna("Producto", 160, false);
            colProducto.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            colProducto.MinimumWidth = 160;
            dgvLotes.Columns.Add(colProducto);
            dgvLotes.Columns.Add(CrearColumna("Unidades", 80, true));
            dgvLotes.Columns.Add(CrearColumna("Vence", 95, false));
            dgvLotes.Columns.Add(CrearColumna("Sede", 150, false));
            dgvLotes.Columns.Add(CrearColumna("Usuario", 130, false));
            dgvLotes.SelectionChanged += DgvLotes_SelectionChanged;

            // Detalle del consumo del lote elegido (Bottom): primero la tabla (Fill) y luego el titulo (Top)
            Panel pnlDetalle = new Panel();
            pnlDetalle.Dock = DockStyle.Bottom;
            pnlDetalle.Height = 190;
            pnlDetalle.Padding = new Padding(0, 6, 0, 0);

            dgvConsumo = CrearGrid();
            DataGridViewTextBoxColumn colMateria = CrearColumna("Materia prima consumida", 200, false);
            colMateria.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            colMateria.MinimumWidth = 200;
            dgvConsumo.Columns.Add(colMateria);
            dgvConsumo.Columns.Add(CrearColumna("Unidad", 90, false));
            dgvConsumo.Columns.Add(CrearColumna("Cantidad", 120, true));

            lblDetalle = new Label();
            lblDetalle.Dock = DockStyle.Top;
            lblDetalle.Height = 26;
            lblDetalle.Font = Estilo.FuenteNegrita(10);
            lblDetalle.ForeColor = Estilo.Texto;
            lblDetalle.TextAlign = ContentAlignment.MiddleLeft;
            lblDetalle.Text = "Selecciona un lote para ver la materia prima consumida.";

            pnlDetalle.Controls.Add(dgvConsumo);
            pnlDetalle.Controls.Add(lblDetalle);

            // Nota y mensajes (Bottom)
            lblNota = new Label();
            lblNota.Dock = DockStyle.Bottom;
            lblNota.Height = 24;
            lblNota.Font = Estilo.Fuente(9);
            lblNota.ForeColor = Estilo.TextoSuave;
            lblNota.TextAlign = ContentAlignment.MiddleLeft;

            lblMensaje = new Label();
            lblMensaje.Dock = DockStyle.Bottom;
            lblMensaje.Height = 24;
            lblMensaje.Font = Estilo.Fuente(9.5f);
            lblMensaje.ForeColor = Estilo.TextoSuave;
            lblMensaje.TextAlign = ContentAlignment.MiddleLeft;

            // Filtros y accion (Top)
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
            btnBuscar.Click += BtnBuscar_Click;

            Button btnNueva = CrearBoton("Nueva producción", 446, 6, 170, 32, Estilo.Caramelo, Color.White);
            btnNueva.Click += BtnNueva_Click;

            cboProducto = new ComboBox();
            cboProducto.DropDownStyle = ComboBoxStyle.DropDownList;
            cboProducto.DisplayMember = "Nombre";
            cboProducto.Font = Estilo.Fuente(10);
            cboProducto.Location = new Point(0, 48);
            cboProducto.Width = 260;
            cboProducto.SelectedIndexChanged += CboProducto_SelectedIndexChanged;

            pnlFiltros.Controls.Add(lblDesde);
            pnlFiltros.Controls.Add(dtpDesde);
            pnlFiltros.Controls.Add(lblHasta);
            pnlFiltros.Controls.Add(dtpHasta);
            pnlFiltros.Controls.Add(btnBuscar);
            pnlFiltros.Controls.Add(btnNueva);
            pnlFiltros.Controls.Add(cboProducto);

            // Fill primero, luego Bottom (el ultimo agregado queda mas abajo) y al final Top
            this.Controls.Add(dgvLotes);
            this.Controls.Add(pnlDetalle);
            this.Controls.Add(lblNota);
            this.Controls.Add(lblMensaje);
            this.Controls.Add(pnlFiltros);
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

        private string Num(decimal valor)
        {
            return valor.ToString("0.##", CultureInfo.InvariantCulture);
        }

        private string Fecha(DateTime? fecha)
        {
            return fecha.HasValue ? fecha.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) : "";
        }

        private void Mensaje(string texto, bool esError)
        {
            lblMensaje.ForeColor = esError ? Estilo.Error : Estilo.TextoSuave;
            lblMensaje.Text = texto;
        }

        // ---------- Carga ----------

        private void UcProduccion_Load(object sender, EventArgs e)
        {
            desdeConsultado = dtpDesde.Value.Date;
            hastaConsultado = dtpHasta.Value.Date;

            LlenarProductos();
            CargarLotes();
        }

        // Llena el filtro de productos, conservando el elegido
        private void LlenarProductos()
        {
            int idAnterior = 0;
            ProductoVenta anterior = cboProducto.SelectedItem as ProductoVenta;
            if (anterior != null)
            {
                idAnterior = anterior.IdProducto;
            }

            cargando = true;
            cboProducto.Items.Clear();

            ProductoVenta todos = new ProductoVenta();
            todos.IdProducto = 0;
            todos.Nombre = "Todos los productos";
            cboProducto.Items.Add(todos);

            int indiceElegido = 0;

            try
            {
                foreach (ProductoVenta p in negocio.ListarProductos(Sesion.SedeActual.IdPunto))
                {
                    int indice = cboProducto.Items.Add(p);
                    if (p.IdProducto == idAnterior)
                    {
                        indiceElegido = indice;
                    }
                }
            }
            catch (SqlException ex)
            {
                Mensaje("No se pudo cargar la lista de productos: " + ex.Message, true);
            }

            cboProducto.SelectedIndex = indiceElegido;
            cargando = false;
        }

        private void BtnBuscar_Click(object sender, EventArgs e)
        {
            string error = negocio.ValidarRango(dtpDesde.Value, dtpHasta.Value);
            if (error != "")
            {
                Mensaje(error, true);
                return;
            }

            desdeConsultado = dtpDesde.Value.Date;
            hastaConsultado = dtpHasta.Value.Date;
            Mensaje("", false);
            CargarLotes();
        }

        private void CboProducto_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cargando)
            {
                return;
            }
            CargarLotes();
        }

        private void CargarLotes()
        {
            int idProducto = 0;
            ProductoVenta producto = cboProducto.SelectedItem as ProductoVenta;
            if (producto != null)
            {
                idProducto = producto.IdProducto;
            }

            try
            {
                lotes = negocio.ListarLotes(desdeConsultado, hastaConsultado, idProducto);
            }
            catch (SqlException ex)
            {
                Mensaje("No se pudo cargar el historial: " + ex.Message, true);
                return;
            }

            // Evita que SelectionChanged consulte el detalle de cada fila mientras se llena la tabla
            cargando = true;
            dgvLotes.Rows.Clear();

            foreach (LoteProducido l in lotes)
            {
                dgvLotes.Rows.Add(Fecha(l.FechaProduccion), l.CodigoLote, l.Producto, Num(l.CantidadProducida),
                                  Fecha(l.FechaVencimiento), l.Sede, l.Usuario);
            }
            cargando = false;

            if (lotes.Count >= 1000)
            {
                lblNota.Text = "Se muestran los 1000 lotes más recientes. Acota las fechas o el producto para ver otros.";
            }
            else
            {
                lblNota.Text = lotes.Count + " lote(s).";
            }

            if (lotes.Count > 0)
            {
                dgvLotes.ClearSelection();
                dgvLotes.Rows[0].Selected = true;
            }

            MostrarConsumo();
        }

        // ---------- Detalle del lote ----------

        private void DgvLotes_SelectionChanged(object sender, EventArgs e)
        {
            if (cargando)
            {
                return;
            }
            MostrarConsumo();
        }

        private void MostrarConsumo()
        {
            dgvConsumo.Rows.Clear();

            if (dgvLotes.SelectedRows.Count == 0)
            {
                lblDetalle.Text = "Selecciona un lote para ver la materia prima consumida.";
                return;
            }

            int indice = dgvLotes.SelectedRows[0].Index;
            if (indice < 0 || indice >= lotes.Count)
            {
                return;
            }

            LoteProducido lote = lotes[indice];
            List<ConsumoMateria> consumos;

            try
            {
                consumos = negocio.ListarConsumo(lote.IdLote);
            }
            catch (SqlException ex)
            {
                Mensaje("No se pudo cargar el detalle del lote: " + ex.Message, true);
                return;
            }

            foreach (ConsumoMateria c in consumos)
            {
                dgvConsumo.Rows.Add(c.MateriaPrima, c.UnidadMedida, Num(c.Cantidad));
            }

            if (consumos.Count == 0)
            {
                lblDetalle.Text = "Lote " + lote.CodigoLote + ": sin consumo de materia prima registrado (lote anterior al sistema).";
            }
            else
            {
                lblDetalle.Text = "Lote " + lote.CodigoLote + ": materia prima consumida";
            }
        }

        // ---------- Nueva produccion ----------

        private void BtnNueva_Click(object sender, EventArgs e)
        {
            FrmProduccion ventana = new FrmProduccion();

            if (ventana.ShowDialog(this.FindForm()) == DialogResult.OK)
            {
                CargarLotes();
                Mensaje("Producción registrada: lote " + ventana.CodigoGuardado + ".", false);

                if (ProduccionRegistrada != null)
                {
                    ProduccionRegistrada(this, EventArgs.Empty);
                }
            }
        }
    }
}