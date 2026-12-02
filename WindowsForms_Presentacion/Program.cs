using System;
using System.Configuration;
using System.Windows.Forms;
using Logica;
using Persistencia;

namespace WindowsForms_Presentacion
{
    public static class Program
    {
        /// <summary>
        /// Punto de entrada principal para la aplicación.
        /// </summary>
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(CrearVentanaAcceso());
        }

        private static FrmAcceso CrearVentanaAcceso()
        {
            var ajustes = ConfigurationManager.AppSettings;
            string estadoActivo = ajustes["EstadoActivo"] ?? "A";
            string terminal = ajustes["IdTerminalAsistencia"];
            if (string.IsNullOrWhiteSpace(terminal)) terminal = ajustes["IdDispositivoFacial"];
            int.TryParse(terminal, out int idTerminal);

            var autenticacion = new ServicioAutenticacion(new RepositorioUsuarios(), new ClavesPbkdf2(), estadoActivo);
            var asistencia = new ConsultaAsistencia();
            var turnos = new ServicioConsultaTurnos(new ConsultaAsignacionesTurno());
            var administracion = new ConsultaAdministracion(estadoActivo);
            var dashboard = new ConsultaDashboard(estadoActivo);
            var repositorioMarcacion = new RepositorioMarcacion(estadoActivo);
            var marcacionConClave = new ServicioMarcacionConClave(autenticacion, repositorioMarcacion);

            bool.TryParse(ajustes["HabilitarBiometriaFacial"], out bool habilitarBiometria);
            var reconocimiento = habilitarBiometria
                ? new ServicioReconocimientoFacial(new RepositorioFacial(estadoActivo), estadoActivo)
                : null;
            var marcacionFacial = reconocimiento != null
                ? new ServicioMarcacionFacial(reconocimiento, repositorioMarcacion)
                : null;

            Form CrearVentanaSesion(SesionUsuario sesion)
            {
                if (sesion.EsAdministrador)
                    return new FrmAdministrador(sesion, administracion, dashboard, estadoActivo, reconocimiento);

                return new FrmPrincipal(sesion, asistencia, turnos, idTerminal, marcacionConClave, marcacionFacial);
            }

            return new FrmAcceso(autenticacion, CrearVentanaSesion, reconocimiento);
        }
    }
}
