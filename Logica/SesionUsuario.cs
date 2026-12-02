using System;
using Entidades;

namespace Logica
{
    public sealed class SesionUsuario
    {
        public int IdUsuario { get; }
        public int IdEmpleado { get; }
        public int IdRol { get; }
        public string NombreUsuario { get; }
        public string Nombre { get; }
        public string Rol { get; }
        public bool EsAdministrador => EsRolAdministrador(Rol);

        public SesionUsuario(Usuario usuario)
        {
            if (usuario == null) throw new ArgumentNullException(nameof(usuario));

            IdUsuario = usuario.IdUsuario;
            IdEmpleado = usuario.IdEmpleado;
            IdRol = usuario.IdRol;
            NombreUsuario = usuario.NombreUsuario;
            Nombre = usuario.Empleado.Nombres + " " + usuario.Empleado.Apellidos;
            Rol = usuario.Rol.NombreRol;
        }

        internal bool EsLaMismaCuenta(SesionUsuario otra)
        {
            return otra != null && otra.IdUsuario == IdUsuario && otra.IdEmpleado == IdEmpleado;
        }

        public static bool EsRolAdministrador(string rol)
        {
            var nombre = rol?.Trim();
            return string.Equals(nombre, "Administrador", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(nombre, "Admin", StringComparison.OrdinalIgnoreCase);
        }
    }
}
