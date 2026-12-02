using System;
using System.Configuration;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Logica;

namespace WindowsForms_Presentacion
{
    public sealed class FrmCapturaFacial : Form
    {
        private readonly PictureBox video = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Black };
        private readonly Label estado = new Label
        {
            Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(14, 0, 14, 0)
        };
        private readonly NumericUpDown camara = new NumericUpDown { Minimum = 0, Maximum = 10, Width = 55, AccessibleName = "Número de cámara" };
        private readonly AccesoButton encender = new AccesoButton { Text = "Encender cámara", Size = new Size(140, 38), Plano = true };
        private readonly AccesoButton capturar = new AccesoButton { Enabled = false, Size = new Size(140, 38), Principal = true, Plano = true };
        private readonly CapturadorFacial capturador = new CapturadorFacial();
        private readonly string accionCaptura;
        private CancellationTokenSource cancelacionCamara;
        private volatile bool solicitarCaptura;
        private bool cerrando;

        internal CapturaFacial Captura { get; private set; }

        internal FrmCapturaFacial(string titulo, bool registrar)
        {
            accionCaptura = registrar ? "Registrar rostro" : "Verificar rostro";
            ConfigurarVentana(titulo);
            CrearContenido(registrar);
            ConectarEventos();
            TemaAplicacion.Registrar(this);
        }

