using System;
using System.Drawing;
using System.IO;
using System.Threading;
using Logica;
using OpenCvSharp;

namespace WindowsForms_Presentacion
{
    public sealed class CapturadorFacial
    {
        private const int MaximoFallosDeLectura = 20;
        private const int EsperaTrasFalloMs = 150;
        private const int EsperaEntreImagenesMs = 160;

        public CapturaFacial Capturar(int indiceCamara, Func<bool> capturaSolicitada,
            Action<VistaPreviaFacial> mostrarVistaPrevia, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            using (var motor = new MotorReconocimientoFacial())
            using (var camara = AbrirCamara(indiceCamara, token))
            using (var imagen = new Mat())
            {
                var sesion = new SesionCapturaFacial();
                int fallos = 0;
                while (true)
                {
                    token.ThrowIfCancellationRequested();
                    bool tomandoMuestras = capturaSolicitada();
                    if (!camara.Read(imagen) || imagen.Empty())
                    {
                        sesion.Reiniciar();
                        if (++fallos >= MaximoFallosDeLectura)
                            throw new InvalidOperationException("La cámara no está entregando imágenes. Cierra otras aplicaciones que la usen o prueba otro número de cámara.");
                        token.WaitHandle.WaitOne(EsperaTrasFalloMs);
                        continue;
                    }

                    fallos = 0;
                    var analisis = motor.Analizar(imagen, extraerCaracteristicas: tomandoMuestras);
                    token.ThrowIfCancellationRequested();
                    int? muestras = null;
                    if (tomandoMuestras)
                    {
                        if (analisis.Caracteristicas == null)
                            sesion.Reiniciar();
                        else
                        {
                            var captura = sesion.AgregarMuestra(analisis.Caracteristicas);
                            if (captura != null) return captura;
                            muestras = sesion.Muestras;
                        }
                    }

                    var vista = CrearVistaPrevia(imagen, analisis, tomandoMuestras, muestras);
                    try
                    {
                        // Al mostrar la vista, el formulario queda a cargo de liberar el bitmap.
                        mostrarVistaPrevia(vista);
                    }
                    catch
                    {
                        vista.Imagen.Dispose();
                        throw;
                    }
                    token.WaitHandle.WaitOne(EsperaEntreImagenesMs);
                }
            }
        }

        private static VistaPreviaFacial CrearVistaPrevia(Mat imagen, ResultadoFacial analisis,
            bool tomandoMuestras, int? muestras)
        {
            if (analisis.Rostro.HasValue)
            {
                var color = analisis.RostroApto ? Scalar.LimeGreen : Scalar.Orange;
                Cv2.Rectangle(imagen, analisis.Rostro.Value, color, 2);
            }
            Cv2.Flip(imagen, imagen, FlipMode.Y);
            Cv2.ImEncode(".bmp", imagen, out byte[] bytes);
            using (var stream = new MemoryStream(bytes))
            using (var original = new Bitmap(stream))
                return new VistaPreviaFacial(new Bitmap(original), analisis.Indicacion, analisis.RostroApto,
                    tomandoMuestras, muestras);
        }

        private static VideoCapture AbrirCamara(int indice, CancellationToken token)
        {
            foreach (var backend in new[] { VideoCaptureAPIs.DSHOW, VideoCaptureAPIs.MSMF })
            {
                token.ThrowIfCancellationRequested();
                var camara = new VideoCapture();
                bool conservarCamara = false;
                try
                {
                    if (!camara.Open(indice, backend) || !camara.IsOpened()) continue;
                    camara.Set(VideoCaptureProperties.FrameWidth, 640);
                    camara.Set(VideoCaptureProperties.FrameHeight, 480);
                    conservarCamara = true;
                    return camara;
                }
                catch (OpenCVException)
                {
                    // Intenta el siguiente backend si OpenCV no puede abrir este.
                }
                finally
                {
                    if (!conservarCamara) camara.Dispose();
                }
            }
            throw new InvalidOperationException("No se pudo abrir la cámara. Revisa los permisos de cámara de Windows, cierra otras aplicaciones que la usen o prueba otro número de cámara.");
        }
    }

    public sealed class VistaPreviaFacial
    {
        public Bitmap Imagen { get; }
        public string Indicacion { get; }
        public bool RostroApto { get; }
        public bool TomandoMuestras { get; }
        public int? Muestras { get; }

        public VistaPreviaFacial(Bitmap imagen, string indicacion, bool rostroApto, bool tomandoMuestras, int? muestras)
        {
            Imagen = imagen;
            Indicacion = indicacion;
            RostroApto = rostroApto;
            TomandoMuestras = tomandoMuestras;
            Muestras = muestras;
        }
    }
}
