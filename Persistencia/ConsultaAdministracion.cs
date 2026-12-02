using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Data.Entity.Validation;
using System.Linq;
using System.Threading.Tasks;
using Entidades;
using Logica;
using Oracle.ManagedDataAccess.Client;

namespace Persistencia
{
    public sealed class ConsultaAdministracion : IConsultaAdministracion, IConsultaAsistenciaHospitalaria
    {
        private const int LongitudMinimaClave = 8;
        private static readonly Dictionary<Type, string> clavesAdministradas = new Dictionary<Type, string>
        {
            { typeof(Sede), nameof(Sede.IdSede) },
            { typeof(Departamento), nameof(Departamento.IdDepartamento) },
            { typeof(Cargo), nameof(Cargo.IdCargo) },
            { typeof(Empleado), nameof(Empleado.IdEmpleado) },
            { typeof(Rol), nameof(Rol.IdRol) },
            { typeof(DispositivoBiometrico), nameof(DispositivoBiometrico.IdDispositivo) },
            { typeof(Horario), nameof(Horario.IdHorario) },
            { typeof(EmpleadoHorario), nameof(EmpleadoHorario.IdEmpleadoHorario) },
            { typeof(TipoNovedad), nameof(TipoNovedad.IdTipoNovedad) },
            { typeof(Novedad), nameof(Novedad.IdNovedad) },
            { typeof(RegistroAsistencia), nameof(RegistroAsistencia.IdRegistro) },
            { typeof(Usuario), nameof(Usuario.IdUsuario) },
            { typeof(PlantillaBiometrica), nameof(PlantillaBiometrica.IdPlantilla) }
        };
        private readonly AccesoAdministrativo acceso;

        public ConsultaAdministracion() : this("A")
        {
        }

        public ConsultaAdministracion(string estadoActivo)
        {
            acceso = new AccesoAdministrativo(estadoActivo);
        }

        public Task<List<RegistroAsistencia>> ConsultarAsistenciaAsync(DateTime desde, DateTime hasta, int? idEmpleado = null,
            string busqueda = null)
        {
            return ConsultarAsistenciaAsync(desde, hasta, idEmpleado, null, null, busqueda);
        }

        public Task<List<RegistroAsistencia>> ConsultarAsistenciaAsync(DateTime desde, DateTime hasta,
            int? idEmpleado, int? idSede, int? idUnidad, string busqueda)
        {
            return ConsultaAsistencia.ConsultarRegistrosAsync(desde, hasta, idEmpleado, incluirDetalle: true,
                busqueda: busqueda, idSede: idSede, idUnidad: idUnidad);
        }

        public async Task<List<Empleado>> ListarEmpleadosAsync()
        {
            using (var contexto = new AssistProContext())
            {
                contexto.Configuration.LazyLoadingEnabled = false;
                contexto.Configuration.ProxyCreationEnabled = false;
                return await contexto.Empleados.AsNoTracking().Include(e => e.Cargo).Include(e => e.Departamento)
                    .OrderBy(e => e.Apellidos).ThenBy(e => e.Nombres).ThenBy(e => e.IdEmpleado)
                    .ToListAsync().ConfigureAwait(false);
            }
        }

        public async Task<List<CuentaAdministrada>> ListarUsuariosAsync()
        {
            using (var contexto = new AssistProContext())
            {
                return await contexto.Usuarios.AsNoTracking().OrderBy(u => u.NombreUsuario)
                    .Select(u => new CuentaAdministrada
                    {
                        IdUsuario = u.IdUsuario,
                        IdEmpleado = u.IdEmpleado,
                        IdRol = u.IdRol,
                        NombreUsuario = u.NombreUsuario,
                        CorreoAcceso = u.CorreoAcceso,
                        Empleado = u.Empleado.Nombres + " " + u.Empleado.Apellidos,
                        Rol = u.Rol.NombreRol,
                        Estado = u.Estado
                    }).ToListAsync().ConfigureAwait(false);
            }
        }

