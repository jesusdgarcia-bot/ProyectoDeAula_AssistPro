using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Logica
{
    public sealed class ServicioConsultaTurnos : IConsultaTurnos
    {
        private readonly IConsultaAsignacionesTurno consultaAsignaciones;

        public ServicioConsultaTurnos(IConsultaAsignacionesTurno consultaAsignaciones)
        {
            this.consultaAsignaciones = consultaAsignaciones ?? throw new ArgumentNullException(nameof(consultaAsignaciones));
        }

        public async Task<List<TurnoProgramado>> ConsultarTurnosAsync(int idEmpleado, DateTime desde, DateTime hasta)
        {
            if (idEmpleado <= 0) throw new ArgumentOutOfRangeException(nameof(idEmpleado));

            var fechas = PlanificacionTurnos.FechasPosiblesDeInicio(desde, hasta);
            var asignaciones = await consultaAsignaciones.ConsultarAsignacionesAsync(idEmpleado, fechas.PrimerDia,
                fechas.UltimoDia).ConfigureAwait(false);
            return PlanificacionTurnos.EnIntervalo(asignaciones, desde, hasta);
        }
    }
}
