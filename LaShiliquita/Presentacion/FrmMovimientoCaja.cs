using System;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;
using LaShiliquita.Entidades;
using LaShiliquita.Negocio;
using LaShiliquita.Utilidades;

namespace LaShiliquita.Presentacion
{
    // Ventana para registrar un ingreso o un egreso manual en la caja de una sede.
    // Devuelve DialogResult.OK si se guardo; el id queda en IdGuardado.
    public class FrmMovimientoCaja : Form
    {
        private CajaNegocio negocio = new CajaNegocio();

        private bool esIngreso;
        private Sede sede;

        public int IdGuardado = 0;

        private ComboBox cboTipo;
        private TextBox txtConcepto;
        private NumericUpDown nudMonto;
        private TextBox txtObservacion;
        private Label lblMensaje;
        private Button btnGuardar;

        public FrmMovimientoCaja(bool esIngreso, Sede sede)
        {
            this.esIngreso = esIngreso;
            this.sede = sede;

            ConstruirInterfaz();
            CargarTipos();
        }

        private void ConstruirInterfaz()
        {
            string nombre = esIngreso ? "ingreso" : "egreso";

            this.Text = "Nuevo " + nombre;
            this.ClientSize = new Size(480, 456);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Color.White;
            this.Font = Estilo.Fuente(10);

            Label lblTitulo = new Label();
            lblTitulo.Text = "Nuevo " + nombre + " de caja";
            lblTitulo.Font = Estilo.FuenteNegrita(13);
            lblTitulo.ForeColor = Estilo.Texto;
            lblTitulo.AutoSize = true;
            lblTitulo.Location = new Point(20, 14);

            Label lblSede = new Label();
            lblSede.Text = "Caja de: " + sede.Nombre;
            lblSede.Font = Estilo.Fuente(10);
            lblSede.ForeColor = Estilo.TextoSuave;
            lblSede.AutoSize = true;
            lblSede.Location = new Point(20, 50);

            Label lblTipo = CrearEtiqueta("Tipo de movimiento", 20, 84);
            cboTipo = new ComboBox();
            cboTipo.DropDownStyle = ComboBoxStyle.DropDownList;
            cboTipo.DisplayMember = "Nombre";
            cboTipo.Font = Estilo.Fuente(10);
            cboTipo.Location = new Point(20, 106);
            cboTipo.Width = 440;

            Label lblConcepto = CrearEtiqueta("Concepto", 20, 146);
            txtConcepto = new TextBox();
            txtConcepto.Font = Estilo.Fuente(10.5f);
            txtConcepto.Location = new Point(20, 168);
            txtConcepto.Width = 440;
            txtConcepto.MaxLength = CajaNegocio.LargoMaximoConcepto;

            Label lblMonto = CrearEtiqueta("Monto (S/)", 20, 208);
            nudMonto = new NumericUpDown();
            nudMonto.DecimalPlaces = 2;
            nudMonto.ThousandsSeparator = false;
            nudMonto.Minimum = 0;
            nudMonto.Maximum = CajaNegocio.MontoMaximo;
            nudMonto.Increment = 1;
            nudMonto.Font = Estilo.Fuente(10.5f);
            nudMonto.TextAlign = HorizontalAlignment.Right;
            nudMonto.Location = new Point(20, 230);
            nudMonto.Width = 160;

            Label lblObservacion = CrearEtiqueta("Observación (opcional)", 20, 270);
            txtObservacion = new TextBox();
            txtObservacion.Font = Estilo.Fuente(10);
            txtObservacion.Location = new Point(20, 292);
            txtObservacion.Width = 440;
            txtObservacion.MaxLength = CajaNegocio.LargoMaximoObservacion;

            Label lblNota = new Label();
            lblNota.Font = Estilo.Fuente(9);
            lblNota.ForeColor = Estilo.TextoSuave;
            lblNota.Location = new Point(20, 328);
            lblNota.Size = new Size(440, 36);
            lblNota.Text = "El movimiento no se puede editar ni borrar después. Si te equivocas, registra uno contrario.";

            lblMensaje = new Label();
            lblMensaje.Font = Estilo.Fuente(9.5f);
            lblMensaje.ForeColor = Estilo.Error;
            lblMensaje.Location = new Point(20, 366);
            lblMensaje.Size = new Size(440, 36);

            btnGuardar = new Button();
            btnGuardar.Text = "Registrar " + nombre;
            btnGuardar.Location = new Point(20, 408);
            btnGuardar.Size = new Size(220, 40);
            btnGuardar.FlatStyle = FlatStyle.Flat;
            btnGuardar.FlatAppearance.BorderSize = 0;
            btnGuardar.BackColor = Estilo.Caramelo;
            btnGuardar.ForeColor = Color.White;
            btnGuardar.Font = Estilo.FuenteNegrita(10.5f);
            btnGuardar.Cursor = Cursors.Hand;
            btnGuardar.Click += BtnGuardar_Click;

            Button btnCancelar = new Button();
            btnCancelar.Text = "Cancelar";
            btnCancelar.Location = new Point(252, 408);
            btnCancelar.Size = new Size(160, 40);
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
            this.Controls.Add(lblTipo);
            this.Controls.Add(cboTipo);
            this.Controls.Add(lblConcepto);
            this.Controls.Add(txtConcepto);
            this.Controls.Add(lblMonto);
            this.Controls.Add(nudMonto);
            this.Controls.Add(lblObservacion);
            this.Controls.Add(txtObservacion);
            this.Controls.Add(lblNota);
            this.Controls.Add(lblMensaje);
            this.Controls.Add(btnGuardar);
            this.Controls.Add(btnCancelar);

            // Sin boton por defecto: con Enter se podria registrar el movimiento sin querer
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

        private void CargarTipos()
        {
            try
            {
                foreach (TipoMovimiento t in (esIngreso ? negocio.ListarTiposIngreso() : negocio.ListarTiposEgreso()))
                {
                    cboTipo.Items.Add(t);
                }
            }
            catch (SqlException ex)
            {
                lblMensaje.Text = "No se pudieron cargar los tipos: " + ex.Message;
                btnGuardar.Enabled = false;
                return;
            }

            if (cboTipo.Items.Count == 0)
            {
                lblMensaje.Text = "No hay tipos de movimiento disponibles.";
                btnGuardar.Enabled = false;
                return;
            }

            cboTipo.SelectedIndex = 0;
        }

        private void BtnGuardar_Click(object sender, EventArgs e)
        {
            // Se deshabilita mientras procesa para evitar movimientos duplicados por doble clic
            btnGuardar.Enabled = false;

            try
            {
                lblMensaje.Text = "";

                TipoMovimiento tipo = cboTipo.SelectedItem as TipoMovimiento;

                MovimientoCaja movimiento = new MovimientoCaja();
                movimiento.EsIngreso = esIngreso;
                movimiento.IdPunto = sede.IdPunto;
                movimiento.IdTipoMovimiento = (tipo == null) ? 0 : tipo.IdTipoMovimiento;
                movimiento.Concepto = txtConcepto.Text;
                movimiento.Observacion = txtObservacion.Text;
                movimiento.Monto = nudMonto.Value;

                string error;

                try
                {
                    error = negocio.RegistrarMovimiento(movimiento);
                }
                catch (SqlException ex)
                {
                    MessageBox.Show("No se pudo registrar el movimiento. No se guardó nada.\n\n" + ex.Message,
                                    "Error de base de datos", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                if (error != "")
                {
                    lblMensaje.Text = error;
                    return;
                }

                IdGuardado = movimiento.IdMovimiento;
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            finally
            {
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