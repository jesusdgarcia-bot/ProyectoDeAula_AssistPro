using System;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using Entidades;
using Logica;
using Oracle.ManagedDataAccess.Client;

namespace Persistencia
{
    public sealed class RepositorioMarcacion : IRepositorioMarcacion
    {
        private static readonly TimeSpan VentanaDeReintento = TimeSpan.FromMinutes(1);
        private readonly string estadoActivo;

        public RepositorioMarcacion(string estadoActivo)
        {
            if (string.IsNullOrWhiteSpace(estadoActivo) || estadoActivo.Length != 1)
                throw new ArgumentException("El estado activo debe tener un carácter.", nameof(estadoActivo));
            this.estadoActivo = estadoActivo;
        }

        public async Task<RegistroAsistencia> GuardarAsync(SesionUsuario identidad, int idDispositivo,
            string tipoMarcacion, string metodoVerificacion)
        {
            if (identidad == null) throw new ArgumentNullException(nameof(identidad));

            using (var contexto = new AssistProContext())
            {
                await contexto.Database.Connection.OpenAsync().ConfigureAwait(false);
                using (var transaccion = contexto.Database.BeginTransaction())
                {
                    await ValidarYBloquearAccesoAsync(contexto, identidad, idDispositivo).ConfigureAwait(false);
                    DateTime ahora = await contexto.Database.SqlQuery<DateTime>(
                        "SELECT CAST(SYSTIMESTAMP AT TIME ZONE 'America/Bogota' AS DATE) FROM DUAL")
                        .SingleAsync().ConfigureAwait(false);
                    var registro = await ObtenerOGuardarAsync(contexto, identidad.IdEmpleado, idDispositivo,
                        tipoMarcacion, metodoVerificacion, ahora).ConfigureAwait(false);
                    transaccion.Commit();
                    return registro;
                }
            }
        }

        private async Task ValidarYBloquearAccesoAsync(AssistProContext contexto, SesionUsuario identidad, int idDispositivo)
        {
            // Mantiene vigentes la cuenta, el empleado y el dispositivo hasta guardar la marcación.
            var autorizacion = await contexto.Database.SqlQuery<decimal>(@"
                SELECT u.ID_USUARIO
                  FROM ASISTENCIA.USUARIO u
                  JOIN ASISTENCIA.EMPLEADO e ON e.ID_EMPLEADO = u.ID_EMPLEADO
                  JOIN ASISTENCIA.DISPOSITIVO_BIOMETRICO d ON d.ID_DISPOSITIVO = :dispositivo
                 WHERE u.ID_USUARIO = :usuario AND e.ID_EMPLEADO = :empleado AND u.ID_ROL = :rol
                   AND u.ESTADO = :estadoUsuario AND e.ESTADO = :estadoEmpleado AND d.ESTADO = :estadoDispositivo
                 FOR UPDATE OF u.ESTADO, e.ESTADO, d.ESTADO",
                new OracleParameter("dispositivo", OracleDbType.Int32) { Value = idDispositivo },
                new OracleParameter("usuario", OracleDbType.Int32) { Value = identidad.IdUsuario },
                new OracleParameter("empleado", OracleDbType.Int32) { Value = identidad.IdEmpleado },
                new OracleParameter("rol", OracleDbType.Int32) { Value = identidad.IdRol },
                new OracleParameter("estadoUsuario", OracleDbType.Varchar2) { Value = estadoActivo },
                new OracleParameter("estadoEmpleado", OracleDbType.Varchar2) { Value = estadoActivo },
                new OracleParameter("estadoDispositivo", OracleDbType.Varchar2) { Value = estadoActivo }
            ).ToListAsync().ConfigureAwait(false);
            if (autorizacion.Count != 1)
                throw new UnauthorizedAccessException("Comprueba que la cuenta, el empleado y el dispositivo asignado estén activos.");
        }

        private static async Task<RegistroAsistencia> ObtenerOGuardarAsync(AssistProContext contexto, int idEmpleado,
            int idDispositivo, string tipoMarcacion, string metodoVerificacion, DateTime ahora)
        {
            var ultima = await BuscarUltimaMarcacionRecienteAsync(contexto, idEmpleado, ahora).ConfigureAwait(false);
            if (ultima != null && ultima.IdDispositivo == idDispositivo &&
                string.Equals(ultima.TipoMarcacion?.Trim(), tipoMarcacion, StringComparison.OrdinalIgnoreCase))
                return ultima;

            var registro = new RegistroAsistencia
            {
                IdEmpleado = idEmpleado,
                IdDispositivo = idDispositivo,
                Fecha = ahora.Date,
                Hora = ahora,
                TipoMarcacion = tipoMarcacion,
                MetodoVerificacion = metodoVerificacion
            };
            contexto.RegistrosAsistencia.Add(registro);
            await contexto.SaveChangesAsync().ConfigureAwait(false);
            return registro;
        }

        private static async Task<RegistroAsistencia> BuscarUltimaMarcacionRecienteAsync(AssistProContext contexto,
            int idEmpleado, DateTime ahora)
        {
            DateTime inicioVentana = ahora - VentanaDeReintento;
            DateTime primerDia = inicioVentana.Date;
            DateTime diaSiguiente = ahora.Date.AddDays(1);
            var recientes = await contexto.RegistrosAsistencia.AsNoTracking()
                .Where(r => r.IdEmpleado == idEmpleado && r.Fecha >= primerDia && r.Fecha < diaSiguiente)
                .ToListAsync().ConfigureAwait(false);
            return recientes
                .Select(r => new { Registro = r, Momento = r.Fecha.Date.Add(r.Hora.TimeOfDay) })
                .Where(r => r.Momento >= inicioVentana && r.Momento <= ahora)
                .OrderByDescending(r => r.Momento)
                .ThenByDescending(r => r.Registro.IdRegistro)
                .Select(r => r.Registro)
                .FirstOrDefault();
        }
    }
}
