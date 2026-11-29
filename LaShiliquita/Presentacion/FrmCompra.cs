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
    // Ventana para registrar una compra de materias primas a un proveedor.
    // Devuelve DialogResult.OK si la compra se guardo; el numero de compra queda en IdGuardado.
    public class FrmCompra : Form
    {
        private CompraNegocio negocio = new CompraNegocio();
        private ProveedorNegocio proveedorNegocio = new ProveedorNegocio();
        private MateriaPrimaNegocio materiaNegocio = new MateriaPrimaNegocio();

        public int IdGuardado = 0;

        private List<DetalleCompra> lineas = new List<DetalleCompra>();

        private ComboBox cboProveedor;
        private ComboBox cboTipo;
        private TextBox txtNumero;
        private ComboBox cboMateria;
        private NumericUpDown nudCantidad;
        private Label lblUnidad;
        private NumericUpDown nudPrecio;
        private DataGridView dgvLineas;
        private Label lblTotal;
        private TextBox txtObservaciones;
        private Label lblMensaje;
        private Button btnGuardar;

        public FrmCompra()
        {
            ConstruirInterfaz();
            CargarListas();
        }

        private void ConstruirInterfaz()
        {
            this.Text = "Nueva compra";
            this.ClientSize = new Size(760, 612);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Color.White;
            this.Font = Estilo.Fuente(10);

            Label lblTitulo = new Label();
            lblTitulo.Text = "Nueva compra de materia prima";
            lblTitulo.Font = Estilo.FuenteNegrita(13);
            lblTitulo.ForeColor = Estilo.Texto;
            lblTitulo.AutoSize = true;
            lblTitulo.Location = new Point(20, 14);

            // ---------- Datos de la compra ----------
            Label lblProveedor = CrearEtiqueta("Proveedor", 20, 52);
            cboProveedor = new ComboBox();
            cboProveedor.DropDownStyle = ComboBoxStyle.DropDownList;
            cboProveedor.DisplayMember = "RazonSocial";
            cboProveedor.Font = Estilo.Fuente(10);
            cboProveedor.Location = new Point(20, 74);
            cboProveedor.Width = 360;

            Label lblTipo = CrearEtiqueta("Comprobante", 396, 52);
            cboTipo = new ComboBox();
            cboTipo.DropDownStyle = ComboBoxStyle.DropDownList;
            cboTipo.Font = Estilo.Fuente(10);
            cboTipo.Location = new Point(396, 74);
            cboTipo.Width = 160;
            foreach (string tipo in CompraNegocio.TiposComprobante)
            {
                cboTipo.Items.Add(tipo);
            }
            cboTipo.SelectedIndex = 0;
            cboTipo.SelectedIndexChanged += CboTipo_SelectedIndexChanged;

            Label lblNumero = CrearEtiqueta("Número", 572, 52);
            txtNumero = new TextBox();
            txtNumero.Font = Estilo.Fuente(10.5f);
            txtNumero.Location = new Point(572, 74);
            txtNumero.Width = 168;
            txtNumero.MaxLength = 50;

            // ---------- Linea nueva ----------
            Label lblMateria = CrearEtiqueta("Materia prima", 20, 114);
            cboMateria = new ComboBox();
            cboMateria.DropDownStyle = ComboBoxStyle.DropDownList;
            cboMateria.DisplayMember = "Nombre";
            cboMateria.Font = Estilo.Fuente(10);
            cboMateria.Location = new Point(20, 136);
            cboMateria.Width = 300;
            cboMateria.SelectedIndexChanged += CboMateria_SelectedIndexChanged;

            Label lblCantidad = CrearEtiqueta("Cantidad", 336, 114);
            nudCantidad = new NumericUpDown();
            nudCantidad.DecimalPlaces = 2;
            nudCantidad.ThousandsSeparator = false;
            nudCantidad.Minimum = 0;
            nudCantidad.Maximum = CompraNegocio.CantidadMaxima;
            nudCantidad.Increment = 1;
            nudCantidad.Font = Estilo.Fuente(10.5f);
            nudCantidad.TextAlign = HorizontalAlignment.Right;
            nudCantidad.Location = new Point(336, 136);
            nudCantidad.Width = 110;

            lblUnidad = new Label();
            lblUnidad.Font = Estilo.FuenteNegrita(10);
            lblUnidad.ForeColor = Estilo.Texto;
            lblUnidad.Location = new Point(452, 140);
            lblUnidad.Size = new Size(46, 22);

            Label lblPrecio = CrearEtiqueta("Precio unit. (S/)", 500, 114);
            nudPrecio = new NumericUpDown();
            nudPrecio.DecimalPlaces = 2;
            nudPrecio.ThousandsSeparator = false;
            nudPrecio.Minimum = 0;
            nudPrecio.Maximum = CompraNegocio.PrecioMaximo;
            nudPrecio.Increment = 0.5m;
            nudPrecio.Font = Estilo.Fuente(10.5f);
            nudPrecio.TextAlign = HorizontalAlignment.Right;
            nudPrecio.Location = new Point(500, 136);
            nudPrecio.Width = 120;

            Button btnAgregar = new Button();
            btnAgregar.Text = "Agregar";
            btnAgregar.Location = new Point(632, 134);
            btnAgregar.Size = new Size(108, 30);
            btnAgregar.FlatStyle = FlatStyle.Flat;
            btnAgregar.FlatAppearance.BorderSize = 0;
            btnAgregar.BackColor = Estilo.Caramelo;
            btnAgregar.ForeColor = Color.White;
            btnAgregar.Font = Estilo.FuenteNegrita(10);
            btnAgregar.Cursor = Cursors.Hand;
            btnAgregar.Click += BtnAgregar_Click;

            // ---------- Tabla de lineas ----------
            dgvLineas = new DataGridView();
            dgvLineas.Location = new Point(20, 176);
            dgvLineas.Size = new Size(720, 200);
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
            dgvLineas.Columns.Add(CrearColumna("Cantidad", 100, true));
            dgvLineas.Columns.Add(CrearColumna("Precio unit.", 110, true));
            dgvLineas.Columns.Add(CrearColumna("Subtotal", 110, true));

            Button btnQuitar = new Button();
            btnQuitar.Text = "Quitar línea";
            btnQuitar.Location = new Point(20, 382);
            btnQuitar.Size = new Size(120, 30);
            btnQuitar.FlatStyle = FlatStyle.Flat;
            btnQuitar.FlatAppearance.BorderSize = 1;
            btnQuitar.FlatAppearance.BorderColor = Estilo.TextoSuave;
            btnQuitar.BackColor = Color.White;
            btnQuitar.ForeColor = Estilo.Texto;
            btnQuitar.Font = Estilo.FuenteNegrita(10);
            btnQuitar.Cursor = Cursors.Hand;
            btnQuitar.Click += BtnQuitar_Click;

            lblTotal = new Label();
            lblTotal.Location = new Point(400, 382);
            lblTotal.Size = new Size(340, 30);
            lblTotal.TextAlign = ContentAlignment.MiddleRight;
            lblTotal.Font = Estilo.FuenteNegrita(13);
            lblTotal.ForeColor = Estilo.Caramelo;
            lblTotal.Text = "Total: S/ 0.00";

            // ---------- Observaciones, aviso de caja y mensajes ----------
            Label lblObservaciones = CrearEtiqueta("Observaciones (opcional)", 20, 424);
            txtObservaciones = new TextBox();
            txtObservaciones.Font = Estilo.Fuente(10);
            txtObservaciones.Location = new Point(20, 446);
            txtObservaciones.Width = 720;
            txtObservaciones.MaxLength = 200;

            Label lblCaja = new Label();
            lblCaja.Font = Estilo.Fuente(9.5f);
            lblCaja.ForeColor = Estilo.TextoSuave;
            lblCaja.Location = new Point(20, 482);
            lblCaja.Size = new Size(720, 22);
            lblCaja.Text = "Pago al contado: se registrará un egreso en la caja de " + Sesion.SedeActual.Nombre + ".";

            lblMensaje = new Label();
            lblMensaje.Font = Estilo.Fuente(9.5f);
            lblMensaje.ForeColor = Estilo.Error;
            lblMensaje.Location = new Point(20, 508);
            lblMensaje.Size = new Size(720, 40);

            btnGuardar = new Button();
            btnGuardar.Text = "Registrar compra";
            btnGuardar.Location = new Point(20, 556);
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
            btnCancelar.Location = new Point(272, 556);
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
            this.Controls.Add(lblProveedor);
            this.Controls.Add(cboProveedor);
            this.Controls.Add(lblTipo);
            this.Controls.Add(cboTipo);
            this.Controls.Add(lblNumero);
            this.Controls.Add(txtNumero);
            this.Controls.Add(lblMateria);
            this.Controls.Add(cboMateria);
            this.Controls.Add(lblCantidad);
            this.Controls.Add(nudCantidad);
            this.Controls.Add(lblUnidad);
            this.Controls.Add(lblPrecio);
            this.Controls.Add(nudPrecio);
            this.Controls.Add(btnAgregar);
            this.Controls.Add(dgvLineas);
            this.Controls.Add(btnQuitar);
            this.Controls.Add(lblTotal);
            this.Controls.Add(lblObservaciones);
            this.Controls.Add(txtObservaciones);
            this.Controls.Add(lblCaja);
            this.Controls.Add(lblMensaje);
            this.Controls.Add(btnGuardar);
            this.Controls.Add(btnCancelar);

            // No hay boton por defecto: con Enter se podria registrar la compra sin querer mientras se escriben las lineas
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

        // Numeros siempre con punto decimal y dos decimales
        private string Num(decimal valor)
        {
            return valor.ToString("0.00", CultureInfo.InvariantCulture);
        }

        // ---------- Carga de listas ----------

        private void CargarListas()
        {
            try
            {
                foreach (Proveedor p in proveedorNegocio.Listar(""))
                {
                    cboProveedor.Items.Add(p);
                }

                foreach (MateriaPrima m in materiaNegocio.ListarConStock())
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

            if (cboProveedor.Items.Count == 0)
            {
                lblMensaje.Text = "Primero registra un proveedor en la pestaña Proveedores.";
                btnGuardar.Enabled = false;
                return;
            }

            cboProveedor.SelectedIndex = 0;

            if (cboMateria.Items.Count > 0)
            {
                cboMateria.SelectedIndex = 0;
            }
        }

        // Con "Sin comprobante" no hace falta el numero
        private void CboTipo_SelectedIndexChanged(object sender, EventArgs e)
        {
            bool sinComprobante = (cboTipo.SelectedItem != null && cboTipo.SelectedItem.ToString() == "Sin comprobante");

            txtNumero.Enabled = !sinComprobante;
            if (sinComprobante)
            {
                txtNumero.Text = "";
            }
        }

        // Muestra la unidad de la materia prima elegida junto a la cantidad
        private void CboMateria_SelectedIndexChanged(object sender, EventArgs e)
        {
            MateriaPrima materia = cboMateria.SelectedItem as MateriaPrima;
            lblUnidad.Text = (materia == null) ? "" : materia.UnidadMedida;
        }

        // ---------- Lineas de la compra ----------

        private void BtnAgregar_Click(object sender, EventArgs e)
        {
            lblMensaje.Text = "";

            MateriaPrima materia = cboMateria.SelectedItem as MateriaPrima;
            if (materia == null)
            {
                lblMensaje.Text = "Elige una materia prima.";
                return;
            }

            if (nudCantidad.Value <= 0)
            {
                lblMensaje.Text = "La cantidad debe ser mayor que cero.";
                return;
            }

            if (nudPrecio.Value <= 0)
            {
                lblMensaje.Text = "El precio unitario debe ser mayor que cero.";
                return;
            }

            foreach (DetalleCompra existente in lineas)
            {
                if (existente.IdMateriaPrima == materia.IdMateriaPrima)
                {
                    lblMensaje.Text = "\"" + materia.Nombre + "\" ya está en la compra. Quita esa línea si quieres cambiarla.";
                    return;
                }
            }

            DetalleCompra linea = new DetalleCompra();
            linea.IdMateriaPrima = materia.IdMateriaPrima;
            linea.MateriaPrima = materia.Nombre;
            linea.UnidadMedida = materia.UnidadMedida;
            linea.Cantidad = nudCantidad.Value;
            linea.PrecioUnitario = nudPrecio.Value;
            lineas.Add(linea);

            nudCantidad.Value = 0;
            nudPrecio.Value = 0;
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

            foreach (DetalleCompra d in lineas)
            {
                dgvLineas.Rows.Add(d.MateriaPrima, d.UnidadMedida, Num(d.Cantidad), Num(d.PrecioUnitario), Num(d.Subtotal));
            }

            lblTotal.Text = "Total: S/ " + Num(negocio.CalcularTotal(lineas));
        }

        // ---------- Registrar ----------

        private void BtnGuardar_Click(object sender, EventArgs e)
        {
            // Se deshabilita mientras procesa para evitar compras duplicadas por doble clic
            btnGuardar.Enabled = false;

            try
            {
                lblMensaje.Text = "";

                Proveedor proveedor = cboProveedor.SelectedItem as Proveedor;

                Compra compra = new Compra();
                compra.IdProveedor = (proveedor == null) ? 0 : proveedor.IdProveedor;
                compra.TipoComprobante = (cboTipo.SelectedItem == null) ? "" : cboTipo.SelectedItem.ToString();
                compra.NumeroComprobante = txtNumero.Text;
                compra.Observaciones = txtObservaciones.Text;
                compra.Detalles = lineas;

                int idCompra = 0;
                string error;

                try
                {
                    error = negocio.RegistrarCompra(compra, out idCompra);
                }
                catch (SqlException ex)
                {
                    MessageBox.Show("No se pudo registrar la compra. No se guardó nada.\n\n" + ex.Message,
                                    "Error de base de datos", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                if (error != "")
                {
                    lblMensaje.Text = error;
                    return;
                }

                IdGuardado = idCompra;
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            finally
            {
                // Si la compra se guardo, la ventana ya se cerro; si no, se vuelve a habilitar para corregir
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