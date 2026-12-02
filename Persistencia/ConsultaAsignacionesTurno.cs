using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using Entidades;
using Logica;

namespace Persistencia
{
    public sealed class ConsultaAsignacionesTurno : IConsultaAsignacionesTurno
    {
        public async Task<List<EmpleadoHorario>> ConsultarAsignacionesAsync(int idEmpleado, DateTime primerDia, DateTime ultimoDia)
        {
            using (var contexto = new AssistProContext())
            {
                var asignaciones = contexto.EmpleadosHorarios.AsNoTracking().Include(a => a.Horario)
                    .Where(a => a.IdEmpleado == idEmpleado && (a.FechaFin == null || a.FechaFin >= primerDia));
                if (ultimoDia < DateTime.MaxValue.Date)
                {
                    DateTime finExclusivo = ultimoDia.AddDays(1);
                    asignaciones = asignaciones.Where(a => a.FechaInicio < finExclusivo);
                }
                return await asignaciones.ToListAsync().ConfigureAwait(false);
            }
        }
    }
}
