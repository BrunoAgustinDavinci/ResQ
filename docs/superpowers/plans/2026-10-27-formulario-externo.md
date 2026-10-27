# Formulario externo (FORM-EXT) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Pagina publica sin login para que terceros manden un caso, que queda pendiente en una bandeja donde un Supervisor/Administrador lo acepta (crea el `Formulario` real) o lo rechaza con motivo (se avisa por mail a quien lo mando).

**Architecture:** Dentro de `ResQ.Web`: controller publico `[AllowAnonymous]` + controller de bandeja `[Authorize(Roles = Administrador,Supervisor)]`. Lo publico escribe solo en la tabla de staging `FormularioExterno` (+ `FormularioExternoCriterio`), nunca en `Formulario`. La logica vive en `FormularioExternoService` (Application), que reusa `IFormularioService.CreateAsync`, `INotificacionService` y `EmailService`.

**Tech Stack:** ASP.NET Core MVC .NET 8, EF Core (SQL Server / InMemory en tests), xUnit, `IMemoryCache` para el rate limit.

**Spec:** `docs/superpowers/specs/2026-09-28-formulario-externo-design.md`

## Global Constraints

- Mismos campos que el alta interna **menos Prioridad**; validacion con `ReglasFormulario` (Dni, Altura, CodigoPostal, Telefono) — no duplicar regex.
- Cifrar con `EncryptionService`: NombreSolicitante, MailSolicitante, TelefonoSolicitante, NombreMenor, DNI, Calle, Altura, CodigoPostal, Comentarios.
- Rate limit: maximo 3 envios por hora por IP y por mail, en `IMemoryCache`. Al superarlo o con honeypot lleno se muestra igual "recibido" sin guardar nada.
- Al aceptar: estado `EsInicial`, prioridad con `Orden` mas bajo (la mas urgente), responsable = quien acepta.
- Rechazo exige motivo (max 500). Mail al solicitante en aceptar y rechazar; si el mail falla se loguea y no se revierte.
- Las FK nuevas deben mapearse con `HasForeignKey` y existir como columna en `CreateResQ.sql` (lo verifica `ModeloRelacionesTests`).
- Commits en español, cortos, sin atribucion. No probar en la app: solo `dotnet build` / `dotnet test`.

---

### Task 1: Modelo de datos

**Files:**
- Create: `src/ResQ.Domain/Entities/FormularioExterno.cs` (incluye `FormularioExternoCriterio`)
- Modify: `src/ResQ.Infrastructure/Data/ResQDbContext.cs` (DbSets + mapeos)
- Modify: `CreateResQ.sql` (tablas despues de `Formulario`/`FormularioCriterio`)

**Interfaces:**
- Produces: `FormularioExterno` (props: `Id, NombreSolicitante, MailSolicitante, TelefonoSolicitante, NombreMenor, DNI, FechaNacimiento, Edad, Calle, Altura, CodigoPostal, Comentarios, MesaArticulacion, EntidadId, Estado, MotivoRechazo, FechaEnvio, FechaRevision, IdUsuarioRevisor, IdFormularioCreado, Criterios`), constantes `EstadoPendiente/Aceptado/Rechazado`, `FormularioExternoCriterio(IdFormularioExterno, IdCriterio)`, `DbSet<FormularioExterno> FormularioExterno`, `DbSet<FormularioExternoCriterio> FormularioExternoCriterio`.

- [ ] **Step 1:** Crear la entidad con las constantes de estado como `const string` y `Estado` por defecto `Pendiente`.
- [ ] **Step 2:** En `ResQDbContext` agregar los dos `DbSet` y los mapeos con `OnDelete(DeleteBehavior.Restrict)`: clave compuesta de `FormularioExternoCriterio`; `FormularioExterno -> Entidad (EntidadId)`, `-> Usuario (IdUsuarioRevisor)`, `-> Formulario (IdFormularioCreado)`.
- [ ] **Step 3:** En `CreateResQ.sql` crear `FormularioExterno` (campos sensibles `nvarchar(max)`, `Estado nvarchar(20) NOT NULL DEFAULT 'Pendiente'`, FKs) y `FormularioExternoCriterio` (PK compuesta, FKs).
- [ ] **Step 4:** `dotnet test --filter ModeloRelacionesTests` (con la app cerrada, o `-o <dir temporal>` copiando el .sql no aplica: correr normal). Esperado: PASS (sin props sombra, columnas presentes en el script).
- [ ] **Step 5:** Commit `form-ext: tablas de staging para casos externos`.

### Task 2: FormularioExternoService

