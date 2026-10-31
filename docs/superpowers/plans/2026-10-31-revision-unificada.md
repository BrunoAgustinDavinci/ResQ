# Pantalla de revisión unificada (REV-01) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Que los casos importados desde el Excel del Google Form y los mandados desde la página pública se revisen en una sola pantalla (la Bandeja de situaciones), de a uno, con el formulario en solo lectura, eligiendo prioridad y responsable, y con "Aceptar caso" / "Devolver" (con motivo).

**Architecture:** Se reusa la tabla de staging `FormularioExterno` (FORM-EXT). La importación deja de crear casos o mostrar una vista previa en lote: valida el Excel y carga las filas válidas como pendientes (`Origen = "Importación"`). La Bandeja pasa de listar tarjetas a mostrar "Caso N de M". Se quita el alta manual.

**Tech Stack:** ASP.NET Core MVC .NET 8, EF Core, xUnit.

**Spec:** conversación del 29–31/10/2026 (6 puntos aprobados); parte de `docs/superpowers/specs/2026-09-28-formulario-externo-design.md`.

## Global Constraints

- Solo lectura en la revisión: lo único editable son Prioridad (obligatoria) y Responsable.
- Grupos de evaluación con criterios tildados desplegados; varios abiertos a la vez (Bootstrap collapse sin `data-bs-parent`).
- Cada caso nuevo de la revisión arranca con la prioridad y el responsable del anterior; botón "Aceptar y siguiente"; no hay "aceptar todos".
- Al aceptar: mail estándar a la solicitante. Al devolver: motivo obligatorio (máx 500) por mail. Si el mail falla, se loguea.
- Filas del Excel con errores no se cargan; se listan con su motivo. Los avisos (entidad genérica, criterio no reconocido) viajan con el caso, cifrados.
- DNI repetido: se calcula al mostrar (contra casos existentes y otros pendientes), no se guarda.
- Una sola notificación por importación ("se cargaron N casos").
- Código postal de lo importado: `1663` (`ValidacionImportacion.CodigoPostalPorDefecto`).
- Alta manual (`Formulario/Create`) se elimina; `Formulario/Edit` se mantiene. Menú: "Importación", "Bandeja de situaciones".
- Cambio de esquema → actualizar `CreateResQ.sql` (`ModeloRelacionesTests` lo verifica).
- Commits en español, cortos, sin atribución. No probar en la app: `dotnet build` / `dotnet test`.

---

### Task 1: Servicio — origen, avisos, importar y aceptar con prioridad/responsable

**Files:**
- Modify: `src/ResQ.Domain/Entities/FormularioExterno.cs`, `CreateResQ.sql`
- Modify: `src/ResQ.Application/DTOs/FormularioExternoDto.cs`, `Interfaces/IFormularioExternoService.cs`, `Services/FormularioExternoService.cs`
- Test: `tests/ResQ.Tests/Application/FormularioExternoServiceTests.cs`

**Interfaces:**
- Produces:
  ```csharp
  // FormularioExterno: string Origen ("Formulario externo" | "Importación"), string? Avisos (cifrado, una por línea)
  // FormularioExternoDto: + Origen, + FechaEnvio (si es default se usa Now), + Avisos (List<string>), + DniExistente (int?)
  Task<ResultadoOperacionDto> ImportarAsync(List<FormularioExternoDto> casos, int usuarioId); // Exito; avisa una vez
  Task<ResultadoOperacionDto> AceptarAsync(int id, int usuarioId, int prioridadId, int responsableId);
  ```
- [ ] Tests: importar guarda N filas `Importación` con la fecha del form y los avisos cifrados, y crea UNA notificación por revisor; aceptar usa la prioridad y el responsable elegidos y falla si no existen; `GetPendientes` devuelve `Origen`, `Avisos` y `DniExistente` (caso ya existente o repetido en otro pendiente).
- [ ] Implementar y correr `dotnet test --filter FormularioExternoServiceTests`.
- [ ] Commit `rev-01: el servicio carga importaciones como pendientes y acepta con prioridad y responsable`.

### Task 2: Importación y baja del alta manual

**Files:**
- Modify: `src/ResQ.Web/Controllers/FormularioController.cs` (quitar `Create` GET/POST, `ImportarPreview`, `ImportarConfirmar`; agregar `Importar` GET y `ImportarArchivo` POST)
- Create: `src/ResQ.Web/Views/Formulario/Importar.cshtml`; Delete: `Views/Formulario/Create.cshtml`
- Modify: `src/ResQ.Application/Services/ImportacionService.cs` (quitar el duplicado de DNI dentro del archivo)
- Modify: `src/ResQ.Web/Views/Shared/_Layout.cshtml` (link a `Formulario/Importar`)
- Test: `tests/ResQ.Tests/Web/ImportacionControllerTests.cs`, `tests/ResQ.Tests/Application/ImportacionServiceTests.cs`

**Interfaces:**
- Consumes: Task 1 (`ImportarAsync`).
- Produces: `GET /Formulario/Importar`, `POST /Formulario/ImportarArchivo(IFormFile archivo)` → JSON `{ success, cargados, omitidos: string[] }`.

- [ ] Tests: el archivo con 1 fila válida y 1 inválida carga 1 pendiente (`Origen = Importación`, CP 1663, mail = Correo) y lista la otra; no se crea ningún `Formulario`; archivo no xlsx se rechaza; `Create` ya no existe (reflexión).
- [ ] Implementar; `ImportarArchivo` lleva `[ValidateAntiForgeryToken]`.
- [ ] Commit `rev-01: la importacion carga los casos como pendientes y se quita el alta manual`.

### Task 3: Bandeja de a un caso

**Files:**
- Create: `src/ResQ.Web/Models/RevisionCasoViewModel.cs`
- Modify: `src/ResQ.Web/Controllers/CasosExternosController.cs`, `src/ResQ.Web/Views/CasosExternos/Index.cshtml`
- Test: `tests/ResQ.Tests/Web/CasosExternosControllerTests.cs`

**Interfaces:**
- Consumes: Task 1.
- Produces: `GET /CasosExternos?n=1&prioridadId=&responsableId=`; `POST Aceptar(int id, int prioridadId, int responsableId, int n)`; `POST Rechazar(int id, string motivo, int n, int prioridadId, int responsableId)` (se muestra como "Devolver").

- [ ] Tests: `Aceptar` pasa prioridad y responsable al servicio y redirige a `Index` con `n` y las mismas elecciones; sin prioridad no acepta y avisa; sigue restringido a Administrador/Supervisor y con antiforgery; `Index` clampa `n`.
- [ ] Vista: "Caso N de M" con Anterior/Siguiente, avisos arriba, datos en solo lectura, acordeón de grupos (abiertos los que tienen criterios tildados), selects de prioridad (sin valor por defecto la primera vez) y responsable (por defecto el usuario actual), botones Aceptar caso / Devolver (textarea de motivo).
- [ ] Commit `rev-01: la bandeja revisa de a un caso con prioridad y responsable`.

### Task 4: Cierre

- [ ] `dotnet build` y `dotnet test` completos; actualizar `PLAN-DE-SEGUIMIENTO.txt` (local); `git push origin main`.

## Self-review

- Spec: 1 importación→pendientes (T2), 2 bandeja de a uno solo lectura + acordeones + selects (T3), 3 Aceptar/Devolver + mails (T1/T3), 4 unificación y vista previa descartada (T2/T3), 5 alta manual fuera (T2), 6 columnas nuevas (T1). Un mail por importación evitado con una sola notificación (T1).