        public Task<List<Sede>> ListarSedesAsync() => ListarAsync(c => c.Sedes.OrderBy(s => s.NombreSede));
        public Task<List<Departamento>> ListarDepartamentosAsync() =>
            ListarAsync(c => c.Departamentos.Include(d => d.Sede).OrderBy(d => d.NombreDepartamento));
        public Task<List<Cargo>> ListarCargosAsync() => ListarAsync(c => c.Cargos.OrderBy(cargo => cargo.NombreCargo));
        public Task<List<Rol>> ListarRolesAsync() => ListarAsync(c => c.Roles.OrderBy(r => r.NombreRol));
        public Task<List<DispositivoBiometrico>> ListarDispositivosAsync() =>
            ListarAsync(c => c.Dispositivos.Include(d => d.Sede).OrderBy(d => d.NombreDispositivo));
        public Task<List<Horario>> ListarHorariosAsync() => ListarAsync(c => c.Horarios.OrderBy(h => h.NombreHorario));
        public Task<List<EmpleadoHorario>> ListarAsignacionesAsync() =>
            ListarAsync(c => c.EmpleadosHorarios.Include(a => a.Empleado).Include(a => a.Horario)
                .OrderByDescending(a => a.FechaInicio).ThenByDescending(a => a.IdEmpleadoHorario));
        public Task<List<TipoNovedad>> ListarTiposNovedadAsync() => ListarAsync(c => c.TiposNovedad.OrderBy(t => t.NombreTipo));
        public Task<List<Novedad>> ListarNovedadesAsync() =>
            ListarAsync(c => c.Novedades.Include(n => n.Empleado).Include(n => n.TipoNovedad)
                .OrderBy(n => n.EstadoAprobacion == "Pendiente" ? 0 : 1)
                .ThenByDescending(n => n.FechaInicio).ThenByDescending(n => n.IdNovedad));
        public Task<List<PlantillaAdministrada>> ListarPlantillasAsync() =>
            ListarAsync(c => c.PlantillasBiometricas.OrderByDescending(p => p.FechaRegistro).Select(p => new PlantillaAdministrada
            {
                IdPlantilla = p.IdPlantilla,
                IdEmpleado = p.IdEmpleado,
                Empleado = p.Empleado.Nombres + " " + p.Empleado.Apellidos,
                TipoBiometria = p.TipoBiometria,
                FechaRegistro = p.FechaRegistro
            }));

        public Task AgregarAsync<T>(SesionUsuario sesion, T registro) where T : class
        {
            if (registro == null) throw new ArgumentNullException(nameof(registro));
            ExigirTipoEditable<T>();
            return GuardarAsync(sesion, registro);
        }

        public async Task CrearUsuarioAsync(SesionUsuario sesion, Usuario usuario, string clave)
        {
            if (usuario == null) throw new ArgumentNullException(nameof(usuario));
            AccesoAdministrativo.ExigirSesion(sesion);
            if (clave == null || clave.Length < LongitudMinimaClave)
                throw new ArgumentException($"La contraseña debe tener al menos {LongitudMinimaClave} caracteres.");
            usuario.ContrasenaHash = await Task.Run(() => new ClavesPbkdf2().CrearHash(clave)).ConfigureAwait(false);
            await GuardarAsync(sesion, usuario).ConfigureAwait(false);
        }

        public Task ActualizarAsync<T>(SesionUsuario sesion, T registro, T original) where T : class
        {
            if (registro == null) throw new ArgumentNullException(nameof(registro));
            if (original == null) throw new ArgumentNullException(nameof(original));
            string clave = ExigirTipoEditable<T>();
            var propiedadClave = typeof(T).GetProperty(clave);
            int id = (int)propiedadClave.GetValue(registro);
            if (id <= 0 || id != (int)propiedadClave.GetValue(original))
                throw new ArgumentException("El identificador del registro no se puede modificar.", nameof(registro));

            return EjecutarCambioAsync(sesion, async contexto =>
            {
                var existente = await contexto.Set<T>().FindAsync(id).ConfigureAwait(false);
                if (existente == null)
                    throw new InvalidOperationException("El registro ya no existe. Actualiza la vista antes de continuar.");
                var actuales = contexto.Entry(existente).CurrentValues;
                var anteriores = actuales.Clone();
                anteriores.SetValues(original);
                foreach (string propiedad in actuales.PropertyNames)
                {
                    if (!Equals(actuales[propiedad], anteriores[propiedad]))
                        throw new InvalidOperationException("Otro proceso modificó el registro. Actualiza la vista y vuelve a editarlo.");
                }
                actuales.SetValues(registro);
            });
        }

        public async Task ActualizarUsuarioAsync(SesionUsuario sesion, Usuario usuario, CuentaAdministrada original,
            string nuevaClave = null)
        {
            if (usuario == null) throw new ArgumentNullException(nameof(usuario));
            if (original == null) throw new ArgumentNullException(nameof(original));
            AccesoAdministrativo.ExigirSesion(sesion);
            if (usuario.IdUsuario <= 0 || usuario.IdUsuario != original.IdUsuario)
                throw new ArgumentException("El identificador del usuario no se puede modificar.", nameof(usuario));
            string nuevoHash = null;
            if (!string.IsNullOrEmpty(nuevaClave))
            {
                if (nuevaClave.Length < LongitudMinimaClave || nuevaClave.Length > 1024)
                    throw new ArgumentException($"La contraseña debe tener entre {LongitudMinimaClave} y 1024 caracteres.");
                nuevoHash = await Task.Run(() => new ClavesPbkdf2().CrearHash(nuevaClave)).ConfigureAwait(false);
            }

            await EjecutarCambioAsync(sesion, async contexto =>
            {
                var existente = await contexto.Usuarios.FindAsync(usuario.IdUsuario).ConfigureAwait(false);
                if (existente == null)
                    throw new InvalidOperationException("El usuario ya no existe. Actualiza la vista antes de continuar.");
                if (existente.IdEmpleado != original.IdEmpleado || existente.IdRol != original.IdRol ||
                    existente.NombreUsuario != original.NombreUsuario || existente.CorreoAcceso != original.CorreoAcceso ||
                    existente.Estado != original.Estado)
                    throw new InvalidOperationException("Otro proceso modificó el usuario. Actualiza la vista y vuelve a editarlo.");

                existente.IdEmpleado = usuario.IdEmpleado;
                existente.IdRol = usuario.IdRol;
                existente.NombreUsuario = usuario.NombreUsuario;
                existente.CorreoAcceso = usuario.CorreoAcceso;
                existente.Estado = usuario.Estado;
                if (nuevoHash != null) existente.ContrasenaHash = nuevoHash;
            }).ConfigureAwait(false);
        }

