using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Entidades;

namespace Logica
{
    public interface IConsultaTurnos
    {
        Task<List<TurnoProgramado>> ConsultarTurnosAsync(int idEmpleado, DateTime desde, DateTime hasta);
    }

    public interface IConsultaAsignacionesTurno
    {
        Task<List<EmpleadoHorario>> ConsultarAsignacionesAsync(int idEmpleado, DateTime primerDia, DateTime ultimoDia);
    }
}
