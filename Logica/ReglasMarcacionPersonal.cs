using System;

namespace Logica
{
    public static class ReglasMarcacionPersonal
    {
        internal static void ValidarSolicitud(SesionUsuario sesion, int idDispositivo, string tipoMarcacion)
        {
            if (sesion == null || sesion.IdUsuario <= 0 || sesion.IdEmpleado <= 0)
                throw new UnauthorizedAccessException("Inicia sesión para registrar la asistencia.");
            if (idDispositivo <= 0)
                throw new ArgumentException("Configura un terminal activo para registrar la asistencia.", nameof(idDispositivo));
            if (tipoMarcacion != "Entrada" && tipoMarcacion != "Salida")
                throw new ArgumentException("Selecciona Entrada o Salida para registrar la asistencia.", nameof(tipoMarcacion));
        }
    }
}
