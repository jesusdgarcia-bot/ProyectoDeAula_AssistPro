using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Logica;

namespace WindowsForms_Presentacion
{
    public partial class FrmAcceso : Form
    {
        private static Color Surface => TemaAplicacion.Actual.Superficie;
        private readonly TextBox usuario = new TextBox();
        private readonly TextBox clave = new TextBox();
        private readonly SelectorDeslizante perfilAcceso = new SelectorDeslizante
        {
            OpcionIzquierda = "Empleado",
            OpcionDerecha = "Administrador",
            AccessibleName = "Perfil de acceso",
            Height = 40
        };
        private readonly Label errorUsuario = new Label();
        private readonly Label errorClave = new Label();
        private readonly Label estado = new Label();

        private readonly ServicioAutenticacion autenticacion;
        private readonly Func<SesionUsuario, Form> crearVentanaSesion;
        private readonly ServicioReconocimientoFacial reconocimientoFacial;
        private bool ReconocimientoHabilitado => reconocimientoFacial != null;
        private AccesoButton entrar;
        private AccesoButton entrarConRostro;
        private bool autenticando;
        public SesionUsuario SesionActual { get; private set; }

        public FrmAcceso(ServicioAutenticacion autenticacion, Func<SesionUsuario, Form> crearVentanaSesion,
            ServicioReconocimientoFacial reconocimientoFacial = null)
        {
            this.autenticacion = autenticacion ?? throw new ArgumentNullException(nameof(autenticacion));
            this.crearVentanaSesion = crearVentanaSesion ?? throw new ArgumentNullException(nameof(crearVentanaSesion));
            this.reconocimientoFacial = reconocimientoFacial;
            InitializeComponent();
            Text = "AssistPRO | Acceso del personal";
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 11);
            BackColor = TemaAplicacion.Actual.Fondo;
            ForeColor = TemaAplicacion.Actual.Texto;
            ClientSize = new Size(820, 660);
            MinimumSize = new Size(420, 540);
            WindowState = FormWindowState.Maximized;
            DoubleBuffered = true;
            CrearAcceso();
            TemaAplicacion.Registrar(this);
        }

        private void CrearAcceso()
        {
            var raiz = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty
            };
            raiz.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            raiz.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
            raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            raiz.Controls.Add(CrearEncabezadoAcceso(), 0, 0);