**Files:**
- Create: `src/ResQ.Application/DTOs/FormularioExternoDto.cs`
- Create: `src/ResQ.Application/Interfaces/IFormularioExternoService.cs`
- Create: `src/ResQ.Application/Services/FormularioExternoService.cs`
- Modify: `src/ResQ.Application/Services/NotificacionService.cs` (const `TipoCasoExterno = "CasoExterno"`)
- Modify: `src/ResQ.Web/Program.cs` (`AddScoped<IFormularioExternoService, FormularioExternoService>()`)
- Test: `tests/ResQ.Tests/Application/FormularioExternoServiceTests.cs`

**Interfaces:**
- Consumes: Task 1; `IFormularioService.CreateAsync(FormularioDto)`, `ReemplazarCriteriosAsync(int, IEnumerable<int>, int?)`; `INotificacionService.NotificarAsync(int, int?, string, string, string?)`; `EmailService.EnviarAsync(string, string, string)`; `EncryptionService`.
- Produces:
  ```csharp
  public class FormularioExternoDto { Id, NombreSolicitante, MailSolicitante, TelefonoSolicitante, NombreMenor, DNI,
      DateTime? FechaNacimiento, int? Edad, Calle, Altura, CodigoPostal, Comentarios, MesaArticulacion,
      int EntidadId, string? NombreEntidad, DateTime FechaEnvio, string Estado, string? MotivoRechazo,
      List<int> Criterios, List<string> CriteriosTexto }
  public interface IFormularioExternoService {
      Task<ResultadoOperacionDto> EnviarAsync(FormularioExternoDto dto);
      Task<List<FormularioExternoDto>> GetPendientesAsync();
      Task<ResultadoOperacionDto> AceptarAsync(int id, int usuarioId);   // Exito + IdFormulario
      Task<ResultadoOperacionDto> RechazarAsync(int id, int usuarioId, string motivo);
  }
  ```

- [ ] **Step 1: Tests** (`FormularioExternoServiceTests`, usando `TestDbContextFactory.Create()`, `FakeGeocodificacionService`, `new EmailService(new SmtpSettings())` — falla rapido y se loguea):
  1. `Enviar_guarda_pendiente_cifrado_y_con_criterios`: la fila queda `Pendiente`, `DNI` empieza con `ENC:`, 1 `FormularioExternoCriterio`.
  2. `Enviar_avisa_a_supervisores_y_administradores_pero_no_a_operadores`: 3 usuarios (roles Administrador/Supervisor/Operador) → 2 `Notificacion` de tipo `CasoExterno`.
  3. `Aceptar_crea_el_formulario_con_estado_inicial_prioridad_mas_urgente_y_responsable`: `Formulario` nuevo con `IdEstado` del `EsInicial`, `IdPrioridad` de menor `Orden`, `IdUsuarioResponsable` = revisor, `FechaCarga` = `FechaEnvio`, criterios copiados; la externa queda `Aceptado` con `IdFormularioCreado`.
  4. `Aceptar_dos_veces_falla`: segundo intento `Exito == false`, un solo `Formulario`.
  5. `Rechazar_exige_motivo`: motivo vacio → `Exito == false`, estado sigue `Pendiente`; con motivo → `Rechazado`, `MotivoRechazo` guardado, ningun `Formulario` creado.
  6. `GetPendientes_solo_trae_pendientes_descifrados`.
- [ ] **Step 2:** Correr; esperado FAIL (no compila: falta el servicio).
- [ ] **Step 3:** Implementar. Reglas: `EnviarAsync` cifra, guarda fila + criterios, y notifica con `NotificarAsync(u.Id, null, TipoCasoExterno, "Llegó un caso externo para revisar", "/CasosExternos")` a usuarios cuyo `Rol.Nombre` es `Administrador` o `Supervisor`. `AceptarAsync`: buscar `Pendiente` (si no, `Error("Este caso ya fue revisado.")`), tomar estado inicial y prioridad de menor `Orden` (si faltan, `Error`), `CreateAsync` con los datos descifrados, `ReemplazarCriteriosAsync`, marcar `Aceptado` (+`FechaRevision`, `IdUsuarioRevisor`, `IdFormularioCreado`), mail al solicitante dentro de `try/catch` (loguea). `RechazarAsync`: `motivo` trim no vacio y <= 500, marca `Rechazado`, mail con el motivo (mismo `try/catch`). El mail HTML escapa lo que viene del usuario con `System.Net.WebUtility.HtmlEncode`.
- [ ] **Step 4:** Correr; esperado PASS.
- [ ] **Step 5:** Commit `form-ext: servicio de casos externos (enviar, aceptar, rechazar)`.

### Task 3: Formulario publico

**Files:**
- Create: `src/ResQ.Web/Models/CasoExternoViewModel.cs`
- Create: `src/ResQ.Web/Controllers/CasoExternoController.cs`
- Create: `src/ResQ.Web/Views/CasoExterno/Nuevo.cshtml`, `Recibido.cshtml` (`Layout = null`, bootstrap por CDN)
- Modify: `src/ResQ.Web/Program.cs` (`builder.Services.AddMemoryCache();`)
- Test: `tests/ResQ.Tests/Web/CasoExternoControllerTests.cs`

