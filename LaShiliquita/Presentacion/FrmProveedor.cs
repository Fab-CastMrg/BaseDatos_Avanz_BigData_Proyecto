using System;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;
using LaShiliquita.Entidades;
using LaShiliquita.Negocio;
using LaShiliquita.Utilidades;

namespace LaShiliquita.Presentacion
{
    // Ventana para crear o editar un proveedor.
    // Se le pasa el proveedor a editar, o null para crear uno nuevo.
    // Devuelve DialogResult.OK si se guardo; el id guardado queda en IdGuardado.
    public class FrmProveedor : Form
    {
        private ProveedorNegocio negocio = new ProveedorNegocio();
        private Proveedor proveedor;

        public int IdGuardado = 0;

        private TextBox txtRazonSocial;
        private TextBox txtRuc;
        private TextBox txtTelefono;
        private TextBox txtContacto;
        private TextBox txtCorreo;
        private TextBox txtDireccion;
        private Label lblMensaje;
        private Button btnGuardar;

        public FrmProveedor(Proveedor proveedor)
        {
            this.proveedor = proveedor;
            ConstruirInterfaz();
            CargarDatos();
        }

        private void ConstruirInterfaz()
        {
            bool esNuevo = (proveedor == null);
            string titulo = esNuevo ? "Nuevo proveedor" : "Editar proveedor";

            this.Text = titulo;
            this.ClientSize = new Size(440, 450);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Color.White;
            this.Font = Estilo.Fuente(10);

            Label lblTitulo = new Label();
            lblTitulo.Text = titulo;
            lblTitulo.Font = Estilo.FuenteNegrita(13);
            lblTitulo.ForeColor = Estilo.Texto;
            lblTitulo.AutoSize = true;
            lblTitulo.Location = new Point(20, 16);

            Label lblRazon = CrearEtiqueta("Razón social", 20, 56);
            txtRazonSocial = CrearCaja(20, 78, 400, 150);

            Label lblRuc = CrearEtiqueta("RUC (11 dígitos)", 20, 114);
            txtRuc = CrearCaja(20, 136, 180, 11);
            txtRuc.KeyPress += TxtRuc_KeyPress;

            Label lblTelefono = CrearEtiqueta("Teléfono (opcional)", 220, 114);
            txtTelefono = CrearCaja(220, 136, 200, 20);

            Label lblContacto = CrearEtiqueta("Contacto (opcional)", 20, 172);
            txtContacto = CrearCaja(20, 194, 400, 100);

            Label lblCorreo = CrearEtiqueta("Correo (opcional)", 20, 230);
            txtCorreo = CrearCaja(20, 252, 400, 100);

            Label lblDireccion = CrearEtiqueta("Dirección (opcional)", 20, 288);
            txtDireccion = CrearCaja(20, 310, 400, 200);

            lblMensaje = new Label();
            lblMensaje.Font = Estilo.Fuente(9.5f);
            lblMensaje.ForeColor = Estilo.Error;
            lblMensaje.Location = new Point(20, 346);
            lblMensaje.Size = new Size(400, 40);

            btnGuardar = new Button();
            btnGuardar.Text = "Guardar";
            btnGuardar.Location = new Point(20, 396);
            btnGuardar.Size = new Size(200, 38);
            btnGuardar.FlatStyle = FlatStyle.Flat;
            btnGuardar.FlatAppearance.BorderSize = 0;
            btnGuardar.BackColor = Estilo.Caramelo;
            btnGuardar.ForeColor = Color.White;
            btnGuardar.Font = Estilo.FuenteNegrita(10);
            btnGuardar.Cursor = Cursors.Hand;
            btnGuardar.Click += BtnGuardar_Click;

            Button btnCancelar = new Button();
            btnCancelar.Text = "Cancelar";
            btnCancelar.Location = new Point(232, 396);
            btnCancelar.Size = new Size(188, 38);
            btnCancelar.FlatStyle = FlatStyle.Flat;
            btnCancelar.FlatAppearance.BorderSize = 1;
            btnCancelar.FlatAppearance.BorderColor = Estilo.TextoSuave;
            btnCancelar.BackColor = Color.White;
            btnCancelar.ForeColor = Estilo.Texto;
            btnCancelar.Font = Estilo.FuenteNegrita(10);
            btnCancelar.Cursor = Cursors.Hand;
            btnCancelar.Click += BtnCancelar_Click;

            this.Controls.Add(lblTitulo);
            this.Controls.Add(lblRazon);
            this.Controls.Add(txtRazonSocial);
            this.Controls.Add(lblRuc);
            this.Controls.Add(txtRuc);
            this.Controls.Add(lblTelefono);
            this.Controls.Add(txtTelefono);
            this.Controls.Add(lblContacto);
            this.Controls.Add(txtContacto);
            this.Controls.Add(lblCorreo);
            this.Controls.Add(txtCorreo);
            this.Controls.Add(lblDireccion);
            this.Controls.Add(txtDireccion);
            this.Controls.Add(lblMensaje);
            this.Controls.Add(btnGuardar);
            this.Controls.Add(btnCancelar);

            this.AcceptButton = btnGuardar;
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

        private TextBox CrearCaja(int x, int y, int ancho, int maximoCaracteres)
        {
            TextBox caja = new TextBox();
            caja.Font = Estilo.Fuente(10.5f);
            caja.Location = new Point(x, y);
            caja.Width = ancho;
            caja.MaxLength = maximoCaracteres;
            return caja;
        }

        // En el RUC solo se pueden escribir digitos
        private void TxtRuc_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
            {
                e.Handled = true;
            }
        }

        // Llena los campos con los datos del proveedor al editar
        private void CargarDatos()
        {
            if (proveedor == null)
            {
                return;
            }

            txtRazonSocial.Text = proveedor.RazonSocial;
            txtRuc.Text = proveedor.Ruc;
            txtTelefono.Text = proveedor.Telefono;
            txtContacto.Text = proveedor.Contacto;
            txtCorreo.Text = proveedor.Correo;
            txtDireccion.Text = proveedor.Direccion;
        }

        private void BtnGuardar_Click(object sender, EventArgs e)
        {
            // Se deshabilita mientras procesa para evitar registros duplicados por doble clic
            btnGuardar.Enabled = false;

            try
            {
                lblMensaje.Text = "";

                Proveedor nuevo = new Proveedor();
                nuevo.IdProveedor = (proveedor == null) ? 0 : proveedor.IdProveedor;
                nuevo.RazonSocial = txtRazonSocial.Text;
                nuevo.Ruc = txtRuc.Text;
                nuevo.Telefono = txtTelefono.Text;
                nuevo.Contacto = txtContacto.Text;
                nuevo.Correo = txtCorreo.Text;
                nuevo.Direccion = txtDireccion.Text;

                string error;

                try
                {
                    error = negocio.GuardarProveedor(nuevo);
                }
                catch (SqlException ex)
                {
                    MessageBox.Show("No se pudo guardar el proveedor.\n\n" + ex.Message,
                                    "Error de base de datos", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                if (error != "")
                {
                    lblMensaje.Text = error;
                    return;
                }

                IdGuardado = nuevo.IdProveedor;
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            finally
            {
                btnGuardar.Enabled = true;
            }
        }

        private void BtnCancelar_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
    }
}