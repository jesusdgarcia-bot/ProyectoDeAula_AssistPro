using System;
using System.Collections.Generic;
using System.Linq;
using Entidades;

namespace Logica
{
    public static class MarcacionesAdministrativas
    {
        public static RegistroAsistencia CrearManual(RegistroAsistencia original, int idEmpleado,
            int idDispositivo, DateTime fecha, TimeSpan hora, string tipoMarcacion)
        {
            bool conservaFechaYHora = original != null && original.Fecha.Date == fecha.Date &&
                original.Hora.TimeOfDay == hora;
            DateTime horaRegistro = conservaFechaYHora ? original.Hora : fecha.Date.Add(hora);
            bool conservaVerificacion = conservaFechaYHora && original.IdEmpleado == idEmpleado &&
                original.IdDispositivo == idDispositivo && original.TipoMarcacion == tipoMarcacion;

            return new RegistroAsistencia
            {
                IdRegistro = original?.IdRegistro ?? 0,
                IdEmpleado = idEmpleado,
                IdDispositivo = idDispositivo,
                Fecha = fecha,
                Hora = horaRegistro,
                TipoMarcacion = tipoMarcacion,
                MetodoVerificacion = conservaVerificacion ? original.MetodoVerificacion ?? "Manual" : "Manual"
            };
        }

        public static RegistroAsistencia CrearFacial(int idEmpleado, int idDispositivo, DateTime instante,
            string tipoMarcacion)
        {
            return new RegistroAsistencia
            {
                IdEmpleado = idEmpleado,
                IdDispositivo = idDispositivo,
                Fecha = instante.Date,
                Hora = instante,
                TipoMarcacion = tipoMarcacion,
                MetodoVerificacion = "Facial"
            };
        }

        public static string SugerirTipo(IEnumerable<RegistroAsistencia> marcaciones, DateTime ahora)
        {
            TimeSpan ventana = TimeSpan.FromDays(1);
            var ultimaMarcacion = marcaciones
                .Select(registro => new { Registro = registro, Momento = registro.Fecha.Date.Add(registro.Hora.TimeOfDay) })
                .Where(registro => registro.Momento <= ahora && ahora - registro.Momento < ventana)
                .OrderByDescending(registro => registro.Momento)
                .ThenByDescending(registro => registro.Registro.IdRegistro)
                .FirstOrDefault()?.Registro;

            return string.Equals(ultimaMarcacion?.TipoMarcacion?.Trim(), "Entrada", StringComparison.OrdinalIgnoreCase)
                ? "Salida" : "Entrada";
        }
    }
}
