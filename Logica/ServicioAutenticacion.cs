using System;
using System.Threading.Tasks;
using Entidades;

namespace Logica
{
    public interface IRepositorioUsuarios
    {
        Task<Usuario> BuscarAsync(string nombreUsuario);
    }

    public interface IVerificadorClave
    {
        bool Verificar(string clave, string hash);
    }

    public sealed class ServicioAutenticacion
    {
        private readonly IRepositorioUsuarios repositorio;
        private readonly IVerificadorClave verificador;
        private readonly string estadoActivo;

        public ServicioAutenticacion(IRepositorioUsuarios repositorio, IVerificadorClave verificador, string estadoActivo)
        {
            this.repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
            this.verificador = verificador ?? throw new ArgumentNullException(nameof(verificador));
            if (string.IsNullOrWhiteSpace(estadoActivo) || estadoActivo.Length != 1)
                throw new ArgumentException("El estado activo debe tener un carácter.", nameof(estadoActivo));
            this.estadoActivo = estadoActivo;
        }

        public async Task<SesionUsuario> AutenticarAsync(string nombre, string clave)
        {
            if (string.IsNullOrWhiteSpace(nombre) || nombre.Trim().Length > 30 ||
                string.IsNullOrEmpty(clave) || clave.Length > 1024)
                return null;

            var usuario = await repositorio.BuscarAsync(nombre.Trim()).ConfigureAwait(false);
            // El verificador también realiza trabajo criptográfico para usuarios inexistentes.
            bool coincide = await Task.Run(() => verificador.Verificar(clave, usuario?.ContrasenaHash)).ConfigureAwait(false);
            if (!coincide || usuario == null || usuario.Estado?.Trim() != estadoActivo ||
                usuario.Empleado == null || usuario.Empleado.Estado?.Trim() != estadoActivo || usuario.Rol == null)
                return null;

            return new SesionUsuario(usuario);
        }
    }
}
