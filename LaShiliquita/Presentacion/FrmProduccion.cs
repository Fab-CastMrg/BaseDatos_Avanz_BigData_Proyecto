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
    // Ventana para registrar una produccion: crea el lote, suma el producto a la sede elegida
    // y descuenta la materia prima consumida.
    // Devuelve DialogResult.OK si se guardo; el id y el codigo del lote quedan en IdGuardado y CodigoGuardado.
    public class FrmProduccion : Form
    {
        private const int DiasVencimientoSugerido = 180;

        private ProduccionNegocio negocio = new ProduccionNegocio();

        public int IdGuardado = 0;
        public string CodigoGuardado = "";

        private List<ConsumoMateria> lineas = new List<ConsumoMateria>();
        private List<MateriaPrima> materias = new List<MateriaPrima>();

        private bool cargando = false;        // evita reacciones en cadena al llenar controles por codigo
        private bool codigoEditado = false;   // true si el usuario escribio el codigo a mano (ya no se sugiere uno nuevo)

        private ComboBox cboSede;
        private ComboBox cboProducto;
        private NumericUpDown nudCantidad;
        private DateTimePicker dtpProduccion;
        private DateTimePicker dtpVencimiento;
        private TextBox txtCodigo;
        private ComboBox cboMateria;
        private NumericUpDown nudConsumo;
        private Label lblUnidad;
        private Label lblStock;
        private DataGridView dgvLineas;
        private TextBox txtObservaciones;
        private Label lblMensaje;
        private Button btnGuardar;

        public FrmProduccion()
        {
            ConstruirInterfaz();
            CargarListas();
        }

        private void ConstruirInterfaz()
        {
            this.Text = "Nueva producción";
            this.ClientSize = new Size(780, 652);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Color.White;
            this.Font = Estilo.Fuente(10);

            Label lblTitulo = new Label();
            lblTitulo.Text = "Nueva producción";
            lblTitulo.Font = Estilo.FuenteNegrita(13);
            lblTitulo.ForeColor = Estilo.Texto;
            lblTitulo.AutoSize = true;
            lblTitulo.Location = new Point(20, 14);

            // ---------- Fila 1: sede, producto, cantidad ----------
            Label lblSede = CrearEtiqueta("Sede destino", 20, 52);
            cboSede = new ComboBox();
            cboSede.DropDownStyle = ComboBoxStyle.DropDownList;
            cboSede.DisplayMember = "Nombre";
            cboSede.Font = Estilo.Fuente(10);
            cboSede.Location = new Point(20, 74);
            cboSede.Width = 220;

            Label lblProducto = CrearEtiqueta("Producto", 256, 52);
            cboProducto = new ComboBox();
            cboProducto.DropDownStyle = ComboBoxStyle.DropDownList;
            cboProducto.DisplayMember = "Nombre";
            cboProducto.Font = Estilo.Fuente(10);
            cboProducto.Location = new Point(256, 74);
            cboProducto.Width = 300;
            cboProducto.SelectedIndexChanged += CboProducto_SelectedIndexChanged;

            Label lblCantidad = CrearEtiqueta("Unidades producidas", 572, 52);
            nudCantidad = new NumericUpDown();
            nudCantidad.DecimalPlaces = 0;
            nudCantidad.ThousandsSeparator = false;
            nudCantidad.Minimum = 0;
            nudCantidad.Maximum = InventarioNegocio.CantidadMaxima;
            nudCantidad.Increment = 1;
            nudCantidad.Font = Estilo.Fuente(10.5f);
            nudCantidad.TextAlign = HorizontalAlignment.Right;
            nudCantidad.Location = new Point(572, 74);
            nudCantidad.Width = 188;

            // ---------- Fila 2: fechas y codigo de lote ----------
            Label lblProduccion = CrearEtiqueta("Fecha de producción", 20, 114);
            dtpProduccion = new DateTimePicker();
            dtpProduccion.Format = DateTimePickerFormat.Short;
            dtpProduccion.Font = Estilo.Fuente(10);
            dtpProduccion.Location = new Point(20, 136);
            dtpProduccion.Width = 150;
            dtpProduccion.MaxDate = DateTime.Today;
            dtpProduccion.Value = DateTime.Today;
            dtpProduccion.ValueChanged += DtpProduccion_ValueChanged;

            Label lblVencimiento = CrearEtiqueta("Fecha de vencimiento", 186, 114);
            dtpVencimiento = new DateTimePicker();
            dtpVencimiento.Format = DateTimePickerFormat.Short;
            dtpVencimiento.Font = Estilo.Fuente(10);
            dtpVencimiento.Location = new Point(186, 136);
            dtpVencimiento.Width = 150;
            dtpVencimiento.Value = DateTime.Today.AddDays(DiasVencimientoSugerido);

            Label lblCodigo = CrearEtiqueta("Código de lote (editable)", 352, 114);
            txtCodigo = new TextBox();
            txtCodigo.Font = Estilo.Fuente(10.5f);
            txtCodigo.Location = new Point(352, 136);
            txtCodigo.Width = 408;
            txtCodigo.MaxLength = ProduccionNegocio.LargoMaximoCodigo;
            txtCodigo.TextChanged += TxtCodigo_TextChanged;

            // ---------- Consumo de materia prima ----------
            Label lblSeccion = new Label();
            lblSeccion.Text = "Materia prima consumida";
            lblSeccion.Font = Estilo.FuenteNegrita(11);
            lblSeccion.ForeColor = Estilo.Texto;
            lblSeccion.AutoSize = true;
            lblSeccion.Location = new Point(20, 178);

            Button btnProponer = new Button();
            btnProponer.Text = "Proponer según receta";
            btnProponer.Location = new Point(560, 172);
            btnProponer.Size = new Size(200, 30);
            btnProponer.FlatStyle = FlatStyle.Flat;
            btnProponer.FlatAppearance.BorderSize = 1;
            btnProponer.FlatAppearance.BorderColor = Estilo.TextoSuave;
            btnProponer.BackColor = Color.White;
            btnProponer.ForeColor = Estilo.Texto;
            btnProponer.Font = Estilo.FuenteNegrita(10);
            btnProponer.Cursor = Cursors.Hand;
            btnProponer.Click += BtnProponer_Click;

            Label lblMateria = CrearEtiqueta("Materia prima", 20, 210);
            cboMateria = new ComboBox();
            cboMateria.DropDownStyle = ComboBoxStyle.DropDownList;
            cboMateria.DisplayMember = "Nombre";
            cboMateria.Font = Estilo.Fuente(10);
            cboMateria.Location = new Point(20, 232);
            cboMateria.Width = 300;
            cboMateria.SelectedIndexChanged += CboMateria_SelectedIndexChanged;

            Label lblConsumo = CrearEtiqueta("Cantidad", 336, 210);
            nudConsumo = new NumericUpDown();
            nudConsumo.DecimalPlaces = 2;
            nudConsumo.ThousandsSeparator = false;
            nudConsumo.Minimum = 0;
            nudConsumo.Maximum = MateriaPrimaNegocio.CantidadMaxima;
            nudConsumo.Increment = 1;
            nudConsumo.Font = Estilo.Fuente(10.5f);
            nudConsumo.TextAlign = HorizontalAlignment.Right;
            nudConsumo.Location = new Point(336, 232);
            nudConsumo.Width = 110;

            lblUnidad = new Label();
            lblUnidad.Font = Estilo.FuenteNegrita(10);
            lblUnidad.ForeColor = Estilo.Texto;
            lblUnidad.Location = new Point(452, 236);
            lblUnidad.Size = new Size(46, 22);

            lblStock = new Label();
            lblStock.Font = Estilo.Fuente(9);
            lblStock.ForeColor = Estilo.TextoSuave;
            lblStock.Location = new Point(500, 236);
            lblStock.Size = new Size(128, 22);

            Button btnAgregar = new Button();
            btnAgregar.Text = "Agregar";
            btnAgregar.Location = new Point(640, 230);
            btnAgregar.Size = new Size(120, 30);
            btnAgregar.FlatStyle = FlatStyle.Flat;
            btnAgregar.FlatAppearance.BorderSize = 0;
            btnAgregar.BackColor = Estilo.Caramelo;
            btnAgregar.ForeColor = Color.White;
            btnAgregar.Font = Estilo.FuenteNegrita(10);
            btnAgregar.Cursor = Cursors.Hand;
            btnAgregar.Click += BtnAgregar_Click;

            // ---------- Tabla de consumo ----------
            dgvLineas = new DataGridView();
            dgvLineas.Location = new Point(20, 270);
            dgvLineas.Size = new Size(740, 188);
            dgvLineas.ReadOnly = true;
            dgvLineas.AllowUserToAddRows = false;
            dgvLineas.AllowUserToDeleteRows = false;
            dgvLineas.AllowUserToResizeRows = false;
            dgvLineas.MultiSelect = false;
            dgvLineas.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvLineas.RowHeadersVisible = false;
            dgvLineas.BackgroundColor = Color.White;
            dgvLineas.BorderStyle = BorderStyle.FixedSingle;
            dgvLineas.Font = Estilo.Fuente(10);
            dgvLineas.RowTemplate.Height = 28;
            dgvLineas.EnableHeadersVisualStyles = false;
            dgvLineas.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgvLineas.ColumnHeadersHeight = 32;
            dgvLineas.ColumnHeadersDefaultCellStyle.BackColor = Estilo.Cafe;
            dgvLineas.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgvLineas.ColumnHeadersDefaultCellStyle.SelectionBackColor = Estilo.Cafe;
            dgvLineas.DefaultCellStyle.SelectionBackColor = Estilo.Caramelo;
            dgvLineas.DefaultCellStyle.SelectionForeColor = Color.White;

            DataGridViewTextBoxColumn colMateria = CrearColumna("Materia prima", 100, false);
            colMateria.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            dgvLineas.Columns.Add(colMateria);
            dgvLineas.Columns.Add(CrearColumna("Unidad", 80, false));
            dgvLineas.Columns.Add(CrearColumna("Cantidad a consumir", 150, true));
            dgvLineas.Columns.Add(CrearColumna("Stock disponible", 140, true));

            Button btnQuitar = new Button();
            btnQuitar.Text = "Quitar línea";
            btnQuitar.Location = new Point(20, 464);
            btnQuitar.Size = new Size(120, 30);
            btnQuitar.FlatStyle = FlatStyle.Flat;
            btnQuitar.FlatAppearance.BorderSize = 1;
            btnQuitar.FlatAppearance.BorderColor = Estilo.TextoSuave;
            btnQuitar.BackColor = Color.White;
            btnQuitar.ForeColor = Estilo.Texto;
            btnQuitar.Font = Estilo.FuenteNegrita(10);
            btnQuitar.Cursor = Cursors.Hand;
            btnQuitar.Click += BtnQuitar_Click;

            Label lblNota = new Label();
            lblNota.Font = Estilo.Fuente(9);
            lblNota.ForeColor = Estilo.TextoSuave;
            lblNota.Location = new Point(150, 468);
            lblNota.Size = new Size(610, 22);
            lblNota.TextAlign = ContentAlignment.MiddleRight;
            lblNota.Text = "Agregar una materia que ya está en la tabla actualiza su cantidad. En rojo: stock insuficiente.";

            // ---------- Observaciones y mensajes ----------
            Label lblObservaciones = CrearEtiqueta("Observaciones (opcional)", 20, 504);
            txtObservaciones = new TextBox();
            txtObservaciones.Font = Estilo.Fuente(10);
            txtObservaciones.Location = new Point(20, 526);
            txtObservaciones.Width = 740;
            txtObservaciones.MaxLength = ProduccionNegocio.LargoMaximoObservaciones;

            lblMensaje = new Label();
            lblMensaje.Font = Estilo.Fuente(9.5f);
            lblMensaje.ForeColor = Estilo.Error;
            lblMensaje.Location = new Point(20, 558);
            lblMensaje.Size = new Size(740, 38);

            btnGuardar = new Button();
            btnGuardar.Text = "Registrar producción";
            btnGuardar.Location = new Point(20, 602);
            btnGuardar.Size = new Size(240, 40);
            btnGuardar.FlatStyle = FlatStyle.Flat;
            btnGuardar.FlatAppearance.BorderSize = 0;
            btnGuardar.BackColor = Estilo.Caramelo;
            btnGuardar.ForeColor = Color.White;
            btnGuardar.Font = Estilo.FuenteNegrita(10.5f);
            btnGuardar.Cursor = Cursors.Hand;
            btnGuardar.Click += BtnGuardar_Click;

            Button btnCancelar = new Button();
            btnCancelar.Text = "Cancelar";
            btnCancelar.Location = new Point(272, 602);
            btnCancelar.Size = new Size(180, 40);
            btnCancelar.FlatStyle = FlatStyle.Flat;
            btnCancelar.FlatAppearance.BorderSize = 1;
            btnCancelar.FlatAppearance.BorderColor = Estilo.TextoSuave;
            btnCancelar.BackColor = Color.White;
            btnCancelar.ForeColor = Estilo.Texto;
            btnCancelar.Font = Estilo.FuenteNegrita(10.5f);
            btnCancelar.Cursor = Cursors.Hand;
            btnCancelar.Click += BtnCancelar_Click;

            this.Controls.Add(lblTitulo);
            this.Controls.Add(lblSede);
            this.Controls.Add(cboSede);
            this.Controls.Add(lblProducto);
            this.Controls.Add(cboProducto);
            this.Controls.Add(lblCantidad);
            this.Controls.Add(nudCantidad);
            this.Controls.Add(lblProduccion);
            this.Controls.Add(dtpProduccion);
            this.Controls.Add(lblVencimiento);
            this.Controls.Add(dtpVencimiento);
            this.Controls.Add(lblCodigo);
            this.Controls.Add(txtCodigo);
            this.Controls.Add(lblSeccion);
            this.Controls.Add(btnProponer);
            this.Controls.Add(lblMateria);
            this.Controls.Add(cboMateria);
            this.Controls.Add(lblConsumo);
            this.Controls.Add(nudConsumo);
            this.Controls.Add(lblUnidad);
            this.Controls.Add(lblStock);
            this.Controls.Add(btnAgregar);
            this.Controls.Add(dgvLineas);
            this.Controls.Add(btnQuitar);
            this.Controls.Add(lblNota);
            this.Controls.Add(lblObservaciones);
            this.Controls.Add(txtObservaciones);
            this.Controls.Add(lblMensaje);
            this.Controls.Add(btnGuardar);
            this.Controls.Add(btnCancelar);

            // Sin boton por defecto: con Enter se podria registrar la produccion sin querer
            this.CancelButton = btnCancelar;
        }

        private Label CrearEtiqueta(string texto, int x, int y)
        {
            Label etiqueta = new Label();
            etiqueta.Text = texto;
            etiqueta.AutoSize = true;
            etiqueta.Location = new Point(x, y);
            etiqueta.Font = Estilo.Fuente(9.5f);
            etiqueta.ForeColor = Estilo.TextoSuave;
            return etiqueta;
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

        // Cantidades con punto decimal y sin ceros sobrantes (12, 12.5)
        private string Num(decimal valor)
        {
            return valor.ToString("0.##", CultureInfo.InvariantCulture);
        }

        // ---------- Carga de listas ----------

        private void CargarListas()
        {
            cargando = true;

            try
            {
                List<Sede> sedes = negocio.ObtenerSedesDisponibles();
                int indiceSede = 0;

                for (int i = 0; i < sedes.Count; i++)
                {
                    cboSede.Items.Add(sedes[i]);
                    if (sedes[i].IdPunto == Sesion.SedeActual.IdPunto)
                    {
                        indiceSede = i;
                    }
                }

                if (cboSede.Items.Count == 0)
                {
                    lblMensaje.Text = "No tienes permiso para registrar producción.";
                    btnGuardar.Enabled = false;
                    return;
                }

                cboSede.SelectedIndex = indiceSede;
                cboSede.Enabled = negocio.PuedeElegirSede() && sedes.Count > 1;

                Sede sede = cboSede.SelectedItem as Sede;
                foreach (ProductoVenta p in negocio.ListarProductos(sede.IdPunto))
                {
                    cboProducto.Items.Add(p);
                }

                materias = negocio.ListarMaterias();
                foreach (MateriaPrima m in materias)
                {
                    cboMateria.Items.Add(m);
                }
            }
            catch (SqlException ex)
            {
                lblMensaje.Text = "No se pudieron cargar las listas: " + ex.Message;
                btnGuardar.Enabled = false;
                return;
            }
            finally
            {
                cargando = false;
            }

            if (cboProducto.Items.Count > 0)
            {
                cboProducto.SelectedIndex = 0;   // dispara la sugerencia del codigo de lote
            }

            if (cboMateria.Items.Count > 0)
            {
                cboMateria.SelectedIndex = 0;
            }
        }

        // ---------- Producto, fechas y codigo ----------

        private void CboProducto_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cargando)
            {
                return;
            }

            SugerirCodigo();
        }

        private void DtpProduccion_ValueChanged(object sender, EventArgs e)
        {
            if (cargando)
            {
                return;
            }

            // El vencimiento siempre debe ser posterior a la produccion
            if (dtpVencimiento.Value.Date <= dtpProduccion.Value.Date)
            {
                dtpVencimiento.Value = dtpProduccion.Value.Date.AddDays(DiasVencimientoSugerido);
            }

            SugerirCodigo();
        }

        private void TxtCodigo_TextChanged(object sender, EventArgs e)
        {
            if (!cargando)
            {
                codigoEditado = true;
            }
        }

        // Propone el codigo de lote (LOT-AAAAMM-NN) mientras el usuario no lo haya escrito a mano
        private void SugerirCodigo()
        {
            ProductoVenta producto = cboProducto.SelectedItem as ProductoVenta;

            if (producto == null || codigoEditado)
            {
                return;
            }

            try
            {
                string codigo = negocio.SugerirCodigoLote(producto.IdProducto, dtpProduccion.Value.Date);

                cargando = true;
                txtCodigo.Text = codigo;
                cargando = false;
            }
            catch (SqlException ex)
            {
                cargando = false;
                lblMensaje.Text = "No se pudo sugerir el código de lote: " + ex.Message;
            }
        }

        // ---------- Consumo de materia prima ----------

        private void CboMateria_SelectedIndexChanged(object sender, EventArgs e)
        {
            MateriaPrima materia = cboMateria.SelectedItem as MateriaPrima;

            if (materia == null)
            {
                lblUnidad.Text = "";
                lblStock.Text = "";
                return;
            }

            lblUnidad.Text = materia.UnidadMedida;
            lblStock.Text = "Stock: " + Num(materia.StockActual);
        }

        private decimal StockDe(int idMateria)
        {
            foreach (MateriaPrima m in materias)
            {
                if (m.IdMateriaPrima == idMateria)
                {
                    return m.StockActual;
                }
            }
            return 0;
        }

        // Reemplaza el consumo por lo que indica la receta del producto para las unidades indicadas
        private void BtnProponer_Click(object sender, EventArgs e)
        {
            lblMensaje.Text = "";

            ProductoVenta producto = cboProducto.SelectedItem as ProductoVenta;
            if (producto == null)
            {
                lblMensaje.Text = "Elige un producto.";
                return;
            }

            if (nudCantidad.Value <= 0)
            {
                lblMensaje.Text = "Indica primero las unidades producidas.";
                return;
            }

            List<ConsumoMateria> propuesta;

            try
            {
                propuesta = negocio.ProponerConsumo(producto.IdProducto, nudCantidad.Value);
            }
            catch (SqlException ex)
            {
                lblMensaje.Text = "No se pudo leer la receta: " + ex.Message;
                return;
            }

            if (propuesta.Count == 0)
            {
                lblMensaje.Text = "\"" + producto.Nombre + "\" no tiene receta registrada. Agrega la materia prima consumida a mano.";
                return;
            }

            lineas = propuesta;
            RefrescarLineas();
        }

        private void BtnAgregar_Click(object sender, EventArgs e)
        {
            lblMensaje.Text = "";

            MateriaPrima materia = cboMateria.SelectedItem as MateriaPrima;
            if (materia == null)
            {
                lblMensaje.Text = "Elige una materia prima.";
                return;
            }

            if (nudConsumo.Value <= 0)
            {
                lblMensaje.Text = "La cantidad a consumir debe ser mayor que cero.";
                return;
            }

            // Si la materia ya esta en la tabla se actualiza su cantidad
            ConsumoMateria linea = null;
            foreach (ConsumoMateria existente in lineas)
            {
                if (existente.IdMateriaPrima == materia.IdMateriaPrima)
                {
                    linea = existente;
                }
            }

            if (linea == null)
            {
                linea = new ConsumoMateria();
                linea.IdMateriaPrima = materia.IdMateriaPrima;
                linea.MateriaPrima = materia.Nombre;
                linea.UnidadMedida = materia.UnidadMedida;
                lineas.Add(linea);
            }

            linea.Cantidad = nudConsumo.Value;
            linea.StockDisponible = materia.StockActual;

            nudConsumo.Value = 0;
            RefrescarLineas();
            cboMateria.Focus();
        }

        private void BtnQuitar_Click(object sender, EventArgs e)
        {
            if (dgvLineas.SelectedRows.Count == 0)
            {
                return;
            }

            int indice = dgvLineas.SelectedRows[0].Index;
            if (indice >= 0 && indice < lineas.Count)
            {
                lineas.RemoveAt(indice);
                lblMensaje.Text = "";
                RefrescarLineas();
            }
        }

        private void RefrescarLineas()
        {
            dgvLineas.Rows.Clear();

            foreach (ConsumoMateria c in lineas)
            {
                decimal stock = StockDe(c.IdMateriaPrima);
                c.StockDisponible = stock;

                int fila = dgvLineas.Rows.Add(c.MateriaPrima, c.UnidadMedida, Num(c.Cantidad), Num(stock));

                if (c.Cantidad > stock)
                {
                    dgvLineas.Rows[fila].DefaultCellStyle.ForeColor = Estilo.Error;
                }
            }
        }

        // ---------- Registrar ----------

        private void BtnGuardar_Click(object sender, EventArgs e)
        {
            // Se deshabilita mientras procesa para evitar producciones duplicadas por doble clic
            btnGuardar.Enabled = false;

            try
            {
                lblMensaje.Text = "";

                Sede sede = cboSede.SelectedItem as Sede;
                ProductoVenta producto = cboProducto.SelectedItem as ProductoVenta;

                Produccion produccion = new Produccion();
                produccion.IdPunto = (sede == null) ? 0 : sede.IdPunto;
                produccion.IdProducto = (producto == null) ? 0 : producto.IdProducto;
                produccion.Cantidad = nudCantidad.Value;
                produccion.CodigoLote = txtCodigo.Text;
                produccion.FechaProduccion = dtpProduccion.Value.Date;
                produccion.FechaVencimiento = dtpVencimiento.Value.Date;
                produccion.Observaciones = txtObservaciones.Text;
                produccion.Consumos = lineas;

                int idLote = 0;
                string error;

                try
                {
                    error = negocio.RegistrarProduccion(produccion, out idLote);
                }
                catch (SqlException ex)
                {
                    MessageBox.Show("No se pudo registrar la producción. No se guardó nada.\n\n" + ex.Message,
                                    "Error de base de datos", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                if (error != "")
                {
                    lblMensaje.Text = error;
                    return;
                }

                IdGuardado = idLote;
                CodigoGuardado = produccion.CodigoLote;
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            finally
            {
                // Si se guardo, la ventana ya se cerro; si no, se vuelve a habilitar para corregir
                if (!this.IsDisposed)
                {
                    btnGuardar.Enabled = true;
                }
            }
        }

        private void BtnCancelar_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
    }
}