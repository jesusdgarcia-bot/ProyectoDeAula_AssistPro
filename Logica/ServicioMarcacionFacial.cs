using System;
using System.Threading.Tasks;
using Entidades;

namespace Logica
{
    public sealed class ServicioMarcacionFacial
    {
        private readonly ServicioReconocimientoFacial reconocimiento;
        private readonly IRepositorioMarcacion repositorio;

        public ServicioMarcacionFacial(ServicioReconocimientoFacial reconocimiento, IRepositorioMarcacion repositorio)
        {
            this.reconocimiento = reconocimiento ?? throw new ArgumentNullException(nameof(reconocimiento));
            this.repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        }

        public async Task<RegistroAsistencia> RegistrarAsync(SesionUsuario sesion, int idDispositivo, string tipoMarcacion,
            CapturaFacial captura)
        {
            ReglasMarcacionPersonal.ValidarSolicitud(sesion, idDispositivo, tipoMarcacion);

            var identidad = await reconocimiento.AutenticarAsync(captura).ConfigureAwait(false);
            if (!sesion.EsLaMismaCuenta(identidad))
                throw new UnauthorizedAccessException("No se pudo confirmar que el rostro corresponde a la cuenta abierta.");

            return await repositorio.GuardarAsync(identidad, idDispositivo, tipoMarcacion, "Facial").ConfigureAwait(false);
        }
    }
}