**Interfaces:**
- Consumes: Task 2 (`IFormularioExternoService.EnviarAsync`), `ICatalogoService.GetEntidadesAsync()`, `GetGruposConCriteriosAsync()`, `IMemoryCache`.
- Produces: `GET /CasoExterno/Nuevo`, `POST /CasoExterno/Nuevo`, `GET /CasoExterno/Recibido`; `CasoExternoController.MaxEnviosPorHora = 3`; view model con honeypot `Sitio`.

- [ ] **Step 1: Tests** (controller con `DefaultHttpContext` y IP en `Connection.RemoteIpAddress`): (1) POST valido guarda 1 fila `Pendiente` y redirige a `Recibido`; (2) honeypot (`Sitio = "x"`) redirige a `Recibido` y no guarda; (3) el 4º envio desde la misma IP redirige a `Recibido` sin guardar; (4) modelo invalido (sin DNI) devuelve la vista, no guarda; (5) por reflexion: el controller y sus acciones llevan `[AllowAnonymous]` y el POST `[ValidateAntiForgeryToken]`.
- [ ] **Step 2:** Correr; esperado FAIL.
- [ ] **Step 3:** Implementar. El view model reusa las mismas anotaciones que `FormularioCreateViewModel` sin `PrioridadId`, mas `Sitio`. En el POST, orden: honeypot → rate limit (clave `ext:ip:{ip}` y `ext:mail:{mail en minusculas}`, contador en `IMemoryCache` con expiracion absoluta de 1h) → `ModelState` → `EnviarAsync`. La vista oculta `Sitio` con CSS fuera de pantalla (`position:absolute;left:-9999px`), `tabindex="-1"`, `autocomplete="off"`.
- [ ] **Step 4:** Correr; esperado PASS.
- [ ] **Step 5:** Commit `form-ext: formulario publico con rate limit y honeypot`.

### Task 4: Bandeja interna

**Files:**
- Create: `src/ResQ.Web/Controllers/CasosExternosController.cs`
- Create: `src/ResQ.Web/Views/CasosExternos/Index.cshtml`
- Modify: `src/ResQ.Web/Views/Shared/_Layout.cshtml` (link "Casos externos" solo para Administrador/Supervisor)
- Test: `tests/ResQ.Tests/Web/CasosExternosControllerTests.cs`

**Interfaces:**
- Consumes: Task 2 (`GetPendientesAsync`, `AceptarAsync`, `RechazarAsync`).
- Produces: `GET /CasosExternos`, `POST /CasosExternos/Aceptar` (`int id`), `POST /CasosExternos/Rechazar` (`int id, string motivo`).

- [ ] **Step 1: Tests**: (1) por reflexion `[Authorize(Roles = "Administrador,Supervisor")]` en el controller (Operador queda afuera); (2) `Aceptar` exitoso deja `TempData["SuccessMessage"]` y redirige a `Index`; (3) `Rechazar` sin motivo deja `TempData["ErrorMessage"]` y no cambia el estado.
- [ ] **Step 2:** Correr; esperado FAIL.
- [ ] **Step 3:** Implementar acciones (POST con `[ValidateAntiForgeryToken]`, usuario actual de `ClaimTypes.NameIdentifier`) y la vista: tarjeta por caso con menor, DNI, domicilio, entidad, solicitante (nombre/mail/telefono), criterios, comentarios, fecha; boton Aceptar (form POST) y Rechazar (modal con textarea `motivo` obligatorio, maxlength 500). Todo texto con encoding de Razor.
- [ ] **Step 4:** Correr; esperado PASS.
- [ ] **Step 5:** Commit `form-ext: bandeja de casos externos para supervisor y administrador`.

### Task 5: Verificacion y cierre

- [ ] **Step 1:** `dotnet build` + `dotnet test` completos; sin warnings nuevos.
- [ ] **Step 2:** Actualizar `PLAN-DE-SEGUIMIENTO.txt` (FORM-EXT hecho; requiere recrear la base) — archivo local, no se commitea.
- [ ] **Step 3:** `git push origin main`.

## Self-review (cobertura del spec)

- Modelo de datos y cifrado → Task 1–2. Flujo publico, anti-abuso, antiforgery → Task 3. Bandeja y roles → Task 4. Avisos internos (in-app + mail via cola de notificaciones, respeta preferencias de cada usuario) y mail al solicitante → Task 2. Aceptar/rechazar con defaults del spec → Task 2. Testing del spec → tests de cada task.
- Desvio menor respecto del spec: el mail a supervisores/administradores va por la cola de `NotificacionService` (con reintento y respetando sus preferencias) en vez de `EmailService` directo.
