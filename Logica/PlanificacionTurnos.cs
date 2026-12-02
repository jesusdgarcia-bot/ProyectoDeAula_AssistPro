using System;
using System.Collections.Generic;
using System.Linq;
using Entidades;

namespace Logica
{
    public sealed class TurnoProgramado
    {
        internal TurnoProgramado(string nombre, DateTime inicio, DateTime fin)
        {
            Nombre = nombre;
            Inicio = inicio;
            Fin = fin;
        }

        public string Nombre { get; }
        public DateTime Inicio { get; }
        public DateTime Fin { get; }
    }

    public static class PlanificacionTurnos
    {
        public const string FormatoDias = DiasDelTurno.Formato;
        private static readonly Lazy<TimeZoneInfo> ZonaHorariaColombia = new Lazy<TimeZoneInfo>(
            () => TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time"));

        public static DateTime AhoraColombia => DateTime.SpecifyKind(
            TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, ZonaHorariaColombia.Value), DateTimeKind.Unspecified);

        public static bool EsNocturno(Horario horario)
        {
            return horario != null && horario.HoraSalida.TimeOfDay < horario.HoraEntrada.TimeOfDay;
        }

        public static bool DiasValidos(string texto)
        {
            return DiasDelTurno.Interpretar(texto) != null;
        }

        public static List<TurnoProgramado> EnIntervalo(IEnumerable<EmpleadoHorario> asignaciones, DateTime desde, DateTime hasta)
        {
            if (asignaciones == null) throw new ArgumentNullException(nameof(asignaciones));

            var fechas = FechasPosiblesDeInicio(desde, hasta);
            var turnos = new List<TurnoProgramado>();
            foreach (var asignacion in asignaciones)
            {
                turnos.AddRange(CalcularTurnos(asignacion, desde, hasta, fechas.PrimerDia, fechas.UltimoDia));
            }
            return turnos.OrderBy(turno => turno.Inicio).ThenBy(turno => turno.Fin).ToList();
        }

        internal static (DateTime PrimerDia, DateTime UltimoDia) FechasPosiblesDeInicio(DateTime desde, DateTime hasta)
        {
            if (hasta <= desde) throw new ArgumentException("La consulta de turnos requiere un intervalo válido.");

            // Una guardia puede comenzar la víspera. El instante hasta queda fuera de la consulta.
            DateTime primerDia = desde.Date == DateTime.MinValue ? desde.Date : desde.Date.AddDays(-1);
            return (primerDia, hasta.AddTicks(-1).Date);
        }

        private static IEnumerable<TurnoProgramado> CalcularTurnos(EmpleadoHorario asignacion, DateTime desde,
            DateTime hasta, DateTime primerDia, DateTime ultimoDia)
        {
            var horario = asignacion?.Horario;
            if (horario == null) yield break;

            var dias = DiasDelTurno.Interpretar(horario.DiasAplicables);
            if (dias == null) yield break;

            TimeSpan entrada = horario.HoraEntrada.TimeOfDay;
            TimeSpan duracion = horario.HoraSalida.TimeOfDay - entrada;
            if (duracion == TimeSpan.Zero) yield break;
            if (duracion < TimeSpan.Zero) duracion += TimeSpan.FromDays(1);

            DateTime inicioVigencia = asignacion.FechaInicio.Date;
            DateTime finVigencia = asignacion.FechaFin?.Date ?? ultimoDia;
            DateTime comienzo = inicioVigencia > primerDia ? inicioVigencia : primerDia;
            DateTime limite = finVigencia < ultimoDia ? finVigencia : ultimoDia;

            // La vigencia y el día de la semana corresponden a la entrada del turno.
            for (DateTime dia = comienzo; dia <= limite; dia = dia.AddDays(1))
            {
                DateTime inicioTurno = dia.Add(entrada);
                if (dias.Contains(dia.DayOfWeek) && inicioTurno < hasta && DateTime.MaxValue - inicioTurno >= duracion)
                {
                    DateTime finTurno = inicioTurno.Add(duracion);
                    if (finTurno > desde)
                        yield return new TurnoProgramado(horario.NombreHorario, inicioTurno, finTurno);
                }

                if (dia == limite) break;
            }
        }
    }
}
