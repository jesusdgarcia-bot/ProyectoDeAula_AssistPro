using System.Threading.Tasks;
using Entidades;

namespace Logica
{
    public interface IRepositorioMarcacion
    {
        // Devuelve la marcación registrada. Un reintento puede devolver un registro previo.
        Task<RegistroAsistencia> GuardarAsync(SesionUsuario identidad, int idDispositivo,
            string tipoMarcacion, string metodoVerificacion);
    }
}
