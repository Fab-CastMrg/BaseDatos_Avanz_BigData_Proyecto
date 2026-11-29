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
    // Modulo de proveedores y compras, con dos pestañas:
    // Proveedores (alta, edicion, busqueda y baja) y Compras (historial con detalle y nueva compra).
    // La interfaz se construye por codigo (no usa el diseñador).
    public class UcProveedores : UserControl
    {
        private ProveedorNegocio proveedorNegocio = new ProveedorNegocio();
        private CompraNegocio compraNegocio = new CompraNegocio();

        private List<Proveedor> proveedores = new List<Proveedor>();
        private List<Compra> compras = new List<Compra>();

        // Rango del historial que se esta mostrando (se fija al pulsar Buscar)
        private DateTime desdeConsultado;
        private DateTime hastaConsultado;

        private bool cargando = false;   // evita reacciones en cadena al llenar tablas y listas por codigo

        private Label lblMensaje;

        private TextBox txtBuscar;
        private DataGridView dgvProveedores;

        private DateTimePicker dtpDesde;
        private DateTimePicker dtpHasta;
        private ComboBox cboProveedorCompra;
        private Label lblNotaCompras;
        private DataGridView dgvCompras;
        private DataGridView dgvDetalle;
        private Label lblDetalle;

        public UcProveedores()
        {
            ConstruirInterfaz();
            this.Load += UcProveedores_Load;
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

            // Pestañas (Fill)
            TabControl tabs = new TabControl();
            tabs.Dock = DockStyle.Fill;
            tabs.Font = Estilo.Fuente(10);
            tabs.TabPages.Add(ConstruirPestanaProveedores());
            tabs.TabPages.Add(ConstruirPestanaCompras());

            // Fill primero y Bottom despues
            this.Controls.Add(tabs);
            this.Controls.Add(lblMensaje);
        }

        private TabPage ConstruirPestanaProveedores()
        {
            TabPage pagina = new TabPage("Proveedores");
            pagina.UseVisualStyleBackColor = false;
            pagina.BackColor = Estilo.Fondo;
            pagina.Padding = new Padding(8);

            // Tabla (Fill)
            dgvProveedores = CrearGrid();
            DataGridViewTextBoxColumn colRazon = CrearColumna("Razón social", 200, false);
            colRazon.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            colRazon.MinimumWidth = 200;
            dgvProveedores.Columns.Add(colRazon);
            dgvProveedores.Columns.Add(CrearColumna("RUC", 110, false));
            dgvProveedores.Columns.Add(CrearColumna("Contacto", 140, false));
            dgvProveedores.Columns.Add(CrearColumna("Teléfono", 100, false));
            dgvProveedores.Columns.Add(CrearColumna("Correo", 190, false));
            dgvProveedores.Columns.Add(CrearColumna("Compras", 80, true));

            // Busqueda y acciones (Top)
            Panel pnlAcciones = new Panel();
            pnlAcciones.Dock = DockStyle.Top;
            pnlAcciones.Height = 48;

            Label lblBuscar = CrearEtiqueta("Buscar:", 0, 15);

            txtBuscar = new TextBox();
            txtBuscar.Font = Estilo.Fuente(10.5f);
            txtBuscar.Location = new Point(60, 11);
            txtBuscar.Width = 220;
            txtBuscar.TextChanged += TxtBuscar_TextChanged;

            Button btnNuevo = CrearBoton("Nuevo", 296, 8, 90, 32, Estilo.Caramelo, Color.White);
            btnNuevo.Click += BtnNuevoProveedor_Click;

            Button btnEditar = CrearBoton("Editar", 392, 8, 90, 32, Color.White, Estilo.Texto);
            ConContorno(btnEditar, Estilo.TextoSuave);
            btnEditar.Click += BtnEditarProveedor_Click;

            Button btnEliminar = CrearBoton("Eliminar", 488, 8, 90, 32, Color.White, Estilo.Error);
            ConContorno(btnEliminar, Estilo.Error);
            btnEliminar.Click += BtnEliminarProveedor_Click;

            pnlAcciones.Controls.Add(lblBuscar);
            pnlAcciones.Controls.Add(txtBuscar);
            pnlAcciones.Controls.Add(btnNuevo);
            pnlAcciones.Controls.Add(btnEditar);
            pnlAcciones.Controls.Add(btnEliminar);

            pagina.Controls.Add(dgvProveedores);
            pagina.Controls.Add(pnlAcciones);

            return pagina;
        }

        private TabPage ConstruirPestanaCompras()
        {
            TabPage pagina = new TabPage("Compras");
            pagina.UseVisualStyleBackColor = false;
            pagina.BackColor = Estilo.Fondo;
            pagina.Padding = new Padding(8);

            // Historial de compras (Fill)
            dgvCompras = CrearGrid();
            dgvCompras.Columns.Add(CrearColumna("N°", 60, true));
            dgvCompras.Columns.Add(CrearColumna("Fecha", 125, false));
            DataGridViewTextBoxColumn colProveedor = CrearColumna("Proveedor", 180, false);
            colProveedor.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            colProveedor.MinimumWidth = 180;
            dgvCompras.Columns.Add(colProveedor);
            dgvCompras.Columns.Add(CrearColumna("Comprobante", 170, false));
            dgvCompras.Columns.Add(CrearColumna("Total (S/)", 100, true));
            dgvCompras.Columns.Add(CrearColumna("Registró", 130, false));
            dgvCompras.SelectionChanged += DgvCompras_SelectionChanged;

            // Detalle de la compra seleccionada (Bottom)
            Panel pnlDetalle = new Panel();
            pnlDetalle.Dock = DockStyle.Bottom;
            pnlDetalle.Height = 210;

            dgvDetalle = CrearGrid();
            dgvDetalle.RowTemplate.Height = 26;
            DataGridViewTextBoxColumn colMateria = CrearColumna("Materia prima", 200, false);
            colMateria.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            colMateria.MinimumWidth = 200;
            dgvDetalle.Columns.Add(colMateria);
            dgvDetalle.Columns.Add(CrearColumna("Unidad", 80, false));
            dgvDetalle.Columns.Add(CrearColumna("Cantidad", 100, true));
            dgvDetalle.Columns.Add(CrearColumna("Precio unit.", 110, true));
            dgvDetalle.Columns.Add(CrearColumna("Subtotal", 110, true));

            lblDetalle = new Label();
            lblDetalle.Dock = DockStyle.Top;
            lblDetalle.Height = 30;
            lblDetalle.Font = Estilo.FuenteNegrita(10);
            lblDetalle.ForeColor = Estilo.Texto;
            lblDetalle.TextAlign = ContentAlignment.MiddleLeft;
            lblDetalle.Text = "Detalle de la compra";

            pnlDetalle.Controls.Add(dgvDetalle);
            pnlDetalle.Controls.Add(lblDetalle);

            // Filtros (Top): fila 1 con las fechas y fila 2 con el proveedor y la nueva compra
            Panel pnlFiltros = new Panel();
            pnlFiltros.Dock = DockStyle.Top;
            pnlFiltros.Height = 92;

            Label lblDesde = CrearEtiqueta("Desde:", 0, 13);

            dtpDesde = new DateTimePicker();
            dtpDesde.Format = DateTimePickerFormat.Short;
            dtpDesde.Font = Estilo.Fuente(10);
            dtpDesde.Location = new Point(48, 8);
            dtpDesde.Width = 110;
            dtpDesde.Value = new DateTime(DateTime.Today.Year, 1, 1);

            Label lblHasta = CrearEtiqueta("Hasta:", 172, 13);

            dtpHasta = new DateTimePicker();
            dtpHasta.Format = DateTimePickerFormat.Short;
            dtpHasta.Font = Estilo.Fuente(10);
            dtpHasta.Location = new Point(218, 8);
            dtpHasta.Width = 110;
            dtpHasta.Value = DateTime.Today;

            Button btnBuscar = CrearBoton("Buscar", 342, 6, 90, 32, Estilo.Caramelo, Color.White);
            btnBuscar.Click += BtnBuscar_Click;

            cboProveedorCompra = new ComboBox();
            cboProveedorCompra.DropDownStyle = ComboBoxStyle.DropDownList;
            cboProveedorCompra.DisplayMember = "RazonSocial";
            cboProveedorCompra.Font = Estilo.Fuente(10);
            cboProveedorCompra.Location = new Point(0, 50);
            cboProveedorCompra.Width = 280;
            cboProveedorCompra.SelectedIndexChanged += CboProveedorCompra_SelectedIndexChanged;

            Button btnNuevaCompra = CrearBoton("Nueva compra", 296, 46, 140, 32, Color.White, Estilo.Texto);
            ConContorno(btnNuevaCompra, Estilo.Caramelo);
            btnNuevaCompra.Click += BtnNuevaCompra_Click;

            lblNotaCompras = new Label();
            lblNotaCompras.Font = Estilo.Fuente(9);
            lblNotaCompras.ForeColor = Estilo.TextoSuave;
            lblNotaCompras.Location = new Point(450, 52);
            lblNotaCompras.Size = new Size(430, 22);
            lblNotaCompras.TextAlign = ContentAlignment.MiddleLeft;

            pnlFiltros.Controls.Add(lblDesde);
            pnlFiltros.Controls.Add(dtpDesde);
            pnlFiltros.Controls.Add(lblHasta);
            pnlFiltros.Controls.Add(dtpHasta);
            pnlFiltros.Controls.Add(btnBuscar);
            pnlFiltros.Controls.Add(cboProveedorCompra);
            pnlFiltros.Controls.Add(btnNuevaCompra);
            pnlFiltros.Controls.Add(lblNotaCompras);

            // Fill primero; despues Bottom y Top
            pagina.Controls.Add(dgvCompras);
            pagina.Controls.Add(pnlDetalle);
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

        // Tabla de solo lectura con el mismo estilo que el resto del sistema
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

        // Numeros siempre con punto decimal y dos decimales
        private string Num(decimal valor)
        {
            return valor.ToString("0.00", CultureInfo.InvariantCulture);
        }

        private void Mensaje(string texto, bool esError)
        {
            lblMensaje.ForeColor = esError ? Estilo.Error : Estilo.TextoSuave;
            lblMensaje.Text = texto;
        }

        private int IndiceSeleccionado(DataGridView dgv)
        {
            if (dgv.SelectedRows.Count == 0)
            {
                return -1;
            }
            return dgv.SelectedRows[0].Index;
        }

        // ---------- Carga inicial ----------

        private void UcProveedores_Load(object sender, EventArgs e)
        {
            desdeConsultado = dtpDesde.Value.Date;
            hastaConsultado = dtpHasta.Value.Date;

            CargarProveedores(0);
            LlenarFiltroProveedores();
            CargarCompras();
        }

        // ---------- Proveedores ----------

        // Lee los proveedores (con el filtro de busqueda) y los muestra; deja seleccionado el de idSeleccionado (si hay)
        private void CargarProveedores(int idSeleccionado)
        {
            try
            {
                proveedores = proveedorNegocio.Listar(txtBuscar.Text);
            }
            catch (SqlException ex)
            {
                Mensaje("No se pudo cargar los proveedores: " + ex.Message, true);
                return;
            }

            dgvProveedores.Rows.Clear();

            foreach (Proveedor p in proveedores)
            {
                dgvProveedores.Rows.Add(p.RazonSocial, p.Ruc, p.Contacto, p.Telefono, p.Correo, p.CantidadCompras.ToString());
            }

            if (idSeleccionado > 0)
            {
                for (int i = 0; i < proveedores.Count; i++)
                {
                    if (proveedores[i].IdProveedor == idSeleccionado)
                    {
                        dgvProveedores.ClearSelection();
                        dgvProveedores.Rows[i].Selected = true;
                        dgvProveedores.CurrentCell = dgvProveedores.Rows[i].Cells[0];
                        break;
                    }
                }
            }
        }

        private int ProveedorSeleccionadoId()
        {
            int indice = IndiceSeleccionado(dgvProveedores);

            if (indice >= 0 && indice < proveedores.Count)
            {
                return proveedores[indice].IdProveedor;
            }
            return 0;
        }

        // Devuelve el proveedor de la fila seleccionada; si no hay, avisa y devuelve null
        private Proveedor ProveedorSeleccionado()
        {
            int indice = IndiceSeleccionado(dgvProveedores);

            if (indice < 0 || indice >= proveedores.Count)
            {
                MessageBox.Show("Selecciona un proveedor de la tabla.", "Proveedores", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return null;
            }

            return proveedores[indice];
        }

        private void TxtBuscar_TextChanged(object sender, EventArgs e)
        {
            CargarProveedores(ProveedorSeleccionadoId());
        }

        private void BtnNuevoProveedor_Click(object sender, EventArgs e)
        {
            FrmProveedor ventana = new FrmProveedor(null);

            if (ventana.ShowDialog(this.FindForm()) == DialogResult.OK)
            {
                CargarProveedores(ventana.IdGuardado);
                LlenarFiltroProveedores();
                Mensaje("Proveedor creado.", false);
            }
        }

        private void BtnEditarProveedor_Click(object sender, EventArgs e)
        {
            Proveedor proveedor = ProveedorSeleccionado();
            if (proveedor == null)
            {
                return;
            }

            FrmProveedor ventana = new FrmProveedor(proveedor);

            if (ventana.ShowDialog(this.FindForm()) == DialogResult.OK)
            {
                CargarProveedores(ventana.IdGuardado);
                LlenarFiltroProveedores();
                CargarCompras();
                Mensaje("Proveedor actualizado.", false);
            }
        }

        private void BtnEliminarProveedor_Click(object sender, EventArgs e)
        {
            Proveedor proveedor = ProveedorSeleccionado();
            if (proveedor == null)
            {
                return;
            }

            DialogResult respuesta = MessageBox.Show("¿Eliminar al proveedor \"" + proveedor.RazonSocial + "\"?\n\nSolo se puede eliminar si no tiene compras registradas.",
                                                     "Eliminar proveedor", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (respuesta != DialogResult.Yes)
            {
                return;
            }

            string error;

            try
            {
                error = proveedorNegocio.EliminarProveedor(proveedor);
            }
            catch (SqlException ex)
            {
                Mensaje("No se pudo eliminar el proveedor: " + ex.Message, true);
                return;
            }

            if (error != "")
            {
                Mensaje(error, true);
                return;
            }

            CargarProveedores(0);
            LlenarFiltroProveedores();
            Mensaje("Proveedor eliminado.", false);
        }

        // ---------- Compras ----------

        // Llena la lista de proveedores del filtro del historial, conservando el elegido
        private void LlenarFiltroProveedores()
        {
            int idAnterior = 0;
            Proveedor anterior = cboProveedorCompra.SelectedItem as Proveedor;
            if (anterior != null)
            {
                idAnterior = anterior.IdProveedor;
            }

            List<Proveedor> todos;

            try
            {
                todos = proveedorNegocio.Listar("");
            }
            catch (SqlException ex)
            {
                Mensaje("No se pudo cargar la lista de proveedores: " + ex.Message, true);
                return;
            }

            cargando = true;
            cboProveedorCompra.Items.Clear();

            Proveedor opcionTodos = new Proveedor();
            opcionTodos.IdProveedor = 0;
            opcionTodos.RazonSocial = "Todos los proveedores";
            cboProveedorCompra.Items.Add(opcionTodos);

            int indiceElegido = 0;
            foreach (Proveedor p in todos)
            {
                int indice = cboProveedorCompra.Items.Add(p);
                if (p.IdProveedor == idAnterior)
                {
                    indiceElegido = indice;
                }
            }

            cboProveedorCompra.SelectedIndex = indiceElegido;
            cargando = false;
        }

        private void BtnBuscar_Click(object sender, EventArgs e)
        {
            string error = compraNegocio.ValidarRango(dtpDesde.Value, dtpHasta.Value);
            if (error != "")
            {
                Mensaje(error, true);
                return;
            }

            desdeConsultado = dtpDesde.Value.Date;
            hastaConsultado = dtpHasta.Value.Date;
            Mensaje("", false);
            CargarCompras();
        }

        private void CboProveedorCompra_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cargando)
            {
                return;
            }
            CargarCompras();
        }

        private void CargarCompras()
        {
            int idProveedor = 0;
            Proveedor elegido = cboProveedorCompra.SelectedItem as Proveedor;
            if (elegido != null)
            {
                idProveedor = elegido.IdProveedor;
            }

            try
            {
                compras = compraNegocio.ListarCompras(desdeConsultado, hastaConsultado, idProveedor);
            }
            catch (SqlException ex)
            {
                Mensaje("No se pudo cargar el historial de compras: " + ex.Message, true);
                return;
            }

            // Mientras se llena la tabla no se reacciona a los cambios de seleccion
            cargando = true;
            dgvCompras.Rows.Clear();

            foreach (Compra c in compras)
            {
                string comprobante = c.TipoComprobante;
                if (c.NumeroComprobante != "")
                {
                    comprobante = comprobante + " " + c.NumeroComprobante;
                }

                dgvCompras.Rows.Add(c.IdCompra.ToString(),
                                    c.Fecha.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture),
                                    c.Proveedor, comprobante, Num(c.Total), c.Usuario);
            }

            cargando = false;

            if (compras.Count >= 1000)
            {
                lblNotaCompras.Text = "Se muestran las 1000 compras más recientes. Acota las fechas o el proveedor.";
            }
            else
            {
                lblNotaCompras.Text = compras.Count + " compra(s) en el rango.";
            }

            MostrarDetalle();
        }

        private void DgvCompras_SelectionChanged(object sender, EventArgs e)
        {
            if (cargando)
            {
                return;
            }
            MostrarDetalle();
        }

        // Muestra las lineas de la compra seleccionada
        private void MostrarDetalle()
        {
            dgvDetalle.Rows.Clear();

            int indice = IndiceSeleccionado(dgvCompras);

            if (indice < 0 || indice >= compras.Count)
            {
                lblDetalle.Text = "Detalle de la compra: selecciona una compra de la tabla.";
                return;
            }

            Compra compra = compras[indice];
            List<DetalleCompra> detalles;

            try
            {
                detalles = compraNegocio.ListarDetalle(compra.IdCompra);
            }
            catch (SqlException ex)
            {
                Mensaje("No se pudo cargar el detalle de la compra: " + ex.Message, true);
                return;
            }

            foreach (DetalleCompra d in detalles)
            {
                dgvDetalle.Rows.Add(d.MateriaPrima, d.UnidadMedida, Num(d.Cantidad), Num(d.PrecioUnitario), Num(d.Subtotal));
            }

            string texto = "Detalle de la compra N° " + compra.IdCompra + " - " + compra.Proveedor;
            if (compra.Observaciones != "")
            {
                texto = texto + "   |   " + compra.Observaciones;
            }
            lblDetalle.Text = texto;
        }

        private void BtnNuevaCompra_Click(object sender, EventArgs e)
        {
            FrmCompra ventana = new FrmCompra();

            if (ventana.ShowDialog(this.FindForm()) == DialogResult.OK)
            {
                CargarProveedores(ProveedorSeleccionadoId());
                CargarCompras();
                Mensaje("Compra N° " + ventana.IdGuardado + " registrada. Se actualizaron el stock de materia prima y la caja.", false);
            }
        }
    }
}