            var scroll = new FondoAcceso { Dock = DockStyle.Fill, AutoScroll = true, Margin = Padding.Empty };
            var composicion = new TableLayoutPanel
            {
                ColumnCount = 2, RowCount = 1, Margin = Padding.Empty, TabStop = false
            };
            composicion.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            composicion.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 452));
            composicion.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var presentacion = CrearPresentacionAcceso();
            composicion.Controls.Add(presentacion, 0, 0);

            var layout = new TarjetaAcceso
            {
                AutoSize = false, Dock = DockStyle.Fill,
                ColumnCount = 1, RowCount = 0, Padding = new Padding(32, 28, 32, 28),
                BackColor = Surface, Margin = Padding.Empty, TabStop = false
            };
            TemaAplicacion.DefinirRol(layout, RolTema.Superficie);
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            Agregar(layout, Texto("Iniciar sesión", 25, RolTema.Normal, FontStyle.Bold), 0, 5);
            var instrucciones = Texto(ReconocimientoHabilitado
                ? "Selecciona tu perfil. Si llevas equipo de protección, usa tu contraseña."
                : "Selecciona tu perfil e ingresa tus credenciales.", 10, RolTema.TextoSecundario);
            Agregar(layout, instrucciones, 0, 20);

            Agregar(layout, Texto("Perfil de acceso", 10, RolTema.TextoSecundario), 0, 5);
            Agregar(layout, perfilAcceso, 0, 18);

            Agregar(layout, Texto("Nombre de usuario", 10, RolTema.TextoSecundario), 0, 7);
            Agregar(layout, Campo(usuario, false), 0, 0);
            PrepararError(errorUsuario);
            Agregar(layout, errorUsuario, 4, 0);
            Agregar(layout, Texto("Contraseña", 10, RolTema.TextoSecundario), 16, 7);
            Agregar(layout, Campo(clave, true), 0, 0);
            PrepararError(errorClave);
            Agregar(layout, errorClave, 4, 0);

            entrar = new AccesoButton
            {
                Text = "Iniciar sesión", Height = 48, Principal = true, Plano = true,
                Font = new Font(Font.FontFamily, 11F, FontStyle.Bold)
            };
            entrar.Click += ValidarAcceso;
            Agregar(layout, entrar, 20, 0);
            AcceptButton = entrar;
            if (ReconocimientoHabilitado)
            {
                entrarConRostro = new AccesoButton
                {
                    Text = "Entrar con reconocimiento facial", Icono = "rostro", Plano = true, Height = 44,
                    Font = new Font(Font.FontFamily, 10, FontStyle.Bold)
                };
                entrarConRostro.Click += ValidarAccesoFacial;
                Agregar(layout, entrarConRostro, 12, 0);
            }

            estado.AutoSize = true;
            TemaAplicacion.DefinirRol(estado, RolTema.TextoSecundario);
            estado.AccessibleDescription = "Estado del acceso";
            estado.Visible = false;
            estado.Font = new Font(Font.FontFamily, 10);
            estado.TextChanged += (s, e) => estado.Visible = estado.Text.Length > 0;
            Agregar(layout, estado, 10, 0);
            composicion.Controls.Add(layout, 1, 0);
            scroll.Controls.Add(composicion);
            raiz.Controls.Add(scroll, 0, 1);
            Controls.Add(raiz);

            bool ajustando = false;
            scroll.Layout += (s, e) =>
            {
                if (ajustando) return;
                ajustando = true;
                try
                {
                    float escala = DeviceDpi / 96F;
                    int margen = (int)(24 * escala);
                    bool dosColumnas = scroll.ClientSize.Width >= 1000 * escala;
                    int ancho = Math.Min((int)((dosColumnas ? 1080 : 452) * escala),
                        Math.Max(1, scroll.ClientSize.Width - 2 * margen));
                    int anchoTarjeta = dosColumnas ? (int)(452 * escala) : ancho;
                    composicion.Width = ancho;
                    composicion.ColumnStyles[1].Width = anchoTarjeta;
                    presentacion.Visible = dosColumnas;
                    presentacion.Margin = new Padding(0, 0, (int)(64 * escala), 0);
                    var anchoTexto = new Size(Math.Max(1, anchoTarjeta - layout.Padding.Horizontal), 0);
                    instrucciones.MaximumSize = anchoTexto;
                    estado.MaximumSize = anchoTexto;
                    errorUsuario.MaximumSize = anchoTexto;
                    errorClave.MaximumSize = anchoTexto;
                    composicion.Height = layout.GetPreferredSize(new Size(anchoTarjeta, 0)).Height;
                    scroll.AutoScrollMinSize = new Size(0, composicion.Height + 2 * margen);
                    int x = Math.Max(margen, (scroll.ClientSize.Width - ancho) / 2);
                    int y = Math.Max(margen, (scroll.ClientSize.Height - composicion.Height) / 2);
                    composicion.Location = new Point(x + scroll.AutoScrollPosition.X, y + scroll.AutoScrollPosition.Y);
                }
                finally
                {
                    ajustando = false;
                }
            };
            EventHandler ajustarAltura = (s, e) => scroll.PerformLayout();
            estado.TextChanged += ajustarAltura;
            errorUsuario.TextChanged += ajustarAltura;
            errorClave.TextChanged += ajustarAltura;
            usuario.TextChanged += (s, e) => errorUsuario.Text = "";
            clave.TextChanged += (s, e) => errorClave.Text = "";
            Shown += (s, e) => usuario.Focus();
        }

        private Control CrearEncabezadoAcceso()
        {
            var encabezado = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1,
                Padding = new Padding(28, 16, 28, 16), Margin = Padding.Empty
            };
            encabezado.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            encabezado.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 88));
            encabezado.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            encabezado.Controls.Add(TemaAplicacion.CrearMarca(), 0, 0);
            var tema = TemaAplicacion.CrearSelectorTema();
            encabezado.Controls.Add(tema, 1, 0);
            return encabezado;
        }

        private Control CrearPresentacionAcceso()
        {
            var presentacion = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4 };
            presentacion.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            presentacion.RowStyles.Add(new RowStyle(SizeType.Percent, 48));
            presentacion.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            presentacion.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            presentacion.RowStyles.Add(new RowStyle(SizeType.Percent, 52));
            var titulo = Texto("Asistencia\nhospitalaria", 44, RolTema.Normal, FontStyle.Bold);
            titulo.Dock = DockStyle.Fill;
            titulo.Margin = Padding.Empty;
            var descripcion = Texto("Consulta tus turnos o gestiona las entradas y salidas del personal del hospital.",
                12, RolTema.TextoSecundario);
            descripcion.Dock = DockStyle.Fill;
            descripcion.Margin = new Padding(0, 20, 0, 0);
            presentacion.Controls.Add(titulo, 0, 1);
            presentacion.Controls.Add(descripcion, 0, 2);
            return presentacion;
        }

        private static Label Texto(string texto, float tamano, RolTema rol, FontStyle estilo = FontStyle.Regular)
        {
            var etiqueta = new Label { Text = texto, AutoSize = true, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", tamano, estilo) };
            TemaAplicacion.DefinirRol(etiqueta, rol);
            return etiqueta;
        }

        private static void Agregar(TableLayoutPanel layout, Control control, int superior, int inferior)
        {
            control.Dock = DockStyle.Fill;
            control.Margin = new Padding(0, superior, 0, inferior);
            control.TabIndex = layout.Controls.Count;
            layout.Controls.Add(control, 0, layout.RowCount++);
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        }

        private static void PrepararError(Label label)
        {
            label.AutoSize = true;
            label.Visible = false;
            TemaAplicacion.DefinirRol(label, RolTema.Error);
            label.Font = new Font("Segoe UI", 9);
            label.TextChanged += (s, e) => label.Visible = label.Text.Length > 0;
        }

        private static Control Campo(TextBox campo, bool password)
        {
            var borde = new CampoAcceso { Height = 48, Padding = new Padding(46, 4, 14, 4), BackColor = Surface, Cursor = Cursors.IBeam, Icono = password ? "candado" : "usuario" };
            var linea = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = password ? 2 : 1, RowCount = 1, Margin = Padding.Empty
            };
            linea.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            linea.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            TemaAplicacion.DefinirRol(linea, RolTema.Entrada);
            var interior = new Panel
            {
                Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 7), Margin = Padding.Empty,
                BackColor = CampoAcceso.Superficie
            };
            TemaAplicacion.DefinirRol(interior, RolTema.Entrada);
            campo.Dock = DockStyle.Fill;
            campo.BorderStyle = BorderStyle.None;
            campo.Font = new Font("Segoe UI", 11.5F);
            campo.BackColor = interior.BackColor;
            campo.ForeColor = TemaAplicacion.Actual.Texto;
            campo.Cursor = Cursors.IBeam;
            campo.UseSystemPasswordChar = password;
            campo.AccessibleName = password ? "Contraseña" : "Nombre de usuario";
            interior.Controls.Add(campo);
            MouseEventHandler enfocarCampo = (s, e) =>
            {
                if (e.Button == MouseButtons.Left) campo.Focus();
            };
            borde.MouseDown += enfocarCampo;
            linea.MouseDown += enfocarCampo;
            interior.MouseDown += enfocarCampo;
            linea.Controls.Add(interior, 0, 0);

            if (password)
            {
                linea.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 34));
                var ojo = new OjoAcceso { Dock = DockStyle.Fill, Margin = Padding.Empty, TabIndex = 1 };
                TemaAplicacion.DefinirRol(ojo, RolTema.Entrada);
                ojo.CheckedChanged += (s, e) =>
                {
                    int inicio = campo.SelectionStart;
                    int longitud = campo.SelectionLength;
                    campo.UseSystemPasswordChar = !ojo.Checked;
                    campo.Select(inicio, longitud);
                };
                ojo.MouseUp += (s, e) =>
                {
                    if (e.Button == MouseButtons.Left && ojo.ClientRectangle.Contains(e.Location)) campo.Focus();
                };
                campo.TextChanged += (s, e) =>
                {
                    if (campo.TextLength == 0) ojo.Checked = false;
                };
                campo.ReadOnlyChanged += (s, e) =>
                {
                    ojo.Enabled = !campo.ReadOnly;
                    if (campo.ReadOnly) ojo.Checked = false;
                };
                linea.Controls.Add(ojo, 1, 0);
            }

            borde.Controls.Add(linea);
            return borde;
        }

        private async void ValidarAcceso(object sender, EventArgs e)
        {
            if (autenticando || SesionActual != null) return;
            errorUsuario.Text = string.IsNullOrWhiteSpace(usuario.Text) ? "Escribe tu nombre de usuario." : "";
            errorClave.Text = string.IsNullOrEmpty(clave.Text) ? "Escribe tu contraseña." : "";
            if (errorUsuario.Text.Length > 0) { usuario.Focus(); return; }
            if (errorClave.Text.Length > 0) { clave.Focus(); return; }
            bool accesoAdministrador = perfilAcceso.Checked;
            CambiarEstadoAcceso(true);
            estado.Text = "Verificando credenciales...";
            try
            {
                var sesion = await autenticacion.AutenticarAsync(usuario.Text, clave.Text);
                if (IsDisposed) return;
                clave.Clear();
                if (sesion == null || sesion.EsAdministrador != accesoAdministrador)
                {
                    estado.Text = "Acceso denegado. Revisa tus credenciales y el perfil elegido.";
                    return;
                }

                AbrirSesion(sesion);
            }
            catch (Exception)
            {
                if (!IsDisposed)
                    estado.Text = "No se pudo completar el acceso. Revisa la conexión y vuelve a intentarlo.";
            }
            finally
            {
                CambiarEstadoAcceso(false);
            }
        }

        private async void ValidarAccesoFacial(object sender, EventArgs e)
        {
            if (!ReconocimientoHabilitado || autenticando || SesionActual != null) return;
            bool accesoAdministrador = perfilAcceso.Checked;
            CambiarEstadoAcceso(true);
            errorUsuario.Text = errorClave.Text = string.Empty;
            clave.Clear();
            try
            {
                using (var captura = new FrmCapturaFacial("AssistPRO | Acceso por rostro", registrar: false))
                {
                    if (captura.ShowDialog(this) != DialogResult.OK)
                    {
                        estado.Text = "Reconocimiento cancelado.";
                        return;
                    }
                    estado.Text = "Comparando con los rostros registrados…";
                    var sesion = await reconocimientoFacial.AutenticarAsync(captura.Captura);
                    if (IsDisposed) return;
                    if (sesion == null)
                    {
                        estado.Text = "No se pudo reconocer tu rostro con suficiente certeza. Repite la captura o usa tu contraseña.";
                        return;
                    }
                    if (sesion.EsAdministrador != accesoAdministrador)
                    {
                        estado.Text = "El rostro no corresponde al perfil elegido. Selecciona el perfil de tu cuenta y vuelve a intentarlo.";
                        return;
                    }
                    AbrirSesion(sesion);
                }
            }
            catch (InvalidOperationException error)
            {
                if (!IsDisposed) estado.Text = error.Message;
            }
            catch (Exception)
            {
                if (!IsDisposed) estado.Text = "No se pudo completar el acceso facial. Revisa la conexión con Oracle e inténtalo de nuevo.";
            }
            finally
            {
                CambiarEstadoAcceso(false);
            }
        }

        private void CambiarEstadoAcceso(bool enCurso)
        {
            autenticando = enCurso;
            if (IsDisposed) return;
            entrar.Enabled = perfilAcceso.Enabled = !enCurso;
            if (entrarConRostro != null) entrarConRostro.Enabled = !enCurso;
            usuario.ReadOnly = clave.ReadOnly = enCurso;
        }

        private void AbrirSesion(SesionUsuario sesion)
        {
            SesionActual = sesion;
            try
            {
                using (Form principal = crearVentanaSesion(sesion))
                {
                    Hide();
                    principal.ShowDialog();
                }
            }
            finally
            {
                SesionActual = null;
                if (!IsDisposed)
                {
                    usuario.Clear();
                    clave.Clear();
                    perfilAcceso.Checked = false;
                    estado.Text = string.Empty;
                    Show();
                    usuario.Focus();
                }
            }
        }
    }
}
