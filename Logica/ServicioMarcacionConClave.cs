using System;
using System.Threading.Tasks;
using Entidades;

namespace Logica
{
    public sealed class ServicioMarcacionConClave
    {
        private readonly ServicioAutenticacion autenticacion;
        private readonly IRepositorioMarcacion repositorio;

        public ServicioMarcacionConClave(ServicioAutenticacion autenticacion, IRepositorioMarcacion repositorio)
        {
            this.autenticacion = autenticacion ?? throw new ArgumentNullException(nameof(autenticacion));
            this.repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        }

        public async Task<RegistroAsistencia> RegistrarAsync(SesionUsuario sesion, int idDispositivo, string tipoMarcacion, string clave)
        {
            ReglasMarcacionPersonal.ValidarSolicitud(sesion, idDispositivo, tipoMarcacion);
            var identidad = await autenticacion.AutenticarAsync(sesion.NombreUsuario, clave).ConfigureAwait(false);
            if (!sesion.EsLaMismaCuenta(identidad))
                throw new UnauthorizedAccessException("No se pudo verificar la contraseña de la cuenta abierta.");

            return await repositorio.GuardarAsync(identidad, idDispositivo, tipoMarcacion, "Clave").ConfigureAwait(false);
        }
    }
}
