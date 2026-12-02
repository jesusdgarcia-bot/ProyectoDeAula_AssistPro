# AssistPRO Hospital

Control de asistencia laboral del personal hospitalario. .NET Framework 4.8 (WinForms) en capas
`Entidades` / `Persistencia` / `Logica` / `WindowsForms_Presentacion`, sobre **Oracle Database**.

## Iniciar la aplicación

Configura la conexión e instala las funciones de Oracle como se indica en **Base de datos**. Abre la solución en Visual Studio y ejecuta `WindowsForms_Presentacion` como proyecto de inicio en Windows x64.

Inicia sesión con una cuenta activa y elige el perfil correspondiente. En **Mi asistencia** el personal puede marcar, consultar sus registros y ver su turno en curso o el siguiente programado. Las cuentas con rol `Administrador` o `Admin` abren el panel de administración.

## Configuración y operación hospitalaria

1. Configura **Sedes**, **Unidades y servicios** y **Cargos** antes de registrar al **Personal** y crear sus cuentas. En **Terminales de asistencia**, asocia cada terminal con la sede donde opera.
2. Guarda el ID del terminal en `WindowsForms_Presentacion/AssistPRO.local.config` y recompila. En un equipo instalado, colócalo junto al ejecutable y reinicia AssistPRO. Las instalaciones anteriores pueden seguir usando `IdDispositivoFacial` como identificador del terminal.

   ```xml
   <appSettings>
       <add key="IdTerminalAsistencia" value="ID_DEL_TERMINAL" />
   </appSettings>
   ```

3. Define los **Turnos** y sus días de inicio, por ejemplo `Lun-Vie`, `Lun,Mié,Sáb` o `Todos`. Una salida anterior a la hora de entrada corresponde al día siguiente. Una guardia de 19:00 a 07:00 que empieza el último día de la asignación sigue vigente hasta las 07:00 del día posterior. Registra la vigencia en **Asignación de turnos**.
4. En **Mi asistencia**, pulsa **Marcar entrada** o **Marcar salida** y confirma con la contraseña de la cuenta abierta. Puedes conservar puesto tu equipo de protección. Oracle usa la hora de Colombia y guarda cada marcación en su fecha real. Si una guardia cruza medianoche, la entrada y la salida pueden aparecer en fechas distintas. Se pueden registrar guardias extraordinarias aunque no haya un turno programado.
5. En **Marcaciones**, filtra por personal, sede del terminal y unidad o servicio actual del personal. El **Dashboard** agrupa las marcaciones diarias por fecha calendario. Si alguien no pudo marcar, indica al administrador la fecha, la hora y el terminal para que use **Marcación manual** o corrija el registro cuando haya conexión. Las novedades son laborales y se describen sin incluir información de pacientes.

## Piloto opcional de verificación facial