        public Task EliminarAsync<T>(SesionUsuario sesion, int id) where T : class
        {
            ExigirTipoEditable<T>(incluirUsuariosYPlantillas: true);
            if (id <= 0) throw new ArgumentException("Selecciona un registro válido para eliminar.", nameof(id));
            return EjecutarCambioAsync(sesion, async contexto =>
            {
                var existente = await contexto.Set<T>().FindAsync(id).ConfigureAwait(false);
                if (existente == null)
                    throw new InvalidOperationException("El registro ya no existe. Actualiza la vista antes de continuar.");
                contexto.Set<T>().Remove(existente);
            });
        }

        private static string ExigirTipoEditable<T>(bool incluirUsuariosYPlantillas = false) where T : class
        {
            string clave;
            if (!clavesAdministradas.TryGetValue(typeof(T), out clave) ||
                (!incluirUsuariosYPlantillas && (typeof(T) == typeof(Usuario) || typeof(T) == typeof(PlantillaBiometrica))))
                throw new ArgumentException("El tipo de registro no admite esta operación en el panel.");
            return clave;
        }

        private static async Task<List<T>> ListarAsync<T>(Func<AssistProContext, IQueryable<T>> consulta) where T : class
        {
            using (var contexto = new AssistProContext())
            {
                contexto.Configuration.LazyLoadingEnabled = false;
                contexto.Configuration.ProxyCreationEnabled = false;
                return await consulta(contexto).AsNoTracking().ToListAsync().ConfigureAwait(false);
            }
        }

        private Task GuardarAsync<T>(SesionUsuario sesion, T registro) where T : class
        {
            return EjecutarCambioAsync(sesion, contexto =>
            {
                contexto.Set<T>().Add(registro);
                if (contexto.ChangeTracker.Entries().Count() != 1)
                    throw new ArgumentException("Selecciona las referencias existentes antes de guardar.");
                return Task.CompletedTask;
            });
        }

        private async Task EjecutarCambioAsync(SesionUsuario sesion, Func<AssistProContext, Task> cambiar)
        {
            AccesoAdministrativo.ExigirSesion(sesion);
            using (var contexto = new AssistProContext())
            {
                try
                {
                    await contexto.Database.Connection.OpenAsync().ConfigureAwait(false);
                    using (var transaccion = contexto.Database.BeginTransaction(IsolationLevel.Serializable))
                    {
                        await acceso.VerificarVigenciaAsync(contexto, sesion).ConfigureAwait(false);
                        await cambiar(contexto).ConfigureAwait(false);
                        await contexto.SaveChangesAsync().ConfigureAwait(false);
                        transaccion.Commit();
                    }
                }
                catch (DbEntityValidationException ex)
                {
                    var mensaje = ex.EntityValidationErrors.SelectMany(e => e.ValidationErrors)
                        .Select(e => e.ErrorMessage).FirstOrDefault();
                    throw new InvalidOperationException(mensaje ?? "Revisa los campos del registro.", ex);
                }
                catch (DbUpdateConcurrencyException ex)
                {
                    throw new InvalidOperationException("Otro proceso modificó o eliminó el registro. Actualiza la vista y vuelve a intentarlo.", ex);
                }
                catch (Exception ex) when (ex.GetBaseException() is OracleException errorOracle &&
                    MensajeErrorOracle(errorOracle.Number) != null)
                {
                    throw new InvalidOperationException(MensajeErrorOracle(errorOracle.Number), ex);
                }
            }
        }

        private static string MensajeErrorOracle(int numero)
        {
            switch (numero)
            {
                case 1:
                    return "Ya existe un registro con esos datos únicos.";
                case 2291:
                    return "Una de las referencias seleccionadas ya no existe. Abre el formulario de nuevo.";
                case 2292:
                    return "El registro tiene datos relacionados y no se puede eliminar. Revisa sus referencias antes de continuar.";
                case 12899:
                    return "Uno de los campos supera el tamaño permitido por Oracle.";
                case 8177:
                    return "Otro proceso modificó los datos. Actualiza la vista y vuelve a intentarlo.";
                default:
                    return null;
            }
        }

    }
}