        private void ConfigurarVentana(string titulo)
        {
            Text = titulo;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 10F);
            ClientSize = new Size(720, 620);
            MinimumSize = new Size(540, 500);
            MaximizeBox = false;
            BackColor = TemaAplicacion.Actual.Fondo;
            ForeColor = TemaAplicacion.Actual.Texto;
            if (int.TryParse(ConfigurationManager.AppSettings["CamaraFacial"], out int indice) &&
                indice >= camara.Minimum && indice <= camara.Maximum)
                camara.Value = indice;
        }

        private void CrearContenido(bool registrar)
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(20) };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var instrucciones = new Label
            {
                Text = "Mira de frente a la cámara con buena iluminación. Coloca todo el rostro dentro de la imagen.",
                Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(0, 0, 0, 12)
            };
            TemaAplicacion.DefinirRol(instrucciones, RolTema.TextoSecundario);
            layout.Controls.Add(instrucciones, 0, 0);
            video.AccessibleName = "Vista previa de la cámara";
            TemaAplicacion.DefinirRol(video, RolTema.Video);
            layout.Controls.Add(video, 0, 1);
            estado.Text = "Preparando cámara…";
            estado.Font = new Font(Font.FontFamily, 11, FontStyle.Bold);
            estado.AccessibleName = "Estado de la captura facial";
            TemaAplicacion.DefinirRol(estado, RolTema.Superficie);
            layout.Controls.Add(estado, 0, 2);
            var acciones = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
            acciones.Controls.Add(new Label { Text = "Cámara", AutoSize = true, Margin = new Padding(0, 7, 6, 0) });
            camara.Margin = new Padding(0, 8, 8, 0);
            acciones.Controls.Add(camara);
            acciones.Controls.Add(encender);
            capturar.Text = accionCaptura;
            acciones.Controls.Add(capturar);
            var cancelar = new AccesoButton { Text = "Cancelar", Size = new Size(88, 38), Plano = true };
            cancelar.Click += (s, e) => Close();
            acciones.Controls.Add(cancelar);
            CancelButton = cancelar;
            layout.Controls.Add(acciones, 0, 3);
            var privacidad = new Label
            {
                Text = registrar
                    ? "El video se procesa en este equipo. Se guarda una plantilla facial en Oracle al finalizar."
                    : "El video se procesa en este equipo. Tu rostro debe estar registrado por un administrador.",
                Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(0, 10, 0, 0)
            };
            TemaAplicacion.DefinirRol(privacidad, RolTema.TextoSecundario);
            layout.Controls.Add(privacidad, 0, 4);
            Controls.Add(layout);
        }

        private void ConectarEventos()
        {
            encender.Click += async (s, e) =>
            {
                if (cancelacionCamara != null) cancelacionCamara.Cancel();
                else await IniciarAsync();
            };
            capturar.Click += (s, e) =>
            {
                solicitarCaptura = true;
                capturar.Enabled = false;
                estado.Text = "Mantén el rostro visible y mira de frente.";
            };
            Shown += async (s, e) => await IniciarAsync();
            FormClosing += AlCerrar;
            FormClosed += (s, e) => CambiarImagen(null);
        }

        private void AlCerrar(object sender, FormClosingEventArgs e)
        {
            if (cancelacionCamara == null) return;

            e.Cancel = true;
            cerrando = true;
            cancelacionCamara.Cancel();
            estado.Text = "Cerrando cámara…";
        }

        private async Task IniciarAsync()
        {
            if (cancelacionCamara != null || cerrando) return;

            Captura = null;
            solicitarCaptura = false;
            camara.Enabled = capturar.Enabled = false;
            encender.Text = "Detener cámara";
            estado.Text = "Cargando los modelos faciales y abriendo la cámara…";
            var cancelacion = new CancellationTokenSource();
            cancelacionCamara = cancelacion;
            var token = cancelacion.Token;
            int indice = (int)camara.Value;
            string mensajeError = null;
            try
            {
                var resultado = await Task.Run(() => capturador.Capturar(indice, () => solicitarCaptura,
                    vista => MostrarVistaPrevia(vista, token), token), token);
                if (!token.IsCancellationRequested) Captura = resultado;
            }
            catch (Exception error)
            {
                if (!token.IsCancellationRequested) mensajeError = MensajeError(error);
            }
            finally
            {
                cancelacionCamara = null;
                cancelacion.Dispose();
            }

            if (IsDisposed) return;
            if (cerrando || Captura != null)
            {
                if (Captura != null) DialogResult = DialogResult.OK;
                Close();
                return;
            }

            CambiarImagen(null);
            capturar.Enabled = false;
            camara.Enabled = true;
            encender.Text = "Encender cámara";
            estado.Text = mensajeError ?? "Cámara detenida. Puedes volver a encenderla.";
        }

        private void MostrarVistaPrevia(VistaPreviaFacial vista, CancellationToken token)
        {
            // La actualización se completa en el hilo de la interfaz antes de leer la próxima imagen.
            Invoke(new Action(() =>
            {
                if (cerrando)
                {
                    vista.Imagen.Dispose();
                    return;
                }

                if (vista.TomandoMuestras || !solicitarCaptura) estado.Text = ObtenerIndicacion(vista);
                capturar.Enabled = vista.RostroApto && !solicitarCaptura && !token.IsCancellationRequested;
                CambiarImagen(vista.Imagen);
            }));
        }

        private string ObtenerIndicacion(VistaPreviaFacial vista)
        {
            if (vista.Muestras.HasValue)
                return $"Mantén el rostro visible. Muestra {vista.Muestras.Value} de {SesionCapturaFacial.MuestrasRequeridas}…";
            if (!vista.TomandoMuestras && vista.RostroApto)
                return $"Pulsa «{accionCaptura}» y mantén la mirada al frente.";
            return vista.Indicacion;
        }

        private void CambiarImagen(Image imagen)
        {
            var anterior = video.Image;
            video.Image = imagen;
            anterior?.Dispose();
        }

        private static string MensajeError(Exception error)
        {
            if (error is FileNotFoundException || error is InvalidOperationException) return error.Message;
            if (error is DllNotFoundException || error is BadImageFormatException || error is TypeInitializationException)
                return "No se pudo cargar OpenCV u ONNX Runtime. Ejecuta la compilación x64 e instala Microsoft Visual C++ Redistributable 2015–2022 (x64).";
            return "No se pudo procesar la cámara. Comprueba los modelos faciales y vuelve a intentarlo.";
        }
    }
}
