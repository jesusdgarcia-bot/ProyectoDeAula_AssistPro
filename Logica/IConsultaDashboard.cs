using System;
using System.Threading.Tasks;

namespace Logica
{
    public interface IConsultaDashboard
    {
        Task<ResumenDashboard> ObtenerDashboardAsync(SesionUsuario sesion, DateTime desde, DateTime hasta);
    }
}