La instalación hospitalaria se entrega con la cámara deshabilitada. Antes de habilitarla, revisa la autorización y el manejo de las plantillas con el responsable de protección de datos. La marcación con contraseña está disponible también en el piloto. [Orientación de la SIC sobre datos biométricos](https://sedeelectronica.sic.gov.co/sites/default/files/normatividad/Concepto_14-118247.pdf)

En Windows x64, instala Microsoft Visual C++ Redistributable 2015–2022 x64. Desde la raíz del proyecto, compila con los modelos en la consola de desarrollador de Visual Studio. [Microsoft Visual C++ Redistributable](https://learn.microsoft.com/cpp/windows/latest-supported-vc-redist)

```powershell
msbuild .\ProyectoDeAula_AssistPro.slnx /p:PrepararBiometriaFacial=true
```

Añade `HabilitarBiometriaFacial=true` como clave y valor en `AssistPRO.local.config`. `CamaraFacial` controla el índice inicial de la cámara.

En **Biometría > Registrar rostro**, un administrador selecciona a una persona con cuenta activa. La persona mira de frente a la cámara y pulsa **Registrar rostro** para guardar su plantilla facial en Oracle. Con el rostro registrado, puede elegir su perfil, pulsar **Entrar con reconocimiento facial** y después **Verificar rostro**.

En el panel de administración, **Marcaciones > Asistencia facial** verifica el rostro y permite confirmar una entrada o salida para la persona identificada. En **Mi asistencia**, quien elija **Verificar con el rostro** realiza una nueva captura al marcar. El rostro reconocido debe corresponder a la cuenta abierta.

Cada captura toma tres muestras consecutivas de un rostro visible y obtiene un solo vector SFace. La captura directa sustituye la prueba de vida. El video se procesa en memoria en el equipo. Oracle conserva el vector normalizado y versionado en `PLANTILLA_BIOMETRICA`, junto con las marcaciones autorizadas. Si ya existe una plantilla de otro tipo para el empleado, se conserva y el registro facial se rechaza.

El reconocimiento usa una similitud de coseno mínima de `0.45` y exige un margen de `0.08` entre los dos mejores candidatos. La eficacia depende de la cámara y la iluminación. [Modelos faciales](WindowsForms_Presentacion/Modelos/README.md)

## Pruebas automatizadas

`Pruebas` es un ejecutable de .NET Framework 4.8 que se puede ejecutar sin cámara ni Oracle. Compílalo en Visual Studio y ejecuta `Pruebas/bin/Debug/Pruebas.exe`. Cubre turnos nocturnos, marcación con contraseña, permisos y reconocimiento facial. Devuelve código 1 ante un fallo.

`Scripts/Datos_Demo_Consultas.sql` carga un lote sintético de Urgencias con una guardia nocturna y marcaciones en dos días. Úsalo en una base de pruebas. Confirma o revierte el lote antes de ejecutar `Scripts/Fn_Contar_Asistencias.sql`, ya que Oracle confirma la transacción al crear la función.

## Guía para la sustentación

Con una cuenta de empleado puedes demostrar el acceso, la entrada y la salida con contraseña, el historial de marcaciones y el turno asignado.

### Cómo seguir una marcación con contraseña

1. [`Program.cs`](WindowsForms_Presentacion/Program.cs) conecta las pantallas con los servicios y los repositorios. Primero abre `FrmAcceso` y, al iniciar sesión, decide qué ventana corresponde al rol.
2. En [`FrmPrincipal.cs`](WindowsForms_Presentacion/FrmPrincipal.cs), el botón **Marcar entrada** llama a `MarcarAsync`. El formulario obtiene la contraseña y muestra el resultado.
3. [`ServicioMarcacionConClave.cs`](Logica/ServicioMarcacionConClave.cs) valida la solicitud, autentica las credenciales y comprueba con `SesionUsuario.EsLaMismaCuenta` que se verificó la cuenta abierta.
4. [`RepositorioMarcacion.cs`](Persistencia/RepositorioMarcacion.cs) llama a dos funciones de Oracle para validar la cuenta y el terminal, y obtener la hora de Colombia. El guardado ocurre en la misma transacción. Si la última marcación corresponde a un reintento del mismo tipo en el mismo terminal, devuelve ese registro.

### Ejemplos de SOLID y GRASP en el código

| Principio | Dónde se ve |
| --- | --- |
| **S** · Responsabilidad única | `DiasDelTurno` interpreta qué días se trabaja. `PlanificacionTurnos` usa esos días y las asignaciones para calcular cuándo empieza y termina cada guardia. |
| **O** · Abierto/cerrado | Se puede agregar otra implementación de `IRepositorioMarcacion` y conectarla en `Program` sin modificar los servicios que registran asistencia. |
| **L** · Sustitución de Liskov | El servicio espera que cualquier `IRepositorioMarcacion` devuelva la marcación que quedó registrada para el empleado y el terminal. La implementación puede devolver un registro previo cuando detecta un reintento. |
| **I** · Segregación de interfaces | `PanelDashboard` recibe `IConsultaDashboard`. `FrmPrincipal` recibe contratos separados para historial y turnos. |
| **D** · Inversión de dependencias | `IRepositorioMarcacion` se declara en `Logica`. `Persistencia` aporta la implementación con Oracle y `Program` la inyecta por constructor. |
| **GRASP** · Controlador | `ServicioMarcacionConClave` coordina el caso de uso, desde validar la solicitud hasta pedir que se guarde el registro. |
| **GRASP** · Experto en información | `SesionUsuario` conoce los identificadores necesarios para comparar dos cuentas. `PlanificacionTurnos` usa las asignaciones y los horarios para calcular qué guardias caen en un intervalo. |
| **GRASP** · Alta cohesión y bajo acoplamiento | `GraficoDashboard` dibuja el gráfico. `PanelDashboard` coordina la consulta y prepara lo que se muestra. Cada uno se puede modificar sin tocar el otro si su contrato se mantiene. |

### Cambios cortos para practicar en vivo

- **Cambiar el texto del botón de entrada.** Edita `entrada` en `FrmPrincipal.cs`. El texto visible y el valor `"Entrada"` que se guarda se definen por separado.
- **Cambiar el tiempo que cubre un reintento.** Modifica `VentanaDeReintento` en `RepositorioMarcacion.cs`. Busca `BuscarUltimaMarcacionRecienteAsync` para explicar cómo se aplica el intervalo incluso al pasar medianoche.
- **Explicar una guardia de 19:00 a 07:00.** Sigue `ConsultarTurnosAsync` en `ServicioConsultaTurnos.cs` y `EnIntervalo` en `PlanificacionTurnos.cs`. El caso de la guardia que empezó el día anterior está en `PruebasTurnos.cs` y se puede ejecutar sin Oracle.

## Base de datos (Entity Framework 6 Code-First + Migraciones)

- Las entidades (POCO) están en `Entidades/`.
- El `DbContext` (`AssistProContext`), el mapeo Fluent API a las tablas/columnas del diagrama
  (`Persistencia/Configuraciones/`) y las migraciones (`Persistencia/Migrations/`) están en `Persistencia/`.
- El esquema de destino es `ASISTENCIA`. Se conecta **como el usuario `ASISTENCIA`**.

### 1. Crear el usuario (una sola vez)

Conectado a `XEPDB1` como `SYSTEM` en SQL Developer:

```sql
CREATE USER ASISTENCIA IDENTIFIED BY "TuPassword"
  DEFAULT TABLESPACE USERS QUOTA UNLIMITED ON USERS;
GRANT CREATE SESSION, CREATE TABLE, CREATE SEQUENCE, CREATE VIEW, CREATE PROCEDURE TO ASISTENCIA;
```

### 2. Cadena de conexión

En `WindowsForms_Presentacion` crea `AssistPRO.oracle.config`. Visual Studio lo copia al directorio de salida. En una instalación, el archivo va junto al ejecutable. Completa los datos de conexión del entorno y protege el archivo con los permisos de Windows del equipo. El repositorio ignora este archivo.

```xml
<connectionStrings>
    <add name="AssistProContext" providerName="Oracle.ManagedDataAccess.Client"
         connectionString="User Id=ASISTENCIA;Password=CLAVE_LOCAL;Data Source=localhost:1521/XEPDB1;" />
</connectionStrings>
```

### 3. Migraciones

La migración inicial ya está generada (`Persistencia/Migrations/*_InitialCreate.cs`). Para crear las tablas, en Visual Studio:
*Herramientas > Administrador de paquetes NuGet > Consola del Administrador de paquetes*.
Los comandos llevan `-ProjectName Persistencia` (donde está el contexto) y
`-StartUpProjectName WindowsForms_Presentacion` (donde está la cadena de conexión).

```powershell
# Crea las 13 tablas (y __MigrationHistory) en Oracle
Update-Database -ProjectName Persistencia -StartUpProjectName WindowsForms_Presentacion -Verbose

# Solo ver el SQL que se ejecutaría (para revisarlo en SQL Developer)
Update-Database -Script -ProjectName Persistencia -StartUpProjectName WindowsForms_Presentacion
```

Cada vez que cambie una entidad o su mapeo:

```powershell
Add-Migration <NombreDelCambio> -ProjectName Persistencia -StartUpProjectName WindowsForms_Presentacion
Update-Database -ProjectName Persistencia -StartUpProjectName WindowsForms_Presentacion
```

Para volver atrás: `Update-Database -TargetMigration:<NombreMigracionAnterior> ...` (o `-TargetMigration:0` para quitar todo).
**Hacer commit de los archivos de `Migrations/`.**

### 4. Instalar las funciones de Oracle

Para un esquema existente, concede `CREATE PROCEDURE` al usuario `ASISTENCIA` desde una cuenta administradora si el usuario aún carece del permiso. [Privilegio requerido por Oracle](https://docs.oracle.com/en/database/oracle/oracle-database/19/lnpls/CREATE-FUNCTION-statement.html)

Una vez creadas las tablas, conecta SQL Developer como `ASISTENCIA` en el mismo servicio que usa la aplicación. Abre cada archivo y ejecútalo con **F5**.

| Archivo | Funciones | Para qué se usan |
| --- | --- | --- |
| [`Fn_Marcacion.sql`](Scripts/Fn_Marcacion.sql) | `FN_AUTORIZAR_MARCACION`, `FN_HORA_COLOMBIA` | Validar y bloquear la cuenta, el empleado y el terminal mientras se guarda la marcación. Obtener la hora del servidor en Colombia. |
| [`Fn_Dashboard.sql`](Scripts/Fn_Dashboard.sql) | `FN_MARCACIONES_POR_DIA`, `FN_MARCACIONES_POR_UNIDAD`, `FN_NOVEDADES_POR_ESTADO` | Leer los totales del panel para el período seleccionado. |

Comprueba que la siguiente consulta devuelva cinco filas con estado `VALID`.

```sql
SELECT OBJECT_NAME, STATUS
FROM USER_OBJECTS
WHERE OBJECT_TYPE = 'FUNCTION'
  AND OBJECT_NAME IN (
    'FN_AUTORIZAR_MARCACION', 'FN_HORA_COLOMBIA',
    'FN_MARCACIONES_POR_DIA', 'FN_MARCACIONES_POR_UNIDAD', 'FN_NOVEDADES_POR_ESTADO'
  )
ORDER BY OBJECT_NAME;
```

`LlamadaOracle` prepara los comandos con parámetros tipados sobre la conexión del repositorio. La aplicación mantiene el control de la transacción. Entity Framework sigue a cargo de las operaciones de lectura y escritura que ya están expresadas con LINQ y las entidades.

### Notas del modelo

- Los `ID_*` son `NUMBER(10) GENERATED ALWAYS AS IDENTITY` (Oracle 12c+): al insertar por SQL no se puede indicar el id.
- Sin borrado en cascada en ninguna FK.
- `USUARIO.ID_EMPLEADO` y `PLANTILLA_BIOMETRICA.ID_EMPLEADO` son 1 a 1 mediante índice único.
- Diferencias con el diagrama: `NUMBER(10)` en vez de `NUMBER(11)`; `VARCHAR2(n CHAR)` en vez de `BYTE`; y el proveedor de
  Oracle pone sus propios nombres a índices y FK (`IX_<TABLA>_<COLUMNA>`, `FK_<TABLA>_<COLUMNA>`), ignorando los `UQ_*`/`FK_*` del diagrama.
  Las PK sí quedan como `PK_<TABLA>`.
