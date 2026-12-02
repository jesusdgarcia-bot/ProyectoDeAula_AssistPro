using System;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using Logica;

namespace Persistencia
{
    public sealed class AccesoAdministrativo
    {
        private readonly string estadoActivo;

        internal AccesoAdministrativo(string estadoActivo)
        {
            if (string.IsNullOrWhiteSpace(estadoActivo) || estadoActivo.Length != 1)
                throw new ArgumentException("El estado activo debe tener un carácter.", nameof(estadoActivo));
            this.estadoActivo = estadoActivo;
        }

        internal async Task VerificarVigenciaAsync(AssistProContext contexto, SesionUsuario sesion)
        {
            var acceso = await contexto.Usuarios.AsNoTracking()
                .Where(u => u.IdUsuario == sesion.IdUsuario && u.IdEmpleado == sesion.IdEmpleado)
                .Select(u => new { u.Estado, EstadoEmpleado = u.Empleado.Estado, u.Rol.NombreRol })
                .SingleOrDefaultAsync().ConfigureAwait(false);
            if (acceso == null || acceso.Estado?.Trim() != estadoActivo ||
                acceso.EstadoEmpleado?.Trim() != estadoActivo || !SesionUsuario.EsRolAdministrador(acceso.NombreRol))
                throw new UnauthorizedAccessException("La cuenta ya no tiene acceso administrativo.");
        }

        internal static void ExigirSesion(SesionUsuario sesion)
        {
            if (sesion == null || !sesion.EsAdministrador)
                throw new UnauthorizedAccessException("Se requiere una cuenta de administrador.");
        }
    }
}
