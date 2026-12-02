using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using Logica;
using Oracle.ManagedDataAccess.Client;

namespace Persistencia
{
    public sealed class ConsultaDashboard : IConsultaDashboard
    {
        private readonly AccesoAdministrativo acceso;
        private readonly string estadoActivo;

        public ConsultaDashboard(string estadoActivo)
        {
            acceso = new AccesoAdministrativo(estadoActivo);
            this.estadoActivo = estadoActivo;
        }

        public async Task<ResumenDashboard> ObtenerDashboardAsync(SesionUsuario sesion, DateTime desde, DateTime hasta)
        {
            AccesoAdministrativo.ExigirSesion(sesion);
            DateTime inicio = desde.Date;
            if (inicio > hasta.Date || hasta.Date == DateTime.MaxValue.Date)
                throw new ArgumentException("El rango de fechas es inválido.");
            DateTime fin = hasta.Date.AddDays(1);

            using (var contexto = new AssistProContext())
            {
                await contexto.Database.Connection.OpenAsync().ConfigureAwait(false);
                using (var transaccion = contexto.Database.BeginTransaction(IsolationLevel.Serializable))
                {
                    await acceso.VerificarVigenciaAsync(contexto, sesion).ConfigureAwait(false);
                    int empleadosActivos = await contexto.Empleados.CountAsync(e => e.Estado == estadoActivo)
                        .ConfigureAwait(false);

                    var porDia = await ConsultarMarcacionesPorDiaAsync(contexto, inicio, fin).ConfigureAwait(false);
                    var porDepartamento = await ConsultarMarcacionesPorDepartamentoAsync(contexto, inicio, fin)
                        .ConfigureAwait(false);
                    var novedadesPorEstado = await ConsultarNovedadesPorEstadoAsync(contexto, inicio, fin)
                        .ConfigureAwait(false);

                    transaccion.Commit();
                    return new ResumenDashboard
                    {
                        EmpleadosActivos = empleadosActivos,
                        EmpleadosConMarcaciones = porDepartamento.Sum(d => d.EmpleadosConMarcaciones),
                        TotalMarcaciones = porDia.Sum(d => d.Total),
                        TotalNovedades = novedadesPorEstado.Sum(n => n.Total),
                        MarcacionesPorDia = porDia,
                        MarcacionesPorDepartamento = porDepartamento,
                        NovedadesPorEstado = novedadesPorEstado
                    };
                }
            }
        }

        private static Task<List<MarcacionesDiaDashboard>> ConsultarMarcacionesPorDiaAsync(AssistProContext contexto,
            DateTime inicio, DateTime fin)
        {
            return ConsultarReporteAsync(contexto, "FN_MARCACIONES_POR_DIA", inicio, fin, lector => new MarcacionesDiaDashboard
            {
                Dia = lector.GetDateTime(lector.GetOrdinal("Dia")),
                Total = lector.GetInt32(lector.GetOrdinal("Total")),
                Entradas = lector.GetInt32(lector.GetOrdinal("Entradas")),
                Salidas = lector.GetInt32(lector.GetOrdinal("Salidas"))
            });
        }

        private static Task<List<MarcacionesDepartamentoDashboard>> ConsultarMarcacionesPorDepartamentoAsync(
            AssistProContext contexto, DateTime inicio, DateTime fin)
        {
            return ConsultarReporteAsync(contexto, "FN_MARCACIONES_POR_UNIDAD", inicio, fin,
                lector => new MarcacionesDepartamentoDashboard
                {
                    Sede = LeerTextoOpcional(lector, "Sede"),
                    Departamento = LeerTextoOpcional(lector, "Departamento"),
                    EmpleadosConMarcaciones = lector.GetInt32(lector.GetOrdinal("EmpleadosConMarcaciones")),
                    TotalMarcaciones = lector.GetInt32(lector.GetOrdinal("TotalMarcaciones"))
                });
        }

        private static Task<List<NovedadesEstadoDashboard>> ConsultarNovedadesPorEstadoAsync(AssistProContext contexto,
            DateTime inicio, DateTime fin)
        {
            return ConsultarReporteAsync(contexto, "FN_NOVEDADES_POR_ESTADO", inicio, fin, lector => new NovedadesEstadoDashboard
            {
                Estado = LeerTextoOpcional(lector, "Estado"),
                Total = lector.GetInt32(lector.GetOrdinal("Total"))
            });
        }

        private static async Task<List<T>> ConsultarReporteAsync<T>(AssistProContext contexto, string funcion,
            DateTime inicio, DateTime fin, Func<DbDataReader, T> leerFila)
        {
            var filas = new List<T>();
            using (var comando = LlamadaOracle.Crear(contexto, funcion, OracleDbType.RefCursor))
            {
                comando.Parameters.Add("p_inicio", OracleDbType.Date).Value = inicio;
                comando.Parameters.Add("p_fin", OracleDbType.Date).Value = fin;
                using (var lector = await comando.ExecuteReaderAsync().ConfigureAwait(false))
                {
                    while (await lector.ReadAsync().ConfigureAwait(false))
                        filas.Add(leerFila(lector));
                }
            }
            return filas;
        }

        private static string LeerTextoOpcional(DbDataReader lector, string columna)
        {
            int indice = lector.GetOrdinal(columna);
            return lector.IsDBNull(indice) ? null : lector.GetString(indice);
        }
    }
}
